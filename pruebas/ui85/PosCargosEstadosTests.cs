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

/// <summary>Pantalla Estados por cargo y proceso: una fila por cargo y proceso con una casilla por estado; se guarda todo junto.</summary>
public class PosCargosEstadosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public PosCargosEstadosConfig Cfg = new()
        {
            Cargos = { new() { COD_CARGO = 106, DES_CARGO = "CAJERO" }, new() { COD_CARGO = 107, DES_CARGO = "MOZO" } },
            Procesos = { new() { COD_PROCESO = "COCIN", DES_PROCESO = "COCINA" }, new() { COD_PROCESO = "BARRA", DES_PROCESO = "BARRA" } },
            Estados = { new() { COD_ESTADO_ALIAS = "PEN", DES_ESTADO = "Pendiente", NUM_ORDEN = 1 }, new() { COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada", NUM_ORDEN = 2 }, new() { COD_ESTADO_ALIAS = "PRE", DES_ESTADO = "En preparación", NUM_ORDEN = 3 }, new() { COD_ESTADO_ALIAS = "LIS", DES_ESTADO = "Lista", NUM_ORDEN = 4 }, new() { COD_ESTADO_ALIAS = "SER", DES_ESTADO = "Servida", NUM_ORDEN = 5 }, new() { COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulada", NUM_ORDEN = 6 } },
            Asignaciones = { new() { COD_CARGO = 107, COD_PROCESO = "COCIN", COD_ESTADO_ALIAS = "PEN" }, new() { COD_CARGO = 107, COD_PROCESO = "COCIN", COD_ESTADO_ALIAS = "ENV" } },
        };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method == HttpMethod.Put)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = body!.Value.GetArrayLength() }) };
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = Cfg }) };
        }
    }
    static JsonElement P(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    H _h = new(); IRenderedComponent<MudSnackbarProvider> _snack = default!;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosCargosEstados>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosCargosEstados>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSCGE"));
        await Espera(() => c.FindAll("[data-tabla='cargos-estados'] tbody tr[data-fila]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_UnaFilaPorCargoYProceso_ConSusEstadosMarcados()
    {
        var c = await Dibuja();
        Assert.Contains("Sin cambios", c.Find("[data-cambios='1']").TextContent); Assert.True(c.Find("[data-accion='guardar']").HasAttribute("disabled"));
        var f = c.Find("tr[data-fila='107-COCIN']"); Assert.Contains("MOZO", f.TextContent); Assert.Contains("COCINA", f.TextContent);
        Assert.Equal(6, f.QuerySelectorAll("input[type=checkbox]").Length);
        Assert.True(f.QuerySelector("[data-estado='PEN']")!.HasAttribute("checked")); Assert.True(f.QuerySelector("[data-estado='ENV']")!.HasAttribute("checked")); Assert.False(f.QuerySelector("[data-estado='LIS']")!.HasAttribute("checked"));
    }

    [Fact]
    public async Task MarcarAgregarYQuitar_Y_Guardar_EnviaTodoJunto()
    {
        var c = await Dibuja();
        c.Find("tr[data-fila='107-COCIN'] [data-estado='LIS']").Change(true); Assert.Contains("Hay cambios", c.Find("[data-cambios='1']").TextContent);
        c.Find("[data-campo='cargo-nuevo']").Change("106"); c.Find("[data-campo='proceso-nuevo']").Change("BARRA"); c.Find("[data-accion='agregar']").Click();
        Assert.Equal(2, c.FindAll("tbody tr[data-fila]").Count); Assert.True(c.Find("tr[data-fila='106-BARRA'] [data-estado='PRE']").HasAttribute("checked"));      // una fila nueva parte con ENV, PRE y LIS
        c.Find("tr[data-fila='106-BARRA'] [data-estado='ANU']").Change(true);
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var put = _h.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("/pos/cargos-estados", put.U);
        var arr = put.B!.Value.EnumerateArray().ToList(); Assert.Equal(2 + 1 + 4, arr.Count);
        Assert.Contains(arr, a => P(a, "COD_CARGO").GetInt32() == 106 && P(a, "COD_PROCESO").GetString() == "BARRA" && P(a, "COD_ESTADO_ALIAS").GetString() == "ANU");
        await Espera(() => _snack.Markup.Contains("Guardado"));
    }

    [Fact]
    public async Task QuitarUnaFila_LaSacaDelEnvio_Y_UnErrorDelServidorSeMuestra()
    {
        var c = await Dibuja();
        c.Find("tr[data-fila='107-COCIN'] [data-accion='quitar']").Click(); Assert.Empty(c.FindAll("tbody tr[data-fila]"));
        _h.Falla = "Hay un cargo que no existe."; c.Find("[data-accion='guardar']").Click(); await Espera(() => c.FindAll("[data-error='cge']").Count == 1);
        Assert.Contains("no existe", c.Find("[data-error='cge']").TextContent);
        Assert.Equal(0, _h.Calls.Single(x => x.M == "PUT").B!.Value.GetArrayLength());
    }

    [Fact]
    public async Task AgregarSinElegir_PideCargoYProceso()
    {
        var c = await Dibuja(); c.Find("[data-accion='agregar']").Click();
        Assert.Contains("Elige el cargo y el proceso", c.Find("[data-error='cge']").TextContent); Assert.Single(c.FindAll("tbody tr[data-fila]"));
    }
}

/// <summary>Demora por producto: el lead time define cuando una linea pasa a ambar y a rojo en el tablero de preparacion.</summary>
public class PosLeadTimeReglasTests
{
    [Fact] public void Umbrales_ConLeadTime_SonElLeadYUnaVezYMedia_SinEl_LosDelProceso()
    {
        Assert.Equal((15, 23), PosReglas.Umbrales(15, 10, 20)); Assert.Equal((10, 20), PosReglas.Umbrales(null, 10, 20)); Assert.Equal((10, 20), PosReglas.Umbrales(0, 10, 20));
    }
    [Fact] public void ColorEspera_SegunElLeadTimeDelProducto()
    {
        var l = new PosPreparacionLinea { NUM_MINUTOS = 14, NUM_LEAD_TIME_MINUTOS = 15 }; Assert.Equal("#16a34a", PosReglas.ColorEspera(l));          // aun dentro del lead time
        l.NUM_MINUTOS = 15; Assert.Equal("#d97706", PosReglas.ColorEspera(l)); l.NUM_MINUTOS = 22; Assert.Equal("#d97706", PosReglas.ColorEspera(l)); // demorada
        l.NUM_MINUTOS = 23; Assert.Equal("#dc2626", PosReglas.ColorEspera(l));                                                                      // muy demorada
        var sin = new PosPreparacionLinea { NUM_MINUTOS = 12 }; Assert.Equal("#d97706", PosReglas.ColorEspera(sin, 10, 20));                          // sin lead time: minutos del proceso
    }
}
