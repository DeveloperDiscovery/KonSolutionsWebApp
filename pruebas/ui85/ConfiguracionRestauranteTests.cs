using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Configuracion general > ficha Restaurante: el producto de servicio de la propina de mozo.</summary>
public class ConfiguracionRestauranteTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Gets = new(), Llamadas = new(), Cuerpos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = (object?)null }) }; }
            Gets.Add(u);
            object? d = u.Contains("combobox-servicios") ? new List<ComboboxItem> { new() { Id = "SRVPRO001", Texto = "SERVICIO DE PROPINA" }, new() { Id = "SRVOTR001", Texto = "OTRO SERVICIO" } }
                : u.Contains("/combobox") || u.Contains("/loadcombos") ? new List<ComboboxItem>()
                : null;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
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
        Services.AddScoped<ConfiguracionGeneralService>(); Services.AddSingleton(new SeguridadContextService(new FakeAuthConAuditoria(), null!)); Services.AddScoped<KONSolutions.Web.Services.JwtAuthStateProvider>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        return h;
    }

    [Fact]
    public async Task Ficha_Restaurante_ofrece_los_servicios_para_la_propina_de_mozo()
    {
        var h = Prepara();
        var cut = RenderComponent<ConfiguracionGeneral>();
        cut.WaitForState(() => h.Gets.Any(g => g.Contains("combobox-servicios")), TimeSpan.FromSeconds(5)); await Task.CompletedTask;
        Assert.Contains(cut.FindAll(".mud-tab"), t => t.TextContent.Contains("Restaurante"));
        Assert.Contains(h.Gets, g => g.Contains("/estandar/productos/combobox-servicios"));
        // la ficha se DIBUJA con su combo (un atributo que AriaCombo no acepta tumba toda la pantalla)
        cut.FindAll(".mud-tab").First(t => t.TextContent.Contains("Restaurante")).Click();
        cut.WaitForState(() => cut.FindAll("[data-propina-mozo]").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Single(cut.FindAll("[data-propina-mozo]"));
        Assert.Contains("Servicio de propina de mozo", cut.Find("[data-propina-mozo]").TextContent);
        Assert.Single(cut.FindAll("[data-tipo-motivo-anulacion]")); Assert.Contains("Tipo de motivo de anulación", cut.Find("[data-tipo-motivo-anulacion]").TextContent);      // el tipo de motivo de anulacion desde la estacion
        Assert.Single(cut.FindAll("[data-mozo-caja]")); Assert.Contains("Mozo genérico", cut.Find("[data-mozo-caja]").TextContent);      // el mozo generico Caja
        Assert.Single(cut.FindAll("[data-producto-delivery]")); Assert.Contains("Servicio de delivery", cut.Find("[data-producto-delivery]").TextContent);      // el servicio de delivery
        Assert.Single(cut.FindAll("[data-factor-recorrido]"));      // el factor de recorrido
        Assert.Single(cut.FindAll("[data-operaciones-compra]")); Assert.Contains("Tipo de operación — servicios", cut.Find("[data-operaciones-compra]").TextContent);      // las operaciones de compras y de servicios
    }
}
