namespace KONSolutions.Shared.Models;

/// <summary>Un grupo, o grupo + familia, o grupo + familia + subfamilia que se comporta como COMBO (configuración general).</summary>
public class ConfiguracionGeneralCombo
{
    public int NUM_COMBO_CLASIFICACION { get; set; }
    public string COD_GRUPO_PRODUCTO { get; set; } = string.Empty;
    public string? DES_GRUPO_PRODUCTO { get; set; }
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public string? COD_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? DES_SUB_FAMILIA_PRODUCTO { get; set; }
}
