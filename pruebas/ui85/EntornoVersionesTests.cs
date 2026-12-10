using Blazored.LocalStorage;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Estandar;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Versiones del entorno de la configuracion general (una version para Apariencia, Grillas, Inputs y Navegacion).</summary>
public class EntornoVersionesTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public List<ConfiguracionEntornoVersion> Items = new() { new() { NUM_VERSION = 1, DES_VERSION = "CLARO" }, new() { NUM_VERSION = 2, DES_VERSION = "OSCURO" } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method != HttpMethod.Get)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = 3 }) };
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = Items }) };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<EntornoVersionesBarra>> Dibuja(Func<Task>? guardar = null, Func<Task>? aplicada = null)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<KONSolutions.Web.Services.ErrorLogService>(); Services.AddScoped<KONSolutions.Web.Services.ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        var c = RenderComponent<EntornoVersionesBarra>(p => p.Add(x => x.GuardarPrimero, guardar).Add(x => x.OnAplicada, EventCallback.Factory.Create(this, aplicada ?? (() => Task.CompletedTask))));
        await Espera(() => _h.Calls.Count > 0); c.Render(); return c;
    }
    static Task Sel(IRenderedComponent<EntornoVersionesBarra> c, short v) => c.InvokeAsync(() => c.FindComponent<MudSelect<short?>>().Instance.ValueChanged.InvokeAsync(v));
    static Task Nombre(IRenderedComponent<EntornoVersionesBarra> c, string v) => c.InvokeAsync(() => c.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync(v));

    [Fact]
    public async Task SinVersionElegida_NoSeAplicaNiSeElimina_YSinNombreNoSeGuarda()
    {
        var c = await Dibuja();
        Assert.Contains(_h.Calls, x => x.M == "GET" && x.U.EndsWith("/entorno-versiones"));
        Assert.True(c.Find("[data-accion='aplicar-version']").HasAttribute("disabled")); Assert.True(c.Find("[data-accion='eliminar-version']").HasAttribute("disabled"));
        Assert.True(c.Find("[data-accion='guardar-version']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Guardar_GrabaPrimeroLaPantalla_YLuegoLaVersionConSuNombre()
    {
        var orden = new List<string>(); _h.Falla = null;
        var c = await Dibuja(guardar: () => { orden.Add("pantalla"); return Task.CompletedTask; });
        await Nombre(c, "  MI TEMA "); c.Render();
        c.Find("[data-accion='guardar-version']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST"));
        Assert.Equal(new[] { "pantalla" }, orden);
        var post = _h.Calls.Single(x => x.M == "POST"); Assert.EndsWith("/entorno-versiones", post.U);
        Assert.Equal("MI TEMA", post.B!.Value.EnumerateObject().First(p => p.Name.Equals("DES_VERSION", StringComparison.OrdinalIgnoreCase)).Value.GetString());
    }

    [Fact]
    public async Task Aplicar_PideLaVersionElegida_YAvisaALaPantallaParaRecargar()
    {
        var avisos = 0; var c = await Dibuja(aplicada: () => { avisos++; return Task.CompletedTask; });
        await Sel(c, 2); c.Render();
        c.Find("[data-accion='aplicar-version']").Click(); await Espera(() => avisos == 1);
        Assert.Contains(_h.Calls, x => x.M == "POST" && x.U.EndsWith("/entorno-versiones/2/aplicar")); Assert.Equal(1, avisos);
    }

    [Fact]
    public async Task Eliminar_BorraLaVersionElegida()
    {
        var c = await Dibuja(); await Sel(c, 1); c.Render();
        c.Find("[data-accion='eliminar-version']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "DELETE"));
        Assert.EndsWith("/entorno-versiones/1", _h.Calls.Single(x => x.M == "DELETE").U);
    }

    [Fact]
    public async Task SiLaApiRechaza_NoAvisaDeAplicada()
    {
        _h.Falla = "La version no existe."; var avisos = 0; var c = await Dibuja(aplicada: () => { avisos++; return Task.CompletedTask; });
        await Sel(c, 1); c.Render(); c.Find("[data-accion='aplicar-version']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "POST")); await Task.Delay(150);
        Assert.Equal(0, avisos);
    }
}
