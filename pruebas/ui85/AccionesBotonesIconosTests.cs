using KONSolutions.Shared.Models.Seguridad;
using KONSolutions.Web.Pages.Shared;
using Xunit;

/// <summary>Los botones de la grilla del Registro de Ventas no deben repetir icono (antes CONSULTAR, CDR y PDF eran tres ojos iguales).</summary>
public class AccionesBotonesIconosTests
{
    private static BotonTreeviewItem B(string nombre, string? metodo, bool get = false, bool put = false, bool post = false, bool del = false)
        => new() { DES_BOTON_OPCION = nombre, DES_METODO = metodo, FLG_ACCION_GET = get, FLG_ACCION_PUT = put, FLG_ACCION_POST = post, FLG_ACCION_DELETE = del };

    [Fact]
    public void CadaBotonDeLaGrillaDeVentasTieneSuPropioIcono()
    {
        var iconos = new[]
        {
            AccionesBotones.IconoEstandar(B("MODIFICAR", null, get: true, put: true)),
            AccionesBotones.IconoEstandar(B("ELIMINAR", null, get: true, del: true)),
            AccionesBotones.IconoEstandar(B("CONSULTAR", null, get: true)),
            AccionesBotones.IconoEstandar(B("Emitir", "Emitir", put: true)),
            AccionesBotones.IconoEstandar(B("XML", "GenerarXml", put: true)),
            AccionesBotones.IconoEstandar(B("Enviar a SUNAT", "EnviarSunat", put: true)),
            AccionesBotones.IconoEstandar(B("CDR", "Cdr", get: true)),
            AccionesBotones.IconoEstandar(B("PDF", "Pdf", get: true)),
            AccionesBotones.IconoEstandar(B("Nota", "Nota", post: true)),
            AccionesBotones.IconoEstandar(B("Anular", "Anular", put: true)),
        };
        Assert.Equal(iconos.Length, iconos.Distinct().Count());
    }
}
