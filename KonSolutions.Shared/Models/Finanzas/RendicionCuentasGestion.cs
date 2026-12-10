using System;
using System.Collections.Generic;

namespace KONSolutions.Shared.Models.Finanzas;

// ===== Rendición de cuentas unificada (script 360): una o varias operaciones de caja o bancos entregan el fondo a una persona, que rinde con comprobantes y se liquida =====
public class RendCtaCombos
{
    /// <summary>Personas de la empresa: entidades con COD_TIPO_ENTIDAD = PER.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Personas { get; set; } = new();
    public List<KONSolutions.Shared.Common.ComboboxItem> CentrosCosto { get; set; } = new(); public List<KONSolutions.Shared.Common.ComboboxItem> Proyectos { get; set; } = new();
    /// <summary>Conceptos financieros del tipo que la Configuración general asocia a la rendición; Id = código del concepto; Grupo = C compras | S servicios | H honorarios.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Conceptos { get; set; } = new();
    /// <summary>Motivos del tipo de motivo asociado a la rendición; Id = código del motivo.</summary>
    public List<KONSolutions.Shared.Common.ComboboxItem> Motivos { get; set; } = new();
}
/// <summary>La rendición se abre sobre una o varias operaciones de caja o bancos ya registradas (tipo con Rendición de cuentas), de la misma persona y moneda.</summary>
public class RendCtaCrearDto
{
    public List<decimal> FONDOS { get; set; } = new();
    public string? COD_CENTRO_COSTO { get; set; } public DateTime? FEC_LIMITE { get; set; } public int? COD_MOTIVO { get; set; } public string? DES_OBSERVACIONES { get; set; } public int? NUM_PROYECTO { get; set; }
}
/// <summary>Datos que se pueden cambiar de una rendición abierta antes de registrar comprobantes.</summary>
public class RendCtaModificarDto
{
    public string? COD_CENTRO_COSTO { get; set; } public int? NUM_PROYECTO { get; set; } public DateTime? FEC_LIMITE { get; set; }
    public int? COD_MOTIVO { get; set; } public string? DES_OBSERVACIONES { get; set; }
}
public class RendCtaFondoDto { public decimal NUM_OPERACION { get; set; } }
/// <summary>Operación de caja o bancos de tipo rendición que aún no está en una rendición (entrega, devolución o reembolso).</summary>
public class RendCtaOperacion
{
    public decimal NUM_OPERACION { get; set; } public DateTime FEC_OPERACION { get; set; } public string COD_CLASE_OPERACION { get; set; } = ""; public string? COD_TIPO_OPERACION { get; set; } public string? DES_TIPO_OPERACION { get; set; }
    public decimal? COD_ENTIDAD { get; set; } public string? DES_PERSONA { get; set; } public string? COD_MONEDA { get; set; } public decimal VAL_OPERACION { get; set; } public string? COD_CAJA { get; set; } public string? DES_CAJA { get; set; }
    public string? COD_BANCO { get; set; } public string? NUM_CUENTA_BANCARIA { get; set; } public decimal? NUM_OPERACION_BANCARIA { get; set; } public string? NUM_PROYECTO { get; set; } public string? DES_OBSERVACION { get; set; }
}
/// <summary>COD_CONCEPTO_FINANCIERO: concepto de la rendición (su operación de compras sale del concepto). COD_TIPO_COMPROBANTE: F factura | B boleta (puede ir sin RUC) | R recibo por honorarios.</summary>
public class RendCtaComprobanteDto
{
    public string COD_CONCEPTO_FINANCIERO { get; set; } = "COM"; public string COD_TIPO_COMPROBANTE { get; set; } = "F"; public string? NUM_RUC { get; set; } public string? DES_PROVEEDOR { get; set; } public string NUM_SERIE { get; set; } = ""; public string NUM_CORRELATIVO { get; set; } = "";
    public DateTime FEC_EMISION { get; set; } = DateTime.Today; public decimal VAL_IMPORTE { get; set; } public string COD_AFECTACION_IGV { get; set; } = "G"; public string? DES_CONCEPTO { get; set; }
}
public class RendCtaAsociarDto { public decimal NUM_REGISTRO { get; set; } public string? COD_CONCEPTO_FINANCIERO { get; set; } public string? DES_CONCEPTO { get; set; } }
/// <summary>Si sobra saldo, NUM_OPERACION_SALDO es la devolución (ingreso) ya registrada; si faltó, el reembolso (egreso); sin saldo va vacío.</summary>
public class RendCtaLiquidarDto { public decimal? NUM_OPERACION_SALDO { get; set; } public string? DES_OBSERVACION { get; set; } }
public class RendCtaAnularDto { public string DES_MOTIVO { get; set; } = ""; }
public class RendCta
{
    public decimal NUM_RENDICION_CUENTAS { get; set; } public string? DES_RENDICION_CUENTAS { get; set; } public decimal? COD_ENTIDAD_RENDIDORA { get; set; } public string? DES_PERSONA { get; set; } public DateTime FEC_RENDICION_CUENTAS { get; set; } public DateTime? FEC_LIMITE { get; set; }
    public string? COD_MONEDA { get; set; } public string? COD_CAJA { get; set; } public string? COD_CENTRO_COSTO { get; set; } public string? DES_CENTRO_COSTO { get; set; } public int? NUM_PROYECTO { get; set; } public string? DES_PROYECTO { get; set; }
    public int? COD_TIPO_MOTIVO { get; set; } public int? COD_MOTIVO { get; set; } public string? DES_MOTIVO { get; set; } public string? DES_OBSERVACIONES { get; set; }
    public decimal VAL_RENDICION { get; set; } public decimal VAL_RENDIDO { get; set; } public decimal VAL_PENDIENTE { get; set; }
    /// <summary>Estado de la rendición (ESTANDAR.ESTADOS) con su color: ABI abierta | APR aprobada (todos sus comprobantes aprobados) | LIQ liquidada | ANU anulada.</summary>
    public int? COD_TIPO_ESTADO { get; set; } public int? COD_ESTADO { get; set; } public string COD_ESTADO_ALIAS { get; set; } = "ABI"; public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; }
    public decimal? VAL_SALDO { get; set; } public string? COD_TIPO_SALDO { get; set; } public string? DES_MOTIVO_ANULACION { get; set; } public decimal? NUM_OPERACION_RENDICION { get; set; }
    public int FONDOS { get; set; } public int COMPROBANTES { get; set; }
}
public class RendCtaDetalle
{
    public decimal NUM_RENDICION_CUENTAS { get; set; } public int NUM_SECUENCIA { get; set; } public decimal? NUM_REGISTRO { get; set; } public string COD_TIPO_COMPROBANTE { get; set; } = "F"; public string? NUM_COMPROBANTE { get; set; } public DateTime? FEC_EMISION { get; set; } public string? NUM_RUC { get; set; }
    public string? DES_PROVEEDOR { get; set; } public string? COD_CONCEPTO_FINANCIERO { get; set; } public string? DES_CONCEPTO_FINANCIERO { get; set; } public string? DES_OBSERVACION { get; set; } public decimal VAL_RENDIDO { get; set; } public bool FLG_CREADA { get; set; }
    /// <summary>Estado del comprobante (ESTANDAR.ESTADOS): PEN pendiente de aprobar | APR aprobado.</summary>
    public int? COD_TIPO_ESTADO { get; set; } public int? COD_ESTADO { get; set; } public string? COD_ESTADO_ALIAS { get; set; } public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; }
    public string? COD_USUARIO_APROBACION { get; set; } public DateTime? FEC_APROBACION { get; set; }
}
/// <summary>Una operación de caja o bancos que entregó parte del fondo de la rendición.</summary>
public class RendCtaFondo
{
    public decimal NUM_RENDICION_CUENTAS { get; set; } public int NUM_SECUENCIA { get; set; } public decimal NUM_OPERACION { get; set; } public DateTime FEC_OPERACION { get; set; } public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; } public string? COD_CAJA { get; set; } public string? COD_BANCO { get; set; } public string? NUM_CUENTA_BANCARIA { get; set; } public decimal? NUM_OPERACION_BANCARIA { get; set; } public string? COD_MONEDA { get; set; } public decimal VAL_OPERACION { get; set; }
}
public class RendCtaListado { public List<RendCta> Rendiciones { get; set; } = new(); public List<RendCtaDetalle> Comprobantes { get; set; } = new(); public List<RendCtaFondo> Fondos { get; set; } = new(); }
/// <summary>Una compra ya registrada que se puede asociar a una rendición.</summary>
public class RendCtaCompra
{
    public decimal NUM_REGISTRO { get; set; } public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; } public string? DES_TIPO_OPERACION { get; set; } public decimal? COD_ENTIDAD { get; set; } public string? DES_ENTIDAD { get; set; } public string? NUM_DOCUMENTO_IDENTIDAD { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; } public string? NUM_COMPROBANTE_PAGO { get; set; } public DateTime? FEC_COMPROBANTE_PAGO { get; set; } public decimal VAL_TOTAL { get; set; }
}

// ===== Gastos sin comprobante (script 351): declaración del gasto con topes configurables (vacío = sin tope) =====
/// <summary>Topes: por gasto (VAL_TOPE_GASTO, y el de cada concepto si lo tiene), por persona en el periodo COD_PERIODO (D diario | S semanal | M mensual) y por rendición.</summary>
public class RendSinCompConcepto { public string COD_CONCEPTO { get; set; } = ""; public string DES_CONCEPTO { get; set; } = ""; public decimal? VAL_TOPE_GASTO { get; set; } public bool FLG_ACTIVO { get; set; } = true; }
public class RendSinCompConfig
{
    public decimal? VAL_TOPE_GASTO { get; set; } public decimal? VAL_TOPE_PERSONA { get; set; } public string COD_PERIODO { get; set; } = "M"; public decimal? VAL_TOPE_RENDICION { get; set; }
    public List<RendSinCompConcepto> Conceptos { get; set; } = new();
}
public class RendCtaSinCompDto { public string COD_CONCEPTO { get; set; } = ""; public DateTime FEC_GASTO { get; set; } = DateTime.Today; public decimal VAL_IMPORTE { get; set; } public string DES_DECLARACION { get; set; } = ""; }

// ===== Imágenes de los comprobantes de la rendición (script 353) =====
public class RendCtaImagen { public int NUM_IMAGEN { get; set; } public decimal NUM_RENDICION_CUENTAS { get; set; } public int NUM_SECUENCIA { get; set; } public string? DES_NOMBRE { get; set; } }
