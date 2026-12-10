using KONSolutions.Web.Pages.Comercial;
using Xunit;

namespace Ui85;

/// <summary>Geometría del plano de unidades comerciales (en cm): cruces y primer hueco libre. Es la misma regla que valida el SP UBICAR.</summary>
public class UnidadesComercialesPlanoTests
{
    private static bool S(int x1, int y1, int w1, int h1, int x2, int y2, int w2, int h2)
        => ComercialUnidadesComercialesPlanoDialog.Geometria.Solapa(x1, y1, w1, h1, x2, y2, w2, h2);

    [Fact] public void DosRectangulosQueComparteAreaSeCruzan() => Assert.True(S(0, 0, 100, 100, 50, 50, 100, 100));
    [Fact] public void UnoDentroDeOtroSeCruzan() => Assert.True(S(0, 0, 200, 200, 50, 50, 20, 20));
    [Fact] public void TocarseDeLadoNoEsCruzarse() => Assert.False(S(0, 0, 100, 100, 100, 0, 100, 100));
    [Fact] public void TocarseArribaYAbajoNoEsCruzarse() => Assert.False(S(0, 0, 100, 100, 0, 100, 100, 100));
    [Fact] public void SeparadosNoSeCruzan() => Assert.False(S(0, 0, 100, 100, 300, 300, 100, 100));
    [Fact] public void EsSimetrico() => Assert.Equal(S(0, 0, 100, 100, 99, 99, 10, 10), S(99, 99, 10, 10, 0, 0, 100, 100));

    [Fact]
    public void PrimerHueco_EnUnPlanoVacio_EsLaEsquina()
        => Assert.Equal((0, 0), ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(1000, 2000, 100, 100, Array.Empty<(int, int, int, int)>()));

    [Fact]
    public void PrimerHueco_SaltaLoOcupado()
    {
        // una mesa de 100x100 en la esquina: la siguiente cabe a 100 cm... el paso es de 50, y 100 es el primer múltiplo libre
        var h = ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(1000, 2000, 100, 100, new[] { (0, 0, 100, 100) });
        Assert.Equal((0, 100), h);
    }

    [Fact]
    public void PrimerHueco_PasaALaFilaSiguienteCuandoLaPrimeraEstaLlena()
    {
        // plano de 200 de ancho, una unidad de 200x100 ocupa toda la primera fila
        var h = ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(500, 200, 100, 100, new[] { (0, 0, 200, 100) });
        Assert.Equal((100, 0), h);
    }

    [Fact]
    public void PrimerHueco_SinLugar_DevuelveNulo()
        => Assert.Null(ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(100, 100, 100, 100, new[] { (0, 0, 100, 100) }));

    [Fact]
    public void PrimerHueco_NoCabeEnElPlano_DevuelveNulo()
        => Assert.Null(ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(100, 100, 200, 50, Array.Empty<(int, int, int, int)>()));

    [Fact]
    public void PrimerHueco_UnaUnidadQueOcupaTodoElPlano_CabeJusto()
        => Assert.Equal((0, 0), ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(100, 100, 100, 100, Array.Empty<(int, int, int, int)>()));

    [Fact]
    public void PrimerHueco_UsaElPasoIndicado()
        => Assert.Equal((0, 25), ComercialUnidadesComercialesPlanoDialog.Geometria.PrimerHueco(1000, 2000, 100, 100, new[] { (0, 0, 20, 100) }, paso: 25));
}

/// <summary>Soltar una unidad del panel sobre el plano: queda centrada en el punto, a la cuadrícula de 5 cm y dentro del plano.</summary>
public class UnidadesComercialesPlanoSoltarTests
{
    private static int C(double punto, int tam, int total) => ComercialUnidadesComercialesPlanoDialog.CentrarEn(punto, tam, total);

    [Fact] public void QuedaCentradaEnElPunto() => Assert.Equal(450, C(500, 100, 2000));
    [Fact] public void SeAjustaALaCuadriculaDe5() => Assert.Equal(450, C(502, 100, 2000));
    [Fact] public void RedondeaHaciaArribaDesdeLaMitad() => Assert.Equal(460, C(508, 100, 2000));
    [Fact] public void RedondeaHaciaAbajoAntesDeLaMitad() => Assert.Equal(455, C(507, 100, 2000));
    [Fact] public void NoSeSaleDelPlanoPorElInicio() => Assert.Equal(0, C(10, 100, 2000));
    [Fact] public void NoSeSaleDelPlanoPorElFinal() => Assert.Equal(1900, C(1990, 100, 2000));
    [Fact] public void SiNoCabeSeQuedaEnCero() => Assert.Equal(0, C(50, 300, 200));
    [Fact] public void ConUnLadoQueOcupaTodoElPlano() => Assert.Equal(0, C(500, 2000, 2000));
}

/// <summary>Tamaño del nombre de la unidad dentro de su rectángulo en el plano.</summary>
public class UnidadesComercialesEtiquetaTests
{
    private static double T(string n, double w, double h) => ComercialUnidadesComercialesPlanoDialog.TamanoEtiqueta(n, w, h);

    [Fact] public void UnNombreCortoEnUnaMesaGrandeNoPasaDe60() => Assert.Equal(60, T("M1", 400, 400));
    [Fact] public void EntraEnElAncho() => Assert.True(T("MESA 25", 100, 100) * 0.62 * 7 <= 100);
    [Fact] public void UnNombreMasLargoSeHaceMasChico() => Assert.True(T("MESA 25 VIP SALON", 100, 100) < T("MESA 5", 100, 100));
    [Fact] public void NoPasaDeUnTercioDelAlto() => Assert.True(T("A", 1000, 90) <= 90 * 0.34 + 1e-9);
    [Fact] public void TieneUnMinimoLegible() => Assert.Equal(8, T("NOMBRE MUY LARGO DE UNA UNIDAD", 30, 30));
    [Fact] public void ElNombreVacioNoRompe() => Assert.True(T("", 100, 100) >= 8);
}

/// <summary>Posición de la ficha de la unidad: pegada a su costado (derecha, o izquierda si no cabe) y dentro de la ventana.</summary>
public class UnidadesComercialesFichaPosicionTests
{
    private static string P(double x, double y, double w, double h, double vw = 1200, double vh = 800, bool junto = true)
        => ComercialUnidadesComercialesPlanoDialog.PosicionFicha(x, y, w, h, vw, vh, junto);

    [Fact] public void SeEnganchaAlaDerechaDeLaUnidad() => Assert.Equal("left:306px;top:200px;", P(100, 200, 200, 100));
    [Fact] public void ConSeparacionDe6() => Assert.StartsWith("left:306px;", P(100, 200, 200, 100));
    [Fact] public void SiNoCabeALaDerechaVaALaIzquierdaAnclada() => Assert.Equal("right:206px;top:200px;", P(1000, 200, 100, 100));
    [Fact] public void NoSeSaleAbajo() => Assert.EndsWith("top:550px;", P(100, 790, 50, 50));
    [Fact] public void NoSeSaleArriba() => Assert.EndsWith("top:4px;", P(100, -30, 50, 50));
    [Fact] public void JuntoAlPunteroNoSeSaleDeLaDerecha() => Assert.Equal("left:936px;top:100px;", P(1190, 100, 0, 0, junto: false));
    [Fact] public void JuntoAlPunteroEnElCentroVaEnElPunto() => Assert.Equal("left:300px;top:100px;", P(300, 100, 0, 0, junto: false));
}

/// <summary>Metros con decimales de la zonificación (12,5 × 7,25 m) a centímetros enteros del plano.</summary>
public class UnidadesComercialesMetrosDecimalesTests
{
    [Theory]
    [InlineData(12.5, 1250)] [InlineData(7.25, 725)] [InlineData(16, 1600)] [InlineData(0.01, 1)] [InlineData(33.33, 3333)]
    public void MetrosACentimetros(double m, int cm) => Assert.Equal(cm, ComercialUnidadesComercialesPlanoDialog.MetrosACm((decimal)m));

    [Fact] public void SinMedidasSonCero() => Assert.Equal(0, ComercialUnidadesComercialesPlanoDialog.MetrosACm(null));
    [Fact] public void NoTruncaLosDecimales() => Assert.NotEqual(1200, ComercialUnidadesComercialesPlanoDialog.MetrosACm(12.5m));

    [Fact]
    public void ElAreaDeUnPoligonoUsaLosMetrosDecimales()
    {
        // todo el plano normalizado (0..1) = 12,5 x 8 m = 100 m2
        var puntos = new List<KONSolutions.Shared.Common.PuntoPoligono> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
        Assert.Equal(100, KONSolutions.Shared.Common.Poligono.AreaM2(puntos, 12.5, 8), 6);
    }
}


/// <summary>Movimiento fino con el teclado en el editor del plano: flechas de a 5 cm, Shift de a 1 cm, sin salirse del plano.</summary>
public class UnidadesComercialesPlanoTecladoTests
{
    private static (int X, int Y)? M(int x, int y, string tecla, bool shift = false, int w = 100, int h = 100, int aw = 1000, int al = 800)
        => ComercialUnidadesComercialesPlanoDialog.Geometria.MoverConTeclado(x, y, w, h, aw, al, tecla, shift);

    [Fact] public void LasFlechasMuevenDeA5cm() { Assert.Equal((105, 200), M(100, 200, "ArrowRight")); Assert.Equal((95, 200), M(100, 200, "ArrowLeft")); Assert.Equal((100, 195), M(100, 200, "ArrowUp")); Assert.Equal((100, 205), M(100, 200, "ArrowDown")); }
    [Fact] public void ConShiftMuevenDeA1cm() { Assert.Equal((101, 200), M(100, 200, "ArrowRight", true)); Assert.Equal((100, 199), M(100, 200, "ArrowUp", true)); }
    [Fact] public void NoSaleDelPlano() { Assert.Equal((0, 3), M(2, 3, "ArrowLeft")); Assert.Equal((2, 0), M(2, 3, "ArrowUp")); Assert.Equal((900, 698), M(898, 698, "ArrowRight")); Assert.Equal((898, 700), M(898, 698, "ArrowDown")); }
    [Fact] public void OtraTeclaNoHaceNada() { Assert.Null(M(100, 200, "a")); Assert.Null(M(100, 200, "Enter", true)); }
}
