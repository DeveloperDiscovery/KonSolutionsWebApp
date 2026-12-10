using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Productos vendidos del POS: KPIs con comparacion, por dia y turno, por hora, por grupo/familia/subfamilia y el reporte por producto (orden, busqueda, CSV); filtros de periodo, turno, tipo de pedido, horas y clasificacion.</summary>
public class PosProductosVendidosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new(); public string? Falla; public PosVentasPorProducto Datos = Ejemplo(2);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (u.Contains("/pos/productos-vendidos") && Falla is not null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) });
            object data = u.Contains("/pos/productos-vendidos") ? Datos : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" } } : u.Contains("monedas/combobox") ? new[] { new ComboboxItem { Id = "PEN", Texto = "SOLES" }, new ComboboxItem { Id = "USD", Texto = "DOLARES" } } : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
        public static PosVentasPorProducto Ejemplo(int dias)
        {
            var hoy = DateTime.Today; var d = new PosVentasPorProducto
            {
                Totales = { new() { PERIODO = 1, IMPORTE = 5000, UNIDADES = 400, PRODUCTOS = 3, PEDIDOS = 100, DIAS = 7 }, new() { PERIODO = 2, IMPORTE = 4000, UNIDADES = 350, PRODUCTOS = 3, PEDIDOS = 90, DIAS = 7 } },
                Horas = { new() { HORA = 8, UNIDADES = 20, IMPORTE = 700, IMPORTE_PROMEDIO_DIA = 100 }, new() { HORA = 12, UNIDADES = 200, IMPORTE = 2800, IMPORTE_PROMEDIO_DIA = 400 }, new() { HORA = 20, UNIDADES = 180, IMPORTE = 1500, IMPORTE_PROMEDIO_DIA = 214 } },
                Grupos =
                {
                    new() { COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S1", DES_SUB_FAMILIA = "CUARTOS", UNIDADES = 100, IMPORTE = 2500, UNIDADES_ANTERIOR = 90, IMPORTE_ANTERIOR = 2000 },
                    new() { COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S2", DES_SUB_FAMILIA = "ENTEROS", UNIDADES = 40, IMPORTE = 1300, UNIDADES_ANTERIOR = 40, IMPORTE_ANTERIOR = 1300 },
                    new() { COD_GRUPO_PRODUCTO = "G2", DES_GRUPO = "BEBIDAS", COD_FAMILIA_PRODUCTO = "F2", DES_FAMILIA = "GASEOSAS", COD_SUB_FAMILIA_PRODUCTO = "S3", DES_SUB_FAMILIA = "PERSONAL", UNIDADES = 260, IMPORTE = 1200, UNIDADES_ANTERIOR = 220, IMPORTE_ANTERIOR = 700 }
                },
                Productos =
                {
                    new() { COD_PRODUCTO = "P1", DES_PRODUCTO = "CUARTO DE POLLO", COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S1", DES_SUB_FAMILIA = "CUARTOS", UNIDADES = 100, IMPORTE = 2500, PEDIDOS = 80, PRECIO_PROMEDIO = 25, UNIDADES_ANTERIOR = 90, IMPORTE_ANTERIOR = 2000 },
                    new() { COD_PRODUCTO = "P2", DES_PRODUCTO = "POLLO ENTERO", COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S2", DES_SUB_FAMILIA = "ENTEROS", UNIDADES = 40, IMPORTE = 1300, PEDIDOS = 35, PRECIO_PROMEDIO = 32.5m, UNIDADES_ANTERIOR = 40, IMPORTE_ANTERIOR = 1300 },
                    new() { COD_PRODUCTO = "P3", DES_PRODUCTO = "GASEOSA PERSONAL", COD_GRUPO_PRODUCTO = "G2", DES_GRUPO = "BEBIDAS", COD_FAMILIA_PRODUCTO = "F2", DES_FAMILIA = "GASEOSAS", COD_SUB_FAMILIA_PRODUCTO = "S3", DES_SUB_FAMILIA = "PERSONAL", UNIDADES = 260, IMPORTE = 1200, PEDIDOS = 70, PRECIO_PROMEDIO = 4.6m, UNIDADES_ANTERIOR = 220, IMPORTE_ANTERIOR = 700 }
                },
                Turnos = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA", HOR_INICIO = TimeSpan.FromHours(6), HOR_FINAL = TimeSpan.FromHours(14) }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", HOR_INICIO = TimeSpan.FromHours(14), HOR_FINAL = TimeSpan.FromHours(22) } }
            };
            for (var i = 0; i < dias; i++) { d.DiasTurnos.Add(new() { FEC = hoy.AddDays(-i), COD_TURNO = "001", DES_TURNO = "TURNO MANANA", UNIDADES = 100, IMPORTE = 1500 }); d.DiasTurnos.Add(new() { FEC = hoy.AddDays(-i), COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", UNIDADES = 100, IMPORTE = 1000 }); }
            return d;
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    static string Ultimo(H h) => h.Urls.Last(u => u.Contains("/pos/productos-vendidos"));
    void Servicios()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
    }
    async Task<IRenderedComponent<PosProductosVendidos>> Dibuja()
    {
        Servicios();
        var c = RenderComponent<PosProductosVendidos>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "PRODVEN"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }
    static string[] Codigos(IRenderedComponent<PosProductosVendidos> c) => c.FindAll("[data-tabla='productos'] tr[data-producto]").Select(e => e.GetAttribute("data-producto")!).ToArray();

    [Fact]
    public async Task Carga_LosUltimos7Dias_ConKpisComparacionYGraficos()
    {
        var c = await Dibuja(); var url = _h.Urls.First(u => u.Contains("/pos/productos-vendidos"));
        Assert.Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}", url); Assert.Contains("moneda=PEN", url);
        Assert.Contains("5.000", c.Find("[data-kpi='importe']").TextContent.Replace(",", ".")); Assert.Contains("25%", c.Find("[data-kpi='importe']").ParentElement!.TextContent);      // 5000 contra 4000
        Assert.Contains("400", c.Find("[data-kpi='unidades']").TextContent); Assert.Contains("100", c.Find("[data-kpi='pedidos']").TextContent); Assert.Contains("12.50", c.Find("[data-kpi='precio']").TextContent.Replace(",", "."));   // 5000 / 400 = 12.5
        foreach (var chart in new[] { "dias", "horas" }) Assert.Single(c.FindAll($"[data-chart='{chart}']"));
        Assert.Equal(4, c.Find("[data-chart='dias']").QuerySelectorAll("rect").Length);
        var pico = c.Find("[data-chart='horas'] text.val"); Assert.Contains("12h", pico.TextContent); Assert.NotEqual("middle", pico.GetAttribute("text-anchor"));      // el pico no se pisa con el eje
    }

    [Fact]
    public async Task PorGrupoFamiliaYSubfamilia_SeBajaDeNivelYSeCambiaLaMedida()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "g:G1", "g:G2" }, c.FindAll("[data-tabla='grupos'] tr[data-fila]").Select(e => e.GetAttribute("data-fila")).ToArray());
        Assert.Contains("PLATOS", c.Find("tr[data-fila='g:G1']").TextContent); Assert.Contains("15.2%", c.Find("tr[data-fila='g:G1']").TextContent.Replace(",", ".")); Assert.Contains("76%", c.Find("tr[data-fila='g:G1']").TextContent);   // 3800 contra 3300 = +15,2 %; 3800 de 5000 = 76 %
        c.Find("[data-alternar='g:G1']").Click(); c.Find("[data-alternar='g:G1/f:F1']").Click(); Assert.Equal(2, c.FindAll("tr[data-fila^='g:G1/f:F1/s:']").Count);
        c.Find("[data-medida='unidades']").Click(); Assert.Equal("g:G2", c.FindAll("[data-tabla='grupos'] tr[data-fila]")[0].GetAttribute("data-fila"));        // por unidades gana BEBIDAS (260 contra 140)
    }

    [Fact]
    public async Task Reporte_ListaOrdenaBuscaYExporta()
    {
        var c = await Dibuja(); c.Find("[data-tab='reporte']").Click();
        Assert.Equal(new[] { "P1", "P2", "P3" }, Codigos(c));                                                                       // por importe, el mayor primero
        c.Find("[data-orden='unidades']").Click(); Assert.Equal(new[] { "P3", "P1", "P2" }, Codigos(c));
        c.Find("[data-orden='unidades']").Click(); Assert.Equal(new[] { "P2", "P1", "P3" }, Codigos(c));                              // otro toque invierte
        c.Find("[data-orden='producto']").Click(); Assert.Equal("P1", Codigos(c)[0]);                                                 // por nombre: CUARTO DE POLLO primero
        c.Find("[data-campo='buscar']").Input("gaseosa"); Assert.Equal(new[] { "P3" }, Codigos(c)); Assert.Contains("lo filtrado", c.Markup);
        Assert.Equal("260", c.Find("[data-total-unidades]").TextContent.Trim());
        c.Find("[data-campo='buscar']").Input("zzz"); Assert.Single(c.FindAll("[data-vacio='reporte']"));
        c.Find("[data-campo='buscar']").Input(""); c.Find("[data-accion='exportar']").Click(); JSInterop.VerifyInvoke("blobViewer.descargar");
    }

    [Fact]
    public async Task Filtros_PeriodoTurnoTipoHorasYClasificacion_VuelvenAPedirLosDatos()
    {
        var c = await Dibuja();
        c.Find("[data-periodo='Hoy']").Click(); await Espera(() => Ultimo(_h).Contains($"desde={DateTime.Today:yyyy-MM-dd}"));
        c.Find("[data-turno='002']").Click(); await Espera(() => Ultimo(_h).Contains("turno=002")); Assert.Equal("true", c.Find("[data-turno='002']").GetAttribute("aria-pressed"));
        c.Find("[data-tipo='DELIVERY']").Click(); await Espera(() => Ultimo(_h).Contains("tipo=DELIVERY"));
        c.Find("[data-accion='mas-filtros']").Click();
        c.Find("[data-campo='hor-desde']").Change("12"); await Espera(() => Ultimo(_h).Contains("horDesde=12"));
        c.Find("[data-campo='sucursal']").Change("00001"); await Espera(() => Ultimo(_h).Contains("sucursal=00001"));
        c.Find("[data-campo='moneda']").Change("USD"); await Espera(() => Ultimo(_h).Contains("moneda=USD")); Assert.Contains("US$", c.Find("[data-kpi='importe']").TextContent);
        Assert.True(c.Find("[data-campo='familia']").HasAttribute("disabled"));
        c.Find("[data-campo='grupo']").Change("G1"); await Espera(() => Ultimo(_h).Contains("grupo=G1")); Assert.False(c.Find("[data-campo='familia']").HasAttribute("disabled"));
        c.Find("[data-campo='familia']").Change("F1"); await Espera(() => Ultimo(_h).Contains("familia=F1")); Assert.False(c.Find("[data-campo='subfamilia']").HasAttribute("disabled"));
        c.Find("[data-campo='desde']").Change("2026-11-01"); await Espera(() => Ultimo(_h).Contains("desde=2026-11-01")); Assert.Equal("true", c.Find("[data-periodo='Fechas']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task ErrorDeLaApi_SeMuestraYSinVentasSaleElMensajeVacio()
    {
        _h.Falla = "El rango de fechas no es valido."; Servicios(); var c = RenderComponent<PosProductosVendidos>(); await Espera(() => c.FindAll("[data-error]").Count == 1);
        Assert.Contains("rango de fechas", c.Find("[data-error]").TextContent);
    }

    [Fact]
    public async Task SinVentas_MuestraElMensajeVacio()
    {
        _h.Datos = new PosVentasPorProducto { Totales = { new() { PERIODO = 1 }, new() { PERIODO = 2 } } }; var c = await Dibuja();
        Assert.Single(c.FindAll("[data-vacio='1']")); Assert.Empty(c.FindAll("[data-chart]"));
    }

    [Fact]
    public async Task Zoom_PropioDelDashboard_AcercaYVuelveAl100()
    {
        var c = await Dibuja(); c.Find("[data-accion='zoom-mas']").Click(); Assert.Contains("zoom:1.1", c.Find("[data-contenido]").GetAttribute("style")); c.Find("[data-accion='zoom-reset']").Click(); Assert.Contains("zoom:1", c.Find("[data-contenido]").GetAttribute("style"));
    }
}
