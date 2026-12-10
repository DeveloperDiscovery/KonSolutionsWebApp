using KONSolutions.Web.Pages.Comercial;
using Xunit;

namespace Ui85;

/// <summary>Nombre de los casilleros de un locker: tiene que coincidir con lo que genera el SP 165.</summary>
public class LockerCasillerosTests
{
    private static string N(string? nom, int f, int c) => ComercialUnidadesComercialesLockerDialog.Nombre(nom, f, c);

    [Theory]
    [InlineData(1, 1, "A1")] [InlineData(1, 4, "A4")] [InlineData(2, 3, "B3")] [InlineData(3, 1, "C1")] [InlineData(26, 50, "Z50")]
    public void LetraNumero_LaFilaEsLetraYLaColumnaNumero(int f, int c, string esperado) => Assert.Equal(esperado, N("LN", f, c));

    [Theory]
    [InlineData(1, 1, "1A")] [InlineData(1, 3, "1C")] [InlineData(2, 2, "2B")] [InlineData(50, 26, "50Z")]
    public void NumeroLetra_LaFilaEsNumeroYLaColumnaLetra(int f, int c, string esperado) => Assert.Equal(esperado, N("NL", f, c));

    [Theory] [InlineData("nl")] [InlineData("NL")] [InlineData("Nl")]
    public void LaNomenclaturaNoDistingueMayusculas(string nom) => Assert.Equal("1B", N(nom, 1, 2));

    [Theory] [InlineData(null)] [InlineData("")] [InlineData("LN")]
    public void SinNomenclaturaConocidaSeUsaLetraNumero(string? nom) => Assert.Equal("B2", N(nom, 2, 2));
}
