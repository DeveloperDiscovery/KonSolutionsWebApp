using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Dialogo de descuento manual del POS: % o monto con motivo, estimado, autorizacion de un supervisor pasado el limite y quitar.</summary>
public class PosDescuentoDialogoTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<JsonElement> Cuerpos = new();
        public Queue<(HttpStatusCode, object)> Respuestas = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Cuerpos.Add(JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct)).RootElement.Clone());
            var (code, body) = Respuestas.Count > 0 ? Respuestas.Dequeue() : (HttpStatusCode.OK, new { Success = true, Data = new PosDescuentoResultado { ESTADO = "OK", VAL_TOTAL = 90, VAL_DESCUENTOS = 10 } });
            return new HttpResponseMessage(code) { Content = JsonContent.Create(body) };
        }
    }
    H _h = new(); IRenderedComponent<MudDialogProvider>? _dlg; IDialogReference? _ref;
    async Task Abre(short? sec = 2, string? existente = null, decimal baseImp = 100)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        _ref = await Services.GetRequiredService<IDialogService>().ShowAsync<PosDescuentoDialog>("Descuento", new DialogParameters { ["Pedido"] = 5, ["Secuencia"] = sec, ["Titulo"] = "CEVICHE", ["Base"] = baseImp, ["Existente"] = existente });
        await Espera(() => _dlg!.FindAll("[data-campo='valor']").Count == 1); _dlg!.Render();
    }
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    async Task Valor(decimal v) { var c = _dlg!.FindComponents<MudNumericField<decimal?>>().First(); await _dlg.InvokeAsync(() => c.Instance.ValueChanged.InvokeAsync(v)); _dlg.Render(); }
    void Motivo(string t) => _dlg!.Find("[data-campo='motivo'] input, input[data-campo='motivo']").Input(t);
    static JsonElement Prop(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public async Task MuestraElTituloYElImporteBase_YAplicarNoSeHabilitaSinValorNiMotivo()
    {
        await Abre(); Assert.Contains("CEVICHE", _dlg!.Find("[data-titulo='descuento']").TextContent); Assert.Contains("100.00", _dlg.Find("[data-base='1']").TextContent);
        Assert.True(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));
        await Valor(10); Assert.True(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));     // falta el motivo
        Motivo("cliente frecuente"); Assert.False(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));
        await Valor(120); Assert.True(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));    // un porcentaje no pasa de 100
    }

    [Fact]
    public async Task ElEstimadoSigueAlTipo_PorcentajeOMonto_YElMontoNoPasaDelImporte()
    {
        await Abre(baseImp: 80);
        await Valor(10); Assert.Contains("8.00", _dlg!.Find("[data-estimado='1']").TextContent); Assert.Contains("72.00", _dlg.Find("[data-estimado='1']").TextContent);
        _dlg.Find("[data-tipo='M']").Click(); await Valor(25); Assert.Contains("25.00", _dlg.Find("[data-estimado='1']").TextContent);
        await Valor(500); Assert.Contains("Descuento estimado: 80.00", _dlg.Find("[data-estimado='1']").TextContent);
    }

    [Fact]
    public async Task Aplicar_EnviaLaLinea_YCierraElDialogo()
    {
        await Abre(sec: 2); await Valor(3); Motivo("cliente frecuente");
        _dlg!.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _h.Cuerpos.Count == 1);
        var b = _h.Cuerpos[0]; Assert.Equal(5, Prop(b, "NUM_PEDIDO_COMERCIAL").GetInt32()); Assert.Equal(2, Prop(b, "NUM_SECUENCIA").GetInt32()); Assert.Equal("P", Prop(b, "COD_TIPO").GetString());
        Assert.Equal(3m, Prop(b, "VAL_VALOR").GetDecimal()); Assert.Equal("cliente frecuente", Prop(b, "DES_MOTIVO").GetString());
        await Espera(() => _ref!.Result.IsCompleted); Assert.False((await _ref!.Result).Canceled);
    }

    [Fact]
    public async Task TodaLaCuenta_VaSinLinea()
    {
        await Abre(sec: null); _dlg!.Find("[data-tipo='M']").Click(); await Valor(15); Motivo("cortesia");
        _dlg.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _h.Cuerpos.Count == 1);
        Assert.Equal(JsonValueKind.Null, Prop(_h.Cuerpos[0], "NUM_SECUENCIA").ValueKind); Assert.Equal("M", Prop(_h.Cuerpos[0], "COD_TIPO").GetString());
    }

    [Fact]
    public async Task PasadoElLimite_PideElSupervisor_YSeAplicaConSuUsuarioYClave()
    {
        _h.Respuestas.Enqueue((HttpStatusCode.OK, new { Success = true, Data = new PosDescuentoResultado { ESTADO = "AUTORIZACION", MENSAJE = "El descuento (20.00%) pasa del limite de 5.00% y necesita la autorizacion de un supervisor.", TAS_SOLICITADA = 20, VAL_LIMITE = 5 } }));
        await Abre(); await Valor(20); Motivo("queja del cliente");
        _dlg!.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _dlg.FindAll("[data-aviso='autorizacion']").Count == 1); _dlg.Render();
        Assert.Contains("necesita la autorizacion", _dlg.Find("[data-aviso='autorizacion']").TextContent);
        Assert.Equal(JsonValueKind.Null, Prop(_h.Cuerpos[0], "AUTORIZA_USUARIO").ValueKind);                     // la primera vez sin supervisor
        Assert.Equal("Autorizar y aplicar", _dlg.Find("[data-accion='aplicar-descuento']").TextContent.Trim()); Assert.True(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));
        _dlg.Find("[data-campo='aut-usuario'] input, input[data-campo='aut-usuario']").Input("SUP.UNO"); _dlg.Find("[data-campo='aut-clave'] input, input[data-campo='aut-clave']").Input("secreta");
        Assert.False(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));
        _dlg.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _h.Cuerpos.Count == 2);
        Assert.Equal("SUP.UNO", Prop(_h.Cuerpos[1], "AUTORIZA_USUARIO").GetString()); Assert.Equal("secreta", Prop(_h.Cuerpos[1], "AUTORIZA_CLAVE").GetString());
        await Espera(() => _ref!.Result.IsCompleted); Assert.False((await _ref!.Result).Canceled);
    }

    [Fact]
    public async Task SiLaApiRechaza_MuestraElMensaje_LimpiaLaClave_YNoCierra()
    {
        _h.Respuestas.Enqueue((HttpStatusCode.OK, new { Success = true, Data = new PosDescuentoResultado { ESTADO = "AUTORIZACION", MENSAJE = "Necesita autorizacion." } }));
        _h.Respuestas.Enqueue((HttpStatusCode.BadRequest, new { Success = false, Message = "El usuario o la clave del supervisor no son validos." }));
        await Abre(); await Valor(20); Motivo("x");
        _dlg!.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _dlg.FindAll("[data-campo='aut-clave']").Count == 1); _dlg.Render();
        _dlg.Find("[data-campo='aut-usuario'] input, input[data-campo='aut-usuario']").Input("SUP"); _dlg.Find("[data-campo='aut-clave'] input, input[data-campo='aut-clave']").Input("mala");
        _dlg.Find("[data-accion='aplicar-descuento']").Click(); await Espera(() => _dlg.FindAll("[data-error='descuento']").Count == 1); _dlg.Render();
        Assert.Contains("no son validos", _dlg.Find("[data-error='descuento']").TextContent); Assert.False(_ref!.Result.IsCompleted);
        Assert.True(_dlg.Find("[data-accion='aplicar-descuento']").HasAttribute("disabled"));                      // la clave se borro: hay que escribirla de nuevo
    }

    [Fact]
    public async Task QuitarSoloAparecesiHayDescuentoVigente_YEnviaQ()
    {
        await Abre(existente: null); Assert.Empty(_dlg!.FindAll("[data-accion='quitar-descuento']"));
    }

    [Fact]
    public async Task ConDescuentoVigente_SeMuestra_Y_Quitar_EnviaTipoQ()
    {
        await Abre(existente: "10% · cortesia"); Assert.Contains("10% · cortesia", _dlg!.Find("[data-existente='1']").TextContent);
        _dlg.Find("[data-accion='quitar-descuento']").Click(); await Espera(() => _h.Cuerpos.Count == 1);
        Assert.Equal("Q", Prop(_h.Cuerpos[0], "COD_TIPO").GetString()); Assert.Equal(JsonValueKind.Null, Prop(_h.Cuerpos[0], "VAL_VALOR").ValueKind);
    }
}

public class PosDescuentoReglasTests
{
    [Fact] public void DescuentoValido_PideValorPositivo_PorcentajeHasta100_YMotivo()
    {
        Assert.True(PosReglas.DescuentoValido("P", 10, "x")); Assert.True(PosReglas.DescuentoValido("P", 100, "x")); Assert.False(PosReglas.DescuentoValido("P", 100.5m, "x"));
        Assert.False(PosReglas.DescuentoValido("P", 0, "x")); Assert.False(PosReglas.DescuentoValido("P", null, "x")); Assert.False(PosReglas.DescuentoValido("P", 5, "  ")); Assert.False(PosReglas.DescuentoValido("P", 5, null));
        Assert.True(PosReglas.DescuentoValido("M", 500, "x")); Assert.False(PosReglas.DescuentoValido("Z", 5, "x"));
    }
    [Fact] public void DescuentoEstimado_Redondea_YNoPasaDelImporte()
    {
        Assert.Equal(8m, PosReglas.DescuentoEstimado("P", 10, 80)); Assert.Equal(3.33m, PosReglas.DescuentoEstimado("P", 10, 33.33m)); Assert.Equal(80m, PosReglas.DescuentoEstimado("M", 500, 80)); Assert.Equal(0m, PosReglas.DescuentoEstimado("P", 10, -5));
    }
    [Fact] public void TextoDescuento_ReunePromocionYManual_YSinDescuentoVaVacio()
    {
        Assert.Equal("", PosReglas.TextoDescuento(new PosCuentaLinea()));
        Assert.Equal("-12.50 (10%) · HAPPY HOUR · 5% · cortesia · cuenta", PosReglas.TextoDescuento(new PosCuentaLinea { VAL_DESCUENTO = 12.5m, TAS_DESCUENTO = 10, DES_PROMOCIONES = "HAPPY HOUR", DES_DESCUENTO_MANUAL = "5% · cortesia", VAL_DESCUENTO_CUENTA = 2 }));
    }
    [Fact] public void PuedeDescontar_NoLaAnulada() { Assert.True(PosReglas.PuedeDescontar(new PosCuentaLinea { COD_ESTADO_ALIAS = "ENV" })); Assert.False(PosReglas.PuedeDescontar(new PosCuentaLinea { COD_ESTADO_ALIAS = "ANU" })); }
}
