using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using FormasPagoModel = KONSolutions.Shared.Models.Comercial.FormasPago;

/// <summary>Formas de pago: las nueve marcas (efectivo, tarjeta, PayPal, billetera, letra, deposito, transferencia, nota de credito, detraccion) en el dialogo, la grilla y el modelo.</summary>
public class FormasPagoMarcasTests : TestContext
{
    [Fact]
    public void LasDoceMarcas_SonDistintas_ConCadaUnaEnSuPropiedad()
    {
        var todas = FormasPagoMarcas.Todas;
        Assert.Equal(12, todas.Count);
        Assert.Equal(12, todas.Select(m => m.Etiqueta).Distinct().Count());
        Assert.Equal(12, todas.Select(m => m.Icono).Distinct().Count());
        foreach (var marca in todas)                                   // al prender una sola, solo esa queda prendida
        {
            var m = new FormasPagoModel();
            marca.Set(m, true);
            Assert.True(marca.Get(m));
            Assert.Equal(1, todas.Count(x => x.Get(m) == true));
        }
        var f = new FormasPagoModel { FLG_EFECTIVO = true, FLG_TARJETA = true, FLG_PAYPAL = true, FLG_BILLETERA_ELECTRONICA = true, FLG_LETRA_CAMBIO = true, FLG_DEPOSITO = true, FLG_TRANSFERENCIA = true, FLG_NOTA_CREDITO = true, FLG_DETRACCION = true, FLG_RENDICION = true, FLG_CHEQUE = true, FLG_POS = true };
        Assert.All(todas, x => Assert.True(x.Get(f)));
        Assert.Equal(new[] { "Efectivo", "Tarjeta", "PayPal", "Billetera electrónica", "Letra de cambio", "Depósito", "Transferencia", "Nota de crédito", "Detracción", "Cheque", "POS", "Rendición de cuentas" }, todas.Select(x => x.Etiqueta).ToArray());
    }

    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(); public List<string> Cuerpos = new();
        public FormasPagoModel Fresco = new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA DE CREDITO / DEBITO", COD_FORMA_PAGO_SUNAT = "ABC", FLG_TARJETA = true };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); }
            object data = r.Method != HttpMethod.Get ? true
                : u.EndsWith("/formas-pago/4") ? Fresco
                : u.Contains("formas-pago") ? new[] { new { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA DE CREDITO / DEBITO", COD_FORMA_PAGO_SUNAT = "ABC", FLG_EFECTIVO = false, FLG_TARJETA = true, FLG_NOTA_CREDITO = true },
                                                      new { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", COD_FORMA_PAGO_SUNAT = "XYZ", FLG_EFECTIVO = true, FLG_TARJETA = false, FLG_NOTA_CREDITO = false } }
                : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    class PieFalso : ComponentBase
    {
        [Parameter] public CrudModo Modo { get; set; }
        [Parameter] public bool Saving { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        { b.OpenElement(0, "button"); b.AddAttribute(1, "type", "submit"); b.AddAttribute(2, "data-accion", "confirmar"); b.AddContent(3, "Aceptar"); b.CloseElement(); }
    }

    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        ComponentFactories.AddStub<CampoTexto>(); ComponentFactories.AddStub<ImagePicker>(); ComponentFactories.AddStub<CrudDialogTitle>();
        ComponentFactories.Add<CrudDialogActions, PieFalso>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        return h;
    }

    (IRenderedComponent<MudDialogProvider> prov, H h) Abre(CrudModo modo, FormasPagoModel? item)
    {
        var h = Prepara();
        var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        var p = new DialogParameters { ["Modo"] = modo }; if (item is not null) p["Item"] = item;
        prov.InvokeAsync(() => ds.ShowAsync<FormasPagoDialog>("t", p));
        prov.WaitForState(() => prov.Markup.Contains("Letra de cambio"), TimeSpan.FromSeconds(5));
        return (prov, h);
    }

    static MudSwitch<bool?> Sw(IRenderedComponent<MudDialogProvider> p, string etiqueta) => p.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == etiqueta).Instance;

    [Fact]
    public void ElDialogo_MuestraLasDoceMarcas_ConLoGuardado()
    {
        var (prov, _) = Abre(CrudModo.Update, new FormasPagoModel { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COD_FORMA_PAGO_SUNAT = "ABC" });
        prov.WaitForState(() => Sw(prov, "Tarjeta").Value == true, TimeSpan.FromSeconds(5));            // se recarga fresco con SHOWBYID
        Assert.Equal(12, prov.FindAll("[data-marca]").Count);
        foreach (var m in FormasPagoMarcas.Todas) Assert.Equal(m.Etiqueta == "Tarjeta", Sw(prov, m.Etiqueta).Value == true);
    }

    [Fact]
    public async Task ElDialogo_GuardaLasMarcasQueSePrenden()
    {
        var (prov, h) = Abre(CrudModo.Update, new FormasPagoModel { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COD_FORMA_PAGO_SUNAT = "ABC" });
        prov.WaitForState(() => Sw(prov, "Tarjeta").Value == true, TimeSpan.FromSeconds(5));
        await prov.InvokeAsync(() => Sw(prov, "Detracción").ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => Sw(prov, "Letra de cambio").ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => Sw(prov, "Cheque").ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => Sw(prov, "POS").ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => Sw(prov, "Tarjeta").ValueChanged.InvokeAsync(false));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        bool? V(string n) => cuerpo.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: System.Text.Json.JsonValueKind.True } ? true : false;
        Assert.True(V("FLG_DETRACCION")); Assert.True(V("FLG_LETRA_CAMBIO")); Assert.True(V("FLG_CHEQUE")); Assert.True(V("FLG_POS")); Assert.False(V("FLG_TARJETA")); Assert.False(V("FLG_PAYPAL")); Assert.False(V("FLG_EFECTIVO"));
    }

    [Fact]
    public async Task ElDialogo_SoloLasBilleterasPidenElQr_YLoGuardan()
    {
        var (prov, h) = Abre(CrudModo.Update, new FormasPagoModel { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COD_FORMA_PAGO_SUNAT = "ABC" });
        prov.WaitForState(() => Sw(prov, "Tarjeta").Value == true, TimeSpan.FromSeconds(5));
        Assert.Empty(prov.FindAll("[data-campo='qr-plantilla']"));                                   // una tarjeta no lleva QR
        var billetera = FormasPagoMarcas.Todas.First(m => m.Etiqueta.Contains("Billetera", StringComparison.OrdinalIgnoreCase)).Etiqueta;
        await prov.InvokeAsync(() => Sw(prov, billetera).ValueChanged.InvokeAsync(true));
        Assert.Single(prov.FindAll("[data-campo='qr-plantilla']"));
        var campo = prov.FindComponents<MudTextField<string>>().First(x => x.Markup.Contains("qr-plantilla"));
        await prov.InvokeAsync(() => campo.Instance.ValueChanged.InvokeAsync("000201010211"));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        Assert.Equal("000201010211", cuerpo.EnumerateObject().First(x => x.Name.Equals("DES_QR_PLANTILLA", StringComparison.OrdinalIgnoreCase)).Value.GetString());
    }

    [Fact]
    public void EnConsulta_LasMarcasNoSeTocan()
    {
        var (prov, _) = Abre(CrudModo.Read, new FormasPagoModel { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", COD_FORMA_PAGO_SUNAT = "ABC" });
        var casillas = prov.FindAll("[data-marca] input");
        Assert.Equal(12, casillas.Count);
        Assert.All(casillas, c => Assert.True(c.HasAttribute("disabled")));
    }

    [Fact]
    public void LaGrilla_MuestraSoloLasMarcasActivasDeCadaFila()
    {
        Prepara();
        ComponentFactories.AddStub<AccionesBotones>(); ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudDialogProvider>();
        var c = RenderComponent<FormasPago>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("TARJETA DE CREDITO"), TimeSpan.FromSeconds(5));
        var filas = c.FindAll("[data-celda='marcas']");
        Assert.Equal(2, filas.Count);
        var tarjeta = filas.First(f => f.QuerySelectorAll("[data-marca]").Any(x => x.GetAttribute("data-marca") == "Tarjeta"));
        Assert.Equal(new[] { "Tarjeta", "Nota de crédito" }, tarjeta.QuerySelectorAll("[data-marca]").Select(x => x.GetAttribute("data-marca")!).ToArray());
        var efectivo = filas.First(f => f != tarjeta);
        Assert.Equal(new[] { "Efectivo" }, efectivo.QuerySelectorAll("[data-marca]").Select(x => x.GetAttribute("data-marca")!).ToArray());
    }
}
