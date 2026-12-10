using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

public class PosModificadoresDialogoTests : TestContext
{
    IRenderedComponent<MudDialogProvider>? _dlg; IDialogReference? _ref;
    static List<PosModificadorOpcion> Ops() => new()
    {
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "COC", DES_GRUPO_MODIFICADOR = "Punto", NUM_MINIMO = 1, NUM_MAXIMO = 1, COD_MODIFICADOR = "PM", DES_MODIFICADOR = "Medio" },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "COC", DES_GRUPO_MODIFICADOR = "Punto", NUM_MINIMO = 1, NUM_MAXIMO = 1, COD_MODIFICADOR = "BC", DES_MODIFICADOR = "Bien cocido" },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "ADI", DES_GRUPO_MODIFICADOR = "Extras", NUM_MINIMO = 0, NUM_MAXIMO = 2, COD_MODIFICADOR = "S", DES_MODIFICADOR = "Salsa", VAL_PRECIO = 3 },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "ADI", DES_GRUPO_MODIFICADOR = "Extras", NUM_MINIMO = 0, NUM_MAXIMO = 2, COD_MODIFICADOR = "C", DES_MODIFICADOR = "Carne", VAL_PRECIO = 5 },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "ADI", DES_GRUPO_MODIFICADOR = "Extras", NUM_MINIMO = 0, NUM_MAXIMO = 2, COD_MODIFICADOR = "Q", DES_MODIFICADOR = "Queso", VAL_PRECIO = 2 },
    };
    async Task Abre(List<PosModificadorSelDto>? sel = null)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        RenderComponent<MudPopoverProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        _ref = await Services.GetRequiredService<IDialogService>().ShowAsync<PosModificadoresDialog>("Opciones", new DialogParameters { ["Titulo"] = "CEVICHE", ["Opciones"] = Ops(), ["Seleccion"] = sel ?? new List<PosModificadorSelDto>() });
        for (var i = 0; i < 60 && _dlg.FindAll("[data-grupo]").Count == 0; i++) await Task.Delay(40);
        _dlg.Render();
    }
    string Marca(string o) => _dlg!.Find($"[data-opcion='{o}']").GetAttribute("data-marcada")!;

    [Fact]
    public async Task MuestraLosGruposConSuRegla_YElRecargoDeLosAdicionales()
    {
        await Abre(); Assert.Equal(2, _dlg!.FindAll("[data-grupo]").Count); Assert.Contains("obligatorio, elige 1", _dlg.Find("[data-regla='COC']").TextContent); Assert.Contains("hasta 2", _dlg.Find("[data-regla='ADI']").TextContent);
        Assert.Contains("Salsa +3.00", _dlg.Find("[data-opcion='ADI:S']").TextContent); Assert.Contains("0.00", _dlg.Find("[data-recargo='1']").TextContent);
        _dlg.Find("[data-opcion='ADI:S']").Click(); _dlg.Find("[data-opcion='ADI:C']").Click(); Assert.Contains("8.00", _dlg.Find("[data-recargo='1']").TextContent);
    }

    [Fact]
    public async Task UnaSolaOpcionReemplaza_VariasNoPasanDelMaximo_YElObligatorioBloqueaAceptar()
    {
        await Abre(); Assert.True(_dlg!.Find("[data-accion='aceptar-opciones']").HasAttribute("disabled")); Assert.NotEmpty(_dlg.FindAll("[data-aviso='faltan']"));
        _dlg.Find("[data-opcion='COC:PM']").Click(); _dlg.Find("[data-opcion='COC:BC']").Click(); Assert.Equal("no", Marca("COC:PM")); Assert.Equal("si", Marca("COC:BC")); Assert.False(_dlg.Find("[data-accion='aceptar-opciones']").HasAttribute("disabled")); Assert.Empty(_dlg.FindAll("[data-aviso='faltan']"));
        foreach (var o in new[] { "ADI:S", "ADI:C", "ADI:Q" }) _dlg.Find($"[data-opcion='{o}']").Click();
        Assert.Equal("si", Marca("ADI:S")); Assert.Equal("si", Marca("ADI:C")); Assert.Equal("no", Marca("ADI:Q"));                         // el maximo es 2
        _dlg.Find("[data-opcion='ADI:S']").Click(); Assert.Equal("no", Marca("ADI:S"));                                                          // se desmarca
    }

    [Fact]
    public async Task Aceptar_DevuelveLoElegido_ParteDeLoQueYaTenia_YCancelarNoDevuelveNada()
    {
        await Abre(new() { new() { COD_GRUPO_MODIFICADOR = "COC", COD_MODIFICADOR = "PM" } }); Assert.Equal("si", Marca("COC:PM"));
        _dlg!.Find("[data-opcion='ADI:C']").Click(); _dlg.Find("[data-accion='aceptar-opciones']").Click();
        for (var i = 0; i < 60 && !_ref!.Result.IsCompleted; i++) await Task.Delay(40);
        var r = await _ref!.Result; Assert.False(r.Canceled); var sel = Assert.IsType<List<PosModificadorSelDto>>(r.Data);
        Assert.Equal(new[] { "ADI:C", "COC:PM" }, sel.Select(x => x.COD_GRUPO_MODIFICADOR + ":" + x.COD_MODIFICADOR).OrderBy(x => x).ToArray());
    }
}
