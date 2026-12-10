using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>La grilla estandar por columnas (GridTabla): orden por valor, filtro Excel en cascada, encabezados, acciones, vacio y redimensionado.</summary>
public class GridTablaTests : TestContext
{
    record Fila(int Id, string Nombre, DateTime Fecha, decimal? Monto);

    static readonly List<Fila> Datos = new()
    {
        new(10, "beta",  new DateTime(2026, 12, 9),  1200.5m),
        new(9,  "Alfa",  new DateTime(2026, 8, 28),  80m),
        new(100,"gamma", new DateTime(2026, 1, 15),  null),
        new(2,  "alfa",  new DateTime(2026, 8, 28),  80m),
    };

    static List<GridColumna<Fila>> Columnas() => new()
    {
        new() { Titulo = "Id", Texto = f => f.Id.ToString(), Orden = f => f.Id },
        new() { Titulo = "Nombre", Texto = f => f.Nombre },
        new() { Titulo = "Fecha", Texto = f => f.Fecha.ToString("dd/MM/yyyy"), Orden = f => f.Fecha },
        new() { Titulo = "Monto", Texto = f => f.Monto?.ToString("N2"), Orden = f => f.Monto, Alineacion = GridAlineacion.Derecha },
    };

    bool _listo;
    void Prepara()
    {
        if (_listo) return; _listo = true;
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton(new HttpClient(new Vacio()) { BaseAddress = new Uri("http://x/") });
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudBlazor.MudPopoverProvider>();
    }
    class Vacio : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = System.Net.Http.Json.JsonContent.Create(new { Success = true, Data = new object[0] }) });
    }

    IRenderedComponent<GridTabla<Fila>> Dibuja(Action<ComponentParameterCollectionBuilder<GridTabla<Fila>>>? extra = null, IEnumerable<Fila>? items = null, List<GridColumna<Fila>>? cols = null)
    {
        Prepara();
        return RenderComponent<GridTabla<Fila>>(p =>
        {
            p.Add(x => x.Items, items ?? Datos).Add(x => x.Columnas, cols ?? Columnas()).Add(x => x.RowsPerPage, 50);
            extra?.Invoke(p);
        });
    }

    static List<string> Celdas(IRenderedComponent<GridTabla<Fila>> c, int columna)
        => c.FindAll("tbody tr").Select(tr => tr.QuerySelectorAll("td")[columna].TextContent.Trim()).ToList();

    [Fact]
    public void DibujaLosEncabezadosYLasCeldasDeCadaColumna()
    {
        var c = Dibuja();
        var titulos = c.FindAll("th [data-columna]").Select(x => x.TextContent.Trim()).ToList();
        Assert.Equal(new[] { "Id", "Nombre", "Fecha", "Monto" }, titulos.Select(t => t.Split(' ', '\n')[0]).ToArray());
        Assert.Equal(new[] { "10", "9", "100", "2" }, Celdas(c, 0));
        Assert.Equal(new[] { "beta", "Alfa", "gamma", "alfa" }, Celdas(c, 1));
    }

    [Fact]
    public void OrdenaPorElValorYNoPorElTexto_AscendenteYDescendente()
    {
        var c = Dibuja();
        c.Find("[data-columna='0'] .eo-titulo").Click();
        Assert.Equal(new[] { "2", "9", "10", "100" }, Celdas(c, 0));               // 9 va antes que 10 (por texto iria 10, 100, 2, 9)
        c.Find("[data-columna='0'] .eo-titulo").Click();
        Assert.Equal(new[] { "100", "10", "9", "2" }, Celdas(c, 0));
        c.Find("[data-columna='2'] .eo-titulo").Click();                             // fechas por su fecha: 28/08 antes que 09/12
        Assert.Equal(new[] { "15/01/2026", "28/08/2026", "28/08/2026", "09/12/2026" }, Celdas(c, 2));
        c.Find("[data-columna='3'] .eo-titulo").Click();                             // los nulos primero
        Assert.Equal(new[] { "", "80.00", "80.00", "1,200.50" }, Celdas(c, 3));
    }

    [Fact]
    public void ElOrdenPorTextoNoDistingueMayusculas()
    {
        var c = Dibuja();
        c.Find("[data-columna='1'] .eo-titulo").Click();
        var nombres = Celdas(c, 1);
        Assert.Equal("beta", nombres[2]); Assert.Equal("gamma", nombres[3]);
        Assert.Equal(new[] { "alfa", "Alfa" }, nombres.Take(2).OrderBy(x => x, StringComparer.Ordinal).Reverse().ToArray());   // las dos alfa juntas
    }

    [Fact]
    public void ElOrdenPorTexto_NoDistingueMayusculasDeMinusculas()
    {
        var items = new List<Fila> { new(1, "Zeta", DateTime.Today, 1m), new(2, "alfa", DateTime.Today, 1m), new(3, "Beta", DateTime.Today, 1m) };
        var c = Dibuja(items: items);
        c.Find("[data-columna='1'] .eo-titulo").Click();
        Assert.Equal(new[] { "alfa", "Beta", "Zeta" }, Celdas(c, 1));
    }

    [Fact]
    public async Task ElFiltroExcelFiltraYAvisaSiHayFiltros()
    {
        bool? hay = null;
        var c = Dibuja(p => p.Add(x => x.OnCambioFiltros, EventCallback.Factory.Create<bool>(this, v => hay = v)));
        var filtros = c.FindComponents<FiltroExcelColumna<Fila>>();
        Assert.Equal(4, filtros.Count);
        await c.InvokeAsync(() => filtros[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "beta", "gamma" }));
        Assert.Equal(new[] { "10", "100" }, Celdas(c, 0));
        Assert.True(hay);
        Assert.True(c.Instance.HayFiltros);
    }

    [Fact]
    public async Task ElFiltroEsEnCascada_CadaColumnaOfreceLoQueDejanLasOtras()
    {
        var c = Dibuja();
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "beta" }));
        var f = c.FindComponents<FiltroExcelColumna<Fila>>();
        Assert.Single(f[0].Instance.ItemsBase);                    // el Id solo ve lo que dejo el filtro de Nombre
        Assert.Equal(4, f[1].Instance.ItemsBase.Count);            // la columna filtrada ve todo: su propio filtro no cuenta
        Assert.Single(f[2].Instance.ItemsBase);
    }

    [Fact]
    public async Task VariosFiltros_SeCombinan()
    {
        var c = Dibuja();
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[2].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "28/08/2026" }));
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "Alfa" }));
        Assert.Equal(new[] { "9" }, Celdas(c, 0));
    }

    [Fact]
    public async Task ConDosFiltros_CadaColumnaOfreceLoQueDejaElOtro_YSuPropioFiltroNoCuenta()
    {
        var c = Dibuja();
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[2].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "28/08/2026" }));
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "Alfa" }));
        var f = c.FindComponents<FiltroExcelColumna<Fila>>();
        Assert.Equal(new[] { "Alfa", "alfa" }, f[1].Instance.ItemsBase.Select(x => x.Nombre).ToArray());     // Nombre ve lo que deja la Fecha (no su propio filtro)
        Assert.Equal(new[] { "Alfa" }, f[2].Instance.ItemsBase.Select(x => x.Nombre).ToArray());              // Fecha ve lo que deja el Nombre
        Assert.Single(f[0].Instance.ItemsBase);                                                                 // Id ve lo que dejan los dos
    }

    [Fact]
    public async Task LasCeldasSinValor_SeFiltranComoTextoVacio()
    {
        var c = Dibuja();
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[3].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "" }));
        Assert.Equal(new[] { "100" }, Celdas(c, 0));                                                            // el unico registro sin monto
    }

    [Fact]
    public void LosNulos_VanPrimeroAlSubirYUltimosAlBajar_VenganDondeVengan()
    {
        var items = new List<Fila> { new(1, "a", DateTime.Today, 5m), new(2, "b", DateTime.Today, null), new(3, "c", DateTime.Today, 3m), new(4, "d", DateTime.Today, null), new(5, "e", DateTime.Today, 1m), new(6, "f", DateTime.Today, 9m) };
        var c = Dibuja(items: items);
        c.Find("[data-columna='3'] .eo-titulo").Click();
        Assert.Equal(new[] { "", "", "1.00", "3.00", "5.00", "9.00" }, Celdas(c, 3));
        c.Find("[data-columna='3'] .eo-titulo").Click();
        Assert.Equal(new[] { "9.00", "5.00", "3.00", "1.00", "", "" }, Celdas(c, 3));
    }

    [Fact]
    public async Task LimpiarFiltros_QuitaTodosYAvisa_ElOrdenSeConserva()
    {
        var avisos = new List<bool>();
        var c = Dibuja(p => p.Add(x => x.OnCambioFiltros, EventCallback.Factory.Create<bool>(this, v => avisos.Add(v))));
        c.Find("[data-columna='0'] .eo-titulo").Click();
        await c.InvokeAsync(() => c.FindComponents<FiltroExcelColumna<Fila>>()[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "beta" }));
        Assert.Single(Celdas(c, 0));
        await c.InvokeAsync(() => c.Instance.LimpiarFiltros());
        Assert.Equal(new[] { "2", "9", "10", "100" }, Celdas(c, 0));
        Assert.Equal(new[] { true, false }, avisos.ToArray());
        Assert.False(c.Instance.HayFiltros);
    }

    [Fact]
    public void LasColumnasSinOrdenOSinFiltroNoLoOfrecen()
    {
        var cols = Columnas(); cols[1].Ordenable = false; cols[2].Filtrable = false;
        var c = Dibuja(cols: cols);
        Assert.NotNull(c.Find("[data-columna='1'] [data-sin-orden]"));
        Assert.Empty(c.FindAll("[data-columna='1'] .eo-flecha"));                 // sin flecha de orden
        Assert.Equal(3, c.FindComponents<FiltroExcelColumna<Fila>>().Count);     // la de Fecha no tiene filtro
        Assert.Throws<MissingEventHandlerException>(() => c.Find("[data-columna='1'] [data-sin-orden]").Click());   // el titulo no es clicable
        Assert.Equal(new[] { "beta", "Alfa", "gamma", "alfa" }, Celdas(c, 1));    // y el orden no cambia
    }

    [Fact]
    public void LaCeldaPersonalizada_ReemplazaAlTexto_YLaAlineacionSeAplica()
    {
        var cols = Columnas();
        cols[1].Celda = f => b => { b.OpenElement(0, "b"); b.AddAttribute(1, "data-celda", "nombre"); b.AddContent(2, f.Nombre.ToUpper()); b.CloseElement(); };
        var c = Dibuja(cols: cols);
        Assert.Equal("BETA", c.FindAll("[data-celda='nombre']")[0].TextContent);
        Assert.Contains("text-align:right", c.FindAll("tbody tr")[0].QuerySelectorAll("td")[3].GetAttribute("style"));
    }

    [Fact]
    public void ElFiltroOfreceElTextoNoLaClave_ElOrdenUsaLaClave()
    {
        var c = Dibuja();
        var fecha = c.FindComponents<FiltroExcelColumna<Fila>>()[2].Instance;
        Assert.Contains("28/08/2026", Datos.Select(fecha.ValorDe));
    }

    [Fact]
    public void LaColumnaDeAcciones_SoloSeDibujaSiSePide()
    {
        var sin = Dibuja();
        Assert.DoesNotContain("data-accion=\"fila\"", sin.Markup);
        var con = Dibuja(p => p.Add(x => x.Acciones, f => b => { b.OpenElement(0, "button"); b.AddAttribute(1, "data-accion", "fila"); b.AddAttribute(2, "data-id", f.Id.ToString()); b.AddContent(3, "x"); b.CloseElement(); }));
        Assert.Equal(new[] { "10", "9", "100", "2" }, con.FindAll("[data-accion='fila']").Select(x => x.GetAttribute("data-id")).ToArray());
    }

    [Fact]
    public async Task SinDatos_MuestraElTextoDeVacio_YConFiltrosSinResultadoOtroDistinto()
    {
        var c = Dibuja(p => p.Add(x => x.TextoVacio, "Aun no hay filas."), items: new List<Fila>());
        Assert.Equal("Aun no hay filas.", c.Find("[data-vacio='grilla']").TextContent.Trim());
        var d = Dibuja();
        await d.InvokeAsync(() => d.FindComponents<FiltroExcelColumna<Fila>>()[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string>()));   // un filtro que no deja nada
        Assert.Equal("Ningún registro coincide con los filtros.", d.Find("[data-vacio='grilla']").TextContent.Trim());
    }

    [Fact]
    public void LaClaveActivaElRedimensionado_SinClaveNo()
    {
        Assert.NotNull(Dibuja(p => p.Add(x => x.Clave, "mi-grilla")).Find("[data-resizable-grid='mi-grilla']"));
        var sin = Dibuja();
        Assert.DoesNotContain("data-resizable-grid", sin.Markup);
        Assert.Empty(sin.FindAll(".grid-resize-handle"));
        Assert.Single(Dibuja(p => p.Add(x => x.Clave, "otra")).FindAll(".grid-resize-handle"));
    }

    [Fact]
    public void ConSeleccionMultiple_AgregaLaColumnaDeCasillas()
    {
        Assert.Empty(Dibuja().FindAll("tbody input[type='checkbox']"));
        var c = Dibuja(p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectedItems, new HashSet<Fila>()));
        Assert.Equal(4, c.FindAll("tbody input[type='checkbox']").Count);
    }

    [Fact]
    public void LaClaseDeFila_SeAplica()
    {
        var c = Dibuja(p => p.Add(x => x.RowClassFunc, (f, i) => f.Id == 9 ? "fila-foco" : ""));
        Assert.Single(c.FindAll("tr.fila-foco"));
    }

    [Fact]
    public void SiLaListaCambia_LaGrillaSeActualizaConLosFiltrosYElOrdenVigentes()
    {
        Prepara();
        var c = RenderComponent<GridTabla<Fila>>(p => p.Add(x => x.Items, Datos).Add(x => x.Columnas, Columnas()).Add(x => x.RowsPerPage, 50));
        c.Find("[data-columna='0'] .eo-titulo").Click();
        c.SetParametersAndRender(p => p.Add(x => x.Items, Datos.Concat(new[] { new Fila(1, "nueva", DateTime.Today, 5m) }).ToList()).Add(x => x.Columnas, Columnas()));
        Assert.Equal(new[] { "1", "2", "9", "10", "100" }, Celdas(c, 0));
    }

    // ── pie con totales ──
    static List<GridColumna<Fila>> ColumnasConTotal() { var c = Columnas(); c[3].Total = l => l.Sum(f => f.Monto ?? 0).ToString("N2"); return c; }

    [Fact]
    public void ConUnaColumnaConTotal_LaGrillaLlevaSuPie_ConLaPalabraTotalYLaSuma()
    {
        var c = Dibuja(cols: ColumnasConTotal());
        Assert.Equal("1,360.50", c.Find("[data-total-columna='3']").TextContent.Trim());
        Assert.Equal("TOTAL", c.Find("[data-total-columna='0']").TextContent.Trim()); Assert.Empty(c.FindAll("[data-total-columna='1']").Where(x => x.TextContent.Trim().Length > 0));
        Assert.Contains("text-align:right", c.Find("tfoot td:nth-child(4)").GetAttribute("style") ?? "");
    }

    [Fact]
    public async Task ElTotal_SeRecalculaConLosFiltros()
    {
        var c = Dibuja(cols: ColumnasConTotal());
        var filtros = c.FindComponents<FiltroExcelColumna<Fila>>();
        await c.InvokeAsync(() => filtros[1].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "Alfa", "alfa" })); c.Render();
        Assert.Equal("160.00", c.Find("[data-total-columna='3']").TextContent.Trim());
    }

    [Fact]
    public void SinColumnasConTotal_NoHayPie()
    {
        var c = Dibuja(); Assert.Empty(c.FindAll("[data-total-columna]"));
    }
}

/// <summary>Los indicadores de lo que dispara un estado (la celda "Dispara" de la grilla de Estados).</summary>
public class EstadoDisparadoresTests : TestContext
{
    [Fact]
    public void MarcaEnVerdeLosActivosYApagaLosDemas()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose; RenderComponent<MudBlazor.MudPopoverProvider>();
        var c = RenderComponent<EstadoDisparadores>(p => p.Add(x => x.Estado, new Estado { FLG_DEFAULT = true, FLG_DISPARADOR_MAIL = false, FLG_DISPARADOR_NOTIFICACION = true, FLG_DISPARADOR_AUTORIZACION = false, FLG_DISPARADOR_AUTORIZACION_COMERCIAL = null }));
        var activos = c.FindAll("[data-indicador]").ToDictionary(x => x.GetAttribute("data-indicador")!, x => x.GetAttribute("data-activo"));
        Assert.Equal(5, activos.Count);
        Assert.Equal("1", activos["Default"]); Assert.Equal("0", activos["Mail"]); Assert.Equal("1", activos["Notificación"]);
        Assert.Equal("0", activos["Autorización"]); Assert.Equal("0", activos["Autorización comercial"]);
    }
}
