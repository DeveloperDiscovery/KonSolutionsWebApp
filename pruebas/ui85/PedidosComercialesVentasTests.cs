using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Shared.Models.Seguridad;
using Xunit;

namespace Ui85;

/// <summary>Opciones de ventas (SQL 158): las cotizaciones (CTZBN) y los pedidos de venta (PEDBN) usan la pantalla de compras sin lo que es solo de compras.</summary>
public class PedidosComercialesVentasTests
{
    [Theory]
    [InlineData("CTZBN")] [InlineData("PEDBN")] [InlineData("ctzbn")] [InlineData(" pedbn ")]
    public void LasClasesDeVenta_NoMuestranRequerimientos(string clase) => Assert.False(PedidosComerciales.MuestraRequerimientos(clase));

    [Theory]
    [InlineData("PRFRM")] [InlineData("ORDCM")] [InlineData("CMPRS")] [InlineData("VNTAS")] [InlineData("")] [InlineData(null)]
    public void LasDemasClases_SiMuestranRequerimientos(string? clase) => Assert.True(PedidosComerciales.MuestraRequerimientos(clase));

    [Theory]
    [InlineData("020300", "08")] [InlineData("020301", "08")] [InlineData("020300", "05")]
    public void LasOpcionesDeVenta_NoTienenBotonesDeReversion(string opcion, string boton)
        => Assert.Null(PedidosComerciales.ReversionDe(new BotonTreeviewItem { COD_OPCION_APLICACION = opcion, COD_BOTON_OPCION = boton }, 1));

    [Fact]
    public void LaReversionSigueSiendoDeLasOpcionesDeCompra()
    {
        Assert.NotNull(PedidosComerciales.ReversionDe(new BotonTreeviewItem { COD_OPCION_APLICACION = "020100", COD_BOTON_OPCION = "08" }, 1));
        Assert.NotNull(PedidosComerciales.ReversionDe(new BotonTreeviewItem { COD_OPCION_APLICACION = "020101", COD_BOTON_OPCION = "08" }, 1));
    }
}

/// <summary>Mesa / unidad comercial de los pedidos de venta (solo lectura, solo en PEDBN).</summary>
public class PedidosComercialesMesaTests
{
    [Theory] [InlineData("PEDBN")] [InlineData("pedbn")] [InlineData(" PedBn ")]
    public void SoloLosPedidosDeVentaMuestranLaMesa(string clase) => Assert.True(PedidosComerciales.EsPedidoVenta(clase));

    [Theory] [InlineData("CTZBN")] [InlineData("PRFRM")] [InlineData("ORDCM")] [InlineData("CMPRS")] [InlineData("VNTAS")] [InlineData("")] [InlineData(null)]
    public void LasDemasClasesNoLaMuestran(string? clase) => Assert.False(PedidosComerciales.EsPedidoVenta(clase));

    private static readonly Dictionary<string, string> Mesas = new() { ["5"] = "5 - Mesa 5", ["12"] = "12 - Terraza 2" };

    [Fact] public void LaMesaSeMuestraConSuDescripcion() => Assert.Equal("5 - Mesa 5", PedidosComerciales.TextoMesa(5m, Mesas));
    [Fact] public void ElNumeroDecimalSeBuscaComoEntero() => Assert.Equal("12 - Terraza 2", PedidosComerciales.TextoMesa(12.0m, Mesas));
    [Fact] public void LaSubUnidadSeMuestraPorSuDescripcion() => Assert.Equal("B3", PedidosComerciales.TextoSubUnidad(7, " B3 "));
    [Fact] public void SinDescripcionSeMuestraElCodigo() => Assert.Equal("7", PedidosComerciales.TextoSubUnidad(7, null));
    [Fact] public void SinSubUnidadNoSeMuestraNada() => Assert.Equal("", PedidosComerciales.TextoSubUnidad(null, null));
    [Fact] public void SiNoEstaEnElCatalogoSeMuestraElNumero() => Assert.Equal("99", PedidosComerciales.TextoMesa(99m, Mesas));
    [Fact] public void SinCatalogoSeMuestraElNumero() => Assert.Equal("7", PedidosComerciales.TextoMesa(7m, null));
    [Fact] public void SinMesaNoSeMuestraNada() => Assert.Equal("", PedidosComerciales.TextoMesa(null, Mesas));
}
