using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

/// <summary>Registro de Ventas (clase VNTAS): un comprobante emitido (factura, boleta, nota) sobre FINANZAS.COMPROBANTES_PAGO.</summary>
public class ComercialRegistroVenta
{
    public decimal NUM_REGISTRO { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_ENTIDAD { get; set; }
    public string? NUM_DOCUMENTO_IDENTIDAD { get; set; }
    public decimal? NUM_SECUENCIA_DIRECCION { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? DES_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_VENCIMIENTO { get; set; }
    public string? COD_SUCURSAL { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? FAC_TIPO_CAMBIO { get; set; }
    public string? COD_FORMA_PAGO { get; set; }
    public string? COD_CONDICION_PAGO { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public decimal? NUM_PEDIDO_COMERCIAL { get; set; }
    public decimal? VAL_TOTAL { get; set; }
    public string? DES_JUSTIFICACION { get; set; }
    public DateTime? FEC_RECEPCION { get; set; }
    public string? COD_CENTRO_COSTO_SOLICITANTE { get; set; }
    public string? COD_CENTRO_COSTO_DESTINO { get; set; }
    public int? COD_MOTIVO { get; set; }
    public int? NUM_PROYECTO { get; set; }
    public string? NUM_LOTE_CONTROL { get; set; }
    public string? COD_INCOTERM { get; set; }
    public int? COD_TIPO_DESCUENTO { get; set; }
    public decimal? NUM_REGISTRO_ORIGEN { get; set; }
    public string? COD_TIPO_NOTA { get; set; }
    public string? DES_SUSTENTO_NOTA { get; set; }
    public string? NUM_COMPROBANTE_ORIGEN { get; set; }
    /// <summary>BOR borrador, EMI emitido, ACE aceptado por SUNAT, REC rechazado por SUNAT, ANU anulado.</summary>
    public short? COD_TIPO_ESTADO { get; set; }
    public short? COD_ESTADO { get; set; }
    public string COD_ESTADO_ALIAS { get; set; } = "BOR";
    public short? COD_TIPO_ESTADO_PAGO { get; set; }
    public short? COD_ESTADO_PAGO { get; set; }
    public string? COD_ESTADO_ALIAS_PAGO { get; set; }
    public string? DES_ESTADO_PAGO { get; set; }
    public string? DES_BACKCOLOR_PAGO { get; set; }
    public string? DES_FORECOLOR_PAGO { get; set; }
    public short? COD_TIPO_ESTADO_CONCILIACION { get; set; }
    public short? COD_ESTADO_CONCILIACION { get; set; }
    public string? COD_ESTADO_ALIAS_CONCILIACION { get; set; }
    public string? DES_ESTADO_CONCILIACION { get; set; }
    public string? DES_BACKCOLOR_CONCILIACION { get; set; }
    public string? DES_FORECOLOR_CONCILIACION { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

public class ComercialRegistroVentaLinea
{
    public decimal NUM_REGISTRO { get; set; }
    public int NUM_SECUENCIA { get; set; }
    public string? COD_PRODUCTO { get; set; }
    public string? DES_PRODUCTO { get; set; }
    public string? DES_PRODUCTO_COMPROBANTE { get; set; }
    public decimal? CAN_PRODUCTO { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    public decimal? VAL_DESCUENTO { get; set; }
    public decimal? VAL_TOTAL { get; set; }
    public decimal? NUM_PEDIDO_COMERCIAL { get; set; }
    public int? NUM_SECUENCIA_PEDIDO_COMERCIAL { get; set; }
    public string? COD_CLASE_OPERACION_PEDIDO { get; set; }
    public string? COD_TIPO_OPERACION_PEDIDO { get; set; }
}

public class ComercialRegistroVentaConcepto
{
    public string? COD_TIPO_VALOR_CALCULO { get; set; }
    public string? DES_TIPO_VALOR_CALCULO { get; set; }
    public decimal? TAS_IMPUESTO { get; set; }
    public decimal? VAL_CALCULO { get; set; }
}

public class ComercialRegistroVentaDocumento
{
    public ComercialRegistroVenta Cabecera { get; set; } = new();
    public List<ComercialRegistroVentaConcepto> Conceptos { get; set; } = new();
    public List<ComercialRegistroVentaLinea> Lineas { get; set; } = new();
}

public class ComercialRvTipoOperacion
{
    public string COD_TIPO_OPERACION { get; set; } = "";
    public string? DES_TIPO_OPERACION { get; set; }
    public bool FLG_BIEN { get; set; }
    public bool FLG_POSITIVO { get; set; }
    public bool FLG_CENTRO_COSTO { get; set; }
    public bool FLG_PROYECTO { get; set; }
    public bool FLG_LOTE_CONTROL { get; set; }
    public bool FLG_COMERCIO_EXTERIOR { get; set; }
    /// <summary>Tipo de operacion de anticipo (la factura de anticipo se aplica luego a la factura real).</summary>
    public bool FLG_ANTICIPO { get; set; }
    public bool FLG_INCIDENCIA_PRODUCTO { get; set; }
    /// <summary>Nota de credito: afecta a una factura (ficha "Factura afectada").</summary>
    public bool FLG_DEVOLUCION { get; set; }
    public bool FLG_ANULACION { get; set; }
    /// <summary>Nota de debito: afecta a una factura (ficha "Factura afectada").</summary>
    public bool FLG_CARGO { get; set; }
    public int? COD_TIPO_MOTIVO { get; set; }
    public int? COD_MOTIVO_DEFAULT { get; set; }
}
public class ComercialRvTipoComprobante
{
    public string? COD_TIPO_OPERACION { get; set; }
    public string COD_TIPO_COMPROBANTE_PAGO { get; set; } = "";
    public string? DES_TIPO_COMPROBANTE_PAGO { get; set; }
    public int? COD_COMPROBANTE_PAGO_SUNAT { get; set; }
}
public class ComercialRvCombo { public string? Id { get; set; } public string? Texto { get; set; } }
public class ComercialRvSerie { public string COD_SUCURSAL { get; set; } = ""; public string COD_TIPO_COMPROBANTE_PAGO { get; set; } = ""; public short NUM_SERIE_COMPROBANTE { get; set; } public int NUM_ULTIMO_CORRELATIVO { get; set; } }
public class ComercialRvEstado { public string COD_ESTADO_ALIAS { get; set; } = ""; public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; } }

public class ComercialRegistroVentaCombos
{
    public List<ComercialRvTipoOperacion> TIPOS_OPERACION { get; set; } = new();
    public List<ComercialRvTipoComprobante> TIPOS_COMPROBANTE_POR_OPERACION { get; set; } = new();
    public List<ComercialRvTipoComprobante> TIPOS_COMPROBANTE { get; set; } = new();
    public List<ComercialRvCombo> MONEDAS { get; set; } = new();
    public List<ComercialRvCombo> FORMAS_PAGO { get; set; } = new();
    public List<ComercialRvCombo> CONDICIONES_PAGO { get; set; } = new();
    public List<ComercialRvSerie> SERIES { get; set; } = new();
    public List<ComercialRvEstado> ESTADOS { get; set; } = new();
    public List<ComercialRvCombo> INCOTERMS { get; set; } = new();
    public List<ComercialRvCombo> PROYECTOS { get; set; } = new();
    public List<ComercialRvTipoDescuento> TIPOS_DESCUENTO { get; set; } = new();
}

public class ComercialRvTipoDescuento { public int COD_TIPO_DESCUENTO { get; set; } public string? DES_TIPO_DESCUENTO { get; set; } public decimal? TAS_DESCUENTO { get; set; } }

public class ComercialRvBusqueda { public string Id { get; set; } = ""; public string Texto { get; set; } = ""; public string? Extra { get; set; } }

public class ComercialRegistroVentaGuardar
{
    public decimal? NUM_REGISTRO { get; set; }
    [Required] public string COD_TIPO_OPERACION { get; set; } = "";
    public decimal COD_ENTIDAD { get; set; }
    public string COD_TIPO_COMPROBANTE_PAGO { get; set; } = "";
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_VENCIMIENTO { get; set; }
    public string? COD_SUCURSAL { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? FAC_TIPO_CAMBIO { get; set; }
    public string? COD_FORMA_PAGO { get; set; }
    public string? COD_CONDICION_PAGO { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public DateTime? FEC_RECEPCION { get; set; }
    public string? COD_CENTRO_COSTO_SOLICITANTE { get; set; }
    public string? COD_CENTRO_COSTO_DESTINO { get; set; }
    public int? COD_MOTIVO { get; set; }
    public int? NUM_PROYECTO { get; set; }
    public string? NUM_LOTE_CONTROL { get; set; }
    public string? COD_INCOTERM { get; set; }
    public int? COD_TIPO_DESCUENTO { get; set; }
}

/// <summary>Un lote ante SUNAT: resumen diario de boletas (RC) o comunicacion de baja (RA).</summary>
public class ComercialResumenSunat
{
    public int NUM_RESUMEN { get; set; }
    public string COD_TIPO { get; set; } = "";
    public DateTime FEC_REFERENCIA { get; set; }
    public DateTime FEC_GENERACION { get; set; }
    public string DES_IDENTIFICADOR { get; set; } = "";
    /// <summary>PEN pendiente de enviar, ENV enviado (con ticket), ACE aceptado, REC rechazado.</summary>
    public string COD_ESTADO { get; set; } = "";
    public string? NUM_TICKET { get; set; }
    public string? COD_RESPUESTA { get; set; }
    public string? DES_RESPUESTA { get; set; }
    public int NUM_COMPROBANTES { get; set; }
    public bool FLG_XML { get; set; }
    public bool FLG_CDR { get; set; }
}

public class ComercialSunatResultado
{
    public string Resultado { get; set; } = "";
    public string? Codigo { get; set; }
    public string? Descripcion { get; set; }
    public string? Ticket { get; set; }
}


/// <summary>Un pedido de venta asociado (o por asociar) al comprobante.</summary>
public class ComercialRegistroVentaPedido
{
    public decimal? NUM_REGISTRO { get; set; }
    public string COD_CLASE_OPERACION { get; set; } = "";
    public string COD_TIPO_OPERACION { get; set; } = "";
    public string? DES_TIPO_OPERACION { get; set; }
    public decimal NUM_PEDIDO_COMERCIAL { get; set; }
    public string? DES_PEDIDO_COMERCIAL { get; set; }
    public DateTime? FEC_PEDIDO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? VAL_TOTAL { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public int? NUM_LINEAS_VINCULADAS { get; set; }
}

public class ComercialRegistroVentaPedidoAsociar
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "";
    public decimal NUM_PEDIDO_COMERCIAL { get; set; }
}

/// <summary>Una linea de los pedidos asociados, con lo facturado y lo que falta.</summary>
public class ComercialRegistroVentaPedidoLinea
{
    public string COD_CLASE_OPERACION { get; set; } = "";
    public string COD_TIPO_OPERACION { get; set; } = "";
    public decimal NUM_PEDIDO_COMERCIAL { get; set; }
    public int NUM_SECUENCIA { get; set; }
    public string? COD_PRODUCTO { get; set; }
    public string? DES_PRODUCTO { get; set; }
    public decimal? CAN_ORDEN { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal? CAN_FACTURADA { get; set; }
    public decimal? CAN_PENDIENTE { get; set; }
}

/// <summary>El XML firmado de un comprobante emitido (lo que devuelve «generar XML»).</summary>
public class ComercialRegistroVentaXml { public string NOMBRE_ARCHIVO { get; set; } = ""; public string COD_HASH { get; set; } = ""; public string XML { get; set; } = ""; }


/// <summary>Un anticipo aplicado (o disponible) a una factura de venta.</summary>
public class ComercialRegistroVentaAnticipo
{
    public decimal NUM_REGISTRO { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public string? DES_DETALLE { get; set; }
}


/// <summary>Una factura o boleta que una nota puede afectar.</summary>
public class ComercialRegistroVentaFacturaAfectable
{
    public decimal NUM_REGISTRO { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? DES_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
}

public class ComercialRegistroVentaFacturaAfectadaAsociar
{
    public decimal NUM_REGISTRO_ORIGEN { get; set; }
    public string COD_TIPO_NOTA { get; set; } = "";
    public string DES_SUSTENTO_NOTA { get; set; } = "";
}


/// <summary>Guía de remisión (movimiento de almacén de salida) del cliente, con cuántas de sus líneas faltan facturar.</summary>
public class ComercialRegistroVentaGuia
{
    public decimal NUM_MOVIMIENTO_ALMACEN { get; set; }
    public DateTime? FEC_MOVIMENTO_ALMACEN { get; set; }
    public string? DES_TIPO_MOVIMIENTO { get; set; }
    public string? COD_TIPO_GUIA { get; set; }
    public string? NUM_GUIA { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public int NUM_LINEAS { get; set; }
    public int NUM_LINEAS_PENDIENTES { get; set; }
    public int NUM_LINEAS_EN_COMPROBANTE { get; set; }
}

public class ComercialRegistroVentaGuiaLinea
{
    public decimal NUM_MOVIMIENTO_ALMACEN { get; set; }
    public int NUM_SECUENCIA_MOVIMIENTO { get; set; }
    public string? COD_PRODUCTO { get; set; }
    public string? DES_PRODUCTO { get; set; }
    public decimal? CAN_GUIA { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal? CAN_FACTURADA { get; set; }
    public decimal? CAN_PENDIENTE { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
    public decimal? NUM_PEDIDO_COMERCIAL { get; set; }
    public bool FLG_EN_COMPROBANTE { get; set; }
}

public class ComercialRegistroVentaGuiaTraerLinea
{
    public decimal NUM_MOVIMIENTO_ALMACEN { get; set; }
    public int NUM_SECUENCIA_MOVIMIENTO { get; set; }
    public decimal CAN_PRODUCTO { get; set; }
    public decimal? PRE_UNITARIO { get; set; }
    public decimal? TAS_DESCUENTO { get; set; }
}

public class ComercialRegistroVentaGuiaTraer
{
    public List<ComercialRegistroVentaGuiaTraerLinea> Lineas { get; set; } = new();
}
