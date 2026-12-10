namespace KONSolutions.Shared.Models.Finanzas;

// LETRAS DE CAMBIO por cobrar (clase LPCOB) y por pagar (LPPAG): las dos pantallas usan estos mismos modelos. Las reglas estan en los SP del script 222.

/// <summary>Un tipo de operacion de la clase (ESTANDAR.TIPOS_OPERACION); COD_TIPO_OPERACION_BANCO es el tipo de Caja y Bancos sincronizado (el que usan por defecto los cobros y pagos).</summary>
public class LetraTipo
{
    public string COD_TIPO_OPERACION { get; set; } = "";
    public string? DES_TIPO_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION_BANCO { get; set; }
}
/// <summary>Tipo de letra (a plazo fijo, a la vista, a dias vista): aparte del tipo de operacion.</summary>
public class LetraTipoLetra { public string COD_TIPO_LETRA { get; set; } = ""; public string? DES_TIPO_LETRA { get; set; } public bool FLG_A_LA_VISTA { get; set; } }
/// <summary>Tipo de operacion de Caja y Bancos que se puede elegir en un movimiento con plata.</summary>
public class LetraTipoBanco { public string COD_TIPO_OPERACION { get; set; } = ""; public string? DES_TIPO_OPERACION { get; set; } public bool FLG_INGRESO { get; set; } }
public class LetraMoneda { public string COD_MONEDA { get; set; } = ""; public string? DES_MONEDA { get; set; } }
public class LetraCuenta { public string COD_BANCO { get; set; } = ""; public string? DES_BANCO { get; set; } public string NUM_CUENTA_BANCARIA { get; set; } = ""; public string? COD_MONEDA { get; set; } }
/// <summary>Un estado de la letra tal como esta en ESTANDAR.ESTADOS: el alias es el codigo que usan las reglas (GIR, ACE...); el texto y los colores se configuran.</summary>
public class LetraEstadoItem { public short COD_ESTADO { get; set; } public string COD_ESTADO_ALIAS { get; set; } = ""; public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; } }
public class LetraTransicion { public string COD_ACCION { get; set; } = ""; public string COD_ESTADO_ORIGEN { get; set; } = ""; public string COD_ESTADO_DESTINO { get; set; } = ""; }
public class LetraCombos
{
    public List<LetraTipo> TIPOS { get; set; } = new();
    public List<LetraTipoLetra> TIPOS_LETRA { get; set; } = new();
    public List<LetraMoneda> MONEDAS { get; set; } = new();
    public List<LetraCuenta> CUENTAS { get; set; } = new();
    public List<LetraTipoBanco> TIPOS_BANCO { get; set; } = new();
    public List<LetraTransicion> TRANSICIONES { get; set; } = new();
    public List<LetraEstadoItem> ESTADOS { get; set; } = new();
}

public class LetraSearchDto
{
    public DateTime? FEC_DESDE { get; set; }
    public DateTime? FEC_HASTA { get; set; }
    /// <summary>Alias del estado (GIR, ACE, COB...): lo que filtra la lista.</summary>
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? SEARCH { get; set; }
}

public class LetraLista
{
    public decimal NUM_LETRA { get; set; }
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public string? COD_TIPO_LETRA { get; set; }
    public string? DES_TIPO_LETRA { get; set; }
    public string? NUM_LETRA_CAMBIO { get; set; }
    public decimal COD_ENTIDAD { get; set; }
    public string? DES_ENTIDAD { get; set; }
    public DateTime FEC_EMISION { get; set; }
    public DateTime FEC_VENCIMIENTO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal VAL_NOMINAL { get; set; }
    public decimal VAL_SALDO { get; set; }
    /// <summary>Numerico de ESTANDAR.ESTADOS (con COD_TIPO_ESTADO), como en compras y ventas; COD_ESTADO_ALIAS es el codigo de las reglas (GIR, ACE...).</summary>
    public short COD_ESTADO { get; set; }
    public string COD_ESTADO_ALIAS { get; set; } = "GIR";
    /// <summary>Tipo de estado de las letras (ESTANDAR.TIPOS_ESTADOS) y el texto y colores del estado en ESTANDAR.ESTADOS.</summary>
    public short? COD_TIPO_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public bool FLG_VENCIDA { get; set; }
    public int NUM_DIAS_VENCIDA { get; set; }
}

public class LetraCabecera : LetraLista
{
    public decimal? COD_ENTIDAD_AVAL { get; set; }
    public string? DES_ENTIDAD_AVAL { get; set; }
    public decimal? COD_ENTIDAD_ENDOSATARIO { get; set; }
    public string? DES_ENTIDAD_ENDOSATARIO { get; set; }
    public decimal? PRC_INTERES { get; set; }
    public string? DES_LUGAR_PAGO { get; set; }
    public string? DES_OBSERVACION { get; set; }
}

/// <summary>Comprobante que cancela la letra (ficha) o que se puede canjear (disponibles).</summary>
public class LetraComprobante
{
    public decimal NUM_REGISTRO { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public decimal VAL_CANJEADO { get; set; }
    public decimal? VAL_DISPONIBLE { get; set; }
}

public class LetraMovimiento
{
    public int NUM_MOVIMIENTO { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public string COD_ACCION { get; set; } = "";
    public short? COD_ESTADO_ANTERIOR { get; set; }
    public short? COD_ESTADO_NUEVO { get; set; }
    public string? COD_ESTADO_ANTERIOR_ALIAS { get; set; }
    public string? COD_ESTADO_NUEVO_ALIAS { get; set; }
    public DateTime FEC_MOVIMIENTO { get; set; }
    public decimal? VAL_IMPORTE { get; set; }
    public decimal? VAL_INTERESES { get; set; }
    public decimal? VAL_COMISION { get; set; }
    public decimal? VAL_ITF { get; set; }
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public decimal? NUM_OPERACION { get; set; }
    public decimal? NUM_LETRA_RELACIONADA { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
}

public class LetraFicha
{
    public LetraCabecera Cabecera { get; set; } = new();
    public List<LetraComprobante> Documentos { get; set; } = new();
    public List<LetraMovimiento> Movimientos { get; set; } = new();
}

public class LetraCanjeDto { public decimal NUM_REGISTRO { get; set; } public decimal VAL_CANJEADO { get; set; } }

public class LetraGuardarDto
{
    public decimal? NUM_LETRA { get; set; }
    public string COD_TIPO_OPERACION { get; set; } = "";
    public string COD_TIPO_LETRA { get; set; } = "PLZ";
    public string? NUM_LETRA_CAMBIO { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public decimal? COD_ENTIDAD_AVAL { get; set; }
    public DateTime? FEC_EMISION { get; set; }
    public DateTime? FEC_VENCIMIENTO { get; set; }
    public string? COD_MONEDA { get; set; }
    public decimal? VAL_NOMINAL { get; set; }
    public decimal? PRC_INTERES { get; set; }
    public string? DES_LUGAR_PAGO { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public List<LetraCanjeDto> DOCUMENTOS { get; set; } = new();
}

public class LetraAnexarDto { public List<LetraCanjeDto> DOCUMENTOS { get; set; } = new(); }

public class LetraGuardarResultado { public decimal NUM_LETRA { get; set; } }

public class LetraMovimientoDto
{
    /// <summary>Lo que se hace: ACE, COB, DSC, GAR, LIB, END, PAG, DEV, PRT, REN o ANU (lo elige el boton del flujo).</summary>
    public string COD_ACCION { get; set; } = "";
    /// <summary>Tipo de operacion de Caja y Bancos del movimiento con plata (opcional: el cobro o pago usa el sincronizado del tipo de la letra).</summary>
    public string? COD_TIPO_OPERACION_BANCO { get; set; }
    public DateTime? FEC_MOVIMIENTO { get; set; }
    public decimal? VAL_IMPORTE { get; set; }
    public decimal? VAL_INTERESES { get; set; }
    public decimal? VAL_COMISION { get; set; }
    public decimal? VAL_ITF { get; set; }
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public decimal? NUM_OPERACION_BANCARIA { get; set; }
    public decimal? COD_ENTIDAD_ENDOSATARIO { get; set; }
    public string? NUM_LETRA_CAMBIO_NUEVA { get; set; }
    public DateTime? FEC_VENCIMIENTO_NUEVO { get; set; }
    public decimal? PRC_INTERES_NUEVO { get; set; }
    public string? DES_OBSERVACION { get; set; }
}

public class LetraMovimientoResultado
{
    public int NUM_MOVIMIENTO { get; set; }
    public decimal? NUM_OPERACION { get; set; }
    public decimal? NUM_LETRA_NUEVA { get; set; }
    public short? COD_ESTADO { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public decimal VAL_SALDO { get; set; }
}
