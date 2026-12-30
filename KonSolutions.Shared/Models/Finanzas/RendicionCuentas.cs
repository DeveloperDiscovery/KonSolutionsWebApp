using System.ComponentModel.DataAnnotations;
namespace KONSolutions.Shared.Models.Finanzas;

/// <summary>FINANZAS.RENDICION_CUENTAS.</summary>
public class RendicionCuentas
{
    public int? NUM_RENDICION_CUENTAS { get; set; }
    [Required] public string DES_RENDICION_CUENTAS { get; set; } = "";
    [Required] public string COD_CAJA { get; set; } = "";
    public decimal? COD_ENTIDAD_RENDIDORA { get; set; }
    public DateTime? FEC_RENDICION_CUENTAS { get; set; }
    public decimal? NUM_OPERACION_RENDICION { get; set; }
    public int? NUM_PROYECTO { get; set; }
    public decimal? VAL_RENDICION { get; set; }
    public decimal? VAL_RENDIDO { get; set; }
    public decimal? VAL_PENDIENTE { get; set; }
    [Required] public string DES_OBSERVACIONES { get; set; } = "";
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }

    // Sólo lectura: los arma el SHOWALL/SHOWBYID a partir de los catálogos relacionados.
    public string DES_CAJA { get; set; } = "";
    public string DES_NOMBRE_COMPLETO { get; set; } = "";
    public string DES_PROYECTO { get; set; } = "";
    public string DES_ESTADO { get; set; } = "";
    public string DES_BACKCOLOR { get; set; } = "";
    public string DES_FORECOLOR { get; set; } = "";
}
