using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

/// <summary>COMERCIAL.CATALOGOS_PRECIOS (cabecera). La empresa, la temporada y la colección son de ESTANDAR.ENTIDADES / COMERCIAL.ENTIDADES_TEMPORADAS(_COLECCIONES).</summary>
public class ComercialCatalogosPrecios
{
    public int? NUM_CATALOGO_PRECIOS { get; set; }
    [Required] public string DES_CATALOGO_PRECIOS { get; set; } = string.Empty;
    public int? NUM_PERIODO_VENTAS { get; set; }
    [Required] public string COD_TIPO_CATALOGO_PRECIO { get; set; } = string.Empty;
    [Required] public string COD_MONEDA { get; set; } = string.Empty;
    public int? NUM_UNIDAD_COMERCIAL { get; set; }
    public int? NUM_CANAL_VENTA { get; set; }
    public int? NUM_SUB_CANAL_VENTA { get; set; }
    /// <summary>Entidad de la empresa; por defecto la de la configuración general.</summary>
    public decimal? COD_ENTIDAD_EMPRESA { get; set; }
    public int? NUM_TEMPORADA { get; set; }
    public int? NUM_COLECCION { get; set; }
    /// <summary>Sucursal y zona (opcionales): sin ellas el catálogo vale para todas; la zona hereda a sus zonas hijas.</summary>
    public string? COD_SUCURSAL { get; set; }
    public string? DES_SUCURSAL { get; set; }
    public string? COD_ZONIFICACION { get; set; }
    public string? DES_ZONIFICACION { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_MONEDA { get; set; }
    public string? DES_TIPO_CATALOGO_PRECIO { get; set; }
    public string? DES_ENTIDAD_EMPRESA { get; set; }
    public string? DES_TEMPORADA { get; set; }
    public string? DES_COLECCION { get; set; }
    /// <summary>Promoción (descuento sobre la carta), si se acumula con otras (combinable), su prioridad (1 = la mayor) y cuántas vigencias tiene (0 = vale siempre).</summary>
    public bool FLG_PROMOCION { get; set; }
    public bool FLG_COMBINABLE { get; set; }
    public int? NUM_PRIORIDAD { get; set; }
    public int NUM_VIGENCIAS { get; set; }
}

/// <summary>Cuándo vale un catálogo: días de la semana, horario, fechas y feriados. Sin ninguna vigencia, el catálogo vale siempre.</summary>
public class ComercialCatalogoVigencia
{
    public int? NUM_VIGENCIA { get; set; }
    public int NUM_CATALOGO_PRECIOS { get; set; }
    public string? DES_VIGENCIA { get; set; }
    public bool FLG_LUNES { get; set; }
    public bool FLG_MARTES { get; set; }
    public bool FLG_MIERCOLES { get; set; }
    public bool FLG_JUEVES { get; set; }
    public bool FLG_VIERNES { get; set; }
    public bool FLG_SABADO { get; set; }
    public bool FLG_DOMINGO { get; set; }
    /// <summary>Hora inicial y final (las dos o ninguna = todo el día). Si la final es menor que la inicial cruza la medianoche.</summary>
    public TimeSpan? HOR_INICIO { get; set; }
    public TimeSpan? HOR_FINAL { get; set; }
    public DateTime? FEC_INICIO { get; set; }
    public DateTime? FEC_FINAL { get; set; }
    /// <summary>T = cualquier día · S = solo feriados · N = no en feriados.</summary>
    public string COD_MODO_FERIADO { get; set; } = "T";
}

/// <summary>Unidad de negocio → canal de venta → subcanal (lista para elegir en el catálogo).</summary>
public class ComercialCatalogoCanalOpcion
{
    public int NUM_UNIDAD_NEGOCIO { get; set; }
    public string? DES_UNIDAD_NEGOCIO { get; set; }
    public int NUM_CANAL_VENTA { get; set; }
    public string? DES_CANAL_VENTA { get; set; }
    public int? NUM_SUB_CANAL_VENTA { get; set; }
    public string? DES_SUB_CANAL_VENTA { get; set; }
}
