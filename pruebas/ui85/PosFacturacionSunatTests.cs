using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Pestana Facturacion del POS: envio a SUNAT de facturas y resumen diario de boletas.</summary>
public class PosFacturacionSunatTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U)> Calls = new();
        public List<PosFacturacionFila> Filas = new()
        {
            new() { NUM_PEDIDO_COMERCIAL = 1, DES_UNIDAD_COMERCIAL = "MESA 1", FLG_EMITIDO = true, NUM_REGISTRO_COMPROBANTE = 11, NUM_COMPROBANTE_PAGO = "F001-1", COD_ESTADO_ALIAS = "EMI", VAL_TOTAL = 100, VAL_COBRADO = 100 },
            new() { NUM_PEDIDO_COMERCIAL = 2, DES_UNIDAD_COMERCIAL = "MESA 2", FLG_EMITIDO = true, NUM_REGISTRO_COMPROBANTE = 12, NUM_COMPROBANTE_PAGO = "F001-2", COD_ESTADO_ALIAS = "ACE", VAL_TOTAL = 50, VAL_COBRADO = 50 },
            new() { NUM_PEDIDO_COMERCIAL = 3, DES_UNIDAD_COMERCIAL = "MESA 3", FLG_EMITIDO = true, NUM_REGISTRO_COMPROBANTE = 13, NUM_COMPROBANTE_PAGO = "F001-3", COD_ESTADO_ALIAS = "REC", DES_RESPUESTA_SUNAT = "ya informado", VAL_TOTAL = 40, VAL_COBRADO = 40 },
            new() { NUM_PEDIDO_COMERCIAL = 4, DES_UNIDAD_COMERCIAL = "BARRA", FLG_EMITIDO = true, FLG_BOLETA = true, NUM_REGISTRO_COMPROBANTE = 14, NUM_COMPROBANTE_PAGO = "B001-1", COD_ESTADO_ALIAS = "EMI", VAL_TOTAL = 18, VAL_COBRADO = 18 },
        };
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Calls.Add((r.Method.Method, u));
            object data = r.Method == HttpMethod.Get ? Filas : u.Contains("enviar-pendientes") ? new PosSunatPendientes { Enviados = 2, Aceptados = 1, Rechazados = 1 } : new PosSunatResultado { Resultado = "ACE" };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosFacturacionPanel>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<KONSolutions.Web.Services.ErrorLogService>(); Services.AddScoped<KONSolutions.Web.Services.ConfigService>(); Services.AddScoped<KONSolutions.Web.Services.EtiquetasService>(); Services.AddScoped<KONSolutions.Web.Services.AccessLogService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        var c = RenderComponent<PosFacturacionPanel>(); await Espera(() => c.FindAll("[data-resumen='cuentas']").Count == 1 && c.Markup.Contains("MESA 1")); c.Render(); return c;
    }

    [Fact]
    public async Task LaColumnaSunat_DiceElEstadoDeCadaComprobante()
    {
        var c = await Dibuja();
        Assert.Contains("Por enviar", c.Markup); Assert.Contains("Aceptado", c.Markup); Assert.Contains("Rechazado: ya informado", c.Markup); Assert.Contains("Va en el resumen diario", c.Markup);
        Assert.Contains("2 por enviar a SUNAT", c.Find("[data-resumen='sunat-por-enviar']").TextContent);        // la emitida y la rechazada
        Assert.Contains("1 boleta(s)", c.Find("[data-resumen='boletas-resumen']").TextContent);
    }

    [Fact]
    public async Task SoloLasFacturasPorEnviarOReenviarTienenBoton_NoLasAceptadasNiLasBoletas()
    {
        var c = await Dibuja();
        var botones = c.FindAll("[data-accion='enviar-sunat']"); Assert.Equal(2, botones.Count);
        Assert.Equal(new[] { "11", "13" }, botones.Select(b => b.GetAttribute("data-registro")!).OrderBy(x => x));
        Assert.Contains("Reenviar", botones.First(b => b.GetAttribute("data-registro") == "13").TextContent);
    }

    [Fact]
    public async Task EnviarUnaFactura_LlamaALaApiDelPos_ConSuRegistro()
    {
        var c = await Dibuja();
        c.Find("[data-accion='enviar-sunat'][data-registro='11']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST"));
        Assert.Contains(_h.Calls, x => x.M == "POST" && x.U.EndsWith("/pos/facturacion/11/enviar-sunat"));
    }

    [Fact]
    public async Task EnviarPendientes_YElResumenDeBoletas_TienenSuBoton()
    {
        var c = await Dibuja();
        c.Find("[data-accion='enviar-pendientes-sunat']").Click(); await Espera(() => _h.Calls.Any(x => x.U.EndsWith("/facturacion/enviar-pendientes-sunat")));
        c.Find("[data-accion='enviar-resumen-boletas']").Click(); await Espera(() => _h.Calls.Any(x => x.U.EndsWith("/facturacion/resumen-boletas")));
        Assert.Contains(_h.Calls, x => x.M == "POST" && x.U.EndsWith("/pos/facturacion/enviar-pendientes-sunat")); Assert.Contains(_h.Calls, x => x.M == "POST" && x.U.EndsWith("/pos/facturacion/resumen-boletas"));
    }
}
