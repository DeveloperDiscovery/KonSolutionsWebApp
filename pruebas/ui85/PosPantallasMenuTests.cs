using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Xunit;

/// <summary>Cada pantalla que los scripts de menu del POS registran por su DES_FORMULARIO tiene que resolverse en el registro de pantallas
/// (la ruta sale del nombre del archivo: Comercial/ComercialPlanoLocal.razor -> /comercial/comercial-plano-local).</summary>
public class PosPantallasMenuTests
{
    [Theory]
    [InlineData("Comercial/ComercialPlanoLocal.razor", typeof(ComercialPlanoLocal))]
    [InlineData("Comercial/PosBilletajeMantenimiento.razor", typeof(PosBilletajeMantenimiento))]
    [InlineData("Comercial/PosDashboardVentas.razor", typeof(PosDashboardVentas))]
    [InlineData("Comercial/PosDeliveryTarifas.razor", typeof(PosDeliveryTarifas))]
    [InlineData("Comercial/PosModificadores.razor", typeof(PosModificadores))]
    [InlineData("Comercial/PosRestaurante.razor", typeof(PosRestaurante))]
    public void ElFormularioDelMenuSeResuelveAlaPantalla(string formulario, Type pantalla)
        => Assert.Equal(pantalla, WorkspaceRegistry.PorRuta(formulario)?.ComponentType);

    [Theory]
    [InlineData(typeof(ComercialPlanoLocal))]
    [InlineData(typeof(PosBilletajeMantenimiento))]
    [InlineData(typeof(PosDashboardVentas))]
    [InlineData(typeof(PosDeliveryTarifas))]
    [InlineData(typeof(PosModificadores))]
    [InlineData(typeof(PosRestaurante))]
    public void LaPantallaRecibeLosCodigosDeSuOpcionDeMenu(Type pantalla)
    {
        // el Workspace pasa CodAplicacion y CodOpcionAplicacion a toda pantalla abierta desde el menu: si falta el parametro, la pantalla falla al dibujarse
        Assert.NotNull(pantalla.GetProperty("CodAplicacion")); Assert.NotNull(pantalla.GetProperty("CodOpcionAplicacion"));
    }
}
