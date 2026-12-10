using Bunit;
using KONSolutions.Web.Pages.Comercial;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Visor del PDF del comprobante: pantalla completa y con boton para cerrar.</summary>
public class ComprobantePdfDialogTests : TestContext
{
    [Fact]
    public async Task ElVisorTieneUnBotonCerrar_QueCierraElDialogo()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        RenderComponent<MudPopoverProvider>(); var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        IDialogReference? r = null;
        await prov.InvokeAsync(async () => r = await ds.ShowAsync<ComprobantePdfDialog>("", new DialogParameters { ["Url"] = "blob:x", ["Titulo"] = "Comprobante B003-00000014" }, new DialogOptions { FullScreen = true, CloseButton = false }));
        Assert.Contains("Comprobante B003-00000014", prov.Markup);
        Assert.Single(prov.FindAll("[data-visor='comprobante-pdf']"));
        prov.Find("[data-accion='cerrar-pdf']").Click();
        var res = await r!.Result;
        Assert.NotNull(res);               // el dialogo se cerro (la tarea del resultado termino)
    }
}
