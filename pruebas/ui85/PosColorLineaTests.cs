using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Xunit;

/// <summary>El detalle de la cuenta se pinta con los colores del estado de cada linea.</summary>
public class PosColorLineaTests
{
    [Fact]
    public void LaFilaUsaElFondoYElTextoDelEstado()
    {
        var e = PosReglas.EstiloLinea(new PosCuentaLinea { DES_BACKCOLOR = "#2563eb", DES_FORECOLOR = "#f9e95b" });
        Assert.Contains("--fila-estado-fondo:#2563eb", e); Assert.Contains("--fila-estado-texto:#f9e95b", e);
    }

    [Fact]
    public void SinTextoDelEstado_SeElige_BlancoSobreOscuro_YNegroSobreClaro()
    {
        Assert.Contains("--fila-estado-texto:#ffffff", PosReglas.EstiloLinea(new PosCuentaLinea { DES_BACKCOLOR = "#144063" }));
        Assert.Contains("--fila-estado-texto:#1d2733", PosReglas.EstiloLinea(new PosCuentaLinea { DES_BACKCOLOR = "#fbed9d" }));
        Assert.Equal("#ffffff", PosReglas.TextoSobre("#000")); Assert.Equal("#1d2733", PosReglas.TextoSobre("#fff"));
    }

    [Fact]
    public void SinColorDeEstado_LaFilaQuedaComoSiempre() => Assert.Equal("", PosReglas.EstiloLinea(new PosCuentaLinea { DES_BACKCOLOR = "  " }));
}

/// <summary>Los mozos caben todos en una linea: la letra se reduce segun cuantos son y lo largo de su nombre mas largo.</summary>
public class PosMozosUnaLineaTests
{
    [Fact]
    public void ElBotonRepartePorIgualYNoSeDesplaza()
    {
        var e = PosReglas.EstiloMozoUnaLinea(5, 28);
        Assert.Contains("flex:1 1 0", e); Assert.Contains("min-width:0", e); Assert.Contains("text-overflow:ellipsis", e); Assert.Contains("100cqw / 5", e);
    }

    [Fact]
    public void ConMasMozosOMasLargoElNombre_LaLetraEsMasChica()
    {
        Assert.NotEqual(PosReglas.EstiloMozoUnaLinea(4, 20), PosReglas.EstiloMozoUnaLinea(8, 30));
        Assert.Contains("/ 18)", PosReglas.EstiloMozoUnaLinea(4, 30));          // 30 letras x 0,6
    }

    [Fact] public void SinMozosNoFalla() => Assert.Contains("100cqw / 1", PosReglas.EstiloMozoUnaLinea(0, 0));
}

/// <summary>Al escribir el documento del cliente nuevo se dice por que no se puede registrar (antes el boton solo no respondia).</summary>
public class PosMotivoDocumentoTests
{
    [Fact] public void RucDe13Digitos_DiceCuantosTiene() => Assert.Equal("El RUC debe tener 11 dígitos (tiene 13).", PosReglas.MotivoDocumento("2", "1020210333451"));
    [Fact] public void RucDe11ConDigitoVerificadorMalo() => Assert.Contains("dígito verificador", PosReglas.MotivoDocumento("2", "20123456780"));
    [Fact] public void RucValidoNoTieneMotivo() => Assert.Null(PosReglas.MotivoDocumento("2", "20100070970"));
    [Fact] public void DniIncompletoYConLetras() { Assert.Equal("El DNI debe tener 8 dígitos (tiene 5).", PosReglas.MotivoDocumento("1", "12345")); Assert.Equal("El DNI solo lleva números.", PosReglas.MotivoDocumento("1", "1234567A")); }
    [Fact] public void VacioNoMuestraNada() { Assert.Null(PosReglas.MotivoDocumento("1", "")); Assert.Null(PosReglas.MotivoDocumento("2", null)); }
    [Fact] public void OtrosDocumentosTienenTopeDeLargo() { Assert.Null(PosReglas.MotivoDocumento("3", "123456789")); Assert.NotNull(PosReglas.MotivoDocumento("3", "123456789012")); Assert.Null(PosReglas.MotivoDocumento("4", "123456789012345")); }
}
