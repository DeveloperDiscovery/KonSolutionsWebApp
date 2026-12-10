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

public class FakeCatalogoCombo : HttpMessageHandler
{
    public List<(string M, string U, JsonElement? B)> Calls = new();
    public string? Falla;
    public List<ComercialCatalogosPreciosDetalleCombo> Comp = new()
    {
        new() { NUM_CATALOGO_PRECIOS = 1, COD_PRODUCTO = "COMBO1", COD_PRODUCTO_COMBO = "SOPA", DES_PRODUCTO = "SOPA", CAN_PRODUCTO_COMBO = 1, PRE_UNITARIO = 5, FLG_CAMBIO = false },
        new() { NUM_CATALOGO_PRECIOS = 1, COD_PRODUCTO = "COMBO1", COD_PRODUCTO_COMBO = "BEBIDA", DES_PRODUCTO = "BEBIDA", CAN_PRODUCTO_COMBO = 2, PRE_UNITARIO = 3, FLG_CAMBIO = true },
    };
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
    {
        var u = r.RequestUri!.PathAndQuery;
        JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
        Calls.Add((r.Method.Method, u, body));
        object? data;
        if (r.Method == HttpMethod.Put)
        {
            if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = true }) };
        }
        if (r.Method != HttpMethod.Get) return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = true }) };
        if (u.Contains("detalle-combo")) data = Comp;
        else if (u.Contains("catalogos-precios-detalle")) data = new[] { new ComercialCatalogosPreciosDetalle { NUM_CATALOGO_PRECIOS = 1, COD_PRODUCTO = "COMBO1", DES_PRODUCTO = "COMBO UNO", PRE_UNITARIO = 14 } };
        else if (u.Contains("productos-combo")) data = new[] { "COMBO1" };
        else data = new object[0];
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
    }
}

public class CatalogoComboCambioTests : TestContext
{
    FakeCatalogoCombo _f = new();
    IRenderedComponent<MudSnackbarProvider> _snack = default!;

    async Task<IRenderedComponent<ComercialCatalogosPreciosDetallePanel>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_f) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<ComercialCatalogosPreciosDetallePanel>(p => p.Add(x => x.NumCatalogo, 1));
        for (var i = 0; i < 60 && c.FindAll("tbody tr").Count == 0; i++) await Task.Delay(40);
        c.FindAll("tbody tr")[0].Click();
        for (var i = 0; i < 60 && c.FindAll("[data-flg-cambio]").Count == 0; i++) await Task.Delay(40);
        return c;
    }
    static JsonElement Prop(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    static bool Marcada(IRenderedComponent<ComercialCatalogosPreciosDetallePanel> c, string comp) => c.Find($"[data-flg-cambio='{comp}']").HasAttribute("checked") || c.Find($"[data-flg-cambio='{comp}'] input, input[data-flg-cambio='{comp}']") is { } i && i.HasAttribute("checked");

    [Fact]
    public async Task LaGrillaDeComponentesMuestraLaColumnaCambiable_ConSuValor()
    {
        var c = await Dibuja();
        Assert.Contains("Cambiable", c.Markup);
        Assert.Equal(2, c.FindAll("[data-flg-cambio]").Count);
        Assert.False(Marcada(c, "SOPA")); Assert.True(Marcada(c, "BEBIDA"));
    }

    [Fact]
    public async Task MarcarCambiableGuardaEnElMomento_ConLoDemasDelComponente_Y_DesmarcarVaComoFalse()
    {
        var c = await Dibuja();
        c.Find("input[data-flg-cambio='SOPA']").Change(true);
        for (var i = 0; i < 60 && !_f.Calls.Any(x => x.M == "PUT"); i++) await Task.Delay(40);
        var put = _f.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("catalogos-precios-detalle-combo", put.U);
        Assert.Equal("SOPA", Prop(put.B!.Value, "COD_PRODUCTO_COMBO").GetString()); Assert.Equal(JsonValueKind.True, Prop(put.B!.Value, "FLG_CAMBIO").ValueKind);
        Assert.Equal(5m, Prop(put.B!.Value, "PRE_UNITARIO").GetDecimal()); Assert.Equal(1m, Prop(put.B!.Value, "CAN_PRODUCTO_COMBO").GetDecimal());   // no pisa cantidad ni precio
        _f.Calls.Clear();
        c.Find("input[data-flg-cambio='BEBIDA']").Change(false);
        for (var i = 0; i < 60 && !_f.Calls.Any(x => x.M == "PUT"); i++) await Task.Delay(40);
        Assert.Equal(JsonValueKind.False, Prop(_f.Calls.First(x => x.M == "PUT").B!.Value, "FLG_CAMBIO").ValueKind);                              // FALSE, no null
    }

    [Fact]
    public async Task CambiarLaCantidadNoPierdeElCambiable()
    {
        var c = await Dibuja();
        var num = c.FindComponents<MudNumericField<decimal?>>().First(n => n.Instance.Value == 2m);
        await c.InvokeAsync(() => num.Instance.ValueChanged.InvokeAsync(3m));
        for (var i = 0; i < 60 && !_f.Calls.Any(x => x.M == "PUT"); i++) await Task.Delay(40);
        var put = _f.Calls.First(x => x.M == "PUT"); Assert.Equal("BEBIDA", Prop(put.B!.Value, "COD_PRODUCTO_COMBO").GetString());
        Assert.Equal(JsonValueKind.True, Prop(put.B!.Value, "FLG_CAMBIO").ValueKind);
    }

    [Fact]
    public async Task SiLaApiRechazaSeVuelveAlValorAnterior()
    {
        var c = await Dibuja(); _f.Falla = "No se pudo.";
        c.Find("input[data-flg-cambio='SOPA']").Change(true);
        for (var i = 0; i < 60 && !_f.Calls.Any(x => x.M == "PUT"); i++) await Task.Delay(40);
        for (var i = 0; i < 60 && Marcada(c, "SOPA"); i++) await Task.Delay(40);
        Assert.False(Marcada(c, "SOPA"));
    }
}
