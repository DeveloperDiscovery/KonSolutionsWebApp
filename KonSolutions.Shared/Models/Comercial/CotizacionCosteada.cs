using System;
using System.Collections.Generic;

namespace KONSolutions.Shared.Models.Comercial;

// ===== Cotización individual (costeada) de una prenda de exportación (script 369) =====
public class CotCostCombos
{
    public List<KONSolutions.Shared.Common.ComboboxItem> Clientes { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> Monedas { get; set; } = new();
    /// <summary>Id = código; Grupo = tramo que cubre: FOB o CIF.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Incoterms { get; set; } = new();
    /// <summary>Id = código; Grupo = tipo: FAB fabricación, FOB gastos hasta FOB, CIF flete y seguro, COM comisión.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Agrupadores { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> Productos { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> Disenos { get; set; } = new();
    /// <summary>Id = número de versión; Grupo = código del diseño.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Versiones { get; set; } = new();
    /// <summary>Id = número de temporada; Grupo = código del cliente.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Temporadas { get; set; } = new();
    /// <summary>Id = número de colección; Grupo = "cliente|temporada".</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Colecciones { get; set; } = new();
}
public class CotCostListado
{
    public int NUM_COTIZACION_COSTEADA { get; set; } public string? DES_NUMERO { get; set; } public decimal? COD_ENTIDAD { get; set; } public string? DES_CLIENTE { get; set; }
    public string? DES_DESTINO { get; set; } public string? COD_MONEDA { get; set; } public string? COD_INCOTERM { get; set; } public DateTime? FEC_COTIZACION { get; set; } public DateTime? FEC_VIGENCIA { get; set; }
    public string? DES_MODELO { get; set; } public decimal? IMP_COSTO_TOTAL { get; set; } public decimal? IMP_PRECIO_VENTA { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; } public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; }
}
public class CotCostLinea
{
    public int NUM_SECUENCIA { get; set; } public string COD_AGRUPADOR_COTIZACION { get; set; } = "";
    public string? DES_AGRUPADOR_COTIZACION { get; set; } public string? COD_TIPO_AGRUPADOR { get; set; }
    public string? DES_CONCEPTO { get; set; } public string? DES_DETALLE { get; set; } public string? COD_BASE_COSTO { get; set; }
    public decimal? IMP_PROMEDIO { get; set; } public decimal? IMP_REPOSICION { get; set; } public decimal? IMP_MERCADO { get; set; } public bool FLG_FORMULADO { get; set; }
}
/// <summary>Cabecera, costos y totales de la cotización; es también lo que se envía para guardar (los totales los calcula el servidor).</summary>
public class CotCostFicha
{
    public int? NUM_COTIZACION_COSTEADA { get; set; } public string? DES_NUMERO { get; set; }
    public decimal? COD_ENTIDAD { get; set; } public string? DES_CLIENTE { get; set; } public string? DES_DESTINO { get; set; } public string? COD_MONEDA { get; set; } public string? COD_INCOTERM { get; set; }
    public DateTime? FEC_COTIZACION { get; set; } public DateTime? FEC_VIGENCIA { get; set; } public decimal? VAL_TIPO_CAMBIO { get; set; }
    public string? COD_DISENO { get; set; } public int? NUM_VERSION { get; set; } public int? NUM_TEMPORADA { get; set; } public int? NUM_COLECCION { get; set; }
    public string? COD_PRODUCTO { get; set; } public string? DES_MODELO { get; set; } public string? DES_DESCRIPCION { get; set; } public string? DES_TEMPORADA { get; set; } public string? DES_COMPOSICION { get; set; }
    public string? COD_BASE_COSTO { get; set; } public decimal? TAS_MARGEN { get; set; } public decimal? TAS_COMISION { get; set; }
    public decimal? IMP_COSTO_MANO_OBRA_MENSUAL { get; set; } public decimal? CAN_CAPACIDAD_PLANTA_MENSUAL { get; set; }
    public decimal? IMP_FABRICACION { get; set; } public decimal? IMP_GASTOS_FOB { get; set; } public decimal? IMP_FOB { get; set; } public decimal? IMP_FLETE_SEGURO { get; set; } public decimal? IMP_CIF { get; set; }
    public decimal? IMP_COMISION { get; set; } public decimal? IMP_COSTO_TOTAL { get; set; } public decimal? IMP_PRECIO_VENTA { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; } public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; }
    public List<CotCostLinea> DETALLE { get; set; } = new();
}
