using System.Net;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Control de errores estándar de la web: lo que se ignora a propósito deja constancia, y lo inesperado se registra y se avisa con un mensaje uniforme.</summary>
public class ErrorEstandarTests : TestContext
{
    class Servidor : HttpMessageHandler
    {
        public readonly List<string> Llamadas = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        { Llamadas.Add(r.Method + " " + r.RequestUri!.PathAndQuery); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"success\":true}", System.Text.Encoding.UTF8, "application/json") }); }
    }

    [Fact]
    public void Seguro_Ignorar_DejaConstanciaEnLaConsola_YNoLanza()
    {
        var original = Console.Error; var sw = new StringWriter(); Console.SetError(sw);
        try { Seguro.Ignorar(new InvalidOperationException("circuito cerrado"), "JS.InvokeVoid"); }
        finally { Console.SetError(original); }
        var texto = sw.ToString(); Assert.Contains("[ignorado]", texto); Assert.Contains("circuito cerrado", texto); Assert.Contains("JS.InvokeVoid", texto);
    }

    [Fact]
    public async Task AvisarAsync_RegistraElErrorYMuestraUnMensajeUniforme_SinElTextoTecnico()
    {
        var srv = new Servidor();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose; Services.AddBlazoredLocalStorage();
        Services.AddSingleton(new HttpClient(srv) { BaseAddress = new Uri("http://x/") });
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        var snack = RenderComponent<MudSnackbarProvider>(); var s = Services.GetRequiredService<ISnackbar>();
        var original = Console.Error; var sw = new StringWriter(); Console.SetError(sw);
        try { await Services.GetRequiredService<ErrorLogService>().AvisarAsync(s, new HttpRequestException("Connection refused 10.0.0.5:443"), "MiPagina", "Guardar", "No se pudo guardar la matriz"); }
        finally { Console.SetError(original); }
        snack.WaitForState(() => snack.Markup.Contains("No se pudo guardar la matriz"));
        Assert.Contains("El detalle quedó en el log de errores", snack.Markup);
        Assert.DoesNotContain("10.0.0.5", snack.Markup);                       // el texto técnico no se muestra
        Assert.Contains("[ERROR] MiPagina.Guardar", sw.ToString());            // y queda registrado en el log de errores
    }
}
