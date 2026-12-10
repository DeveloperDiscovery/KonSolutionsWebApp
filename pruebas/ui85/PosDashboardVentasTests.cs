using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

/// <summary>Dashboard de ventas del POS: KPIs con comparacion, por dia y turno, hora, grupo/familia/subfamilia, forma de pago, mozo, propinas y tipo de pedido; filtros de periodo, fechas, turno, sucursal y moneda.</summary>
public class PosDashboardVentasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new();
        public string? Falla;
        public PosDashboard Datos = Ejemplo();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (u.Contains("/pos/dashboard") && Falla is not null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) });
            object data = u.Contains("/pos/dashboard") ? Datos : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" } } : u.Contains("monedas/combobox") ? new[] { new ComboboxItem { Id = "PEN", Texto = "SOLES" }, new ComboboxItem { Id = "USD", Texto = "DOLARES" } } : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
        static PosDashboard Ejemplo()
        {
            var hoy = DateTime.Today;
            return new PosDashboard
            {
                Kpis = { new() { PERIODO = 1, VENTAS = 5000, PEDIDOS = 100, PERSONAS = 320, PROPINAS = 300, PEDIDOS_CON_PROPINA = 60, VENTAS_DELIVERY_LLEVAR = 1500, COSTO_DELIVERY = 120, DIAS = 7 }, new() { PERIODO = 2, VENTAS = 4000, PEDIDOS = 80, PERSONAS = 256, PROPINAS = 320, PEDIDOS_CON_PROPINA = 50, DIAS = 7 } },
                DiasTurnos = { new() { FEC = hoy.AddDays(-1), COD_TURNO = "001", DES_TURNO = "TURNO MANANA", VENTAS = 1000, PEDIDOS = 20 }, new() { FEC = hoy.AddDays(-1), COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", VENTAS = 1500, PEDIDOS = 30 }, new() { FEC = hoy, COD_TURNO = "001", DES_TURNO = "TURNO MANANA", VENTAS = 1000, PEDIDOS = 20 }, new() { FEC = hoy, COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", VENTAS = 1500, PEDIDOS = 30 } },
                Horas = { new() { HORA = 12, VENTAS_PERIODO = 700, VENTAS_ULTIMO_DIA = 200, PEDIDOS = 20 }, new() { HORA = 13, VENTAS_PERIODO = 1400, VENTAS_ULTIMO_DIA = 500, PEDIDOS = 40 }, new() { HORA = 20, VENTAS_PERIODO = 2900, VENTAS_ULTIMO_DIA = 1800, PEDIDOS = 40 } },
                Grupos = { new() { COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S1", DES_SUB_FAMILIA = "CUARTOS", UNIDADES = 100, IMPORTE = 3000 }, new() { COD_GRUPO_PRODUCTO = "G1", DES_GRUPO = "PLATOS", COD_FAMILIA_PRODUCTO = "F1", DES_FAMILIA = "POLLOS", COD_SUB_FAMILIA_PRODUCTO = "S2", DES_SUB_FAMILIA = "MOSTRITOS", UNIDADES = 40, IMPORTE = 800 }, new() { COD_GRUPO_PRODUCTO = "G2", DES_GRUPO = "BEBIDAS", COD_FAMILIA_PRODUCTO = "F2", DES_FAMILIA = "GASEOSAS", COD_SUB_FAMILIA_PRODUCTO = "S3", DES_SUB_FAMILIA = "500 ML", UNIDADES = 300, IMPORTE = 1200 } },
                FormasPago = { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", IMPORTE = 3000, COBROS = 60 }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", IMPORTE = 2300, COBROS = 40 } },
                Mozos = { new() { COD_ENTIDAD = 21, DES_MOZO = "FLORES SILVA DANIELA", PEDIDOS = 60, PERSONAS = 190, VENTAS = 3200, PROPINAS = 200 }, new() { COD_ENTIDAD = 99, DES_MOZO = "CAJA", PEDIDOS = 40, PERSONAS = 130, VENTAS = 1800, PROPINAS = 100 } },
                PropinasDia = { new() { FEC = hoy.AddDays(-1), PROPINAS = 150, PEDIDOS_CON_PROPINA = 30, PEDIDOS = 50 }, new() { FEC = hoy, PROPINAS = 150, PEDIDOS_CON_PROPINA = 30, PEDIDOS = 50 } },
                Tipos = { new() { TIPO = "SALON", PEDIDOS = 70, PERSONAS = 220, VENTAS = 3500 }, new() { TIPO = "DELIVERY", PEDIDOS = 20, PERSONAS = 60, VENTAS = 1000, KM_PROMEDIO = 5.4m, COSTO_DELIVERY = 120 }, new() { TIPO = "PARA LLEVAR", PEDIDOS = 10, PERSONAS = 40, VENTAS = 500 } },
                Turnos = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA", HOR_INICIO = TimeSpan.FromHours(6), HOR_FINAL = TimeSpan.FromHours(14) }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", HOR_INICIO = TimeSpan.FromHours(14), HOR_FINAL = TimeSpan.FromHours(22) } }
            };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosDashboardVentas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosDashboardVentas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSDSH"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_LosUltimos7Dias_ConSusKpisYLaComparacion()
    {
        var c = await Dibuja();
        var url = _h.Urls.First(u => u.Contains("/pos/dashboard")); Assert.Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}", url); Assert.Contains($"hasta={DateTime.Today:yyyy-MM-dd}", url); Assert.Contains("moneda=PEN", url);
        Assert.Contains("5", c.Find("[data-kpi='ventas']").TextContent); Assert.Contains("S/", c.Find("[data-kpi='ventas']").TextContent); Assert.Contains("100", c.Find("[data-kpi='pedidos']").TextContent);
        Assert.Contains("320", c.Find("[data-kpi='personas']").TextContent); Assert.Contains("S/ 16 por persona", c.Find("[data-kpi='personas']").ParentElement!.TextContent);     // 5000 / 320 personas = 15.6 por persona
        Assert.Contains("50", c.Find("[data-kpi='ticket']").TextContent);                                        // 5000 / 100 pedidos = 50
        Assert.Contains("25%", c.Find("[data-kpis]").TextContent); Assert.Contains("30%", c.Find("[data-kpi='delivery']").TextContent);   // +25% contra 4000; delivery+llevar 1500/5000
        Assert.Contains("6%", c.Find("[data-kpi='propinas']").ParentElement!.TextContent);                         // 300 de 5000
        Assert.Contains("ventas", c.Markup, StringComparison.OrdinalIgnoreCase);
        foreach (var chart in new[] { "dias", "horas", "pagos", "propinas" }) Assert.Single(c.FindAll($"[data-chart='{chart}']"));
        Assert.Equal(4, c.Find("[data-chart='dias']").QuerySelectorAll("rect").Length);                          // 2 dias x 2 turnos
    }

    [Fact]
    public async Task GraficoPorHora_ElPicoNoSePisaConElEjeNiConLasEtiquetas()
    {
        var c = await Dibuja();
        var pico = c.Find("[data-chart='horas'] text.val"); Assert.NotEqual("middle", pico.GetAttribute("text-anchor"));      // va al costado del punto, no encima del eje
        Assert.Contains("paint-order:stroke", c.Markup);                                                                      // y lleva un halo del color del fondo
    }

    [Fact]
    public async Task PorGrupoFamiliaYSubfamilia_SeBajaDeNivelAlTocar()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "g:G1", "g:G2" }, c.FindAll("[data-tabla='grupos'] tr[data-fila]").Select(e => e.GetAttribute("data-fila")).ToArray());      // solo los grupos, el de mayor importe primero
        Assert.Contains("PLATOS", c.Find("tr[data-fila='g:G1']").TextContent); Assert.Contains("3.800", c.Find("tr[data-fila='g:G1']").TextContent.Replace(",", "."));
        c.Find("[data-alternar='g:G1']").Click(); Assert.Single(c.FindAll("tr[data-fila='g:G1/f:F1']"));
        c.Find("[data-alternar='g:G1/f:F1']").Click(); Assert.Equal(2, c.FindAll("tr[data-fila^='g:G1/f:F1/s:']").Count); Assert.Contains("CUARTOS", c.Markup);
        c.Find("[data-alternar='g:G1']").Click(); Assert.Empty(c.FindAll("tr[data-fila='g:G1/f:F1']"));                                                  // al cerrar el grupo se esconde su contenido
        c.Find("[data-medida='unidades']").Click(); Assert.Equal("g:G2", c.FindAll("[data-tabla='grupos'] tr[data-fila]")[0].GetAttribute("data-fila")); // por unidades gana BEBIDAS (300 contra 140)
    }

    [Fact]
    public async Task FormaDePagoMozoYTipoDePedido_MuestranSusFilas()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "1", "4" }, c.FindAll("[data-lista='pagos'] [data-forma]").Select(e => e.GetAttribute("data-forma")).ToArray()); Assert.Contains("56", c.Find("[data-forma='1']").TextContent);   // 3000 de 5300
        Assert.Contains("190", c.Find("tr[data-mozo='21']").TextContent); Assert.Contains("60 personas", c.Find("[data-tipo='DELIVERY']").TextContent);        // las personas por mozo y por tipo de pedido
        Assert.Equal(2, c.FindAll("[data-tabla='mozos'] tr[data-mozo]").Count); Assert.Contains("CAJA", c.Find("tr[data-mozo='99']").TextContent);
        Assert.Equal(new[] { "SALON", "DELIVERY", "PARA LLEVAR" }, c.FindAll("[data-tipo]").Select(e => e.GetAttribute("data-tipo")).ToArray()); Assert.Contains("5,4 km", c.Find("[data-tipo='DELIVERY']").TextContent.Replace(".", ","));
        Assert.Contains("300", c.Find("[data-propinas-total]").TextContent);
    }

    [Fact]
    public async Task Filtros_PeriodoFechasTurnoSucursalYMoneda_VuelvenAPedirLosDatos()
    {
        var c = await Dibuja(); var n0 = _h.Urls.Count(u => u.Contains("/pos/dashboard"));
        c.Find("[data-periodo='Hoy']").Click(); await Espera(() => _h.Urls.Count(u => u.Contains("/pos/dashboard")) > n0);
        var u1 = _h.Urls.Last(u => u.Contains("/pos/dashboard")); Assert.Contains($"desde={DateTime.Today:yyyy-MM-dd}", u1); Assert.Contains($"hasta={DateTime.Today:yyyy-MM-dd}", u1);
        c.Find("[data-periodo='Ayer']").Click(); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains($"desde={DateTime.Today.AddDays(-1):yyyy-MM-dd}"));
        c.Find("[data-periodo='Este mes']").Click(); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains($"desde={new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1):yyyy-MM-dd}"));
        c.Find("[data-turno='002']").Click(); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains("turno=002")); Assert.Equal("true", c.Find("[data-turno='002']").GetAttribute("aria-pressed"));
        c.Find("[data-campo='sucursal']").Change("00001"); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains("sucursal=00001"));
        c.Find("[data-campo='moneda']").Change("USD"); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains("moneda=USD")); Assert.Contains("US$", c.Find("[data-kpi='ventas']").TextContent);
        c.Find("[data-campo='desde']").Change("2026-11-01"); await Espera(() => _h.Urls.Last(u => u.Contains("/pos/dashboard")).Contains("desde=2026-11-01")); Assert.Equal("true", c.Find("[data-periodo='Fechas']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task Zoom_PropioDelDashboard_AcercaAlejaYVuelveAl100()
    {
        var c = await Dibuja();
        Assert.Equal("1", c.Find("[data-contenido]").GetAttribute("data-zoom-efectivo")); Assert.Contains("100", c.Find("[data-zoom]").TextContent);
        c.Find("[data-accion='zoom-mas']").Click(); c.Find("[data-accion='zoom-mas']").Click(); Assert.Equal("1.2", c.Find("[data-contenido]").GetAttribute("data-zoom-efectivo")); Assert.Contains("zoom:1.2", c.Find("[data-contenido]").GetAttribute("style")); Assert.Contains("120", c.Find("[data-zoom]").TextContent);
        c.Find("[data-accion='zoom-menos']").Click(); Assert.Equal("1.1", c.Find("[data-contenido]").GetAttribute("data-zoom-efectivo"));
        c.Find("[data-accion='zoom-reset']").Click(); Assert.Equal("1", c.Find("[data-contenido]").GetAttribute("data-zoom-efectivo"));
        for (var i = 0; i < 12; i++) if (!c.Find("[data-accion='zoom-menos']").HasAttribute("disabled")) c.Find("[data-accion='zoom-menos']").Click();
        Assert.Equal("0.5", c.Find("[data-contenido]").GetAttribute("data-zoom-efectivo")); Assert.True(c.Find("[data-accion='zoom-menos']").HasAttribute("disabled"));      // no baja de 50 %
    }

    [Fact]
    public async Task SinVentas_MuestraUnMensaje_YUnErrorDelServidorSeMuestra()
    {
        _h.Datos = new PosDashboard { Turnos = _h.Datos.Turnos }; var c = await Dibuja();
        Assert.Single(c.FindAll("[data-vacio]")); Assert.Empty(c.FindAll("[data-chart]"));
        _h.Falla = "El rango de fechas no es valido."; c.Find("[data-periodo='Hoy']").Click(); await Espera(() => c.FindAll("[data-error='dv']").Count == 1); Assert.Contains("rango de fechas", c.Find("[data-error='dv']").TextContent);
    }
}
