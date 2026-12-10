namespace KONSolutions.Shared.Models.Finanzas;

// CONCILIACION BANCARIA: extractos del banco (tabla intermedia) que se cruzan con las operaciones de la clase BANCO. Las reglas estan en los SP del script 220.

public class ConciliacionCuenta
{
    public string COD_BANCO { get; set; } = "";
    public string? DES_BANCO { get; set; }
    public string NUM_CUENTA_BANCARIA { get; set; } = "";
    public string? COD_MONEDA { get; set; }
    public bool FLG_CUENTA_EMPRESA { get; set; }
    public decimal VAL_SALDO_FINAL { get; set; }
}

/// <summary>Como leer el archivo de un banco (columnas, separador, formato de fecha y de decimales).</summary>
public class ConciliacionFormato
{
    public int COD_FORMATO { get; set; }
    public string DES_FORMATO { get; set; } = "";
    public string? COD_BANCO { get; set; }
    public string COD_SEPARADOR { get; set; } = ";";
    public int NUM_FILAS_SALTAR { get; set; }
    public string DES_FORMATO_FECHA { get; set; } = "dd/MM/yyyy";
    public bool FLG_COMA_DECIMAL { get; set; }
    public int NUM_COL_FECHA { get; set; }
    public int? NUM_COL_FECHA_VALOR { get; set; }
    public int NUM_COL_GLOSA { get; set; }
    public int? NUM_COL_NUMERO { get; set; }
    public int? NUM_COL_CARGO { get; set; }
    public int? NUM_COL_ABONO { get; set; }
    public int? NUM_COL_IMPORTE { get; set; }
    public int? NUM_COL_SALDO { get; set; }
}

public class ConciliacionTipoAjuste
{
    public string COD_TIPO_OPERACION { get; set; } = "";
    public string? DES_TIPO_OPERACION { get; set; }
    public bool FLG_POSITIVO { get; set; }
}

public class ConciliacionCombos
{
    public List<ConciliacionCuenta> CUENTAS { get; set; } = new();
    public List<ConciliacionFormato> FORMATOS { get; set; } = new();
    public List<ConciliacionTipoAjuste> TIPOS_AJUSTE { get; set; } = new();
}

public class ExtractoSearchDto
{
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public DateTime? FEC_DESDE { get; set; }
    public DateTime? FEC_HASTA { get; set; }
    public string? COD_ESTADO { get; set; }
}

public class ExtractoLista
{
    public decimal NUM_EXTRACTO { get; set; }
    public string? COD_BANCO { get; set; }
    public string? DES_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public DateTime? FEC_DESDE { get; set; }
    public DateTime? FEC_HASTA { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public string? NOM_ARCHIVO { get; set; }
    public string? COD_ESTADO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public int CAN_LINEAS { get; set; }
    public int CAN_PENDIENTES { get; set; }
    public int CAN_SUGERIDAS { get; set; }
    public int CAN_CONCILIADAS { get; set; }
    public int CAN_IGNORADAS { get; set; }
}

public class ExtractoCabecera
{
    public decimal NUM_EXTRACTO { get; set; }
    public string? COD_BANCO { get; set; }
    public string? DES_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public string? COD_MONEDA { get; set; }
    public int? COD_FORMATO { get; set; }
    public DateTime? FEC_DESDE { get; set; }
    public DateTime? FEC_HASTA { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public decimal? VAL_SALDO_CALCULADO { get; set; }
    public string? NOM_ARCHIVO { get; set; }
    public int CAN_LINEAS { get; set; }
    public string? COD_ESTADO { get; set; }
    public string? DES_OBSERVACION { get; set; }
}

/// <summary>Una linea del banco con su estado: PEN pendiente, SUG sugerida, CON conciliada, IGN ignorada.</summary>
public class ExtractoLinea
{
    public int NUM_LINEA { get; set; }
    public DateTime FEC_MOVIMIENTO { get; set; }
    public DateTime? FEC_VALOR { get; set; }
    public string? DES_GLOSA { get; set; }
    public string? NUM_OPERACION_BANCARIA { get; set; }
    public decimal VAL_CARGO { get; set; }
    public decimal VAL_ABONO { get; set; }
    public decimal VAL_FIRMADO { get; set; }
    public decimal? VAL_SALDO { get; set; }
    public string COD_ESTADO_LINEA { get; set; } = "PEN";
    public string? DES_MOTIVO_IGNORADA { get; set; }
    public int? NUM_GRUPO { get; set; }
    public decimal? NUM_CONCILIACION { get; set; }
    public string? DES_OPERACIONES { get; set; }
    public string? COD_TIPO_MATCH { get; set; }
}

public class ExtractoDocumento
{
    public ExtractoCabecera Cabecera { get; set; } = new();
    public List<ExtractoLinea> Lineas { get; set; } = new();
}

public class ExtractoLineaDto
{
    public DateTime? FEC_MOVIMIENTO { get; set; }
    public DateTime? FEC_VALOR { get; set; }
    public string? DES_GLOSA { get; set; }
    public string? NUM_OPERACION_BANCARIA { get; set; }
    public decimal VAL_CARGO { get; set; }
    public decimal VAL_ABONO { get; set; }
    public decimal? VAL_SALDO { get; set; }
}

public class ExtractoCargarDto
{
    public string? COD_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public int? COD_FORMATO { get; set; }
    public string? NOM_ARCHIVO { get; set; }
    public string? COD_HASH_ARCHIVO { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public List<ExtractoLineaDto> LINEAS { get; set; } = new();
}

public class ExtractoCargarResultado
{
    public decimal NUM_EXTRACTO { get; set; }
    public int CAN_LINEAS { get; set; }
    public int CAN_DUPLICADAS { get; set; }
    public decimal? VAL_SALDO_CALCULADO { get; set; }
    public decimal? VAL_DIFERENCIA { get; set; }
}

public class ExtractoAnularDto { public string? DES_JUSTIFICACION { get; set; } }

public class ConciliacionAutoDto { public int NUM_DIAS_TOLERANCIA { get; set; } = 3; }

public class ConciliacionAutoResultado
{
    public int CAN_EXACTAS { get; set; }
    public int CAN_MONTO_FECHA { get; set; }
    public int CAN_SUGERIDAS { get; set; }
    public int CAN_PENDIENTES { get; set; }
}

/// <summary>Una operacion de libros que se puede cruzar con una linea del banco.</summary>
public class ConciliacionCandidato
{
    public decimal NUM_OPERACION { get; set; }
    public DateTime FEC_OPERACION { get; set; }
    public decimal? NUM_OPERACION_BANCARIA { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_TIPO_OPERACION { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_ENTIDAD { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public decimal VAL_FIRMADO { get; set; }
    public bool FLG_COINCIDE_MONTO { get; set; }
    public int? NUM_DIAS { get; set; }
}

public class ConciliacionManualDto
{
    public List<int> NUM_LINEAS { get; set; } = new();
    public List<decimal> NUM_OPERACIONES { get; set; } = new();
}

public class ConciliacionAjusteDto
{
    public int NUM_LINEA { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public decimal? NUM_OPERACION_BANCARIA { get; set; }
}

public class ConciliacionAjusteResultado
{
    public decimal NUM_OPERACION { get; set; }
    public int NUM_GRUPO { get; set; }
}

public class ConciliacionIgnorarDto
{
    public int NUM_LINEA { get; set; }
    public bool FLG_IGNORAR { get; set; } = true;
    public string? DES_MOTIVO { get; set; }
}

public class ConciliacionResumen
{
    public DateTime? FEC_CORTE { get; set; }
    public DateTime? FEC_ULTIMO_EXTRACTO { get; set; }
    public decimal? VAL_SALDO_EXTRACTO { get; set; }
    public decimal VAL_PENDIENTE_BANCO { get; set; }
    public decimal VAL_TRANSITO_LIBROS { get; set; }
    public decimal? VAL_SALDO_AJUSTADO { get; set; }
    public decimal VAL_SALDO_LIBROS { get; set; }
    public decimal? VAL_DIFERENCIA { get; set; }
    public int CAN_LINEAS_POR_RESOLVER { get; set; }
}

public class ConciliacionLista
{
    public decimal NUM_CONCILIACION { get; set; }
    public string? COD_BANCO { get; set; }
    public string? DES_BANCO { get; set; }
    public string? NUM_CUENTA_BANCARIA { get; set; }
    public DateTime? FEC_CORTE { get; set; }
    public decimal? VAL_SALDO_EXTRACTO { get; set; }
    public decimal? VAL_SALDO_LIBROS { get; set; }
    public decimal? VAL_TRANSITO_LIBROS { get; set; }
    public decimal? VAL_PENDIENTE_BANCO { get; set; }
    public decimal? VAL_DIFERENCIA { get; set; }
    public string? COD_ESTADO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
    public int CAN_GRUPOS { get; set; }
}

public class ConciliacionCabecera : ConciliacionLista { public string? DES_OBSERVACION { get; set; } }

public class ConciliacionGrupoDetalle
{
    public int NUM_GRUPO { get; set; }
    public int NUM_DETALLE { get; set; }
    public string? COD_TIPO_MATCH { get; set; }
    public decimal? NUM_EXTRACTO { get; set; }
    public int? NUM_LINEA { get; set; }
    public decimal? NUM_OPERACION { get; set; }
    public decimal VAL_CONCILIADO { get; set; }
    public string? DES_DETALLE { get; set; }
    public DateTime? FEC { get; set; }
}

public class ConciliacionDocumento
{
    public ConciliacionCabecera Cabecera { get; set; } = new();
    public List<ConciliacionGrupoDetalle> Detalle { get; set; } = new();
}

public class ConciliacionCerrarDto
{
    public DateTime? FEC_CORTE { get; set; }
    public bool FLG_PERMITIR_DIFERENCIA { get; set; }
}
