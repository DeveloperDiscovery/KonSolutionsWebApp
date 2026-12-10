namespace KONSolutions.Shared.Models.Finanzas;

// REGISTRO DE MOVIMIENTOS DE CAJA (clase CAJAS) y REGISTRO DE TRANSACCIONES BANCARIAS (clase BANCO): las dos pantallas usan estos mismos modelos.

/// <summary>Una fila de la lista (PROC_FINANZAS_CAJA_BANCOS_SEARCH).</summary>
public class CajaBancoOperacion
{
    public decimal NUM_OPERACION { get; set; }
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public DateTime? FEC_OPERACION { get; set; }
    public string? COD_CAJA { get; set; }
    public string? DES_CAJA { get; set; }
    public string? COD_SUCURSAL { get; set; }
    public string? DES_SUCURSAL { get; set; }
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public decimal? NUM_OPERACION_BANCARIA { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_ENTIDAD { get; set; }
    public decimal? VAL_OPERACION { get; set; }
    public bool? FLG_POSITIVO { get; set; }
    public bool? FLG_PAGO_ENTIDAD { get; set; }
    public bool? FLG_TRANSFERENCIA { get; set; }
    public decimal? NUM_OPERACION_RELACIONADA { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public short? COD_TIPO_ESTADO { get; set; }
    public short? COD_ESTADO { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

/// <summary>Cabecera de la ficha (PROC_FINANZAS_CAJA_BANCOS_SHOWBYID, primer resultado).</summary>
public class CajaBancoCabecera : CajaBancoOperacion
{
    public decimal? FAC_TIPO_CAMBIO { get; set; }
    public string? COD_BANCO_DESTINO { get; set; }
    public string? NUM_CUENTA_BANCARIA_DESTINO { get; set; }
    public string? COD_CAJA_DESTINO { get; set; }
    public string? NUM_PROYECTO { get; set; }
}

public class CajaBancoDetalle
{
    public decimal NUM_OPERACION { get; set; }
    public short NUM_SECUENCIA { get; set; }
    public decimal? NUM_REGISTRO_COMPROBANTES { get; set; }
    /// <summary>Si la linea paga o cobra una letra (script 225): su numero; entonces no hay comprobante.</summary>
    public decimal? NUM_LETRA { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? VAL_TOTAL { get; set; }
    public short? COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public decimal? VAL_OPERACION { get; set; }
    /// <summary>A quien se entrego (entrega de propinas: una fila por persona).</summary>
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_ENTIDAD { get; set; }
}

public class CajaBancoDocumento
{
    public CajaBancoCabecera Cabecera { get; set; } = new();
    public List<CajaBancoDetalle> Detalle { get; set; } = new();
    /// <summary>De donde viene el movimiento (liquidacion de propinas): una fila por persona; vacio si no viene de un proceso.</summary>
    public List<CajaBancoOrigen> Origen { get; set; } = new();
}

/// <summary>Reparto del proceso que genero el movimiento (3er resultado de PROC_FINANZAS_CAJA_BANCOS_SHOWBYID).</summary>
public class CajaBancoOrigen
{
    public string? TIPO_ORIGEN { get; set; }
    public decimal NUM_ORIGEN { get; set; }
    public string? DES_ORIGEN { get; set; }
    public string? DES_NOMBRE { get; set; }
    public string? DES_CARGO { get; set; }
    public decimal VAL_IMPORTE { get; set; }
}

/// <summary>Comprobante por pagar de una entidad (PROC_FINANZAS_CAJA_BANCOS_POR_PAGAR).</summary>
public class CajaBancoPorPagar
{
    /// <summary>Comprobante por pagar; 0 si la fila es una letra.</summary>
    public decimal NUM_REGISTRO { get; set; }
    /// <summary>Letra por pagar (o por cobrar en un cobro), con su numero; 0 si la fila es un comprobante. En las letras COD_TIPO_COMPROBANTE_PAGO es "LET" y COD_ESTADO_ALIAS_CONCILIACION es el estado de la letra.</summary>
    public decimal NUM_LETRA { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_COMPROBANTE_PAGO { get; set; }
    public DateTime? FEC_VENCIMIENTO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public decimal VAL_AJUSTES { get; set; }
    public decimal VAL_PAGADO { get; set; }
    public decimal VAL_POR_PAGAR { get; set; }
    public string? COD_ESTADO_ALIAS_CONCILIACION { get; set; }
}

public class CajaBancoSearchDto
{
    public string? SEARCH { get; set; }
    public DateTime? FEC_DESDE { get; set; }
    public DateTime? FEC_HASTA { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
}

public class CajaBancoDetalleGuardarDto
{
    public decimal? NUM_REGISTRO_COMPROBANTES { get; set; }
    public decimal? NUM_LETRA { get; set; }
    public short? COD_FORMA_PAGO { get; set; }
    public decimal VAL_OPERACION { get; set; }
}

/// <summary>Alta (NUM_OPERACION vacio o 0) o edicion (solo en estado REG). La clase la fija la ruta.</summary>
public class CajaBancoGuardarDto
{
    public decimal? NUM_OPERACION { get; set; }
    public string COD_TIPO_OPERACION { get; set; } = string.Empty;
    public DateTime? FEC_OPERACION { get; set; }
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public decimal? NUM_OPERACION_BANCARIA { get; set; }
    public string? COD_CAJA { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? FAC_TIPO_CAMBIO { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public decimal? VAL_OPERACION { get; set; }
    public string? COD_BANCO_DESTINO { get; set; }
    public string? NUM_CUENTA_BANCARIA_DESTINO { get; set; }
    public string? COD_CAJA_DESTINO { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public string? NUM_PROYECTO { get; set; }
    public List<CajaBancoDetalleGuardarDto>? DETALLE { get; set; }
}

public class CajaBancoGuardarResultado
{
    public decimal NUM_OPERACION { get; set; }
    public decimal? NUM_OPERACION_RELACIONADA { get; set; }
}

public class CajaBancoAnularDto { public string? DES_JUSTIFICACION { get; set; } }

public class CajaBancoAperturaDto
{
    public DateTime? FEC_CIERRE { get; set; }
    public string? COD_TURNO { get; set; }
    public decimal? COD_ENTIDAD_CAJERO { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
}

public class CajaBancoLiquidacionDto
{
    public DateTime? FEC_CIERRE { get; set; }
    public string? COD_TURNO { get; set; }
}

/// <summary>Una apertura de caja (CAJAS_SALDOS) con su estado (450: PEN, APE, CLO, LIQ).</summary>
public class CajaBancoCajaSaldo
{
    public string? COD_CAJA { get; set; }
    public DateTime? FEC_CIERRE { get; set; }
    public string? COD_TURNO { get; set; }
    public string? DES_TURNO { get; set; }
    public decimal? COD_ENTIDAD_CAJERO { get; set; }
    public string? DES_CAJERO { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
    public decimal? VAL_MOVIMIENTOS_INGRESO { get; set; }
    public decimal? VAL_MOVIMIENTOS_SALIDA { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

public class CajaBancoTipoOperacion
{
    public string COD_TIPO_OPERACION { get; set; } = string.Empty;
    public string? DES_TIPO_OPERACION { get; set; }
    public bool FLG_POSITIVO { get; set; }
    public bool FLG_PAGO_ENTIDAD { get; set; }
    /// <summary>Tipo de rendicion de cuentas (entrega, devolucion o reembolso): pide una persona de la empresa (PER) y no pide comprobantes.</summary>
    public bool FLG_RENDICION_CUENTAS { get; set; }
    public bool FLG_TRANSFERENCIA { get; set; }
    /// <summary>Transferencia entre cuentas de la empresa: el destino solo puede ser una cuenta de la empresa.</summary>
    public bool FLG_ENTRE_EMPRESA { get; set; }
    public string? COD_CLASE_OPERACION_SINCRONIZADA { get; set; }
    public string? COD_TIPO_OPERACION_SINCRONIZADA { get; set; }
    public short? COD_FORMA_PAGO { get; set; }
}

public class CajaBancoMoneda { public string COD_MONEDA { get; set; } = string.Empty; public string? DES_MONEDA { get; set; } }

public class CajaBancoFormaPago
{
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public bool? FLG_EFECTIVO { get; set; }
    public bool? FLG_TARJETA { get; set; }
    public bool? FLG_PAYPAL { get; set; }
    public bool? FLG_BILLETERA_ELECTRONICA { get; set; }
    public bool? FLG_LETRA_CAMBIO { get; set; }
    public bool? FLG_DEPOSITO { get; set; }
    public bool? FLG_TRANSFERENCIA { get; set; }
    public bool? FLG_NOTA_CREDITO { get; set; }
    public bool? FLG_DETRACCION { get; set; }
    public bool? FLG_CHEQUE { get; set; }
    public bool? FLG_POS { get; set; }
}

public class CajaBancoCaja
{
    public string COD_CAJA { get; set; } = string.Empty;
    public string? DES_CAJA { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    public string? COD_TURNO { get; set; }
    public bool FLG_APERTURADA { get; set; }
}

public class CajaBancoCuenta
{
    public string COD_BANCO { get; set; } = string.Empty;
    public string? DES_BANCO { get; set; }
    public string NUM_CUENTA_BANCARIA { get; set; } = string.Empty;
    public string? COD_MONEDA { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    /// <summary>Cuenta de la empresa (BANCOS_CUENTAS_BANCARIAS.FLG_CUENTA_EMPRESA): solo estas pueden ser el destino de una transferencia.</summary>
    public bool FLG_CUENTA_EMPRESA { get; set; }
}

public class CajaBancoEstado
{
    public string COD_ESTADO_ALIAS { get; set; } = string.Empty;
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

public class CajaBancoTurno { public string COD_TURNO { get; set; } = string.Empty; public string? DES_TURNO { get; set; } }

public class CajaBancoCombos
{
    public List<CajaBancoTipoOperacion> TIPOS_OPERACION { get; set; } = new();
    public List<CajaBancoMoneda> MONEDAS { get; set; } = new();
    public List<CajaBancoFormaPago> FORMAS_PAGO { get; set; } = new();
    public List<CajaBancoCaja> CAJAS { get; set; } = new();
    public List<CajaBancoCuenta> CUENTAS { get; set; } = new();
    public List<CajaBancoEstado> ESTADOS { get; set; } = new();
    public List<CajaBancoTurno> TURNOS { get; set; } = new();
}

public class CajaBancoBusqueda { public string? Id { get; set; } public string? Texto { get; set; } public string? Extra { get; set; } }
