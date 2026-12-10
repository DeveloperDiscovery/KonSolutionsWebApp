using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Finanzas;

/// <summary>FINANZAS.CAJAS: caja de una sucursal (serie de comprobantes y cuenta contable).</summary>
public class Cajas
{
    [Required] public string COD_CAJA { get; set; } = string.Empty;
    [Required] public string DES_CAJA { get; set; } = string.Empty;
    [Required] public string COD_SUCURSAL { get; set; } = string.Empty;
    public string? DES_SUCURSAL { get; set; }
    /// <summary>Zona de la sucursal donde está la caja (opcional).</summary>
    public string? COD_ZONIFICACION { get; set; }
    public string? DES_ZONIFICACION { get; set; }
    public int? NUM_SERIE { get; set; }
    [Required] public string COD_CUENTA_CONTABLE { get; set; } = string.Empty;
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public string? COD_ESTACION_REGISTRO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; }
    public string? COD_ESTACION_ACTUALIZACION { get; set; }
    public DateTime? FEC_ACTUALIZACION { get; set; }
}
