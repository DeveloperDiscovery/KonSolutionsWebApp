namespace KONSolutions.Shared.Models.Ingenieria;

/// <summary>Un color que caracteriza a una variante (un ítem técnico de una especificación de color).</summary>
public class DisenoVarianteColor { public string COD_ESPECIFICACION_TECNICA { get; set; } = ""; public int COD_ITEM_TECNICO { get; set; } public string? DES_ITEM_TECNICO { get; set; } public string? DES_COLOR { get; set; } }

/// <summary>Un insumo propio de una variante (la primera variante usa los insumos del componente y no los lleva aquí).</summary>
public class DisenoVarianteInsumo { public string COD_PRODUCTO_COMPONENTE { get; set; } = ""; public string? DES_PRODUCTO { get; set; } public string? COD_UNIDAD_MEDIDA { get; set; } public decimal? CAN_CONSUMO { get; set; } public decimal? TAS_MERMA { get; set; } public decimal? PRE_UNITARIO { get; set; } }

/// <summary>Variante de un componente de una versión de diseño (script 386). La primera (NUM_ORDEN menor) es la principal: usa los insumos del componente, entra en el costo de la versión y se usa cuando un color no coincide con ninguna.</summary>
public class DisenoComponenteVariante
{
    public string COD_SECTOR_PRODUCTO { get; set; } = ""; public string COD_COMPONENTE_PRODUCTO { get; set; } = ""; public int COD_VARIANTE { get; set; }
    public string DES_VARIANTE { get; set; } = ""; public string? COD_RUTA_PRODUCCION { get; set; } public int NUM_ORDEN { get; set; } public bool FLG_PRINCIPAL { get; set; }
    public List<DisenoVarianteColor> COLORES { get; set; } = new(); public List<DisenoVarianteInsumo> INSUMOS { get; set; } = new();
}

/// <summary>Deja al componente con EXACTAMENTE estas variantes, en este orden.</summary>
public class DisenoComponenteVariantesGuardarDto
{
    public string COD_DISENO { get; set; } = ""; public int NUM_VERSION { get; set; } public string COD_SECTOR_PRODUCTO { get; set; } = ""; public string COD_COMPONENTE_PRODUCTO { get; set; } = "";
    public List<DisenoComponenteVariante> VARIANTES { get; set; } = new();
}
