using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using KONSolutions.Shared.Common;
using KONSolutions.Web.Pages.Shared;
using MudBlazor.Services;
using Xunit;

public class AriaComboMinimoTests : TestContext
{
    IRenderedComponent<AriaCombo<ComboboxItem>> Dibuja(int minimo)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(new HttpClientHandler()) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        return RenderComponent<AriaCombo<ComboboxItem>>(p => p
            .Add(x => x.Items, new List<ComboboxItem> { new() { Id = "1234567", Texto = "ARROZ" }, new() { Id = "1234999", Texto = "AZUCAR" } })
            .Add(x => x.TextFunc, i => $"{i.Id} - {i.Texto}").Add(x => x.ValueFunc, i => i.Id).Add(x => x.Label, "CUBSO").Add(x => x.MinCaracteresLista, minimo));
    }

    [Fact] public void Con_minimo_7_no_despliega_hasta_digitar_7_caracteres()
    {
        var c = Dibuja(7);
        var input = c.Find("input");
        input.Focus(); input.Input("123456");
        Assert.Empty(c.FindAll("li.aria-combo-option"));
        Assert.Contains("al menos 7", c.Find("[data-aviso-minimo]").TextContent);
        input.Input("1234567");
        Assert.Single(c.FindAll("li.aria-combo-option"));
    }

    [Fact] public void Sin_minimo_se_despliega_de_inmediato()
    {
        var c = Dibuja(0);
        var input = c.Find("input"); input.Focus(); input.Input("1");
        Assert.Equal(2, c.FindAll("li.aria-combo-option").Count);
    }
}
