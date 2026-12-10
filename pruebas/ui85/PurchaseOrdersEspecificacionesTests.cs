using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>Especificaciones técnicas de una PO como treelist: especificación → ítems asignados, y el alta de ítems del cliente.</summary>
public class PurchaseOrdersEspecificacionesTests : TestContext
{
    class H : HttpMessageHandler
    {
        public string? CuerpoSet;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method == HttpMethod.Post && u.Contains("entidades-purchase-orders-especificaciones-po")) { CuerpoSet = await r.Content!.ReadAsStringAsync(ct); return Json(new { Success = true, Data = true }); }
            object data = u.Contains("entidades-purchase-orders-especificaciones-po")
                ? new List<PoEspecificacion> { new() { COD_ENTIDAD = 5, NUM_PURCHASE_ORDER = "PO1", COD_ESPECIFICACION_TECNICA = "00009", DES_ESPECIFICACION_TECNICA = "COLORES DE PRENDA", COD_ITEM_TECNICO = 1, DES_ITEM_TECNICO = "NAVY", DES_COLOR = "#0b2a4a" } }
                : new List<EspecificacionesItemsTecnicosTreeList>
                {
                    new() { COD_KEY = "00009", DES_KEY = "COLORES DE PRENDA", COD_KEY_TYPE = "1" },
                    new() { COD_KEY = "i1", COD_KEY_FATHER = "00009", DES_KEY = "NAVY", COD_KEY_TYPE = "2", COD_EP = "00009", COD_ITEM = "1", FLG_HABILITADO = true },
                    new() { COD_KEY = "i2", COD_KEY_FATHER = "00009", DES_KEY = "TURQUESA", COD_KEY_TYPE = "2", COD_EP = "00009", COD_ITEM = "2", FLG_HABILITADO = true }
                };
            return Json(new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o) };
    }

    async Task<(IRenderedComponent<PurchaseOrdersEspecificacionesPanel>, H)> Abre(string? po = "PO1")
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<PurchaseOrdersEspecificacionesPanel>(p => p.Add(x => x.CodEntidad, 5m).Add(x => x.NumPurchaseOrder, po));
        for (var i = 0; i < 60 && c.FindAll(".tl-po-row").Count == 0 && po is not null; i++) await Task.Delay(30);
        return (c, h);
    }

    [Fact]
    public async Task MuestraElArbolDelClienteConUnaCasillaPorItem_YMarcadosLosAsignados()
    {
        var (c, _) = await Abre();
        var filas = c.FindAll(".tl-po-row").Select(f => f.TextContent).ToList();
        Assert.Equal(3, filas.Count);                                                         // la especificación y sus dos ítems
        Assert.Contains("COLORES DE PRENDA", filas[0]); Assert.Contains("NAVY", filas[1]); Assert.Contains("TURQUESA", filas[2]);
        var casillas = c.FindAll("[data-campo='asignado']");
        Assert.Equal(2, casillas.Count);
        Assert.True(casillas[0].HasAttribute("checked")); Assert.False(casillas[1].HasAttribute("checked"));   // NAVY está asignado; TURQUESA no
    }

    [Fact]
    public async Task MarcarUnItemLoAsignaALaPo_GrabandoLaListaCompleta()
    {
        var (c, h) = await Abre();
        c.FindAll("[data-campo='asignado']")[1].Change(true);                                // TURQUESA
        for (var i = 0; i < 60 && h.CuerpoSet is null; i++) await Task.Delay(30);
        Assert.NotNull(h.CuerpoSet);
        Assert.Contains("\"i\":1", h.CuerpoSet, StringComparison.Ordinal); Assert.Contains("\"i\":2", h.CuerpoSet, StringComparison.Ordinal);        // los que ya tenía + el nuevo
    }

    [Fact]
    public async Task ConSoloAsignados_SeVenSoloLasRamasConItemsAsignados()
    {
        var (c, _) = await Abre();
        await c.InvokeAsync(() => c.FindComponent<MudBlazor.MudSwitch<bool>>().Instance.ValueChanged.InvokeAsync(true));
        await Task.Delay(100); c.Render();
        Assert.DoesNotContain("TURQUESA", c.Markup);
        Assert.Contains("NAVY", c.Markup);
    }

    [Fact]
    public async Task SinPurchaseOrder_PideSeleccionarUna()
    {
        var (c, _) = await Abre(null);
        Assert.Contains("Selecciona una purchase order", c.Markup);
    }
}
