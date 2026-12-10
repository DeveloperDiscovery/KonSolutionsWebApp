namespace KONSolutions.Shared.Models.Estandar;

/// <summary>Una version guardada del entorno (Apariencia, Grillas, Inputs y Navegacion juntas).</summary>
public class ConfiguracionEntornoVersion
{
    public short NUM_VERSION { get; set; }
    public string DES_VERSION { get; set; } = "";
    public DateTime FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public DateTime? FEC_ACTUALIZACION { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; }
}
public class ConfiguracionEntornoVersionGuardarDto { public string? DES_VERSION { get; set; } }
