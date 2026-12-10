using System.Text.Json;
using KONSolutions.Shared.Models.Estandar;

namespace KONSolutions.Web.Pages.Estandar;

/// <summary>Una columna (un campo) de la matriz de productos. Tipo: "bool" (casilla), "combo" (lista) o "texto".</summary>
public sealed record MatrizProductosCampo(string Clave, string Titulo, string Tipo, string? Lista = null, string? SoloSi = null);

/// <summary>Reglas de la pantalla Matriz de productos (script 244): campos por nivel, reglas de las familias y deteccion de cambios.</summary>
public static class MatrizProductosReglas
{
    public const string Grupos = "GRU", Familias = "FAM", SubFamilias = "SUB";

    public static IReadOnlyList<MatrizProductosCampo> Campos(string nivel) => nivel switch
    {
        Grupos => new MatrizProductosCampo[]
        {
            new("FLG_BIEN", "Bien", "bool"),
            new("COD_TIPO_VALOR_CALCULO", "Valor de cálculo", "combo", "valor"),
            new("COD_UNIDAD_MEDIDA", "Unidad de medida", "combo", "um"),
            new("COD_UNIDAD_MEDIDA_SECUNDARIA", "Unidad secundaria", "combo", "um"),
            new("COD_PARTIDA_ARANCELARIA", "Partida arancelaria", "texto"),
            new("COD_CUBSO", "CUBSO", "texto"),
        },
        Familias => new MatrizProductosCampo[]
        {
            new("FLG_BIEN", "Bien", "bool"),
            new("FLG_CONTROL_STOCK", "Control de stock", "bool", SoloSi: "FLG_BIEN"),
            new("FLG_PRODUCCION_A_PEDIDO_INMEDIATO", "Prod. a pedido inmediato", "bool", SoloSi: "FLG_BIEN"),
            new("FLG_PRODUCCION_A_PEDIDO_PROGRAMADO", "Prod. a pedido programado", "bool", SoloSi: "FLG_BIEN"),
            new("COD_TIPO_PRODUCTO", "Tipo de producto", "combo", "tipo"),
            new("COD_TIPO_VALOR_CALCULO", "Valor de cálculo", "combo", "valor"),
            new("COD_UNIDAD_MEDIDA", "Unidad de medida", "combo", "um"),
            new("COD_UNIDAD_MEDIDA_SECUNDARIA", "Unidad secundaria", "combo", "um"),
            new("COD_PARTIDA_ARANCELARIA", "Partida arancelaria", "texto"),
            new("COD_CUBSO", "CUBSO", "texto"),
        },
        SubFamilias => new MatrizProductosCampo[]
        {
            new("COD_TIPO_PRODUCTO", "Tipo de producto", "combo", "tipo"),
            new("COD_TIPO_VALOR_CALCULO", "Valor de cálculo", "combo", "valor"),
            new("COD_UNIDAD_MEDIDA", "Unidad de medida", "combo", "um"),
            new("COD_UNIDAD_MEDIDA_SECUNDARIA", "Unidad secundaria", "combo", "um"),
            new("COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN", "Unidad despacho almacén", "combo", "um"),
            new("COD_PARTIDA_ARANCELARIA", "Partida arancelaria", "texto"),
            new("COD_CUBSO", "CUBSO", "texto"),
            new("COD_TIPO_LECTURA", "Tipo de lectura", "combo", "lectura"),
            new("COD_TIPO_MATERIAL_DEFECTO", "Material por defecto", "texto"),
        },
        _ => Array.Empty<MatrizProductosCampo>(),
    };

    public static string Titulo(string nivel) => nivel switch { Grupos => "Grupos", Familias => "Familias", _ => "Sub familias" };

    public static string Clave(string nivel, MatrizProductoFila f) => nivel switch
    {
        Grupos => f.COD_GRUPO_PRODUCTO,
        Familias => $"{f.COD_GRUPO_PRODUCTO}|{f.COD_FAMILIA_PRODUCTO}",
        _ => $"{f.COD_GRUPO_PRODUCTO}|{f.COD_FAMILIA_PRODUCTO}|{f.COD_SUB_FAMILIA_PRODUCTO}",
    };

    /// <summary>Texto de la fila: el codigo completo y su descripcion.</summary>
    public static string Etiqueta(string nivel, MatrizProductoFila f) => nivel switch
    {
        Grupos => f.COD_GRUPO_PRODUCTO.Trim(),
        Familias => $"{f.COD_GRUPO_PRODUCTO.Trim()}{f.COD_FAMILIA_PRODUCTO?.Trim()}",
        _ => $"{f.COD_GRUPO_PRODUCTO.Trim()}{f.COD_FAMILIA_PRODUCTO?.Trim()}{f.COD_SUB_FAMILIA_PRODUCTO?.Trim()}",
    };

    public static bool GetBool(MatrizProductoFila f, string clave) => clave switch
    {
        "FLG_BIEN" => f.FLG_BIEN,
        "FLG_CONTROL_STOCK" => f.FLG_CONTROL_STOCK,
        "FLG_PRODUCCION_A_PEDIDO_INMEDIATO" => f.FLG_PRODUCCION_A_PEDIDO_INMEDIATO,
        "FLG_PRODUCCION_A_PEDIDO_PROGRAMADO" => f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO,
        _ => false,
    };

    public static string? GetTexto(MatrizProductoFila f, string clave) => clave switch
    {
        "COD_TIPO_PRODUCTO" => f.COD_TIPO_PRODUCTO,
        "COD_TIPO_VALOR_CALCULO" => f.COD_TIPO_VALOR_CALCULO,
        "COD_UNIDAD_MEDIDA" => f.COD_UNIDAD_MEDIDA,
        "COD_UNIDAD_MEDIDA_SECUNDARIA" => f.COD_UNIDAD_MEDIDA_SECUNDARIA,
        "COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN" => f.COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN,
        "COD_PARTIDA_ARANCELARIA" => f.COD_PARTIDA_ARANCELARIA,
        "COD_CUBSO" => f.COD_CUBSO,
        "COD_TIPO_LECTURA" => f.COD_TIPO_LECTURA,
        "COD_TIPO_MATERIAL_DEFECTO" => f.COD_TIPO_MATERIAL_DEFECTO,
        _ => null,
    };

    public static void SetTexto(MatrizProductoFila f, string clave, string? v)
    {
        v = string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        switch (clave)
        {
            case "COD_TIPO_PRODUCTO": f.COD_TIPO_PRODUCTO = v; break;
            case "COD_TIPO_VALOR_CALCULO": f.COD_TIPO_VALOR_CALCULO = v; break;
            case "COD_UNIDAD_MEDIDA": f.COD_UNIDAD_MEDIDA = v; break;
            case "COD_UNIDAD_MEDIDA_SECUNDARIA": f.COD_UNIDAD_MEDIDA_SECUNDARIA = v; break;
            case "COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN": f.COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN = v; break;
            case "COD_PARTIDA_ARANCELARIA": f.COD_PARTIDA_ARANCELARIA = v; break;
            case "COD_CUBSO": f.COD_CUBSO = v; break;
            case "COD_TIPO_LECTURA": f.COD_TIPO_LECTURA = v; break;
            case "COD_TIPO_MATERIAL_DEFECTO": f.COD_TIPO_MATERIAL_DEFECTO = v; break;
        }
    }

    /// <summary>Marca o desmarca una casilla aplicando las reglas de las familias: las tres banderas (control de stock / produccion a pedido
    /// inmediato / programado) son excluyentes y solo valen si es bien; sin bien se apagan.</summary>
    public static void SetBool(string nivel, MatrizProductoFila f, string clave, bool valor)
    {
        switch (clave)
        {
            case "FLG_BIEN":
                f.FLG_BIEN = valor;
                if (!valor && nivel == Familias) { f.FLG_CONTROL_STOCK = false; f.FLG_PRODUCCION_A_PEDIDO_INMEDIATO = false; f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = false; }
                break;
            case "FLG_CONTROL_STOCK":
            case "FLG_PRODUCCION_A_PEDIDO_INMEDIATO":
            case "FLG_PRODUCCION_A_PEDIDO_PROGRAMADO":
                if (valor && !f.FLG_BIEN) return;
                if (valor) { f.FLG_CONTROL_STOCK = false; f.FLG_PRODUCCION_A_PEDIDO_INMEDIATO = false; f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = false; }
                if (clave == "FLG_CONTROL_STOCK") f.FLG_CONTROL_STOCK = valor;
                else if (clave == "FLG_PRODUCCION_A_PEDIDO_INMEDIATO") f.FLG_PRODUCCION_A_PEDIDO_INMEDIATO = valor;
                else f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = valor;
                break;
        }
    }

    /// <summary>La casilla esta habilitada: las banderas de stock / produccion solo si la fila es bien.</summary>
    public static bool Habilitada(MatrizProductosCampo c, MatrizProductoFila f) => c.SoloSi is null || GetBool(f, c.SoloSi);

    public static MatrizProductoFila Copia(MatrizProductoFila f) => JsonSerializer.Deserialize<MatrizProductoFila>(JsonSerializer.Serialize(f))!;

    /// <summary>La fila cambio respecto de la original (solo se comparan los campos de la matriz del nivel).</summary>
    public static bool Cambio(string nivel, MatrizProductoFila actual, MatrizProductoFila original)
        => Campos(nivel).Any(c => c.Tipo == "bool" ? GetBool(actual, c.Clave) != GetBool(original, c.Clave)
                                                   : (GetTexto(actual, c.Clave) ?? "") != (GetTexto(original, c.Clave) ?? ""));
}

/// <summary>Listas de apoyo de las celdas de lista (unidades, tipos de producto...), compartidas por las tres pestanas.</summary>
public class MatrizProductosListas
{
    public List<KONSolutions.Shared.Common.ComboboxItem> TiposProducto { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> TiposValorCalculo { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> UnidadesMedida { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> TiposLectura { get; set; } = new();
}
