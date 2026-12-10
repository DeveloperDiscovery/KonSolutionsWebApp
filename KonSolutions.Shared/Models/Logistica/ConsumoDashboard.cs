namespace KONSolutions.Shared.Models.Logistica;

/// <summary>Dashboard de consumo (321): lo que sale de almacen por el POS (00005 salida por venta - 00006 devolucion), insumos y reventa, con proyeccion de compras.</summary>
public class ConsumoDashboard
{
    public List<ConsumoKpi> Kpis { get; set; } = new();
    public ConsumoResumen Resumen { get; set; } = new();
    public List<ConsumoDiaTurno> DiasTurnos { get; set; } = new();
    public List<ConsumoHora> Horas { get; set; } = new();
    public List<ConsumoTop> Top { get; set; } = new();
    public List<ConsumoProyeccion> Proyeccion { get; set; } = new();
    public List<ConsumoTurno> Turnos { get; set; } = new();
}
/// <summary>PERIODO 1 = el pedido, 2 = el periodo anterior de igual duracion.</summary>
public class ConsumoKpi { public byte PERIODO { get; set; } public decimal VALOR { get; set; } public int PRODUCTOS { get; set; } public int INSUMOS { get; set; } public int REVENTA { get; set; } public int DIAS { get; set; } }
public class ConsumoResumen { public int CRITICOS { get; set; } public int RIESGO { get; set; } public decimal COMPRA_SUGERIDA { get; set; } public int PRODUCTOS_A_COMPRAR { get; set; } }
public class ConsumoDiaTurno { public DateTime FEC { get; set; } public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public decimal VALOR { get; set; } public decimal CANTIDAD { get; set; } }
public class ConsumoHora { public int HORA { get; set; } public decimal VALOR_PERIODO { get; set; } public decimal VALOR_PROMEDIO_DIA { get; set; } }
public class ConsumoTop { public string COD_PRODUCTO { get; set; } = ""; public string? DES_PRODUCTO { get; set; } public string? TIPO { get; set; } public string? COD_UNIDAD_MEDIDA { get; set; } public decimal CANTIDAD { get; set; } public decimal VALOR { get; set; } }
/// <summary>COD_ESTADO: CRITICO (no alcanza hasta que llegue la reposicion), BAJO, RIESGO (perecible con exceso) u OK.</summary>
public class ConsumoProyeccion
{
    public string COD_PRODUCTO { get; set; } = ""; public string? DES_PRODUCTO { get; set; } public string? TIPO { get; set; } public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal STOCK { get; set; } public decimal CONSUMO_DIARIO { get; set; } public decimal? COBERTURA_DIAS { get; set; }
    public bool FLG_PERECIBLE { get; set; } public int? NUM_DIAS_VIDA_UTIL { get; set; } public int NUM_REPOSICION_DIAS { get; set; }
    public decimal SUGERIDO { get; set; } public decimal COSTO { get; set; } public decimal VAL_SUGERIDO { get; set; } public decimal EXCEDENTE_PERECIBLE { get; set; } public string? COD_ESTADO { get; set; }
}
public class ConsumoTurno { public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public TimeSpan HOR_INICIO { get; set; } public TimeSpan HOR_FINAL { get; set; } }

/// <summary>Regla de perecibilidad (ESTANDAR.PERECIBILIDAD): F familia | S subfamilia | P producto; el producto manda sobre la subfamilia y esta sobre la familia.</summary>
public class Perecibilidad
{
    public int NUM_PERECIBILIDAD { get; set; } public string COD_NIVEL { get; set; } = "P";
    public string? COD_GRUPO_PRODUCTO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? COD_PRODUCTO { get; set; }
    public bool FLG_PERECIBLE { get; set; } public int? NUM_DIAS_VIDA_UTIL { get; set; } public string? DES_NIVEL { get; set; } public string? DES_NOMBRE { get; set; }
}
public class PerecibilidadClasificacion { public string COD_GRUPO_PRODUCTO { get; set; } = ""; public string? DES_GRUPO_PRODUCTO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? DES_FAMILIA_PRODUCTO { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? DES_SUB_FAMILIA_PRODUCTO { get; set; } }
/// <summary>Lo que envía la pantalla para crear o actualizar una regla de perecibilidad.</summary>
public class PerecibilidadGuardarDto
{
    public string COD_NIVEL { get; set; } = "P"; public string? COD_GRUPO_PRODUCTO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? COD_PRODUCTO { get; set; }
    public bool FLG_PERECIBLE { get; set; } public int? NUM_DIAS_VIDA_UTIL { get; set; }
}
