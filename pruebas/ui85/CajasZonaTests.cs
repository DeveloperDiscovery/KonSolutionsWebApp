using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models;
using ModeloCaja = KONSolutions.Shared.Models.Finanzas.Cajas;
using KONSolutions.Web.Pages.Finanzas;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Cajas: ademas de la sucursal, la zona de la sucursal donde esta la caja (opcional).</summary>
public class CajasZonaTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Gets = new(), Llamadas = new(), Cuerpos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = true }) }; }
            Gets.Add(u);
            object d = u.Contains("/combobox/00003") ? new List<ComboboxItem> { new() { Id = "000", Texto = "PISO 1" }, new() { Id = "001", Texto = "PISO 2" } }
                : u.Contains("/combobox/00001") ? new List<ComboboxItem> { new() { Id = "000", Texto = "SALON SANTA SOFIA" } }
                : new List<ComboboxItem> { new() { Id = "00003", Texto = "RESTAURANTE MAYOLO" }, new() { Id = "00001", Texto = "LOCAL SANTA SOFIA" } };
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
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        ComponentFactories.AddStub<CrudDialogActions>("<button data-accion='guardar-caja' type='submit'>Guardar</button>");
        ComponentFactories.AddStub<EstadoCombo>(); ComponentFactories.AddStub<CrudDialogTitle>(); ComponentFactories.AddStub<CampoTexto>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        return h;
    }

    static AriaCombo<ComboboxItem> Combo(IRenderedComponent<MudDialogProvider> d, string etiqueta) => d.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == etiqueta).Instance;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 50 && !c(); i++) await Task.Delay(40); }

    async Task<IRenderedComponent<MudDialogProvider>> Abre(ModeloCaja item, CrudModo modo = CrudModo.Update)
    {
        await Services.GetRequiredService<IDialogService>().ShowAsync<CajasDialog>("Caja", new DialogParameters { ["Item"] = item, ["Modo"] = modo }, new DialogOptions { MaxWidth = MaxWidth.Small });
        await Espera(() => _dlg!.FindComponents<AriaCombo<ComboboxItem>>().Any(x => x.Instance.Label == "Zona (opcional)")); _dlg!.Render();
        return _dlg!;
    }

    [Fact]
    public async Task LaZona_SeCargaDeLaSucursalDeLaCaja_YMuestraLaGuardada()
    {
        var h = Prepara(); var d = await Abre(new ModeloCaja { COD_CAJA = "00001", DES_CAJA = "CAJA 1", COD_SUCURSAL = "00003", COD_ZONIFICACION = "001", COD_CUENTA_CONTABLE = "101" });
        await Espera(() => Combo(d, "Zona (opcional)").Items.Count() == 2);
        Assert.Contains(h.Gets, g => g.EndsWith("/combobox/00003")); Assert.Equal(new[] { "000", "001" }, Combo(d, "Zona (opcional)").Items.Select(i => i.Id).ToArray()); Assert.Equal("001", Combo(d, "Zona (opcional)").Value);
    }

    [Fact]
    public async Task AlCambiarDeSucursal_SeVaciaLaZona_YSeCargaLaDeLaNueva()
    {
        var h = Prepara(); var d = await Abre(new ModeloCaja { COD_CAJA = "00001", DES_CAJA = "CAJA 1", COD_SUCURSAL = "00003", COD_ZONIFICACION = "001", COD_CUENTA_CONTABLE = "101" });
        await Espera(() => Combo(d, "Zona (opcional)").Items.Count() == 2);
        await d.InvokeAsync(() => Combo(d, "Sucursal").ValueChanged.InvokeAsync("00001")); await Espera(() => Combo(d, "Zona (opcional)").Items.Count() == 1); d.Render();
        Assert.Contains(h.Gets, g => g.EndsWith("/combobox/00001")); Assert.Null(Combo(d, "Zona (opcional)").Value); Assert.Equal("SALON SANTA SOFIA", Combo(d, "Zona (opcional)").Items.Single().Texto);
    }

    [Fact]
    public async Task SinSucursal_LaZonaEstaDeshabilitada_ConLaCajaNueva()
    {
        Prepara(); var d = await Abre(new ModeloCaja(), CrudModo.Create);
        Assert.True(Combo(d, "Zona (opcional)").Disabled);
    }
}
