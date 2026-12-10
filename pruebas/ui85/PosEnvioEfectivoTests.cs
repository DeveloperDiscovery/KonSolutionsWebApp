using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Enviar efectivo a otra caja / al banco desde la pestana Caja del POS.</summary>
public class PosEnvioEfectivoTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public PosEnvioDatos Datos = new()
        {
            Caja = new() { COD_CAJA = "00001", DES_CAJA = "CAJA 1", VAL_DISPONIBLE = 120m },
            Cajas = new() { new() { COD_CAJA = "00002", DES_CAJA = "CAJA 2" } },
            Cuentas = new() { new() { COD_BANCO = "002", NUM_CUENTA_BANCARIA = "191-1", DES_BANCO = "BCP", COD_MONEDA = "PEN" } },
            PorRecibir = new() { new() { NUM_ENVIO = 7, COD_CAJA_ORIGEN = "00002", DES_CAJA_ORIGEN = "CAJA 2", VAL_IMPORTE = 40m, DES_MOTIVO = "cambio", FEC_REGISTRO = new DateTime(2026, 12, 5, 21, 0, 0) } },
            Movimientos = new() { new() { NUM_ENVIO = 6, FEC_REGISTRO = new DateTime(2026, 12, 5, 20, 0, 0), FLG_ENVIADO = true, COD_CAJA_ORIGEN = "00001", COD_CAJA_DESTINO = "00002", DES_DESTINO = "CAJA 2", VAL_IMPORTE = 10m, DES_MOTIVO = "vuelto", COD_ESTADO_ALIAS = "ENV" } }
        };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null || r.Method == HttpMethod.Get ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method != HttpMethod.Get)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = 1 }) };
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = Datos }) };
        }
    }
    H _h = new();
    static JsonElement P(JsonElement? e, string n) => e!.Value.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosEnvioEfectivoPanel>> Dibuja(Action<PosEnvioDatos>? ajusta = null)
    {
        ajusta?.Invoke(_h.Datos);
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        RenderComponent<MudPopoverProvider>();
        var c = RenderComponent<PosEnvioEfectivoPanel>();
        await Espera(() => c.FindAll("[data-seccion='enviar']").Count == 1); c.Render(); return c;
    }
    static Task Set<T>(IRenderedComponent<PosEnvioEfectivoPanel> c, string campo, T v) where T : class =>
        c.InvokeAsync(() => c.FindComponents<MudSelect<T>>().First(x => x.Markup.Contains(campo)).Instance.ValueChanged.InvokeAsync(v));
    static Task Num(IRenderedComponent<PosEnvioEfectivoPanel> c, decimal v) => c.InvokeAsync(() => c.FindComponent<MudNumericField<decimal?>>().Instance.ValueChanged.InvokeAsync(v));
    static Task Txt(IRenderedComponent<PosEnvioEfectivoPanel> c, string campo, string v) => c.InvokeAsync(() => c.FindComponents<MudTextField<string>>().First(x => x.Markup.Contains(campo)).Instance.ValueChanged.InvokeAsync(v));

    [Fact]
    public async Task Muestra_ElEfectivoDisponible_LoPorRecibir_YLosEnviosRecientes()
    {
        var c = await Dibuja();
        Assert.Contains("120.00", c.Find("[data-v='disponible']").TextContent);
        Assert.Contains("40.00", c.Find("[data-recibir='7']").TextContent);
        Assert.Contains("En tránsito", c.Find("[data-movimiento='6']").TextContent);
        Assert.Contains(_h.Calls, x => x.M == "GET" && x.U.EndsWith("/pos/caja/envios"));
    }

    [Fact]
    public async Task Enviar_ExigeDestino_ImporteDentroDelEfectivo_YMotivo()
    {
        var c = await Dibuja();
        Assert.True(c.Find("[data-accion='enviar-efectivo']").HasAttribute("disabled"));
        await Set<string>(c, "caja-destino", "00002"); await Num(c, 50); c.Render();
        Assert.True(c.Find("[data-accion='enviar-efectivo']").HasAttribute("disabled"));          // falta el motivo
        await Txt(c, "motivo-envio", "cambio para la barra"); c.Render();
        Assert.False(c.Find("[data-accion='enviar-efectivo']").HasAttribute("disabled"));
        await Num(c, 120.01m); c.Render();
        Assert.True(c.Find("[data-accion='enviar-efectivo']").HasAttribute("disabled"));          // mas que el efectivo
    }

    [Fact]
    public async Task Enviar_ACajaDestino_PublicaElEnvio_ConSuMotivo()
    {
        var c = await Dibuja();
        await Set<string>(c, "caja-destino", "00002"); await Num(c, 50); await Txt(c, "motivo-envio", "cambio para la barra"); c.Render();
        c.Find("[data-accion='enviar-efectivo']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST"));
        var post = _h.Calls.Single(x => x.M == "POST"); Assert.EndsWith("/pos/caja/envios", post.U);
        Assert.Equal("00002", P(post.B, "COD_CAJA_DESTINO").GetString()); Assert.Equal(50m, P(post.B, "VAL_IMPORTE").GetDecimal()); Assert.Equal("cambio para la barra", P(post.B, "DES_MOTIVO").GetString());
    }

    [Fact]
    public async Task Enviar_AlBanco_MandaBancoYCuenta_SinCaja()
    {
        var c = await Dibuja();
        c.Find("[data-destino='banco']").Click();
        await Set<string>(c, "cuenta-destino", "002|191-1"); await Num(c, 80); await Txt(c, "motivo-envio", "deposito del dia"); c.Render();
        c.Find("[data-accion='enviar-efectivo']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST"));
        var post = _h.Calls.Single(x => x.M == "POST");
        Assert.Equal("002", P(post.B, "COD_BANCO_DESTINO").GetString()); Assert.Equal("191-1", P(post.B, "NUM_CUENTA_BANCARIA_DESTINO").GetString()); Assert.Equal(JsonValueKind.Null, P(post.B, "COD_CAJA_DESTINO").ValueKind);
    }

    [Fact]
    public async Task PorRecibir_Confirma_YRechazaSoloConMotivo()
    {
        var c = await Dibuja();
        Assert.True(c.Find("[data-accion='rechazar-envio']").HasAttribute("disabled"));
        await Txt(c, "motivo-rechazo", "no lo necesito"); c.Render();
        Assert.False(c.Find("[data-accion='rechazar-envio']").HasAttribute("disabled"));
        c.Find("[data-accion='rechazar-envio']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST"));
        var rech = _h.Calls.Single(x => x.M == "POST"); Assert.EndsWith("/pos/caja/envios/7/rechazar", rech.U); Assert.Equal("no lo necesito", P(rech.B, "DES_MOTIVO").GetString());
        c.Find("[data-accion='confirmar-envio']").Click(); await Espera(() => _h.Calls.Count(x => x.M == "POST") == 2);
        Assert.EndsWith("/pos/caja/envios/7/confirmar", _h.Calls.Last(x => x.M == "POST").U);
    }

    [Fact]
    public async Task SiLaApiRechaza_MuestraSuMensaje()
    {
        var c = await Dibuja();
        _h.Falla = "No hay tanto efectivo en la caja.";
        c.Find("[data-accion='confirmar-envio']").Click(); await Espera(() => c.FindAll("[data-aviso='error-envio']").Count == 1); c.Render();
        Assert.Contains("No hay tanto efectivo", c.Find("[data-aviso='error-envio']").TextContent);
    }
}
