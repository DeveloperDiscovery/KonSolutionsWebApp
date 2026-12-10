using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Xunit;

/// <summary>Boleta o factura POR CONSUMO: al imprimirla sale una sola linea en vez del detalle. Sin comprobante no aplica.</summary>
public class PosPorConsumoTests
{
    private static List<PosCobroLinea> Pago() => new() { new PosCobroLinea { COD_FORMA_PAGO = 1, Importe = 50m, Efectivo = true } };

    [Fact] public void LaBoletaPorConsumoViajaMarcadaAlCobro() => Assert.True(PosReglas.ArmaCobro(1, Pago(), PosReglas.Boleta, null, 0, true).FLG_POR_CONSUMO);
    [Fact] public void SinMarcarLaBoletaSaleConDetalle() => Assert.False(PosReglas.ArmaCobro(1, Pago(), PosReglas.Boleta, null, 0, false).FLG_POR_CONSUMO);
    [Fact] public void LaFacturaTambienPuedeSalirPorConsumo() => Assert.True(PosReglas.ArmaCobro(1, Pago(), PosReglas.Factura, new PosCliente { COD_ENTIDAD = 5 }, 0, true).FLG_POR_CONSUMO);
    [Fact] public void SinComprobanteNoHayMarca() => Assert.False(PosReglas.ArmaCobro(1, Pago(), null, null, 0, true).FLG_POR_CONSUMO);

    [Fact]
    public void ReiniciarElCobroQuitaLaMarca()
    {
        var e = new PosCobroEstado { PorConsumo = true }; e.Reiniciar();
        Assert.False(e.PorConsumo);
    }
}
