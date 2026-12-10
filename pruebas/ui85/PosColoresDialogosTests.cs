using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Shared.Models.Zonificacion;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using TipoUnidad = KONSolutions.Shared.Models.Comercial.ComercialTiposUnidadComercial;

/// <summary>Colores (fondo y texto) en tipos de unidad comercial y en zonas, y "delivery por app" en los tipos de unidad.</summary>
public class PosColoresDialogosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Escrituras = new(), Cuerpos = new(), Gets = new(); public object? Fresco;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Escrituras.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = new { Estado = "OK" } }) }; }
            Gets.Add(u);
            object? d = u.Contains("/sub-procesos/combobox") ? new object[] { new { Id = "PAR", Texto = "PARRILLA" }, new { Id = "FRI", Texto = "FRITURA" } }
                : u.Contains("/procesos/combobox") ? new object[] { new { Id = "COC", Texto = "COCINA" }, new { Id = "BAR", Texto = "BAR" } }
                : u.Contains("loadcombos", StringComparison.OrdinalIgnoreCase) ? new { CodTipoEstado = 0, TiposZonificacion = new object[0], Zonificaciones = new object[0], Estados = new object[0] }
                : u.EndsWith("/canales") || u.EndsWith("/operaciones") || u.Contains("combobox", StringComparison.OrdinalIgnoreCase) ? new object[0] : Fresco;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
    }
    IRenderedComponent<MudDialogProvider>? _dlg;
    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<ColorClipboardService>(); Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        Services.AddScoped(sp => new CatalogoService<KONSolutions.Shared.Models.Entorno.BancoColor, KONSolutions.Shared.Models.Entorno.BancoColorDto>(
            sp.GetRequiredService<HttpClient>(), sp.GetRequiredService<AccessLogService>(), sp.GetRequiredService<ErrorLogService>(), ApiRoutes.Entorno.BancoColores, "BANCO_COLORES"));
        ComponentFactories.AddStub<CrudDialogActions>("<button data-accion='guardar' type='submit'>Guardar</button>");
        ComponentFactories.AddStub<EstadoCombo>(); ComponentFactories.AddStub<CrudDialogTitle>(); ComponentFactories.AddStub<CampoTexto>(); ComponentFactories.AddStub<ImagePicker>(); ComponentFactories.AddStub<PanelAuditoria>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        return h;
    }
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    static IRenderedComponent<ColorConSwatch> Color(IRenderedComponent<MudDialogProvider> d, string etiqueta) => d.FindComponents<ColorConSwatch>().First(x => x.Instance.Label == etiqueta);

    [Fact]
    public async Task TipoDeUnidad_MuestraYGuardaColoresYDeliveryPorApp()
    {
        var h = Prepara(); var item = new TipoUnidad { COD_TIPO_UNIDAD_COMERCIAL = "BAR", DES_TIPO_UNIDAD_COMERCIAL = "BARRA", FLG_MESA = true, DES_BACKCOLOR = "#112233", DES_FORECOLOR = "#ffffff" }; h.Fresco = item;
        await Services.GetRequiredService<IDialogService>().ShowAsync<ComercialTiposUnidadComercialDialog>("Tipo", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update });
        await Espera(() => _dlg!.FindComponents<ColorConSwatch>().Count == 2); _dlg!.Render();
        Assert.Equal("#112233", Color(_dlg, "Color de fondo (POS)").Instance.Text); Assert.Equal("#ffffff", Color(_dlg, "Color de texto (POS)").Instance.Text);
        Assert.Contains("Delivery por app", _dlg.Markup);
        await _dlg.InvokeAsync(() => Color(_dlg, "Color de fondo (POS)").Instance.TextChanged.InvokeAsync("#445566"));
        await _dlg.InvokeAsync(() => Color(_dlg, "Color de texto (POS)").Instance.TextChanged.InvokeAsync(""));                      // vacio = sin color
        _dlg.FindComponents<MudSwitch<bool>>().First(x => x.Instance.Label == "Delivery por app").Find("input").Change(true);
        _dlg.Find("form").Submit(); await Espera(() => h.Escrituras.Count == 1);
        Assert.StartsWith("PUT", h.Escrituras[0]); using var doc = JsonDocument.Parse(h.Cuerpos[0]); var j = doc.RootElement;
        JsonElement Prop(string n) => j.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
        Assert.Equal("#445566", Prop("DES_BACKCOLOR").GetString()); Assert.Equal(JsonValueKind.Null, Prop("DES_FORECOLOR").ValueKind); Assert.True(Prop("FLG_DELIVERY_APP").GetBoolean());
    }

    [Fact]
    public async Task Zona_MuestraYGuardaSusColores()
    {
        var h = Prepara(); var item = new Zonificacion { COD_SUCURSAL = "00003", COD_ZONIFICACION = "003", DES_ZONIFICACION = "SALON PRINCIPAL", DES_BACKCOLOR_ZONA = "#aa0000", DES_FORECOLOR_ZONA = "#fefefe", DES_BACKCOLOR = "#00ff00" }; h.Fresco = item;
        await Services.GetRequiredService<IDialogService>().ShowAsync<ZonificacionDialog>("Zona", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update, ["CodSucursal"] = "00003" });
        await Espera(() => _dlg!.FindComponents<ColorConSwatch>().Count == 2); _dlg!.Render();
        Assert.Equal("#aa0000", Color(_dlg, "Color de fondo (POS)").Instance.Text); Assert.Equal("#fefefe", Color(_dlg, "Color de texto (POS)").Instance.Text);   // los de la zona, no los del estado
        await _dlg.InvokeAsync(() => Color(_dlg, "Color de fondo (POS)").Instance.TextChanged.InvokeAsync("#123456"));
        _dlg.Find("form").Submit(); await Espera(() => h.Escrituras.Count == 1);
        Assert.StartsWith("POST", h.Escrituras[0]); using var doc = JsonDocument.Parse(h.Cuerpos[0]); var j = doc.RootElement;
        string Prop(string n) => j.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value.GetString() ?? "";
        Assert.Equal("#123456", Prop("DES_BACKCOLOR_ZONA")); Assert.Equal("#fefefe", Prop("DES_FORECOLOR_ZONA"));
    }

    [Fact]
    public async Task Zona_VinculaProcesoYSubProceso_OpcionalesYElSubProcesoSigueAlProceso()
    {
        var h = Prepara(); var item = new Zonificacion { COD_SUCURSAL = "00003", COD_ZONIFICACION = "003", DES_ZONIFICACION = "COCINA", COD_PROCESO = "COC", COD_SUB_PROCESO = "PAR" }; h.Fresco = item;
        await Services.GetRequiredService<IDialogService>().ShowAsync<ZonificacionDialog>("Zona", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update, ["CodSucursal"] = "00003" });
        await Espera(() => h.Gets.Any(g => g.Contains("/sub-procesos/combobox") && g.Contains("COD_PROCESO=COC"))); _dlg!.Render();
        var proceso = _dlg.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Proceso"); var sub = _dlg.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Sub proceso");
        Assert.Equal("COC", proceso.Instance.Value); Assert.Equal("PAR", sub.Instance.Value); Assert.False(sub.Instance.Disabled);
        await _dlg.InvokeAsync(() => proceso.Instance.ValueChanged.InvokeAsync("BAR"));                          // otro proceso: el sub proceso se limpia y se recarga
        await Espera(() => h.Gets.Any(g => g.Contains("COD_PROCESO=BAR"))); _dlg.Render();
        Assert.Null(_dlg.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Sub proceso").Instance.Value);
        _dlg.Find("form").Submit(); await Espera(() => h.Escrituras.Count == 1);
        using var doc = JsonDocument.Parse(h.Cuerpos[0]); var j = doc.RootElement;
        JsonElement Prop(string n) => j.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
        Assert.Equal("BAR", Prop("COD_PROCESO").GetString()); Assert.Equal(JsonValueKind.Null, Prop("COD_SUB_PROCESO").ValueKind);
    }

    [Fact]
    public async Task Zona_SinProceso_EsValido_ElSubProcesoQuedaDeshabilitado()
    {
        var h = Prepara(); var item = new Zonificacion { COD_SUCURSAL = "00003", COD_ZONIFICACION = "004", DES_ZONIFICACION = "SALON" }; h.Fresco = item;
        await Services.GetRequiredService<IDialogService>().ShowAsync<ZonificacionDialog>("Zona", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update, ["CodSucursal"] = "00003" });
        await Espera(() => _dlg!.FindComponents<AriaCombo<ComboboxItem>>().Any(x => x.Instance.Label == "Proceso")); _dlg!.Render();
        Assert.True(_dlg.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Sub proceso").Instance.Disabled);
        _dlg.Find("form").Submit(); await Espera(() => h.Escrituras.Count == 1);
        using var doc = JsonDocument.Parse(h.Cuerpos[0]); Assert.Equal(JsonValueKind.Null, doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "COD_PROCESO", StringComparison.OrdinalIgnoreCase)).Value.ValueKind);
    }
}
