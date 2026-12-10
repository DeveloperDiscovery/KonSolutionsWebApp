using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

/// <summary>COMERCIAL.TIPOS_CATALOGO_PRECIOS: clase de catálogo de precios (FLG_CATALOGO_MATRIZ = el catálogo base del que se derivan otros).</summary>
public class ComercialTiposCatalogoPrecios
{
    [Required] public string COD_TIPO_CATALOGO_PRECIO { get; set; } = string.Empty;
    [Required] public string DES_TIPO_CATALOGO_PRECIO { get; set; } = string.Empty;
    public bool? FLG_CATALOGO_MATRIZ { get; set; }
}
