using FamiliasProductoModel = KONSolutions.Shared.Models.Estandar.FamiliasProducto;

namespace KONSolutions.Web.Pages.Estandar;

/// <summary>Una familia de BIENES puede tener control de stock, produccion a pedido inmediato o produccion a pedido programado: solo una de las tres (o ninguna).</summary>
public static class FamiliasProductoReglas
{
    public const string Ninguna = "";
    public const string ControlStock = "stock";
    public const string PedidoInmediato = "inmediato";
    public const string PedidoProgramado = "programado";

    public static string Opcion(FamiliasProductoModel m)
        => m.FLG_CONTROL_STOCK == true ? ControlStock : m.FLG_PRODUCCION_A_PEDIDO_INMEDIATO == true ? PedidoInmediato : m.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO == true ? PedidoProgramado : Ninguna;

    /// <summary>Marca la opcion elegida y apaga las otras dos; solo si la familia es un bien (si no, las tres quedan apagadas).</summary>
    public static void Aplicar(FamiliasProductoModel m, string? opcion)
    {
        var bien = m.FLG_BIEN == true;
        m.FLG_CONTROL_STOCK = bien && opcion == ControlStock;
        m.FLG_PRODUCCION_A_PEDIDO_INMEDIATO = bien && opcion == PedidoInmediato;
        m.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = bien && opcion == PedidoProgramado;
    }

    /// <summary>Al cambiar "Bien": si deja de serlo, se apagan las tres.</summary>
    public static void CambiaBien(FamiliasProductoModel m, bool? bien) { m.FLG_BIEN = bien; if (bien != true) Aplicar(m, Ninguna); }
}
