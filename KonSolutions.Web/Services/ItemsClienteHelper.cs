using KONSolutions.Shared.Models.Comercial;

namespace KONSolutions.Web.Services;

/// <summary>Los ítems de una especificación que el cliente tiene registrados en "Registro de Especificaciones Técnicas Comerciales" (árbol por entidad). Colores y tallas, por ejemplo, viven ahí y no en el catálogo general de la especificación.</summary>
public static class ItemsClienteHelper
{
    /// <summary>Ítems habilitados del cliente para la especificación; la especificación se reconoce por COD_EP, o por ser el padre directo del ítem.</summary>
    public static List<EspecificacionesItemsTecnicosTreeList> DeEspecificacion(IEnumerable<EspecificacionesItemsTecnicosTreeList> arbol, string codEsp)
    {
        var items = arbol.Where(i => i.COD_KEY_TYPE == "2" && i.FLG_HABILITADO != false).ToList();
        var propios = items.Where(i => i.COD_EP == codEsp).ToList();
        if (propios.Count == 0) propios = items.Where(i => string.IsNullOrEmpty(i.COD_EP) && i.COD_KEY_FATHER == codEsp).ToList();
        return propios.OrderBy(i => i.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ToList();
    }

    /// <summary>Catálogo + los del cliente que el catálogo no trae (sin repetir por COD_ITEM).</summary>
    public static List<EspecificacionesItemsTecnicosTreeList> Unir(List<EspecificacionesItemsTecnicosTreeList> catalogo, List<EspecificacionesItemsTecnicosTreeList> cliente)
    {
        var ya = catalogo.Select(c => c.COD_ITEM).ToHashSet();
        return catalogo.Concat(cliente.Where(c => !ya.Contains(c.COD_ITEM))).OrderBy(i => i.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ToList();
    }
}
