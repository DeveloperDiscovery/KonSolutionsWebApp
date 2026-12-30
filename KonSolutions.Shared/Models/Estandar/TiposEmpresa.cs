using System.ComponentModel.DataAnnotations;
namespace KONSolutions.Shared.Models.Estandar;

/// <summary>ESTANDAR.TIPOS_EMPRESA.</summary>
public class TipoEmpresa
{
    public string COD_TIPO_EMPRESA { get; set; } = "";
    [Required] public string DES_TIPO_EMPRESA { get; set; } = "";
    public bool? FLG_PRIVADA { get; set; }
}
