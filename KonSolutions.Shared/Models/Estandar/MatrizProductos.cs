namespace KONSolutions.Shared.Models.Estandar;

/// <summary>Una fila de la matriz de productos: un grupo, una familia o una sub familia con los campos que se llenan en bloque (script 244).
/// Los campos que no aplican al nivel salen en falso / vacios.</summary>
public class MatrizProductoFila
{
    public string COD_GRUPO_PRODUCTO { get; set; } = "";
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? COD_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? DES_GRUPO_PRODUCTO { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public string? DES_NIVEL { get; set; }
    public bool FLG_BIEN { get; set; }
    public bool FLG_CONTROL_STOCK { get; set; }
    public bool FLG_PRODUCCION_A_PEDIDO_INMEDIATO { get; set; }
    public bool FLG_PRODUCCION_A_PEDIDO_PROGRAMADO { get; set; }
    public string? COD_TIPO_PRODUCTO { get; set; }
    public string? COD_TIPO_VALOR_CALCULO { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public string? COD_UNIDAD_MEDIDA_SECUNDARIA { get; set; }
    public string? COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN { get; set; }
    public string? COD_PARTIDA_ARANCELARIA { get; set; }
    public string? COD_CUBSO { get; set; }
    public string? COD_TIPO_LECTURA { get; set; }
    public string? COD_TIPO_MATERIAL_DEFECTO { get; set; }
}

/// <summary>Guardado de una pestana: el nivel (GRU, FAM o SUB) y las filas cambiadas. Un campo logico que no viene o no esta marcado se guarda como FALSE.</summary>
public class MatrizProductosGuardarDto
{
    public string NIVEL { get; set; } = "";
    public List<MatrizProductoFila> FILAS { get; set; } = new();
}

public class MatrizProductosGuardado
{
    public int FILAS_ACTUALIZADAS { get; set; }
}
