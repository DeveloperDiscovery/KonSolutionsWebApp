using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

/// <summary>COMERCIAL.UNIDADES_NEGOCIO: una linea de negocio (Restaurante, Tienda...). Sus canales de venta cuelgan de ella.</summary>
public class ComercialUnidadesNegocio
{
    /// <summary>Vacio o 0 al crear: la base asigna el numero.</summary>
    public int? NUM_UNIDAD_NEGOCIO { get; set; }
    [Required] public string DES_UNIDAD_NEGOCIO { get; set; } = string.Empty;
    [Required] public string COD_TIPO_UNIDAD_NEGOCIO { get; set; } = string.Empty;
    public string? DES_TIPO_UNIDAD_NEGOCIO { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
}

/// <summary>COMERCIAL.CANALES_VENTA: por donde se vende dentro de una unidad de negocio (Salon, Delivery, Para llevar).</summary>
public class ComercialCanalesVenta
{
    public int? NUM_UNIDAD_NEGOCIO { get; set; }
    public string? DES_UNIDAD_NEGOCIO { get; set; }
    /// <summary>Vacio o 0 al crear: toma el siguiente de la unidad.</summary>
    public int? NUM_CANAL_VENTA { get; set; }
    [Required] public string DES_CANAL_VENTA { get; set; } = string.Empty;
    public bool FLG_PRODUCTO { get; set; }
    public bool FLG_COMBO { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
}

/// <summary>COMERCIAL.SUB_CANALES_VENTA: subdivision de un canal (Comedor, Barra, Terraza...).</summary>
public class ComercialSubCanalesVenta
{
    public int? NUM_UNIDAD_NEGOCIO { get; set; }
    public int? NUM_CANAL_VENTA { get; set; }
    public string? DES_CANAL_VENTA { get; set; }
    /// <summary>Vacio o 0 al crear: toma el siguiente del canal.</summary>
    public int? NUM_SUB_CANAL_VENTA { get; set; }
    public string? DES_SUB_CANAL_VENTA { get; set; }
    public bool FLG_PRODUCTO { get; set; }
    public bool FLG_COMBO { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
}

public class ComercialTiposUnidadNegocio
{
    [Required] public string COD_TIPO_UNIDAD_NEGOCIO { get; set; } = string.Empty;
    [Required] public string DES_TIPO_UNIDAD_NEGOCIO { get; set; } = string.Empty;
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}
