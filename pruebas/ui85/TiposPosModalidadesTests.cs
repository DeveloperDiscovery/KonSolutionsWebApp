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
using TiposPosModel = KONSolutions.Shared.Models.Comercial.TiposPos;

/// <summary>Tipos de POS: las trece modalidades (las tres de siempre y retail, supermarket, farmacia, hotel, sauna, peluqueria, servicios, renta, panaderia, autoservicio); un tipo tiene una sola.</summary>
public class TiposPosModalidadesTests : TestContext
{
    [Fact]
    public void LasModalidades_SonTrece_Distintas_ConLasDiezNuevas_YUnaSolaQuedaMarcada()
    {
        var todas = TiposPosModalidades.Todas;
        Assert.Equal(13, todas.Count);
        Assert.Equal(13, todas.Select(m => m.Clave).Distinct().Count()); var dup = todas.GroupBy(m => m.Icono).Where(g => g.Count() > 1).Select(g => string.Join("=", g.Select(x => x.Clave))).ToList(); Assert.True(dup.Count == 0, "iconos repetidos: " + string.Join(", ", dup));
        Assert.Equal(new[] { "RETAIL", "SUPERMARKET", "FARMACIA", "HOTEL", "SAUNA", "PELUQUERIA", "SERVICIOS", "RENTA", "PANADERIA", "AUTOSERVICIO" }, todas.Skip(3).Select(m => m.Clave).ToArray());
        foreach (var mod in todas)
        {
            var m = new TiposPosModel { FLG_VENTA_MENUDEO = true };
            TiposPosModalidades.Elegir(m, mod.Clave);
            Assert.Equal(mod.Clave, TiposPosModalidades.De(m)!.Clave); Assert.Equal(1, todas.Count(x => x.Get(m) == true));
        }
        var n = new TiposPosModel { FLG_HOTEL = true }; TiposPosModalidades.Elegir(n, null); Assert.Null(TiposPosModalidades.De(n));
    }

    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(); public List<string> Cuerpos = new();
        public TiposPosModel Fresco = new() { COD_TIPO_POS = "BOD", DES_TIPO_POS = "BODEGA", FLG_SAUNA = true };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + r.RequestUri!.PathAndQuery); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); }
            object data = r.Method != HttpMethod.Get ? true : Fresco;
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
        [Parameter] public RenderFragment? LeftContent { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        { b.OpenElement(0, "button"); b.AddAttribute(1, "type", "submit"); b.AddAttribute(2, "data-accion", "confirmar"); b.AddContent(3, "Aceptar"); b.CloseElement(); }
    }

    (IRenderedComponent<MudDialogProvider> prov, H h) Abre(CrudModo modo, TiposPosModel? item)
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        ComponentFactories.AddStub<CampoTexto>(); ComponentFactories.AddStub<ImagePicker>(); ComponentFactories.AddStub<CrudDialogTitle>(); ComponentFactories.AddStub<PanelAuditoria>();
        ComponentFactories.Add<CrudDialogActions, PieFalso>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        var p = new DialogParameters { ["Modo"] = modo }; if (item is not null) p["Item"] = item;
        prov.InvokeAsync(() => ds.ShowAsync<TiposPosDialog>("t", p));
        prov.WaitForState(() => prov.FindAll("[data-modalidad]").Count == 13, TimeSpan.FromSeconds(5));
        return (prov, h);
    }

    [Fact]
    public void ElDialogo_MuestraLasTreceModalidades_ConLaGuardadaMarcada()
    {
        var (prov, _) = Abre(CrudModo.Update, new TiposPosModel { COD_TIPO_POS = "BOD", DES_TIPO_POS = "BODEGA", FLG_VENTA_MENUDEO = true });
        prov.WaitForState(() => prov.Find("[data-modalidad='SAUNA']").InnerHtml.Contains("mud-checked"), TimeSpan.FromSeconds(5));   // se recarga fresco (SHOWBYID)
        Assert.DoesNotContain("mud-checked", prov.Find("[data-modalidad='VENTA_MENUDEO']").InnerHtml);
        Assert.Equal(13, prov.FindAll("[data-modalidad]").Count);
        Assert.Contains("Peluquería", prov.Markup); Assert.Contains("Autoservicio", prov.Markup); Assert.Contains("Supermarket", prov.Markup);
    }

    [Fact]
    public void ElDialogo_GuardaSoloLaModalidadElegida()
    {
        var (prov, h) = Abre(CrudModo.Update, new TiposPosModel { COD_TIPO_POS = "BOD", DES_TIPO_POS = "BODEGA", FLG_VENTA_MENUDEO = true });
        prov.WaitForState(() => prov.Find("[data-modalidad='SAUNA']").InnerHtml.Contains("mud-checked"), TimeSpan.FromSeconds(5));
        prov.Find("[data-modalidad='FARMACIA'] input").Click();
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var o = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value);
        Assert.Equal(System.Text.Json.JsonValueKind.True, o["FLG_FARMACIA"].ValueKind);
        foreach (var mod in TiposPosModalidades.Todas.Where(x => x.Clave != "FARMACIA")) Assert.NotEqual(System.Text.Json.JsonValueKind.True, o["FLG_" + mod.Clave].ValueKind);
    }
}
