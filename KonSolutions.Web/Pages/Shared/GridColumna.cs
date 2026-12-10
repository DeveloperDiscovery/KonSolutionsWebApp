using Microsoft.AspNetCore.Components;

namespace KONSolutions.Web.Pages.Shared;

public enum GridAlineacion { Izquierda, Centro, Derecha }

/// <summary>
/// Una columna de <see cref="GridTabla{T}"/>. Se define una sola vez: de ahí salen el orden, el filtro tipo Excel, el texto de la celda y el ancho.
/// </summary>
public class GridColumna<T>
{
    /// <summary>Título fijo. Si se omite se usa <see cref="Campo"/> con el Diccionario de Etiquetas (igual que EncabezadoOrdenable).</summary>
    public string? Titulo { get; set; }
    /// <summary>Nombre del campo (ej. "DES_ESTADO") para resolver el título desde el Diccionario de Etiquetas.</summary>
    public string? Campo { get; set; }
    /// <summary>El texto de la celda y el valor que ofrece el filtro de la columna. Si no hay <see cref="Orden"/>, también ordena por él.</summary>
    public Func<T, string?> Texto { get; set; } = _ => null;
    /// <summary>La clave de orden cuando el texto no sirve (fechas, importes, números): se ordena por el VALOR, no por el texto formateado.</summary>
    public Func<T, object?>? Orden { get; set; }
    /// <summary>Contenido propio de la celda (chips, íconos…). Sin él se muestra <see cref="Texto"/>.</summary>
    public RenderFragment<T>? Celda { get; set; }
    public string? Ancho { get; set; }
    /// <summary>Alineación de la columna. Sin indicar (null): a la derecha si el campo es numérico por su prefijo (VAL_, IMP_, CAN_, TAS_, PRE_), si no a la izquierda.</summary>
    public GridAlineacion? Alineacion { get; set; }

    /// <summary>Los campos numéricos se reconocen por su prefijo: VAL_ (valores), IMP_ (importes), CAN_ (cantidades), TAS_ (tasas) y PRE_ (precios).</summary>
    public static bool EsCampoNumerico(string? campo)
        => !string.IsNullOrEmpty(campo) && NumericoPrefijos.Any(p => campo.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    private static readonly string[] NumericoPrefijos = { "VAL_", "IMP_", "CAN_", "TAS_", "PRE_" };

    /// <summary>La alineación efectiva: la indicada, o derecha si el campo es numérico.</summary>
    public GridAlineacion AlineacionEfectiva => Alineacion ?? (EsCampoNumerico(Campo) ? GridAlineacion.Derecha : GridAlineacion.Izquierda);
    public bool Ordenable { get; set; } = true;
    public bool Filtrable { get; set; } = true;
    /// <summary>Total de la columna para el PIE de la grilla: recibe las filas que se están viendo (ya filtradas) y devuelve el texto (ej. la suma de un importe). Sin él la columna no lleva total.</summary>
    public Func<IReadOnlyList<T>, string?>? Total { get; set; }
}
