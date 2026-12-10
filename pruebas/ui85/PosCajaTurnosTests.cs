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

/// <summary>Dashboard de caja por turno: KPIs, ventas por dia y medio de pago, tabla de turnos (abierto en vivo / cerrado con arqueo), detalle del turno, diferencias y filtros.</summary>
public class PosCajaTurnosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new(); public string? Falla; public PosCajaTurnosResultado Datos = Ejemplo(); public int ConError;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (u.Contains("/caja/turnos") && Falla is not null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) });
            object data = u.Contains("/caja/turnos/detalle") ? Detalle() : u.Contains("/caja/turnos") ? Datos : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" } } : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
        static PosCajaTurnoDetalle Detalle() => new()
        {
            Medios = { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true, COBROS = 5, IMPORTE = 150 }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COBROS = 2, IMPORTE = 50 } },
            Movimientos = { new() { NUM_OPERACION = 1, TIPO = "GASTO PAGADO CON EFECTIVO DE LA CAJA (POS)", FLG_INGRESO = false, VAL_OPERACION = 20, DES_OBSERVACION = "Hielo" } },
            Arqueo = new() { NUM_ARQUEO = 1, VAL_ESPERADO = 230, VAL_CONTADO = 225, VAL_DIFERENCIA = -5, DES_OBSERVACION = "faltante de vuelto" }, ArqueoMedios = { new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", VAL_SISTEMA = 50, VAL_DECLARADO = 50 } },
            Gastos = { new() { NUM_GASTO = 1, DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Hielo", VAL_IMPORTE = 20, COD_TIPO_COMPROBANTE = "B", IMAGENES = 0, COD_ESTADO_ALIAS = "REG" } },
            Envios = { new() { NUM_ENVIO = 3, COD_CAJA_ORIGEN = "CAJA1", COD_CAJA_DESTINO = "CAJA2", VAL_IMPORTE = 40, DES_MOTIVO = "cambio", COD_ESTADO_ALIAS = "REC" } }
        };
        public static PosCajaTurnosResultado Ejemplo()
        {
            var hoy = DateTime.Today;
            return new PosCajaTurnosResultado
            {
                Turnos =
                {
                    new() { COD_CAJA = "CAJA1", DES_CAJA = "CAJA 01", FEC_CIERRE = hoy, COD_TURNO = "002", DES_TURNO = "TURNO NOCHE", DES_CAJERO = "ANA TORRES", COD_ESTADO_ALIAS = "APE", VAL_SALDO_INICIAL = 100, PEDIDOS = 12, VAL_COBRADO = 600, VAL_EFECTIVO = 400, VAL_OTROS_MEDIOS = 200, VAL_PROPINAS = 40, VAL_GASTOS = 30, VAL_GASTOS_PENDIENTES = 30, VAL_ESPERADO = 470 },
                    new() { COD_CAJA = "CAJA1", DES_CAJA = "CAJA 01", FEC_CIERRE = hoy, COD_TURNO = "001", DES_TURNO = "TURNO MANANA", DES_CAJERO = "ANA TORRES", COD_ESTADO_ALIAS = "CLO", FEC_CIERRE_REAL = hoy.AddHours(14), VAL_SALDO_INICIAL = 100, PEDIDOS = 8, VAL_COBRADO = 200, VAL_EFECTIVO = 150, VAL_OTROS_MEDIOS = 50, VAL_PROPINAS = 10, VAL_GASTOS = 20, VAL_ESPERADO = 230, VAL_CONTADO = 225, VAL_DIFERENCIA = -5 },
                    new() { COD_CAJA = "CAJA1", DES_CAJA = "CAJA 01", FEC_CIERRE = hoy.AddDays(-1), COD_TURNO = "001", DES_TURNO = "TURNO MANANA", DES_CAJERO = "ANA TORRES", COD_ESTADO_ALIAS = "CLO", VAL_SALDO_INICIAL = 100, PEDIDOS = 10, VAL_COBRADO = 500, VAL_EFECTIVO = 300, VAL_OTROS_MEDIOS = 200, VAL_PROPINAS = 30, VAL_GASTOS = 0, VAL_ESPERADO = 400, VAL_CONTADO = 408, VAL_DIFERENCIA = 8 }
                },
                Medios = { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true, COBROS = 40, IMPORTE = 850 }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COBROS = 20, IMPORTE = 450 } },
                TurnosFiltro = { new() { COD_TURNO = "001", DES_TURNO = "TURNO MANANA" }, new() { COD_TURNO = "002", DES_TURNO = "TURNO NOCHE" } },
                Cajas = { new() { COD_CAJA = "CAJA1", DES_CAJA = "CAJA 01", COD_SUCURSAL = "00001" } }
            };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosCajaTurnos>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosCajaTurnos>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "CAJT"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }
    static string Ultimo(H h) => h.Urls.Last(u => u.Contains("/caja/turnos?"));
    string Clave(string turno, int dias = 0) => $"CAJA1|{DateTime.Today.AddDays(dias):yyyy-MM-dd}|{turno}";

    [Fact]
    public async Task Carga_LosUltimos7Dias_ConKpisGraficosYTurnos()
    {
        var c = await Dibuja(); var url = _h.Urls.First(u => u.Contains("/caja/turnos?"));
        Assert.Contains($"desde={DateTime.Today.AddDays(-6):yyyy-MM-dd}", url); Assert.Contains("soloDiferencias=false", url);
        Assert.Contains("1,300.00", c.Find("[data-kpi='ventas']").TextContent); Assert.Contains("30 pedidos en 3 turnos", c.Find("[data-kpi='ventas']").ParentElement!.TextContent);
        Assert.Contains("850.00", c.Find("[data-kpi='efectivo']").TextContent); Assert.Contains("80.00", c.Find("[data-kpi='propinas']").TextContent); Assert.Contains("50.00", c.Find("[data-kpi='gastos']").TextContent);
        Assert.Contains("+S/ 3.00", c.Find("[data-kpi='diferencia']").TextContent); Assert.Contains("1 abiertos", c.Find("[data-kpi='diferencia']").ParentElement!.TextContent);        // -5 + 8 = +3
        Assert.Equal(3, c.FindAll("[data-tabla='turnos'] tr[data-turno-fila]").Count); Assert.Single(c.FindAll("[data-chart='ventas']")); Assert.Single(c.FindAll("[data-chart='diferencias']"));
        Assert.Equal(2, c.Find("[data-chart='diferencias']").QuerySelectorAll("rect").Length);                                               // solo los 2 turnos cerrados
        Assert.Equal(2, c.FindAll("[data-panel='medios'] [data-medio]").Count);
    }

    [Fact]
    public async Task Tabla_AbiertoMuestraEsperadoEnVivo_CerradoSuDiferenciaConColor()
    {
        var c = await Dibuja();
        Assert.Contains("Abierto", c.Find($"[data-turno-fila='{Clave("002")}']").TextContent); Assert.Contains("470.00", c.Find($"[data-turno-fila='{Clave("002")}']").TextContent); Assert.Contains("—", c.Find($"[data-dif='{Clave("002")}']").TextContent); Assert.Contains("⚠", c.Find($"[data-turno-fila='{Clave("002")}']").TextContent);
        Assert.Contains("Cerrado", c.Find($"[data-turno-fila='{Clave("001")}']").TextContent); Assert.Contains("ct-neg", c.Find($"[data-dif='{Clave("001")}']").ClassName!); Assert.Contains("−S/ 5.00", c.Find($"[data-dif='{Clave("001")}']").TextContent);
        Assert.Contains("ct-pos", c.Find($"[data-dif='{Clave("001", -1)}']").ClassName!);
    }

    [Fact]
    public async Task Detalle_AlTocarUnTurno_MuestraArqueoMovimientosGastosYEnvios_YAlVolverATocarSeCierra()
    {
        var c = await Dibuja(); c.Find($"[data-turno-fila='{Clave("001")}']").Click(); await Espera(() => c.FindAll("[data-detalle]").Count == 1);
        Assert.Contains("caja=CAJA1", _h.Urls.Last(u => u.Contains("detalle"))); Assert.Contains("turno=001", _h.Urls.Last(u => u.Contains("detalle")));
        var det = c.Find("[data-detalle]").TextContent; Assert.Contains("faltante de vuelto", det); Assert.Contains("230.00", det); Assert.Contains("GASTO PAGADO", det); Assert.Contains("falta imagen", det); Assert.Contains("A CAJA2", det);
        c.Find($"[data-turno-fila='{Clave("001")}']").Click(); Assert.Empty(c.FindAll("[data-detalle]"));
    }

    [Fact]
    public async Task Filtros_PeriodoTurnoCajaSucursalYSoloDiferencias_VuelvenAPedirLosDatos()
    {
        var c = await Dibuja();
        c.Find("[data-periodo='Hoy']").Click(); await Espera(() => Ultimo(_h).Contains($"desde={DateTime.Today:yyyy-MM-dd}"));
        c.Find("[data-turno='002']").Click(); await Espera(() => Ultimo(_h).Contains("turno=002")); Assert.Equal("true", c.Find("[data-turno='002']").GetAttribute("aria-pressed"));
        c.Find("[data-campo='sucursal']").Change("00001"); await Espera(() => Ultimo(_h).Contains("sucursal=00001"));
        c.Find("[data-campo='caja']").Change("CAJA1"); await Espera(() => Ultimo(_h).Contains("caja=CAJA1"));
        c.Find("[data-campo='solo-diferencias']").Change(true); await Espera(() => Ultimo(_h).Contains("soloDiferencias=true"));
        c.Find("[data-campo='desde']").Change("2026-11-01"); await Espera(() => Ultimo(_h).Contains("desde=2026-11-01")); Assert.Equal("true", c.Find("[data-periodo='Fechas']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task ErrorDeLaApi_SeMuestra()
    {
        _h.Falla = "El rango de fechas no es valido."; Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosCajaTurnos>(); await Espera(() => c.FindAll("[data-error]").Count == 1); Assert.Contains("rango de fechas", c.Find("[data-error]").TextContent);
    }

    [Fact]
    public async Task SinTurnos_MuestraElMensajeVacio()
    {
        _h.Datos = new PosCajaTurnosResultado(); var c = await Dibuja(); Assert.Single(c.FindAll("[data-vacio='1']")); Assert.Empty(c.FindAll("[data-chart]"));
    }
}
