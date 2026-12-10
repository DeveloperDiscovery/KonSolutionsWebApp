namespace KONSolutions.Shared.Models.Comercial;

/// <summary>COMERCIAL.CATALOGOS_PRECIOS_DETALLE: el precio de un producto en un catálogo.</summary>
public class ComercialCatalogosPreciosDetalle
{
    public int? NUM_CATALOGO_PRECIOS { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public string? COD_SKU_INTERMEDIARIO { get; set; }
    public string? DES_SKU_INTERMEDIARIO { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    /// <summary>Solo en promociones: % de descuento o monto de descuento (en vez de un precio fijo).</summary>
    public decimal? TAS_DESCUENTO { get; set; }
    public decimal? VAL_DESCUENTO { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
}

/// <summary>COMERCIAL.CATALOGOS_PRECIOS_DETALLE_COMBO: el precio de un componente de un producto combo.</summary>
public class ComercialCatalogosPreciosDetalleCombo
{
    public int? NUM_CATALOGO_PRECIOS { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string COD_PRODUCTO_COMBO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public string? COD_SKU_INTERMEDIARIO { get; set; }
    public string? DES_SKU_INTERMEDIARIO { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    /// <summary>Cantidad del componente en el combo (NULL = 1).</summary>
    public decimal? CAN_PRODUCTO_COMBO { get; set; }
    /// <summary>El componente se puede cambiar por otro producto de su misma sub familia (al ingresar la comanda y mientras no se entregue).</summary>
    public bool FLG_CAMBIO { get; set; }
}

/// <summary>Grupo / familia / subfamilia con descripciones, para la seleccion multiple.</summary>
public class ComercialCatalogoClasificacion
{
    public string COD_GRUPO_PRODUCTO { get; set; } = string.Empty;
    public string? DES_GRUPO_PRODUCTO { get; set; }
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public string? COD_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? DES_SUB_FAMILIA_PRODUCTO { get; set; }
}

/// <summary>Producto que todavía no está en el catálogo (FLG_COMBO: su familia es de combos).</summary>
public class ComercialCatalogoProductoFiltro
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public string? COD_GRUPO_PRODUCTO { get; set; }
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public string? COD_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? DES_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? COD_TIPO_PRODUCTO { get; set; }
    public bool FLG_COMBO { get; set; }
}

/// <summary>Componente de la composición de un producto combo.</summary>
public class ComercialCatalogoComboComponente
{
    public string COD_PRODUCTO_COMPONENTE { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public decimal? CAN_CONSUMO { get; set; }
}
