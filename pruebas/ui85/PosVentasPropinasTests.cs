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

/// <summary>Ventas y propinas del POS por mozo y por tipo de unidad comercial: KPIs con comparacion, graficos por dia, turno y hora, tablas por mozo y por tipo, y la matriz mozo x tipo; filtros y CSV.</summary>
public class PosVentasPropinasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new(); public string? Falla; public PosVpResultado Datos = Ejemplo();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (u.Contains("/pos/ventas-propinas") && Falla is not null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) });
            object data = u.Contains("/pos/ventas-propinas") ? Datos : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" } } : u.Contains("monedas/combobox") ? new[] { new ComboboxItem { Id = "PEN", Texto = "SOLES" }, new ComboboxItem { Id = "USD", Texto = "DOLARES" } } : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
        public static PosVpResultado Ejemplo()
        {
            var hoy = DateTime.Today;
            return new PosVpResultado
            {
                Totales = { new() { PERIODO = 1, VENTAS = 5000, PROPINAS = 300, PEDIDOS = 100, PEDIDOS_CON_PROPINA = 60, PERSONAS = 320, DIAS = 7 }, new() { PERIODO = 2, VENTAS = 4000, PROPINAS = 200, PEDIDOS = 90, PEDIDOS_CON_PROPINA = 40, PERSONAS = 280, DIAS = 7 } },
                Mozos =
                {
                    new() { COD_ENTIDAD = 21, DES_MOZO = "FLORES SILVA DANIELA", PEDIDOS = 60, PERSONAS = 190, VENTAS = 3200, PROPINAS = 240, PEDIDOS_CON_PROPINA = 50, VENTAS_ANTERIOR = 2000, PROPINAS_ANTERIOR = 150 },
                    new() { COD_ENTIDAD = 99, DES_MOZO = "CAJA", PEDIDOS = 40, PERSONAS = 130, VENTAS = 1800, PROPINAS = 60, PEDIDOS_CON_PROPINA = 10, VENTAS_ANTERIOR = 2000, PROPINAS_ANTERIOR = 50 }
                },
                Tipos =
                {
                    new() { COD_TIPO_UNIDAD_COMERCIAL = "MESA", DES_TIPO = "MESA", PEDIDOS = 70, PERSONAS = 250, VENTAS = 3800, PROPINAS = 280, PEDIDOS_CON_PROPINA = 55, VENTAS_ANTERIOR = 3000, PROPINAS_ANTERIOR = 180 },
                    new() { COD_TIPO_UNIDAD_COMERCIAL = "DELIV", DES_TIPO = "DELIVERY", PEDIDOS = 30, PERSONAS = 70, VENTAS = 1200, PROPINAS = 20, PEDIDOS_CON_PROPINA = 5, VENTAS_ANTERIOR = 1000, PROPINAS_ANTERIOR = 20 }
                },
                Cruce = { new() { COD_ENTIDAD = 21, COD_TIPO_UNIDAD_COMERCIAL = "MESA", PEDIDOS = 50, VENTAS = 2800, PROPINAS = 230 }, new() { COD_ENTIDAD = 21, COD_TIPO_UNIDAD_COMERCIAL = "DELIV", PEDIDOS = 10, VENTAS = 400, PROPINAS = 10 }, new() { COD_ENTIDAD = 99, COD_TIPO_UNIDAD_COMERCIAL = "MESA", PEDIDOS = 20, VENTAS = 1000, PROPINAS = 50 }, new() { COD_ENTIDAD = 99, COD_TIPO_UNIDAD_COMERCIAL = "DELIV", PEDIDOS = 20, VENTAS = 800, PROPINAS = 10 } },
                DiasTurnos = { new() { FEC = hoy.AddDays(-1), COD_TURNO = "001", DES_TURNO = "TURNO MANANA", VENTAS = 1500, PROPINAS = 100, PEDIDOS = 30 }, new() { FEC = hoy.AddDays(-1), COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", VENTAS = 1000, PROPINAS = 50, PEDIDOS = 20 }, new() { FEC = hoy, COD_TURNO = "001", DES_TURNO = "TURNO MANANA", VENTAS = 1500, PROPINAS = 100, PEDIDOS = 30 }, new() { FEC = hoy, COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", VENTAS = 1000, PROPINAS = 50, PEDIDOS = 20 } },
                Horas = { new() { HORA = 12, VENTAS = 2800, PROPINAS = 150, PEDIDOS = 40 }, new() { HORA = 13, VENTAS = 1400, PROPINAS = 100, PEDIDOS = 30 }, new() { HORA = 20, VENTAS = 800, PROPINAS = 50, PEDIDOS = 30 } },
                Turnos = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA", HOR_INICIO = TimeSpan.FromHours(6), HOR_FINAL = TimeSpan.FromHours(14) }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", HOR_INICIO = TimeSpan.FromHours(14), HOR_FINAL = TimeSpan.FromHours(22) } }
            };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    static string Ultimo(H h) => h.Urls.Last(u => u.Contains("/pos/ventas-propinas"));
    void Servicios()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
    }
    async Task<IRenderedComponent<PosVentasPropinas>> Dibuja()
    {
        Servicios(); var c = RenderComponent<PosVentasPropinas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "VENPRO"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_LosUltimos7Dias_ConKpisYSusComparaciones()
    {
        var c = await Dibuja(); var url = _h.Urls.First(u => u.Contains("/pos/ventas-propinas"));
        Assert.Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}", url); Assert.Contains("moneda=PEN", url);
        Assert.Contains("5.000", c.Find("[data-kpi='ventas']").TextContent.Replace(",", ".")); Assert.Contains("25%", c.Find("[data-kpi='ventas']").ParentElement!.TextContent);     // 5000 contra 4000
        Assert.Contains("300", c.Find("[data-kpi='propinas']").TextContent); Assert.Contains("50%", c.Find("[data-kpi='propinas']").ParentElement!.TextContent);                    // 300 contra 200
        Assert.Contains("6%", c.Find("[data-kpi='pct']").TextContent); Assert.Contains("60%", c.Find("[data-kpi='con-propina']").TextContent);                                     // 300 de 5000; 60 de 100 pedidos
        Assert.Contains("5.00", c.Find("[data-kpi='promedio']").TextContent.Replace(",", "."));                                                                                      // 300 / 60 pedidos con propina
    }

    [Fact]
    public async Task Dashboard_MuestraMozosTiposYCuatroGraficosSinSuperponerElPico()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "21", "99" }, c.FindAll("[data-panel='mozos-barras'] [data-mozo]").Select(e => e.GetAttribute("data-mozo")!).ToArray()); Assert.Contains("7.5%", c.Find("[data-panel='mozos-barras'] [data-mozo='21']").TextContent.Replace(",", "."));   // 240 de 3200
        Assert.Equal(new[] { "MESA", "DELIV" }, c.FindAll("[data-panel='tipos-barras'] [data-tipo]").Select(e => e.GetAttribute("data-tipo")!).ToArray());
        foreach (var chart in new[] { "dias", "horas", "propinas-dias", "propinas-horas" }) Assert.Single(c.FindAll($"[data-chart='{chart}']"));
        Assert.Equal(4, c.Find("[data-chart='dias']").QuerySelectorAll("rect").Length); Assert.Equal(4, c.Find("[data-chart='propinas-dias']").QuerySelectorAll("rect").Length);
        Assert.NotEqual("middle", c.Find("[data-chart='horas'] text.val").GetAttribute("text-anchor"));
    }

    [Fact]
    public async Task PorMozoYPorTipo_TablasConTotalesYVariacion_YExportan()
    {
        var c = await Dibuja(); c.Find("[data-tab='mozos']").Click();
        Assert.Equal(new[] { "21", "99" }, c.FindAll("[data-tabla='mozos'] tr[data-fila]").Select(e => e.GetAttribute("data-fila")!).ToArray());
        var f21 = c.Find("tr[data-fila='21']").TextContent.Replace(",", ".");
        Assert.Contains("7.5%", f21); Assert.Contains("83.3%", f21); Assert.Contains("60%", f21);                                                                              // propina 240 de 3200; 50 de 60 pedidos con propina; ventas 3200 contra 2000 = +60 %
        Assert.Contains("S/ 5.000", c.Find("[data-total-ventas]").TextContent.Replace(",", ".")); Assert.Contains("S/ 300", c.Find("[data-total-propinas]").TextContent);
        c.Find("[data-accion='exportar-mozos']").Click(); JSInterop.VerifyInvoke("blobViewer.descargar");
        c.Find("[data-tab='tipos']").Click(); Assert.Equal(new[] { "MESA", "DELIV" }, c.FindAll("[data-tabla='tipos'] tr[data-fila]").Select(e => e.GetAttribute("data-fila")!).ToArray()); Assert.Contains("DELIVERY", c.Find("tr[data-fila='DELIV']").TextContent);
        c.Find("[data-accion='exportar-tipos']").Click(); Assert.Equal(2, JSInterop.Invocations.Count(i => i.Identifier == "blobViewer.descargar"));
    }

    [Fact]
    public async Task Cruce_MozoPorTipo_SumaElTotal()
    {
        var c = await Dibuja(); c.Find("[data-tab='cruce']").Click();
        Assert.Contains("2,800", c.Find("[data-celda='21|MESA']").TextContent); Assert.Contains("230", c.Find("[data-celda='21|MESA']").TextContent); Assert.Contains("800", c.Find("[data-celda='99|DELIV']").TextContent);
        Assert.Contains("5,000", c.Find("[data-total-ventas]").TextContent);
    }

    [Fact]
    public async Task Filtros_PeriodoTurnoHorasMozoYTipo_VuelvenAPedirLosDatos()
    {
        var c = await Dibuja();
        c.Find("[data-periodo='Hoy']").Click(); await Espera(() => Ultimo(_h).Contains($"desde={DateTime.Today:yyyy-MM-dd}"));
        c.Find("[data-turno='002']").Click(); await Espera(() => Ultimo(_h).Contains("turno=002")); Assert.Equal("true", c.Find("[data-turno='002']").GetAttribute("aria-pressed"));
        c.Find("[data-accion='mas-filtros']").Click();
        c.Find("[data-campo='hor-desde']").Change("12"); await Espera(() => Ultimo(_h).Contains("horDesde=12"));
        c.Find("[data-campo='mozo']").Change("21"); await Espera(() => Ultimo(_h).Contains("mozo=21"));
        c.Find("[data-campo='tipo-unidad']").Change("MESA"); await Espera(() => Ultimo(_h).Contains("tipoUnidad=MESA"));
        c.Find("[data-campo='moneda']").Change("USD"); await Espera(() => Ultimo(_h).Contains("moneda=USD")); Assert.Contains("US$", c.Find("[data-kpi='ventas']").TextContent);
        c.Find("[data-campo='desde']").Change("2026-11-01"); await Espera(() => Ultimo(_h).Contains("desde=2026-11-01")); Assert.Equal("true", c.Find("[data-periodo='Fechas']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task ErrorDeLaApi_SeMuestra_YSinVentasSaleElMensajeVacio()
    {
        _h.Falla = "El rango de fechas no es valido."; Servicios(); var c = RenderComponent<PosVentasPropinas>(); await Espera(() => c.FindAll("[data-error]").Count == 1);
        Assert.Contains("rango de fechas", c.Find("[data-error]").TextContent);
    }

    [Fact]
    public async Task SinVentas_MuestraElMensajeVacio_Y_ElZoomFunciona()
    {
        _h.Datos = new PosVpResultado { Totales = { new() { PERIODO = 1 }, new() { PERIODO = 2 } } }; var c = await Dibuja();
        Assert.Single(c.FindAll("[data-vacio='1']")); Assert.Empty(c.FindAll("[data-chart]"));
        c.Find("[data-accion='zoom-mas']").Click(); Assert.Contains("zoom:1.1", c.Find("[data-contenido]").GetAttribute("style"));
    }
}
