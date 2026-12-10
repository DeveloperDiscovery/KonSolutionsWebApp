using System.Collections.Generic;

namespace KONSolutions.Shared.Models.Comercial;

// ===== Registro Comercial por matrices (script 372) =====
/// <summary>Una especificación del Registro Comercial: rol FIL (fila), COL (columna) o DAT (dato); GRUPO = bloque de la matriz; PADRE = de qué otra especificación depende (modelo → marca).</summary>
public class RcEspecificacion
{
    public string COD_ESPECIFICACION_TECNICA { get; set; } = ""; public string? DES_ESPECIFICACION_TECNICA { get; set; } public string? DES_ESPECIFICACION_TECNICA_SINGULAR { get; set; }
    public string? COD_ESPECIFICACION_TECNICA_PADRE { get; set; } public string COD_TIPO_REGISTRO_DATOS { get; set; } = "";
    public int? COD_GRUPO_ESPECIFICACION_TECNICA { get; set; } public string? DES_GRUPO_ESPECIFICACION_TECNICA { get; set; } public int? NUM_ORDEN_PRESENTACION { get; set; }
}
/// <summary>NUM_NIVEL: 1 sub familia, 2 familia (sub 00000), 3 grupo (familia y sub 00000), 0 sin Registro Comercial. Los flags son los de la familia (solo si es una familia concreta).</summary>
public class RcEstructura
{
    public int NUM_NIVEL { get; set; } public bool FLG_FAMILIA_CONCRETA { get; set; } public bool FLG_CONTROL_STOCK { get; set; } public bool FLG_PRODUCCION_A_PEDIDO_INMEDIATO { get; set; } public bool FLG_PRODUCCION_A_PEDIDO_PROGRAMADO { get; set; }
    public List<RcEspecificacion> ESPECIFICACIONES { get; set; } = new();
}
public class RcPar { public string E { get; set; } = ""; public int I { get; set; } }
public class RcCelda { public int ID { get; set; } public List<RcPar> VALORES { get; set; } = new();  public string? DIS { get; set; } public int? VER { get; set; } }
public class RcResolverDto { public string COD_GRUPO_PRODUCTO { get; set; } = ""; public string? COD_FAMILIA_PRODUCTO { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public List<RcCelda> CELDAS { get; set; } = new(); }
public class RcCeldaResuelta
{
    public int ID { get; set; } public string? COD_PRODUCTO { get; set; } public string? DES_PRODUCTO { get; set; } public string? COD_UNIDAD_MEDIDA { get; set; } public int NUM_COINCIDENCIAS { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; } public bool FLG_CONTROL_STOCK { get; set; } public bool FLG_PRODUCCION_A_PEDIDO_INMEDIATO { get; set; } public bool FLG_PRODUCCION_A_PEDIDO_PROGRAMADO { get; set; } public decimal CAN_STOCK_DISPONIBLE { get; set; }
    /// <summary>Solo al crear productos (pedido programado): el producto se creó ahora; false = ya existía y se reutilizó.</summary>
    public bool FLG_CREADO { get; set; }
}

// ===== Vista por matriz de un pedido (script 374) =====
public class RcPedidoLinea { public int NUM_SECUENCIA { get; set; } public string COD_PRODUCTO { get; set; } = ""; public string? DES_PRODUCTO { get; set; } public decimal? CAN_PRODUCTO { get; set; } public decimal? PRE_UNITARIO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? DES_FAMILIA_PRODUCTO { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? DES_SUB_FAMILIA_PRODUCTO { get; set; } }
public class RcPedidoValor
{
    public int NUM_SECUENCIA { get; set; } public string COD_ESPECIFICACION_TECNICA { get; set; } = ""; public string? DES_ESPECIFICACION_TECNICA { get; set; } public string COD_TIPO_REGISTRO_DATOS { get; set; } = "";
    public int? COD_GRUPO_ESPECIFICACION_TECNICA { get; set; } public string? DES_GRUPO_ESPECIFICACION_TECNICA { get; set; } public int? NUM_ORDEN_PRESENTACION { get; set; } public int COD_ITEM_TECNICO { get; set; } public string? DES_ITEM_TECNICO { get; set; }
}
public class RcPedidoMatriz { public List<RcPedidoLinea> LINEAS { get; set; } = new(); public List<RcPedidoValor> VALORES { get; set; } = new(); }
