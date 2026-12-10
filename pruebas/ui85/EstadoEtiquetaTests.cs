using Bunit;
using KONSolutions.Web.Pages.Shared;
using MudBlazor.Services;
using Xunit;

/// <summary>El estado como etiqueta con los colores configurados en ESTANDAR.ESTADOS.</summary>
public class EstadoEtiquetaTests : TestContext
{
    EstadoEtiquetaTests Prepara() { Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose; RenderComponent<MudBlazor.MudPopoverProvider>(); return this; }

    [Fact]
    public void ConTextoYColores_LosAplicaALaEtiqueta()
    {
        Prepara();
        var c = RenderComponent<EstadoEtiqueta>(p => p.Add(x => x.Texto, "Pagado").Add(x => x.ColorFondo, "#112233").Add(x => x.ColorTexto, "#ffeedd").AddUnmatched("data-estado", "PAG"));
        var chip = c.Find("[data-estado='PAG']");
        Assert.Equal("Pagado", chip.TextContent.Trim());
        Assert.Contains("background-color:#112233", chip.GetAttribute("style"));
        Assert.Contains("color:#ffeedd", chip.GetAttribute("style"));
    }

    [Fact]
    public void SinColores_NoPonePintura()
    {
        Prepara();
        var c = RenderComponent<EstadoEtiqueta>(p => p.Add(x => x.Texto, "Pendiente"));
        Assert.DoesNotContain("background-color", c.Markup);
        Assert.Contains("Pendiente", c.Markup);
    }

    [Fact]
    public void SinEstado_MuestraUnGuion_ONada()
    {
        Prepara();
        Assert.Contains("—", RenderComponent<EstadoEtiqueta>(p => p.Add(x => x.Texto, "")).Markup);
        Assert.DoesNotContain("—", RenderComponent<EstadoEtiqueta>(p => p.Add(x => x.Texto, null).Add(x => x.MostrarVacio, false)).Markup);
        Assert.DoesNotContain("mud-chip", RenderComponent<EstadoEtiqueta>(p => p.Add(x => x.Texto, null)).Markup);
    }

    /// <summary>El EstadoChip compartido (usado en las grillas de todo el sistema, entre ellas Estados) no se toca: muestra la descripcion con sus colores.</summary>
    [Fact]
    public void ElEstadoChipCompartido_MuestraLaDescripcionConSusColores()
    {
        var c = RenderComponent<EstadoChip>(p => p.Add(x => x.Estado, "REGISTRADO").Add(x => x.BackColor, "#faf6ac").Add(x => x.ForeColor, "#144063"));
        Assert.Contains("REGISTRADO", c.Markup);
        Assert.Contains("#faf6ac", c.Markup);
        Assert.Contains("#144063", c.Markup);
        Assert.DoesNotContain("—", c.Markup);
        Assert.DoesNotContain("REGISTRADO", RenderComponent<EstadoChip>(p => p.Add(x => x.Estado, "")).Markup);
    }
}
