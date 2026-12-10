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

/// <summary>Mantenimiento del billetaje: denominaciones por moneda (billete/moneda, activa, imagen); se guarda fila por fila.</summary>
public class PosBilletajeTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public List<PosBilletajeMant> Items = new() { new() { COD_MONEDA = "PEN", VAL_DENOMINACION = 100, COD_TIPO = "BIL", TIENE_IMAGEN = true }, new() { COD_MONEDA = "PEN", VAL_DENOMINACION = 0.5m, COD_TIPO = "MON" } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method == HttpMethod.Put || r.Method == HttpMethod.Delete)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = true }) };
            }
            object data = u.Contains("billetaje/todos") ? Items : u.Contains("billetaje/imagen") ? Convert.ToBase64String(new byte[] { 1, 2, 3 })
                : u.Contains("monedas/combobox") ? new[] { new ComboboxItem { Id = "PEN", Texto = "SOLES" }, new ComboboxItem { Id = "USD", Texto = "DOLARES" } } : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }
    H _h = new(); IRenderedComponent<MudDialogProvider> _dlg = default!;
    static JsonElement P(JsonElement? e, string n) => e!.Value.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosBilletajeMantenimiento>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosBilletajeMantenimiento>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSBIL"));
        await Espera(() => c.FindAll("[data-tabla='billetaje'] tbody tr[data-fila]").Count == 2); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_LasDenominacionesDeLaMoneda_ConSuTipo_YSinGuardarHastaEditar()
    {
        var c = await Dibuja();
        Assert.Contains(_h.Calls, x => x.U.Contains("billetaje/todos?moneda=PEN"));
        Assert.Equal("BIL", c.Find("tr[data-fila='100'] [data-campo='tipo']").GetAttribute("value")); Assert.Equal("MON", c.Find("tr[data-fila='0.5'] [data-campo='tipo']").GetAttribute("value"));
        Assert.True(c.Find("tr[data-fila='100'] [data-accion='guardar']").HasAttribute("disabled"));
        Assert.Contains("Ver / cambiar imagen", c.Find("tr[data-fila='100'] [data-accion='imagen']").TextContent); Assert.Contains("Agregar imagen", c.Find("tr[data-fila='0.5'] [data-accion='imagen']").TextContent);
    }

    [Fact]
    public async Task Agregar_UnaDenominacion_Guarda_SinTocarLaImagen()
    {
        var c = await Dibuja();
        c.Find("[data-accion='agregar']").Click(); Assert.Equal(3, c.FindAll("tbody tr[data-fila]").Count);
        c.Find("[data-campo='denominacion']").Change("20"); c.Find("tr[data-fila='20'] [data-campo='tipo']").Change("BIL");
        c.Find("tr[data-fila='20'] [data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var put = _h.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("/pos/billetaje", put.U);
        Assert.Equal(20m, P(put.B, "VAL_DENOMINACION").GetDecimal()); Assert.Equal("BIL", P(put.B, "COD_TIPO").GetString()); Assert.False(P(put.B, "CAMBIA_IMAGEN").GetBoolean());
    }

    [Fact]
    public async Task Editar_Desactivar_Guarda_YEliminarPideConfirmacion()
    {
        var c = await Dibuja();
        c.Find("tr[data-fila='0.5'] [data-campo='tipo']").Change("BIL"); Assert.False(c.Find("tr[data-fila='0.5'] [data-accion='guardar']").HasAttribute("disabled"));
        c.Find("tr[data-fila='0.5'] [data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        Assert.Equal("BIL", P(_h.Calls.Single(x => x.M == "PUT").B, "COD_TIPO").GetString());
        c.Find("tr[data-fila='100'] [data-accion='eliminar']").Click(); await Espera(() => _dlg.FindAll(".mud-message-box").Count == 1);
        Assert.DoesNotContain(_h.Calls, x => x.M == "DELETE"); Assert.Contains("100", _dlg.Find(".mud-message-box").TextContent);
        _dlg.Find(".mud-message-box__yes-button").Click(); await Espera(() => _h.Calls.Any(x => x.M == "DELETE"));
        Assert.Contains("denominacion=100", _h.Calls.Single(x => x.M == "DELETE").U);
    }

    [Fact]
    public async Task UnErrorDelServidor_SeMuestra()
    {
        var c = await Dibuja(); _h.Falla = "El tipo debe ser BIL (billete) o MON (moneda).";
        c.Find("tr[data-fila='100'] [data-campo='tipo']").Change("MON"); c.Find("tr[data-fila='100'] [data-accion='guardar']").Click();
        await Espera(() => c.FindAll("[data-error='bj']").Count == 1); Assert.Contains("BIL (billete)", c.Find("[data-error='bj']").TextContent);
    }
}
