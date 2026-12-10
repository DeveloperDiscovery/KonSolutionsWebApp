using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Logistica;
using KONSolutions.Web.Pages.Logistica;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Dashboard de consumo: KPIs con comparacion, por dia y turno, por hora, lo mas consumido, proyeccion de compras (con perecibilidad editable y CSV) y reglas de perecibilidad.</summary>
public class LogisticaConsumoDashboardTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new(); public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new();
        public ConsumoDashboard Datos = Ejemplo(); public string? Falla;
        public List<Perecibilidad> Reglas = new() { new() { NUM_PERECIBILIDAD = 7, COD_NIVEL = "F", DES_NIVEL = "Familia", DES_NOMBRE = "VERDURAS", FLG_PERECIBLE = true, NUM_DIAS_VIDA_UTIL = 4 } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); if (Falla is not null) return Json(HttpStatusCode.BadRequest, new { Success = false, Message = Falla }); return Json(HttpStatusCode.OK, new { Success = true, Data = 1 }); }
            if (u.Contains("/consumo/dashboard") && Falla is not null) return Json(HttpStatusCode.BadRequest, new { Success = false, Message = Falla });
            object data = u.Contains("/consumo/dashboard") ? Datos : u.Contains("perecibilidad/clasificaciones") ? new[] { new PerecibilidadClasificacion { COD_GRUPO_PRODUCTO = "G1", DES_GRUPO_PRODUCTO = "ALIMENTOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA_PRODUCTO = "VERDURAS", COD_SUB_FAMILIA_PRODUCTO = "S1", DES_SUB_FAMILIA_PRODUCTO = "HOJAS" } }
                : u.Contains("/consumo/perecibilidad") ? Reglas : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" } } : u.Contains("almacenes/combobox") ? new[] { new ComboboxItem { Id = "00000", Texto = "COCINA" } } : new object[0];
            return Json(HttpStatusCode.OK, new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(HttpStatusCode c, object o) => new(c) { Content = JsonContent.Create(o) };
        public static ConsumoDashboard Ejemplo(int dias = 2)
        {
            var hoy = DateTime.Today; var d = new ConsumoDashboard
            {
                Kpis = { new() { PERIODO = 1, VALOR = 1500, PRODUCTOS = 3, INSUMOS = 2, REVENTA = 1, DIAS = 7 }, new() { PERIODO = 2, VALOR = 1200, PRODUCTOS = 3, INSUMOS = 2, REVENTA = 1, DIAS = 7 } },
                Resumen = new() { CRITICOS = 2, RIESGO = 1, COMPRA_SUGERIDA = 340, PRODUCTOS_A_COMPRAR = 2 },
                Horas = { new() { HORA = 8, VALOR_PERIODO = 700, VALOR_PROMEDIO_DIA = 100 }, new() { HORA = 12, VALOR_PERIODO = 1400, VALOR_PROMEDIO_DIA = 200 }, new() { HORA = 20, VALOR_PERIODO = 350, VALOR_PROMEDIO_DIA = 50 } },
                Top = { new() { COD_PRODUCTO = "GAS1", DES_PRODUCTO = "GASEOSA 500ML", TIPO = "R", COD_UNIDAD_MEDIDA = "UND", CANTIDAD = 300, VALOR = 900 }, new() { COD_PRODUCTO = "POLLO", DES_PRODUCTO = "POLLO", TIPO = "I", COD_UNIDAD_MEDIDA = "KG", CANTIDAD = 60, VALOR = 600 } },
                Proyeccion =
                {
                    new() { COD_PRODUCTO = "GAS1", DES_PRODUCTO = "GASEOSA 500ML", TIPO = "R", COD_UNIDAD_MEDIDA = "UND", STOCK = 10, CONSUMO_DIARIO = 40, COBERTURA_DIAS = 0.25m, NUM_REPOSICION_DIAS = 1, SUGERIDO = 310, COSTO = 1, VAL_SUGERIDO = 310, COD_ESTADO = "CRITICO" },
                    new() { COD_PRODUCTO = "LECHUGA", DES_PRODUCTO = "LECHUGA", TIPO = "I", COD_UNIDAD_MEDIDA = "KG", STOCK = 50, CONSUMO_DIARIO = 5, COBERTURA_DIAS = 10, FLG_PERECIBLE = true, NUM_DIAS_VIDA_UTIL = 4, NUM_REPOSICION_DIAS = 1, EXCEDENTE_PERECIBLE = 30, COD_ESTADO = "RIESGO" },
                    new() { COD_PRODUCTO = "POLLO", DES_PRODUCTO = "POLLO", TIPO = "I", COD_UNIDAD_MEDIDA = "KG", STOCK = 300, CONSUMO_DIARIO = 8, COBERTURA_DIAS = 37.5m, NUM_REPOSICION_DIAS = 2, SUGERIDO = 30, COSTO = 1, VAL_SUGERIDO = 30, COD_ESTADO = "OK" }
                },
                Turnos = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA", HOR_INICIO = TimeSpan.FromHours(6), HOR_FINAL = TimeSpan.FromHours(14) }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", HOR_INICIO = TimeSpan.FromHours(14), HOR_FINAL = TimeSpan.FromHours(22) } }
            };
            for (var i = 0; i < dias; i++) { d.DiasTurnos.Add(new() { FEC = hoy.AddDays(-i), COD_TURNO = "001", DES_TURNO = "TURNO MANANA", VALOR = 300, CANTIDAD = 20 }); d.DiasTurnos.Add(new() { FEC = hoy.AddDays(-i), COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", VALOR = 200, CANTIDAD = 10 }); }
            return d;
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<LogisticaConsumoDashboard>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<LogisticaConsumoDashboard>(p => p.Add(x => x.CodAplicacion, "LOG").Add(x => x.CodOpcionAplicacion, "CONSUMO"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }
    static string UltimoDash(H h) => h.Urls.Last(u => u.Contains("/consumo/dashboard"));

    [Fact]
    public async Task Carga_LosUltimos7Dias_ConKpisGraficosYLoMasConsumido()
    {
        var c = await Dibuja(); var url = _h.Urls.First(u => u.Contains("/consumo/dashboard"));
        Assert.Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}", url); Assert.Contains("diasBase=14", url); Assert.Contains("diasCubrir=7", url); Assert.Contains("soloPerecibles=false", url);
        Assert.Contains("1.500", c.Find("[data-kpi='valor']").TextContent.Replace(",", ".")); Assert.Contains("25%", c.Find("[data-kpi='valor']").ParentElement!.TextContent);       // 1500 contra 1200
        Assert.Contains("2 insumos", c.Find("[data-kpi='productos']").ParentElement!.TextContent); Assert.Contains("1 de reventa", c.Find("[data-kpi='productos']").ParentElement!.TextContent);
        Assert.Equal("2", c.Find("[data-kpi='criticos']").TextContent.Trim()); Assert.Contains("340", c.Find("[data-kpi='compra']").TextContent);
        foreach (var chart in new[] { "dias", "horas" }) Assert.Single(c.FindAll($"[data-chart='{chart}']"));
        Assert.Equal(4, c.Find("[data-chart='dias']").QuerySelectorAll("rect").Length);                                   // 2 dias x 2 turnos
        Assert.Equal(new[] { "GAS1", "POLLO" }, c.FindAll("[data-tabla='top'] tr[data-producto]").Select(e => e.GetAttribute("data-producto")).ToArray());
        Assert.Contains("Reventa", c.Find("[data-tabla='top'] tr[data-producto='GAS1']").TextContent);
    }

    [Fact]
    public async Task Graficos_LasEtiquetasNoSePisan_ElPicoVaAlCostadoYElEjeSeAdelgazaConMuchosDias()
    {
        _h.Datos = H.Ejemplo(30); var c = await Dibuja();
        var dias = c.Find("[data-chart='dias']"); var ejeX = dias.QuerySelectorAll("text").Where(t => t.GetAttribute("class") != "val" && t.GetAttribute("y") == "261").ToList();
        Assert.InRange(ejeX.Count, 5, 15);                                                                              // 30 dias en 720 de ancho: no se escribe un rotulo por dia
        var pico = c.Find("[data-chart='horas'] text.val"); Assert.Equal("start", pico.GetAttribute("text-anchor")); Assert.Contains("12h", pico.TextContent);   // el pico no se centra sobre su barra: va al costado, lejos del eje
        Assert.Contains("paint-order:stroke", c.Markup);                                                                  // los numeros llevan un halo del color del fondo
    }

    [Fact]
    public async Task Filtros_TurnoTipoHorasAlmacenYProyeccion_VuelvenAPedirLosDatos()
    {
        var c = await Dibuja(); var n0 = _h.Urls.Count(u => u.Contains("/consumo/dashboard"));
        c.Find("[data-turno='002']").Click(); await Espera(() => UltimoDash(_h).Contains("turno=002")); Assert.Equal("true", c.Find("[data-turno='002']").GetAttribute("aria-pressed"));
        c.Find("[data-tipo='R']").Click(); await Espera(() => UltimoDash(_h).Contains("tipo=R"));
        c.Find("[data-periodo='Hoy']").Click(); await Espera(() => UltimoDash(_h).Contains($"desde={DateTime.Today:yyyy-MM-dd}"));
        c.Find("[data-accion='mas-filtros']").Click();
        c.Find("[data-campo='almacen']").Change("00000"); await Espera(() => UltimoDash(_h).Contains("almacen=00000"));
        c.Find("[data-campo='hor-desde']").Change("12"); await Espera(() => UltimoDash(_h).Contains("horDesde=12"));
        c.Find("[data-campo='solo-perecibles']").Change(true); await Espera(() => UltimoDash(_h).Contains("soloPerecibles=true"));
        c.Find("[data-campo='incluir-otros']").Change(true); await Espera(() => UltimoDash(_h).Contains("incluirOtros=true"));
        c.Find("[data-campo='base']").Change("30"); await Espera(() => UltimoDash(_h).Contains("diasBase=30"));
        c.Find("[data-campo='cubrir']").Change("10"); await Espera(() => UltimoDash(_h).Contains("diasCubrir=10"));
        c.Find("[data-campo='mismo-dia']").Change(true); await Espera(() => UltimoDash(_h).Contains("mismoDiaSemana=true"));
        c.Find("[data-campo='grupo']").Change("G1"); await Espera(() => UltimoDash(_h).Contains("grupo=G1")); Assert.False(c.Find("[data-campo='familia']").HasAttribute("disabled"));
        Assert.True(_h.Urls.Count(u => u.Contains("/consumo/dashboard")) > n0 + 8);
    }

    [Fact]
    public async Task Proyeccion_ListaEstadosFiltraPerecibleSeEditaYSeExporta()
    {
        var c = await Dibuja(); c.Find("[data-tab='proyeccion']").Click();
        Assert.Equal(new[] { "GAS1", "LECHUGA", "POLLO" }, c.FindAll("[data-tabla='proyeccion'] tr[data-producto]").Select(e => e.GetAttribute("data-producto")).ToArray());
        Assert.Contains("Por agotarse", c.Find("tr[data-producto='GAS1']").TextContent); Assert.Contains("4 d", c.Find("tr[data-producto='LECHUGA']").TextContent); Assert.Contains("340", c.Find("[data-total]").TextContent);
        c.Find("[data-estado='RIESGO']").Click(); Assert.Equal(new[] { "LECHUGA" }, c.FindAll("[data-tabla='proyeccion'] tr[data-producto]").Select(e => e.GetAttribute("data-producto")).ToArray());
        c.Find("[data-estado='COMPRAR']").Click(); Assert.Equal(new[] { "GAS1", "POLLO" }, c.FindAll("[data-tabla='proyeccion'] tr[data-producto]").Select(e => e.GetAttribute("data-producto")).ToArray());
        // perecibilidad del producto en la misma fila
        c.Find("tr[data-producto='GAS1'] [data-accion='editar-perecibilidad']").Click();
        c.Find("[data-campo='edit-perecible']").Change(true); c.Find("[data-campo='edit-dias']").Change("3");
        var n0 = _h.Urls.Count(u => u.Contains("/consumo/dashboard")); c.Find("[data-accion='guardar-producto']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        var w = _h.Escrituras[0]; Assert.Equal("PUT", w.Metodo); Assert.EndsWith("/consumo/perecibilidad", w.Url);
        Assert.Contains("\"GAS1\"", w.Cuerpo); Assert.Contains("\"P\"", w.Cuerpo); Assert.Contains("3", w.Cuerpo);
        await Espera(() => _h.Urls.Count(u => u.Contains("/consumo/dashboard")) > n0);                                        // al guardar se vuelve a calcular
        c.Find("[data-accion='exportar']").Click(); JSInterop.VerifyInvoke("blobViewer.descargar");
    }

    [Fact]
    public async Task ErrorDeLaApi_SeMuestraSinTumbarLaPantalla()
    {
        _h.Falla = "La fecha inicial no puede ser mayor que la final."; Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<LogisticaConsumoDashboard>(); await Espera(() => c.FindAll("[data-error]").Count == 1);
        Assert.Contains("fecha inicial", c.Find("[data-error]").TextContent);
    }

    [Fact]
    public async Task SinConsumo_MuestraElMensajeVacio()
    {
        _h.Datos = new ConsumoDashboard { Kpis = { new() { PERIODO = 1 }, new() { PERIODO = 2 } } }; var c = await Dibuja();
        Assert.Single(c.FindAll("[data-vacio='1']")); Assert.Empty(c.FindAll("[data-chart]"));
    }

    [Fact]
    public async Task Perecibilidad_ListaLasReglas_CreaUnaDeFamiliaYLaQuita()
    {
        var c = await Dibuja(); c.Find("[data-tab='perecibilidad']").Click(); await Espera(() => c.FindAll("tr[data-regla]").Count == 1);
        Assert.Contains("VERDURAS", c.Find("tr[data-regla='7']").TextContent); Assert.Contains("4 días", c.Find("tr[data-regla='7']").TextContent);
        c.Find("[data-accion='guardar-regla']").Click(); Assert.Contains("grupo", c.Find("[data-error]").TextContent);                 // sin elegir la familia no guarda
        c.Find("[data-campo='n-grupo']").Change("G1"); c.Find("[data-campo='n-familia']").Change("F1"); c.Find("[data-campo='n-dias']").Change("5");
        c.Find("[data-accion='guardar-regla']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("PUT", _h.Escrituras[0].Metodo); Assert.Contains("G1", _h.Escrituras[0].Cuerpo); Assert.Contains("F1", _h.Escrituras[0].Cuerpo); Assert.Contains("5", _h.Escrituras[0].Cuerpo);
        c.Find("[data-campo='nivel']").Change("S"); Assert.Single(c.FindAll("[data-campo='n-sub']"));
        c.Find("[data-accion='eliminar-regla']").Click(); await Espera(() => _h.Escrituras.Count == 2); Assert.Equal("DELETE", _h.Escrituras[1].Metodo); Assert.EndsWith("/perecibilidad/7", _h.Escrituras[1].Url);
    }

    [Fact]
    public async Task Zoom_PropioDelDashboard_AcercaAlejaYVuelveAl100()
    {
        var c = await Dibuja(); Assert.Contains("100", c.Find("[data-zoom]").TextContent);
        c.Find("[data-accion='zoom-mas']").Click(); Assert.Contains("zoom:1.1", c.Find("[data-contenido]").GetAttribute("style")); c.Find("[data-accion='zoom-reset']").Click(); Assert.Contains("zoom:1", c.Find("[data-contenido]").GetAttribute("style"));
    }
}
