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

/// <summary>Pantalla Cuentas por forma de pago: a que cuenta bancaria va cada forma de pago en cada sucursal; se guarda todo junto.</summary>
public class PosFormasPagoCuentasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public List<PosFormaCuenta> Filas = new() { new() { COD_SUCURSAL = "00001", DES_SUCURSAL = "CENTRAL", COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "YAPE", COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "19-424234230-2423-42" } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method == HttpMethod.Put)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = body!.Value.GetArrayLength() }) };
            }
            object data = u.Contains("formas-cuentas/cuentas") ? new[] { new PosFormaCuentaCuenta { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "19-424234230-2423-42", COD_MONEDA = "PEN" }, new PosFormaCuentaCuenta { COD_BANCO = "003", DES_BANCO = "INTERBANK", NUM_CUENTA_BANCARIA = "898-0001", COD_MONEDA = "PEN" } }
                : u.Contains("formas-cuentas") ? Filas
                : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" }, new ComboboxItem { Id = "00002", Texto = "MIRAFLORES" } }
                : u.Contains("formas-pago/combobox") ? new[] { new ComboboxItem { Id = "2", Texto = "YAPE" }, new ComboboxItem { Id = "3", Texto = "PLIN" } } : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }
    H _h = new(); IRenderedComponent<MudSnackbarProvider> _snack = default!;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    static JsonElement P(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    async Task<IRenderedComponent<PosFormasPagoCuentas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosFormasPagoCuentas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSFPC"));
        await Espera(() => c.FindAll("[data-tabla='formas-cuentas'] tbody tr[data-fila]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_LaCuentaDeCadaFormaEnCadaSucursal_SinCambios()
    {
        var c = await Dibuja();
        Assert.Contains("Sin cambios", c.Find("[data-cambios='1']").TextContent); Assert.True(c.Find("[data-accion='guardar']").HasAttribute("disabled"));
        var f = c.Find("tr[data-fila='0']"); Assert.Equal("00001", f.QuerySelector("[data-campo='sucursal']")!.GetAttribute("value")); Assert.Equal("2", f.QuerySelector("[data-campo='forma']")!.GetAttribute("value"));
        Assert.Equal("002|19-424234230-2423-42", f.QuerySelector("[data-campo='cuenta']")!.GetAttribute("value")); Assert.Contains("BCP", f.QuerySelector("[data-campo='cuenta']")!.TextContent);
    }

    [Fact]
    public async Task AgregarYEditar_Guardar_EnviaTodoJunto_YQuitarLaSaca()
    {
        var c = await Dibuja();
        c.Find("[data-accion='agregar']").Click(); Assert.Equal(2, c.FindAll("tbody tr[data-fila]").Count); Assert.Contains("Hay cambios", c.Find("[data-cambios='1']").TextContent);
        var f = c.Find("tr[data-fila='1']"); f.QuerySelector("[data-campo='sucursal']")!.Change("00002"); c.Find("tr[data-fila='1'] [data-campo='forma']").Change("3"); c.Find("tr[data-fila='1'] [data-campo='cuenta']").Change("003|898-0001");
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var put = _h.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("/pos/formas-cuentas", put.U);
        var arr = put.B!.Value.EnumerateArray().ToList(); Assert.Equal(2, arr.Count);
        Assert.Contains(arr, a => P(a, "COD_SUCURSAL").GetString() == "00002" && P(a, "COD_FORMA_PAGO").GetInt32() == 3 && P(a, "COD_BANCO").GetString() == "003" && P(a, "NUM_CUENTA_BANCARIA").GetString() == "898-0001");
        await Espera(() => _snack.Markup.Contains("Guardado"));
        c.Find("tr[data-fila='0'] [data-accion='quitar']").Click(); Assert.Empty(c.FindAll("tbody tr[data-fila]")); Assert.Contains("Sin cuentas", c.Markup);      // tras guardar se recarga del servidor; quitar la unica fila deja la tabla vacia
    }

    [Fact]
    public async Task UnaFilaIncompletaOUnaRepetida_NoSeEnvia_YUnErrorDelServidorSeMuestra()
    {
        var c = await Dibuja();
        c.Find("[data-accion='agregar']").Click(); c.Find("[data-accion='guardar']").Click();
        Assert.Contains("necesita sucursal", c.Find("[data-error='fpc']").TextContent); Assert.DoesNotContain(_h.Calls, x => x.M == "PUT");
        var f = "tr[data-fila='1']"; c.Find(f + " [data-campo='sucursal']").Change("00001"); c.Find(f + " [data-campo='forma']").Change("2"); c.Find(f + " [data-campo='cuenta']").Change("003|898-0001");
        c.Find("[data-accion='guardar']").Click(); Assert.Contains("repetida", c.Find("[data-error='fpc']").TextContent); Assert.DoesNotContain(_h.Calls, x => x.M == "PUT");
        c.Find(f + " [data-campo='forma']").Change("3"); _h.Falla = "Hay una cuenta bancaria que no existe."; c.Find("[data-accion='guardar']").Click(); await Espera(() => c.Markup.Contains("no existe"));
        Assert.Contains("no existe", c.Find("[data-error='fpc']").TextContent);
    }
}
