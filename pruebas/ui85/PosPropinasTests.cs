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

/// <summary>Distribucion de propinas: vista previa del periodo (resumen y entrega por persona), liquidacion desde la caja con confirmacion, reglas de reparto (% fijo del mozo, saldo, flag del mozo, cargos) e historial.</summary>
public class PosPropinasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new(); public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public string? Falla; public PosPropVistaPrevia Vista = Ejemplo(); public decimal Efectivo = 1850; public PosPropPeriodo Periodo = new() { COD_PERIODICIDAD = "L", FEC_DESDE = DateTime.Today, FEC_HASTA = DateTime.Today };
        public PosPropReglas Reglas = new() { TAS_MOZO = 40, TAS_EMPRESA = 0, FLG_MOZO_SALDO = true, VAL_PUNTOS_MOZO = 2, Cargos = { new() { COD_CARGO = 109, DES_CARGO = "JEFE DE COCINA", FLG_PARTICIPA = true, COD_MODO = "P", VAL_VALOR = 3, PERSONAS = 2 }, new() { COD_CARGO = 112, DES_CARGO = "PORTERO", FLG_PARTICIPA = false, COD_MODO = "P", VAL_VALOR = 1, PERSONAS = 1 } } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); return Falla is not null ? Json(HttpStatusCode.BadRequest, new { Success = false, Message = Falla }) : Json(HttpStatusCode.OK, new { Success = true, Data = 13 }); }
            object data = u.Contains("/propinas/periodo-sugerido") ? Periodo : u.Contains("/propinas/vista-previa") ? Vista : u.Contains("/propinas/reglas") ? Reglas : u.Contains("/propinas/historial") ? Historial(u) : u.Contains("/pos/dashboard") ? new PosDashboard { Turnos = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA" }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE" } } } : new object[0];
            return Json(HttpStatusCode.OK, new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(HttpStatusCode c, object o) => new(c) { Content = JsonContent.Create(o) };
        static PosPropHistorial Historial(string u) => new()
        {
            Liquidaciones = { new() { NUM_LIQUIDACION = 12, FEC_DESDE = new DateTime(2026, 12, 6), FEC_HASTA = new DateTime(2026, 12, 6), VAL_PROPINAS = 286, VAL_MOZOS = 114.4m, VAL_SALDO = 171.6m, VAL_ENTREGADO = 286, PERSONAS = 2, COD_CAJA = "CAJA1", COD_ESTADO_ALIAS = "LIQ" } },
            Detalle = u.Contains("numLiquidacion=12") ? new() { new() { NUM_LIQUIDACION = 12, COD_ENTIDAD = 21, DES_NOMBRE = "FLORES SILVA DANIELA", DES_CARGO = "MOZO", VAL_PROPIA = 114.4m, VAL_SALDO = 50, VAL_TOTAL = 164.4m }, new() { NUM_LIQUIDACION = 12, COD_ENTIDAD = 30, DES_NOMBRE = "LUIS QUISPE", DES_CARGO = "JEFE DE COCINA", VAL_SALDO = 121.6m, VAL_TOTAL = 121.6m } } : new()
        };
        public static PosPropVistaPrevia Ejemplo() => new()
        {
            COD_CAJA = "CAJA1", VAL_EFECTIVO_CAJA = 1850,
            Resumen = new() { VAL_PROPINAS = 180, VAL_MOZOS = 60, VAL_EMPRESA = 0, VAL_SALDO = 120, VAL_SIN_ASIGNAR = 0, PEDIDOS = 4, TAS_MOZO = 40, TAS_EMPRESA = 0, FLG_MOZO_SALDO = true, VAL_PUNTOS_MOZO = 2, VAL_ENTREGAR = 180 },
            Personas = { new() { COD_ENTIDAD = 21, DES_NOMBRE = "FLORES SILVA DANIELA", DES_CARGO = "MOZO", FLG_MOZO = true, VAL_UNIDADES = 1, VAL_PROPIA = 40, VAL_SALDO = 32.86m, VAL_TOTAL = 72.86m }, new() { COD_ENTIDAD = 30, DES_NOMBRE = "LUIS QUISPE", DES_CARGO = "JEFE DE COCINA", VAL_UNIDADES = 1, VAL_SALDO = 49.28m, VAL_TOTAL = 49.28m }, new() { COD_ENTIDAD = 31, DES_NOMBRE = "ROSA HUAMAN", DES_CARGO = "AYUDANTE", VAL_UNIDADES = 1, VAL_FIJO = 5, VAL_TOTAL = 5 }, new() { COD_ENTIDAD = 22, DES_NOMBRE = "OTRO MOZO", DES_CARGO = "MOZO", FLG_MOZO = true, VAL_UNIDADES = 1, VAL_PROPIA = 20, VAL_SALDO = 32.86m, VAL_TOTAL = 52.86m } }
        };
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosPropinas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosPropinas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "PROP"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task VistaPrevia_MuestraElResumenLasReglasLaCajaYLaEntregaPorPersona()
    {
        var c = await Dibuja();
        Assert.Contains("desde=" + DateTime.Today.ToString("yyyy-MM-dd"), _h.Urls.First(u => u.Contains("vista-previa")));
        Assert.Contains("180.00", c.Find("[data-kpi='total']").TextContent.Replace(",", ".")); Assert.Contains("60.00", c.Find("[data-kpi='mozos']").TextContent.Replace(",", ".")); Assert.Contains("120.00", c.Find("[data-kpi='saldo']").TextContent.Replace(",", "."));
        Assert.Contains("40", c.Find("[data-regla='mozo']").TextContent); Assert.Equal("Sí", c.Find("[data-regla='flag']").TextContent.Trim());
        Assert.Contains("CAJA1", c.Find("[data-caja]").TextContent); Assert.Contains("1.850", c.Find("[data-caja]").TextContent.Replace(",", "."));
        Assert.Equal(new[] { "21", "30", "31", "22" }, c.FindAll("[data-tabla='personas'] tr[data-persona]").Select(e => e.GetAttribute("data-persona")!).ToArray());
        Assert.Contains("180.00", c.Find("[data-total-entregar]").TextContent.Replace(",", "."));
        Assert.Contains("Pendiente de liquidar", c.Find("[data-estado]").TextContent);
    }

    [Fact]
    public async Task Periodos_CambianLasFechasYPidenOtraVezLaVistaPrevia()
    {
        var c = await Dibuja();
        c.Find("[data-periodo='MES']").Click(); await Espera(() => _h.Urls.Last(u => u.Contains("vista-previa")).Contains($"desde={new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1):yyyy-MM-dd}"));
        c.Find("[data-periodo='SEMANA']").Click(); await Espera(() => _h.Urls.Last(u => u.Contains("vista-previa")).Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}"));
        c.Find("[data-periodo='TURNO']").Click(); await Espera(() => c.FindAll("[data-campo='turno']").Count == 1); c.Find("[data-campo='turno']").Change("002"); await Espera(() => _h.Urls.Last(u => u.Contains("vista-previa")).Contains("turno=002"));
        c.Find("[data-campo='desde']").Change("2026-11-01"); await Espera(() => _h.Urls.Last(u => u.Contains("vista-previa")).Contains("desde=2026-11-01"));
    }

    [Fact]
    public async Task Liquidar_PideConfirmacion_ElPeriodoSeEnviaYSeMuestraElResultado()
    {
        var c = await Dibuja();
        c.Find("[data-accion='liquidar']").Click(); Assert.Contains("Confirmar entrega de S/ 180", c.Find("[data-accion='confirmar']").TextContent); Assert.Empty(_h.Escrituras);       // todavia no se entrego nada
        c.Find("[data-accion='cancelar']").Click(); Assert.Single(c.FindAll("[data-accion='liquidar']"));
        c.Find("[data-accion='liquidar']").Click(); _h.Vista = new PosPropVistaPrevia { COD_CAJA = "CAJA1", VAL_EFECTIVO_CAJA = 1670, Resumen = new() { TAS_MOZO = 40 } };
        c.Find("[data-accion='confirmar']").Click(); await Espera(() => _h.Escrituras.Count == 1 && c.FindAll("[data-ok]").Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/propinas/liquidar", _h.Escrituras[0].Url); Assert.Contains("DIA", _h.Escrituras[0].Cuerpo);
        Assert.Contains("180", c.Find("[data-ok]").TextContent); Assert.Single(c.FindAll("[data-vacio='1']"));                                                                      // ya no queda nada por liquidar
    }

    [Fact]
    public async Task Liquidar_SeBloquea_SinCajaAperturada()
    {
        _h.Vista.COD_CAJA = null; var c = await Dibuja(); Assert.True(c.Find("[data-accion='liquidar']").HasAttribute("disabled")); Assert.Single(c.FindAll("[data-caja='sin']"));
    }

    [Fact]
    public async Task Liquidar_SeBloquea_SiLaCajaNoTieneEfectivo()
    {
        _h.Vista.VAL_EFECTIVO_CAJA = 100; var c = await Dibuja(); Assert.True(c.Find("[data-accion='liquidar']").HasAttribute("disabled")); Assert.Single(c.FindAll("[data-caja-corta]"));
    }

    [Fact]
    public async Task Liquidar_SeBloquea_ConSaldoSinAsignar()
    {
        _h.Vista.Resumen.VAL_SIN_ASIGNAR = 120; var c = await Dibuja(); Assert.True(c.Find("[data-accion='liquidar']").HasAttribute("disabled")); Assert.Single(c.FindAll("[data-sin-asignar]"));
    }

    [Fact]
    public async Task ErrorDelApi_AlLiquidar_SeMuestraSinPerderLaVista()
    {
        var c = await Dibuja(); _h.Falla = "No hay tanto efectivo en la caja para entregar las propinas.";
        c.Find("[data-accion='liquidar']").Click(); c.Find("[data-accion='confirmar']").Click(); await Espera(() => c.FindAll("[data-error]").Count == 1);
        Assert.Contains("efectivo", c.Find("[data-error]").TextContent); Assert.Single(c.FindAll("[data-tabla='personas']"));
    }

    [Fact]
    public async Task Pestanas_SoloLiquidarYHistorial_LasReglasEstanAparte()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "liquidar", "historial" }, c.FindAll("[data-tab]").Select(e => e.GetAttribute("data-tab")!).ToArray()); Assert.Contains("aparte", c.Find("[data-panel='reglas-resumen']").TextContent);
    }

    [Fact]
    public async Task Historial_ListaLasLiquidacionesYMuestraElDetalleAlTocarUnaFila()
    {
        var c = await Dibuja(); c.Find("[data-tab='historial']").Click(); await Espera(() => c.FindAll("tr[data-liq]").Count == 1);
        Assert.Contains("000012", c.Find("tr[data-liq='12']").TextContent); Assert.Contains("286.00", c.Find("tr[data-liq='12']").TextContent.Replace(",", "."));
        c.Find("tr[data-liq='12']").Click(); await Espera(() => c.FindAll("[data-detalle='12']").Count == 1);
        Assert.Equal(2, c.FindAll("[data-detalle='12'] tr[data-persona-liq]").Count); Assert.Contains("LUIS QUISPE", c.Find("[data-detalle='12']").TextContent);
        c.Find("tr[data-liq='12']").Click(); Assert.Empty(c.FindAll("[data-detalle='12']"));
    }

    [Fact]
    public async Task Exportar_GeneraElCsvDeLaEntrega()
    {
        var c = await Dibuja(); c.Find("[data-accion='exportar']").Click(); JSInterop.VerifyInvoke("blobViewer.descargar");
    }

    [Fact]
    public async Task Periodicidad_SemanalProponeElSiguientePeriodoYSePuedeVolverAUsar()
    {
        var lun = new DateTime(2026, 11, 30); _h.Periodo = new() { COD_PERIODICIDAD = "S", FEC_DESDE = lun, FEC_HASTA = lun.AddDays(6), FEC_ULTIMA = lun.AddDays(-1) };
        var c = await Dibuja();
        Assert.Contains("semanal", c.Find("[data-periodicidad-aviso]").TextContent); Assert.Contains("30/11/2026 al 06/12/2026", c.Find("[data-periodicidad-aviso]").TextContent);
        Assert.Equal("true", c.Find("[data-periodo='SEMANA']").GetAttribute("aria-pressed")); Assert.Equal("2026-11-30", c.Find("[data-campo='desde']").GetAttribute("value")); Assert.Equal("2026-12-06", c.Find("[data-campo='hasta']").GetAttribute("value"));
        Assert.Contains(_h.Urls, u => u.Contains("vista-previa") && u.Contains("desde=2026-11-30") && u.Contains("hasta=2026-12-06"));
        c.Find("[data-periodo='DIA']").Click(); c.Find("[data-accion='usar-sugerido']").Click(); await Espera(() => c.Find("[data-periodo='SEMANA']").GetAttribute("aria-pressed") == "true");
        Assert.Equal("2026-12-06", c.Find("[data-campo='hasta']").GetAttribute("value"));
    }

    [Fact]
    public async Task Periodicidad_PorTurno_AbreEnPorTurno_ConLaFechaDeHoyDelCliente()
    {
        var hoy = DateTime.Today; _h.Periodo = new() { COD_PERIODICIDAD = "T", FEC_DESDE = hoy, FEC_HASTA = hoy, FEC_ULTIMA = hoy.AddDays(-1), COD_TURNO = "002" };
        var c = await Dibuja();
        Assert.Equal("true", c.Find("[data-periodo='TURNO']").GetAttribute("aria-pressed")); Assert.Equal("false", c.Find("[data-periodo='DIA']").GetAttribute("aria-pressed"));
        Assert.Equal(hoy.ToString("yyyy-MM-dd"), c.Find("[data-campo='desde']").GetAttribute("value"));
        Assert.Contains(_h.Urls, u => u.Contains("periodo-sugerido?hoy=" + hoy.ToString("yyyy-MM-dd")));
        Assert.Contains(_h.Urls, u => u.Contains("vista-previa") && u.Contains("turno=002"));
    }

    [Fact]
    public async Task Periodicidad_LibreNoMuestraAviso()
    {
        var c = await Dibuja(); Assert.Empty(c.FindAll("[data-periodicidad-aviso]"));
    }

    [Fact]
    public async Task Programados_QuienesTrabajaronPeroNoParticipanSalenConTotalCero()
    {
        _h.Vista.Personas.Add(new() { COD_ENTIDAD = 77, DES_NOMBRE = "ROSA CHAVEZ", DES_CARGO = "COCINERO · no participa", VAL_UNIDADES = 1, VAL_TOTAL = 0 });
        var c = await Dibuja();
        var fila = c.Find("tr[data-persona='77']"); Assert.Contains("ROSA CHAVEZ", fila.TextContent); Assert.Contains("no participa", fila.TextContent); Assert.Contains("opacity", fila.GetAttribute("style")); Assert.Contains("cargo no participa", fila.GetAttribute("title"));
        Assert.Contains("72.86", c.Find("tr[data-persona='21']").TextContent.Replace(",", "."));                    // quienes reciben siguen igual
    }
}
