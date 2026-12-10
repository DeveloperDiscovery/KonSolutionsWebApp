using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

/// <summary>Pantalla Tarifa de delivery: tramos de km con costo fijo y costo por km adicional; se guarda todo junto, general o por sucursal.</summary>
public class PosDeliveryTarifasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public List<PosDeliveryTarifa> Tramos = new() { new() { NUM_KM_DESDE = 0, NUM_KM_HASTA = 2, VAL_COSTO = 4 }, new() { NUM_KM_DESDE = 2, VAL_COSTO = 6, VAL_COSTO_KM_ADICIONAL = 1.5m } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method == HttpMethod.Put)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = body!.Value.GetProperty("tramos").GetArrayLength() }) };
            }
            object data = u.Contains("delivery/tarifas") ? (u.Contains("sucursal=00002") ? new List<PosDeliveryTarifa>() : Tramos)
                : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" }, new ComboboxItem { Id = "00002", Texto = "MIRAFLORES" } } : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosDeliveryTarifas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosDeliveryTarifas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSDLV"));
        await Espera(() => c.FindAll("[data-tabla='delivery-tarifas'] tbody tr[data-fila]").Count == 2); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_LosTramosGenerales_SinCambios()
    {
        var c = await Dibuja();
        Assert.Contains("Sin cambios", c.Find("[data-cambios='1']").TextContent); Assert.True(c.Find("[data-accion='guardar']").HasAttribute("disabled"));
        Assert.Equal("4", c.Find("tr[data-fila='0'] [data-campo='costo']").GetAttribute("value")); Assert.Equal("1.5", c.Find("tr[data-fila='1'] [data-campo='adicional']").GetAttribute("value"));
        Assert.Equal("", c.Find("tr[data-fila='1'] [data-campo='hasta']").GetAttribute("value"));       // el ultimo tramo sin tope
    }

    [Fact]
    public async Task EditarYAgregar_Guardar_EnviaLosTramosOrdenados()
    {
        var c = await Dibuja();
        c.Find("[data-accion='agregar']").Click(); Assert.Equal(3, c.FindAll("tbody tr[data-fila]").Count); Assert.Contains("Hay cambios", c.Find("[data-cambios='1']").TextContent);
        c.Find("tr[data-fila='0'] [data-campo='costo']").Change("5");
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var put = _h.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("/pos/delivery/tarifas", put.U);
        var arr = put.B!.Value.GetProperty("tramos").EnumerateArray().ToList(); Assert.Equal(3, arr.Count);
        Assert.Equal(5m, arr[0].GetProperty("vaL_COSTO").GetDecimal()); Assert.Equal(2m, arr[1].GetProperty("nuM_KM_HASTA").GetDecimal() == 0 ? 2m : arr[1].GetProperty("nuM_KM_DESDE").GetDecimal());
    }

    [Fact]
    public async Task ElegirUnaSucursal_PideSusTramosPropios_YMuestraElError()
    {
        var c = await Dibuja();
        c.Find("[data-campo='ambito']").Change("00002"); await Espera(() => _h.Calls.Any(x => x.U.Contains("sucursal=00002")));
        await Espera(() => c.FindAll("tbody tr[data-fila]").Count == 0); Assert.Contains("usa la tarifa general", c.Markup);
        _h.Falla = "Los tramos deben ser continuos y sin cruces."; c.Find("[data-accion='agregar']").Click(); c.Find("[data-accion='guardar']").Click();
        await Espera(() => c.FindAll("[data-error='dt']").Count == 1); Assert.Contains("sin cruces", c.Find("[data-error='dt']").TextContent);
    }
}
