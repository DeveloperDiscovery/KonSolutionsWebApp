namespace KONSolutions.Shared.Models.Comercial;

/// <summary>POS restaurante: mesa del plano con su estado (ESTANDAR.ESTADOS tipo de la unidad comercial) y su cuenta abierta.</summary>
public class PosMesa
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public string? DES_UNIDAD_COMERCIAL { get; set; }
    public string? COD_TIPO_UNIDAD_COMERCIAL { get; set; }
    public string? COD_SUCURSAL { get; set; }
    public string? COD_ZONIFICACION { get; set; }
    public int? CAN_CAPACIDAD { get; set; }
    public int? NUM_POSICION_SUPERIOR { get; set; }
    public int? NUM_POSICION_IZQUIERDA { get; set; }
    public int? NUM_LONGITUD_LARGO { get; set; }
    public int? NUM_LONGITUD_ANCHO { get; set; }
    public short? COD_ESTADO { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public int? NUM_PEDIDO_COMERCIAL { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    public int CAN_LINEAS { get; set; }
    public decimal VAL_TOTAL { get; set; }
    /// <summary>Color de la zona de la unidad (ya resuelto: el de la zona o el de la zona padre más cercana con color) y del tipo de unidad. El POS pinta con la zona y, si no hay, con el tipo.</summary>
    public string? DES_BACKCOLOR_ZONA { get; set; }
    public string? DES_FORECOLOR_ZONA { get; set; }
    public string? DES_BACKCOLOR_TIPO { get; set; }
    public string? DES_FORECOLOR_TIPO { get; set; }
    /// <summary>Color del texto del ESTADO de la unidad (el fondo es DES_BACKCOLOR): la unidad se pinta con el color de su estado.</summary>
    public string? DES_FORECOLOR_ESTADO { get; set; }
    /// <summary>Unidad de pedidos por aplicación de delivery (Rappi, PedidosYa...).</summary>
    public bool FLG_DELIVERY_APP { get; set; }
    /// <summary>Nombre de la zona de la unidad.</summary>
    public string? DES_ZONIFICACION { get; set; }
}

/// <summary>Plato de la carta (catálogo de precios vigente). El precio incluye IGV.</summary>
public class PosCartaItem
{
    public int NUM_CATALOGO_PRECIOS { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public string? DES_DETALLADA { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal PRE_UNITARIO { get; set; }
    public string? COD_GRUPO_PRODUCTO { get; set; }
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? DES_FAMILIA_PRODUCTO { get; set; }
}

public class PosCuentaCabecera
{
    /// <summary>El mozo a cargo de la cuenta (COD_ENTIDAD_VENDEDOR del pedido).</summary>
    public decimal? COD_ENTIDAD_VENDEDOR { get; set; }
    public string? DES_MOZO { get; set; }
    /// <summary>Personas de la mesa / pedido (minimo 1).</summary>
    public short CAN_PERSONAS { get; set; } = 1;
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public int? NUM_PEDIDO_COMERCIAL { get; set; }
    public short COD_UNIDAD_COMERCIAL { get; set; }
    public string? DES_UNIDAD_COMERCIAL { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    /// <summary>Importe bruto (carta) de las lineas vigentes; VAL_TOTAL es el neto despues de descuentos.</summary>
    public decimal VAL_SUBTOTAL { get; set; }
    public decimal VAL_DESCUENTOS { get; set; }
    /// <summary>Descuento manual de toda la cuenta vigente ("10% · motivo").</summary>
    public string? DES_DESCUENTO_CUENTA { get; set; }
}

public class PosCuentaLinea
{
    public short NUM_SECUENCIA { get; set; }
    public short? NUM_COMANDA { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public decimal CAN_PRODUCTO { get; set; }
    public decimal PRE_UNITARIO { get; set; }
    public decimal VAL_TOTAL { get; set; }
    /// <summary>Observación de preparación para la cocina (sin cebolla, término medio...).</summary>
    public string? DES_PREPARACION { get; set; }
    public DateTime? FEC_COMANDA { get; set; }
    public short? COD_ESTADO { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    /// <summary>Color del texto del estado (el fondo es DES_BACKCOLOR).</summary>
    public string? DES_FORECOLOR { get; set; }
    /// <summary>Cantidad x precio de la carta; VAL_TOTAL es el neto (bruto - VAL_DESCUENTO).</summary>
    public decimal VAL_BRUTO { get; set; }
    public decimal VAL_DESCUENTO { get; set; }
    public decimal TAS_DESCUENTO { get; set; }
    public decimal VAL_DESCUENTO_PROMOCION { get; set; }
    public decimal VAL_DESCUENTO_MANUAL { get; set; }
    public decimal VAL_DESCUENTO_CUENTA { get; set; }
    /// <summary>Promociones aplicadas a la linea (nombres de los catalogos).</summary>
    public string? DES_PROMOCIONES { get; set; }
    /// <summary>Descuento manual vigente de la linea ("10% · motivo").</summary>
    public string? DES_DESCUENTO_MANUAL { get; set; }
    /// <summary>Opciones elegidas en la linea, en JSON: [{"COD_GRUPO_MODIFICADOR":"..","COD_MODIFICADOR":".."}] (o vacio).</summary>
    public string? MODIFICADORES { get; set; }
}

public class PosCuenta
{
    public PosCuentaCabecera Cabecera { get; set; } = new();
    public List<PosCuentaLinea> Lineas { get; set; } = new();
}

public class PosComandaLineaDto
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public decimal CAN_PRODUCTO { get; set; }
    public string? DES_PREPARACION { get; set; }
    /// <summary>Componentes de combo cambiados por otro producto de su sub familia.</summary>
    public List<PosCambioDto> Cambios { get; set; } = new();
    /// <summary>Opciones / adicionales elegidos para el plato (grupo + opcion).</summary>
    public List<PosModificadorSelDto> Modificadores { get; set; } = new();
}

/// <summary>Un componente de combo cambiado por otro producto de la misma sub familia.</summary>
public class PosCambioDto
{
    public string COD_PRODUCTO_COMBO { get; set; } = string.Empty;
    public string COD_PRODUCTO_CAMBIO { get; set; } = string.Empty;
}

/// <summary>Cambia (o quita) los cambios de una linea de combo ya registrada y aun no servida.</summary>
public class PosLineaCambiarDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    public List<PosCambioDto> Cambios { get; set; } = new();
}

/// <summary>Producto por el que se puede cambiar un componente cambiable de un combo (misma sub familia).</summary>
public class PosComboCambioOpcion
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string COD_PRODUCTO_COMBO { get; set; } = string.Empty;
    public string? DES_PRODUCTO_COMBO { get; set; }
    public string COD_PRODUCTO_ALTERNO { get; set; } = string.Empty;
    public string? DES_PRODUCTO_ALTERNO { get; set; }
}

/// <summary>Comanda = lo que se pide en un momento. La primera comanda abre la cuenta y la mesa.</summary>
public class PosComandaDto
{
    public short COD_UNIDAD_COMERCIAL { get; set; }
    /// <summary>El mozo de la comanda (entidad programada en la sucursal y turno); se guarda en COD_ENTIDAD_VENDEDOR del pedido.</summary>
    public decimal? COD_ENTIDAD_MOZO { get; set; }
    /// <summary>true: las lineas se graban Pendientes de enviar (PEN), exige mozo; false: se envian a la estacion.</summary>
    public bool GRABAR_PENDIENTE { get; set; }
    /// <summary>Personas de la cuenta al abrirla (minimo 1); vacio = no cambia (1 si es nueva).</summary>
    public short? CAN_PERSONAS { get; set; }
    public List<PosComandaLineaDto> Lineas { get; set; } = new();
}

public class PosComandaResultado
{
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_COMANDA { get; set; }
}

public class PosLineaAnularDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
}

/// <summary>Familia (categoría de la carta) con la estación que la atiende; las de una estación son las que se le asignan.</summary>
public class PosFamilia
{
    public string COD_GRUPO_PRODUCTO { get; set; } = string.Empty;
    public string COD_FAMILIA_PRODUCTO { get; set; } = string.Empty;
    public string? DES_FAMILIA_PRODUCTO { get; set; }
}

public class PosLineaEstadoDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    /// <summary>Estado nuevo: PRE, LIS, SER, ANU, PEN, ENV (las acciones validas dependen del estado actual).</summary>
    public string COD_ESTADO_ALIAS { get; set; } = string.Empty;
    /// <summary>Componente del combo (1..n); 0 = la linea completa.</summary>
    public short NUM_COMPONENTE { get; set; }
    /// <summary>Motivo de la anulacion (ESTANDAR.MOTIVOS del tipo configurado en Configuracion General > Restaurante); obligatorio al anular desde la estacion si hay un tipo configurado.</summary>
    public short? COD_MOTIVO { get; set; }
}

/// <summary>Quién puede usar el POS y con qué caja y zona: sale del usuario, su cargo y su programación de turno (cajero con caja).</summary>
public class PosSesion
{
    public bool FLG_PERMITIDO { get; set; }
    public string? DES_MOTIVO { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_NOMBRE_COMPLETO { get; set; }
    public int? COD_AREA { get; set; }
    public string? DES_AREA { get; set; }
    public int? COD_CARGO { get; set; }
    public string? DES_CARGO { get; set; }
    public string? COD_SUCURSAL { get; set; }
    /// <summary>Local (sucursal) de la programación.</summary>
    public string? DES_SUCURSAL { get; set; }
    public string? COD_ZONIFICACION { get; set; }
    public string? DES_ZONIFICACION { get; set; }
    public DateTime? FEC_TURNO { get; set; }
    public string? COD_TURNO { get; set; }
    public string? DES_TURNO { get; set; }
    /// <summary>Franja del turno.</summary>
    public TimeSpan? HOR_INICIO { get; set; }
    public TimeSpan? HOR_FINAL { get; set; }
    public string? COD_CAJA { get; set; }
    public string? DES_CAJA { get; set; }
    /// <summary>Serie de comprobantes de la caja = punto de emisión.</summary>
    public string? NUM_SERIE { get; set; }
    /// <summary>La caja del cajero está aperturada (con su saldo inicial): recién entonces se puede vender. Mientras no se cierre, se sigue vendiendo y el turno no se cierra.</summary>
    public bool FLG_CAJA_APERTURADA { get; set; }
    public decimal? VAL_SALDO_INICIAL { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    /// <summary>Saldo que se sugiere al abrir: el saldo final de la última apertura cerrada de la caja.</summary>
    public decimal VAL_SALDO_SUGERIDO { get; set; }
}

/// <summary>Plano (imagen y medidas en metros) de la zona del cajero, para dibujar sus mesas.</summary>
public class PosPlano
{
    public string? COD_SUCURSAL { get; set; }
    public string? COD_ZONIFICACION { get; set; }
    public string? DES_ZONIFICACION { get; set; }
    public decimal? VAL_ANCHO_METROS { get; set; }
    public decimal? VAL_LARGO_METROS { get; set; }
    public byte[]? IMG_PLANO { get; set; }
}

/// <summary>Familia de la carta con su imagen y colores (ESTANDAR.FAMILIAS_PRODUCTO), para los filtros de la carta.</summary>
public class PosFamiliaVista
{
    public string COD_GRUPO_PRODUCTO { get; set; } = string.Empty;
    public string COD_FAMILIA_PRODUCTO { get; set; } = string.Empty;
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public byte[]? IMG_PICTURE { get; set; }
}

/// <summary>Medio de pago que se puede usar para cobrar en el POS (COMERCIAL.FORMAS_PAGO sin letras, detracciones, notas de crédito ni cheques).</summary>
public class PosFormaPago
{
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public bool FLG_EFECTIVO { get; set; }
    public bool FLG_TARJETA { get; set; }
    public bool FLG_BILLETERA_ELECTRONICA { get; set; }
    public bool FLG_TRANSFERENCIA { get; set; }
    public bool FLG_DEPOSITO { get; set; }
    public bool FLG_POS { get; set; }
    public byte[]? IMG_ICONO { get; set; }
    /// <summary>Cadena del QR del comercio (EMV) para el QR dinamico de las billeteras.</summary>
    public string? DES_QR_PLANTILLA { get; set; }
}

/// <summary>Un medio de pago del cobro: VAL_IMPORTE es lo que paga de la cuenta; VAL_RECIBIDO (opcional, solo efectivo) lo que entrega el cliente: la diferencia es el vuelto.</summary>
public class PosCobroPagoDto
{
    public short COD_FORMA_PAGO { get; set; }
    public decimal VAL_IMPORTE { get; set; }
    public decimal? VAL_RECIBIDO { get; set; }
    public string? DES_REFERENCIA { get; set; }
}

public class PosCobrarDto
{
    public short COD_UNIDAD_COMERCIAL { get; set; }
    public List<PosCobroPagoDto> Pagos { get; set; } = new();
    /// <summary>BLETA (boleta), FCTRA (factura) o vacio (ticket sin comprobante).</summary>
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public decimal? COD_ENTIDAD_CLIENTE { get; set; }
    /// <summary>Propina de mozo (opcional): se inserta en el pedido como una linea aparte; los pagos deben sumar consumo + propina.</summary>
    public decimal? VAL_PROPINA { get; set; }
    /// <summary>Solo boleta: al imprimirla, en vez del detalle sale una sola linea "POR CONSUMO" con el total.</summary>
    public bool FLG_POR_CONSUMO { get; set; }
}

public class PosCobroPagoResultado
{
    public short NUM_SECUENCIA { get; set; }
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public decimal VAL_IMPORTE { get; set; }
    public decimal VAL_RECIBIDO { get; set; }
    public decimal VAL_VUELTO { get; set; }
    public string? DES_REFERENCIA { get; set; }
}

public class PosCobroResultado
{
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    /// <summary>Consumo + propina.</summary>
    public decimal VAL_TOTAL { get; set; }
    public decimal VAL_CONSUMO { get; set; }
    public decimal VAL_PROPINA { get; set; }
    /// <summary>Comprobante emitido al cobrar (FINANZAS.COMPROBANTES_PAGO): registro y numero (B002-00000001).</summary>
    public decimal? NUM_REGISTRO_COMPROBANTE { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public decimal VAL_RECIBIDO { get; set; }
    public decimal VAL_VUELTO { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? DES_COMPROBANTE { get; set; }
    public decimal? COD_ENTIDAD_CLIENTE { get; set; }
    public string? DES_CLIENTE { get; set; }
    public string? NUM_DOCUMENTO_CLIENTE { get; set; }
    public List<PosCobroPagoResultado> Pagos { get; set; } = new();
}

public class PosCobroReabrirDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
}

/// <summary>Componente de un combo de la carta (su composición).</summary>
public class PosComboItem
{
    public int NUM_CATALOGO_PRECIOS { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? COD_PRODUCTO_COMBO { get; set; }
    public string? DES_PRODUCTO_COMBO { get; set; }
    public decimal CAN_PRODUCTO_COMBO { get; set; }
    /// <summary>El componente se puede cambiar por otro producto de su sub familia.</summary>
    public bool FLG_CAMBIO { get; set; }
}

/// <summary>Resultado de leer un código de barras / RFID: el plato de la carta y por dónde se reconoció (CODIGO, SKU, RFID).</summary>
public class PosEscaneo
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_ORIGEN { get; set; }
}

/// <summary>Línea de la cuenta abierta de una mesa (para la ficha al pasar el mouse por la mesa).</summary>
public class PosContenidoMesa
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    public short? NUM_COMANDA { get; set; }
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public decimal CAN_PRODUCTO { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; }
}

public class PosAperturaCajaDto
{
    /// <summary>Saldo con el que arranca la caja (efectivo de apertura).</summary>
    public decimal VAL_SALDO_INICIAL { get; set; }
}

/// <summary>Icono (imagen) de un tipo de unidad comercial; las unidades lo muestran en el POS.</summary>
public class PosTipoUnidadIcono
{
    public string COD_TIPO_UNIDAD_COMERCIAL { get; set; } = "";
    public byte[]? IMG_PICTURE { get; set; }
}

/// <summary>Descuento manual en la cuenta: COD_TIPO = P (porcentaje), M (monto) o Q (quitar). Sin NUM_SECUENCIA es de toda la cuenta.
/// Si pasa del limite sin autorizacion, la respuesta pide autorizador (ESTADO = AUTORIZACION): se repite con el usuario y la clave de un supervisor.</summary>
public class PosDescuentoDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short? NUM_SECUENCIA { get; set; }
    public string COD_TIPO { get; set; } = "P";
    public decimal? VAL_VALOR { get; set; }
    public string? DES_MOTIVO { get; set; }
    public string? AUTORIZA_USUARIO { get; set; }
    public string? AUTORIZA_CLAVE { get; set; }
}

public class PosDescuentoResultado
{
    /// <summary>OK, o AUTORIZACION cuando necesita la autorizacion de un supervisor (no se cambio nada).</summary>
    public string ESTADO { get; set; } = "OK";
    public string? MENSAJE { get; set; }
    public decimal? TAS_SOLICITADA { get; set; }
    public decimal? VAL_LIMITE { get; set; }
    public decimal? VAL_TOTAL { get; set; }
    public decimal? VAL_DESCUENTOS { get; set; }
}

// ───────────── modificadores del POS (script 250) ─────────────
/// <summary>Una opcion elegida: el grupo y la opcion.</summary>
public class PosModificadorSelDto
{
    public string COD_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public string COD_MODIFICADOR { get; set; } = string.Empty;
}

/// <summary>Una opcion que se ofrece a un plato de la carta, con los datos de su grupo (minimo / maximo) y su recargo.</summary>
public class PosModificadorOpcion
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string COD_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public string? DES_GRUPO_MODIFICADOR { get; set; }
    public byte NUM_MINIMO { get; set; }
    public byte NUM_MAXIMO { get; set; } = 1;
    public string COD_MODIFICADOR { get; set; } = string.Empty;
    public string? DES_MODIFICADOR { get; set; }
    public decimal VAL_PRECIO { get; set; }
    public bool FLG_DEFECTO { get; set; }
}

public class PosObservacionRapida
{
    public int NUM_OBSERVACION { get; set; }
    public string DES_OBSERVACION { get; set; } = string.Empty;
}

/// <summary>Cambia las opciones de una linea ya registrada (mientras no este servida ni anulada).</summary>
public class PosLineaModificadoresDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    public List<PosModificadorSelDto> Modificadores { get; set; } = new();
}

public class PosModGrupo
{
    public string COD_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public string DES_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public byte NUM_MINIMO { get; set; }
    public byte NUM_MAXIMO { get; set; } = 1;
    public short NUM_ORDEN { get; set; }
    public bool FLG_ACTIVO { get; set; } = true;
}

public class PosModOpcion
{
    public string COD_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public string COD_MODIFICADOR { get; set; } = string.Empty;
    public string DES_MODIFICADOR { get; set; } = string.Empty;
    public decimal VAL_PRECIO { get; set; }
    public bool FLG_DEFECTO { get; set; }
    public short NUM_ORDEN { get; set; }
    public bool FLG_ACTIVO { get; set; } = true;
    /// <summary>Producto de la opcion: su PRECIO viene del catalogo (carta) y su cantidad/unidad descargan el stock al servir.</summary>
    public string? COD_PRODUCTO_CONSUMO { get; set; }
    public string? DES_PRODUCTO { get; set; }
    public decimal? CAN_CONSUMO { get; set; }
    public string? COD_UNIDAD_MEDIDA { get; set; }
    /// <summary>Precio del producto en el catalogo (carta); se cobra cuando VAL_PRECIO es 0.</summary>
    public decimal? PRE_CATALOGO { get; set; }
}

public class PosModAsignacion
{
    public int NUM_ASIGNACION { get; set; }
    public string COD_GRUPO_MODIFICADOR { get; set; } = string.Empty;
    public string? COD_GRUPO_PRODUCTO { get; set; }
    public string? COD_FAMILIA_PRODUCTO { get; set; }
    public string? COD_SUB_FAMILIA_PRODUCTO { get; set; }
    public string? COD_PRODUCTO { get; set; }
    public string? DES_ALCANCE { get; set; }
}

public class PosModObservacion
{
    public int NUM_OBSERVACION { get; set; }
    public string DES_OBSERVACION { get; set; } = string.Empty;
    public short NUM_ORDEN { get; set; }
    public bool FLG_ACTIVO { get; set; } = true;
}

/// <summary>Toda la configuracion de modificadores (pantalla de configuracion): se lee y se guarda completa.</summary>
public class PosModConfig
{
    public List<PosModGrupo> Grupos { get; set; } = new();
    public List<PosModOpcion> Opciones { get; set; } = new();
    public List<PosModAsignacion> Asignaciones { get; set; } = new();
    public List<PosModObservacion> Observaciones { get; set; } = new();
}

public class PosModConfigGuardado
{
    public int GRUPOS { get; set; }
    public int OPCIONES { get; set; }
    public int ASIGNACIONES { get; set; }
    public int OBSERVACIONES { get; set; }
}

/// <summary>Lo que dice el sistema para el turno del cajero: saldo inicial, efectivo cobrado, otros movimientos de la caja y lo esperado en el cajon.</summary>
public class PosArqueoResumen
{
    public string COD_CAJA { get; set; } = "";
    public string? DES_CAJA { get; set; }
    public DateTime FEC_CIERRE { get; set; }
    public string COD_TURNO { get; set; } = "";
    public string? DES_TURNO { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    public decimal VAL_SALDO_INICIAL { get; set; }
    public decimal VAL_EFECTIVO_COBRADO { get; set; }
    public decimal VAL_OTROS_INGRESOS { get; set; }
    public decimal VAL_OTRAS_SALIDAS { get; set; }
    public decimal VAL_ESPERADO { get; set; }
    public int NUM_CUENTAS_ABIERTAS { get; set; }
    public int NUM_COBROS { get; set; }
    public decimal VAL_TOTAL_COBRADO { get; set; }
}

/// <summary>Total cobrado en el turno por medio de pago (el efectivo entra al cajon; los demas se comparan con lo que declara el cajero).</summary>
public class PosArqueoMedio
{
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public bool FLG_EFECTIVO { get; set; }
    public int CAN_COBROS { get; set; }
    public decimal VAL_SISTEMA { get; set; }
    public decimal? VAL_DECLARADO { get; set; }
    public decimal? VAL_DIFERENCIA { get; set; }
}

public class PosArqueo
{
    public PosArqueoResumen Resumen { get; set; } = new();
    public List<PosArqueoMedio> Medios { get; set; } = new();
}

/// <summary>Un billete o moneda contado: denominacion y cantidad.</summary>
public class PosConteoItem
{
    public decimal VAL { get; set; }
    public int CAN { get; set; }
}

public class PosDeclaradoMedio
{
    public short COD_FORMA_PAGO { get; set; }
    public decimal VAL_DECLARADO { get; set; }
}

public class PosCierreCajaDto
{
    /// <summary>Efectivo que el cajero conto en el cajon.</summary>
    public decimal VAL_CONTADO { get; set; }
    public List<PosConteoItem> CONTEO { get; set; } = new();
    public List<PosDeclaradoMedio> DECLARADOS { get; set; } = new();
    /// <summary>Obligatorio si lo contado no coincide con lo esperado.</summary>
    public string? DES_OBSERVACION { get; set; }
}

public class PosCierreCajaResultado
{
    public int NUM_ARQUEO { get; set; }
    public decimal VAL_ESPERADO { get; set; }
    public decimal VAL_CONTADO { get; set; }
    public decimal VAL_DIFERENCIA { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public decimal? NUM_OPERACION { get; set; }
    public string COD_CAJA { get; set; } = "";
    public DateTime FEC_CIERRE { get; set; }
    public string COD_TURNO { get; set; } = "";
}

/// <summary>Un arqueo guardado (cabecera + detalle por medio de pago).</summary>
public class PosArqueoGuardado
{
    public int NUM_ARQUEO { get; set; }
    public string? COD_CAJA { get; set; }
    public string? DES_CAJA { get; set; }
    public DateTime FEC_CIERRE { get; set; }
    public string? COD_TURNO { get; set; }
    public string? DES_TURNO { get; set; }
    public decimal? COD_ENTIDAD_CAJERO { get; set; }
    public string? DES_CAJERO { get; set; }
    public DateTime? FEC_APERTURA { get; set; }
    public DateTime FEC_ARQUEO { get; set; }
    public decimal VAL_SALDO_INICIAL { get; set; }
    public decimal VAL_EFECTIVO_COBRADO { get; set; }
    public decimal VAL_OTROS_INGRESOS { get; set; }
    public decimal VAL_OTRAS_SALIDAS { get; set; }
    public decimal VAL_ESPERADO { get; set; }
    public decimal VAL_CONTADO { get; set; }
    public decimal VAL_DIFERENCIA { get; set; }
    public decimal? VAL_SALDO_FINAL { get; set; }
    public decimal? NUM_OPERACION { get; set; }
    public string? DES_CONTEO { get; set; }
    public string? DES_OBSERVACION { get; set; }
    public List<PosArqueoMedio> Medios { get; set; } = new();
}

/// <summary>Un cliente (persona o empresa) para el comprobante del cobro.</summary>
public class PosCliente
{
    public decimal COD_ENTIDAD { get; set; }
    public string? DES_NOMBRE_COMPLETO { get; set; }
    public string? COD_TIPO_DOCUMENTO_IDENTIDAD { get; set; }
    public string? DES_TIPO_DOCUMENTO { get; set; }
    public string? NUM_DOCUMENTO_IDENTIDAD { get; set; }
    public bool FLG_CLIENTE { get; set; }
    /// <summary>Al registrar: el documento ya estaba registrado y se devolvio a esa persona (no se creo otra).</summary>
    public bool FLG_EXISTENTE { get; set; }
}

public class PosClienteGuardarDto
{
    /// <summary>1 = DNI, 2 = RUC, 3 = carnet de extranjeria, 4 = pasaporte...</summary>
    public string COD_TIPO_DOCUMENTO_IDENTIDAD { get; set; } = "1";
    public string NUM_DOCUMENTO_IDENTIDAD { get; set; } = "";
    public string? DES_NOMBRE_COMPLETO { get; set; }
}

/// <summary>Un proceso de las zonas del local (sub pestana de Preparacion) con lo que tiene pendiente.</summary>
public class PosPreparacionProceso
{
    public string COD_PROCESO { get; set; } = "";
    public string? DES_PROCESO { get; set; }
    public int NUM_ENVIADAS { get; set; }
    public int NUM_EN_PREPARACION { get; set; }
    public int NUM_LISTAS { get; set; }
    /// <summary>Cada cuantos segundos se actualiza el tablero de este proceso.</summary>
    public int NUM_SEGUNDOS_ACTUALIZA { get; set; } = 20;
    /// <summary>Desde cuantos minutos de espera la linea pasa a ambar.</summary>
    public int NUM_MIN_AMBAR { get; set; } = 10;
    /// <summary>Desde cuantos minutos de espera la linea pasa a rojo.</summary>
    public int NUM_MIN_ROJO { get; set; } = 20;
}

/// <summary>Configuracion del tablero de un proceso (Cocina, Bar...).</summary>
public class PosPreparacionConfigDto
{
    public string COD_PROCESO { get; set; } = "";
    public int NUM_SEGUNDOS_ACTUALIZA { get; set; } = 20;
    public int NUM_MIN_AMBAR { get; set; } = 10;
    public int NUM_MIN_ROJO { get; set; } = 20;
}

/// <summary>Una linea de comanda en el tablero de un proceso (enviada, en preparacion o lista).</summary>
public class PosPreparacionLinea
{
    /// <summary>El mozo de la comanda.</summary>
    public string? DES_MOZO { get; set; }
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    /// <summary>Componente del combo que se produce (1..n); 0 = la linea completa (plato simple).</summary>
    public short NUM_COMPONENTE { get; set; }
    /// <summary>El combo del que viene el componente.</summary>
    public string? DES_PRODUCTO_COMBO { get; set; }
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public string? DES_UNIDAD_COMERCIAL { get; set; }
    public string COD_PRODUCTO { get; set; } = "";
    public string? DES_PRODUCTO { get; set; }
    public decimal CAN_PRODUCTO { get; set; }
    public string? DES_PREPARACION { get; set; }
    public string? DES_MODIFICADORES { get; set; }
    public int? NUM_COMANDA { get; set; }
    public DateTime? FEC_COMANDA { get; set; }
    public DateTime? FEC_INICIO_PREPARACION { get; set; }
    public DateTime? FEC_LISTA { get; set; }
    /// <summary>ENV enviada, PRE en preparacion, LIS lista.</summary>
    public string COD_ESTADO_ALIAS { get; set; } = "ENV";
    public int NUM_MINUTOS { get; set; }
    /// <summary>Lead time del producto (minutos): define su demora; null = se usan los minutos ambar/rojo del proceso.</summary>
    public int? NUM_LEAD_TIME_MINUTOS { get; set; }
    /// <summary>Motivo con que se anulo la linea o el componente (solo en Anuladas).</summary>
    public string? DES_MOTIVO { get; set; }
}

/// <summary>Familia de la carta sin proceso: sus lineas no salen en ninguna sub pestana de Preparacion.</summary>
public class PosFamiliaSinProceso
{
    public string COD_GRUPO_PRODUCTO { get; set; } = "";
    public string COD_FAMILIA_PRODUCTO { get; set; } = "";
    public string? DES_FAMILIA_PRODUCTO { get; set; }
    public int NUM_PRODUCTOS { get; set; }
    public int NUM_LINEAS_ESPERAN { get; set; }
}

/// <summary>Una cuenta cobrada en el turno: lo ya emitido y cobrado.</summary>
public class PosFacturacionFila
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public string? DES_UNIDAD_COMERCIAL { get; set; }
    public string? COD_TIPO_COMPROBANTE_PAGO { get; set; }
    public string? DES_COMPROBANTE { get; set; }
    public decimal? COD_ENTIDAD { get; set; }
    public string? DES_CLIENTE { get; set; }
    public decimal VAL_TOTAL { get; set; }
    public decimal VAL_CONSUMO { get; set; }
    public decimal VAL_PROPINA { get; set; }
    public decimal VAL_COBRADO { get; set; }
    public string? DES_FORMAS_PAGO { get; set; }
    public DateTime? FEC_COBRO { get; set; }
    public decimal? NUM_REGISTRO_COMPROBANTE { get; set; }
    public string? NUM_COMPROBANTE_PAGO { get; set; }
    public bool FLG_EMITIDO { get; set; }
    /// <summary>Estado del comprobante: EMI emitido, ACE aceptado por SUNAT, REC rechazado.</summary>
    public string? COD_ESTADO_ALIAS { get; set; }
    public short? COD_COMPROBANTE_PAGO_SUNAT { get; set; }
    /// <summary>Las boletas no se envian una a una: van por el resumen diario.</summary>
    public bool FLG_BOLETA { get; set; }
    /// <summary>Ultima respuesta de SUNAT: ACE / REC / ERR.</summary>
    public string? COD_RESULTADO_SUNAT { get; set; }
    public string? COD_RESPUESTA_SUNAT { get; set; }
    public string? DES_RESPUESTA_SUNAT { get; set; }
}

public class PosSunatResultado { public string Resultado { get; set; } = ""; public string? Codigo { get; set; } public string? Descripcion { get; set; } public string? Ticket { get; set; } public int? NUM_RESUMEN { get; set; } }
public class PosSunatPendientes { public int Enviados { get; set; } public int Aceptados { get; set; } public int Rechazados { get; set; } public int Errores { get; set; } public List<string> Detalle { get; set; } = new(); }

/// <summary>Una denominacion del billetaje de una moneda (COMERCIAL.BILLETAJE): BIL = billete, MON = moneda.</summary>
public class PosBilletaje
{
    public string COD_MONEDA { get; set; } = "PEN";
    public decimal VAL_DENOMINACION { get; set; }
    public string COD_TIPO { get; set; } = "BIL";
    /// <summary>Imagen del billete o la moneda (opcional); el POS la muestra en el cobro en efectivo.</summary>
    public byte[]? IMG_DENOMINACION { get; set; }
}

/// <summary>Una denominacion en el mantenimiento del billetaje (sin la imagen, para que la lista sea liviana).</summary>
public class PosBilletajeMant
{
    public string COD_MONEDA { get; set; } = "PEN";
    public decimal VAL_DENOMINACION { get; set; }
    public string COD_TIPO { get; set; } = "BIL";
    public bool FLG_ACTIVO { get; set; } = true;
    public bool TIENE_IMAGEN { get; set; }
}

public class PosBilletajeGuardarDto
{
    public string COD_MONEDA { get; set; } = "PEN";
    public decimal VAL_DENOMINACION { get; set; }
    public string COD_TIPO { get; set; } = "BIL";
    public bool FLG_ACTIVO { get; set; } = true;
    public byte[]? IMG_DENOMINACION { get; set; }
    /// <summary>true: se graba IMG_DENOMINACION (null la quita); false: la imagen no se toca.</summary>
    public bool CAMBIA_IMAGEN { get; set; }
}

/// <summary>Pasa lineas de la cuenta de una mesa a la de otra (dividir) o todas (unir). Lineas vacia = todas las lineas.</summary>
public class PosCuentaMoverDto
{
    public short COD_UNIDAD_ORIGEN { get; set; }
    public short COD_UNIDAD_DESTINO { get; set; }
    /// <summary>Vacia = pasar TODAS las lineas (unir las cuentas).</summary>
    public List<PosCuentaMoverLinea> Lineas { get; set; } = new();
}

public class PosCuentaMoverLinea
{
    public short NUM_SECUENCIA { get; set; }
    /// <summary>Cantidad a pasar; sin valor = la linea entera. Menor que la de la linea = divide la linea.</summary>
    public decimal? CAN_PRODUCTO { get; set; }
}

public class PosCuentaMoverResultado
{
    public int NUM_PEDIDO_DESTINO { get; set; }
    public string? COD_CLASE_OPERACION { get; set; }
    public string? COD_TIPO_OPERACION { get; set; }
}

/// <summary>Tipo de medio de contacto que ofrece el POS (correo, celular, telefono fijo, whatsapp).</summary>
public class PosTipoContacto
{
    public string COD_TIPO_MEDIO_CONTACTO { get; set; } = "";
    public string? DES_TIPO_MEDIO_CONTACTO { get; set; }
    public bool FLG_CORREO { get; set; }
    public bool FLG_TELEFONO { get; set; }
}

/// <summary>Un contacto del cliente (COMERCIAL.ENTIDADES_TIPOS_MEDIO_CONTACTO).</summary>
public class PosContacto
{
    public int NUM_SECUENCIA { get; set; }
    public string COD_TIPO_MEDIO_CONTACTO { get; set; } = "";
    public string? DES_TIPO_MEDIO_CONTACTO { get; set; }
    public string? DAT_TIPO_MEDIO_CONTACTO { get; set; }
}

/// <summary>Deja al cliente con estos contactos (correo, celular...): agrega los nuevos y quita los de esos tipos que ya no estan.</summary>
public class PosContactosGuardarDto
{
    public List<PosContacto> Contactos { get; set; } = new();
}

/// <summary>Un mozo programado en la sucursal y el turno del cajero.</summary>
public class PosMozo
{
    public decimal COD_ENTIDAD { get; set; }
    public string? DES_NOMBRE_COMPLETO { get; set; }
}

/// <summary>El producto de servicio de la propina de mozo (Configuracion General > Restaurante). Sin producto, el POS no ofrece propina.</summary>
public class PosPropinaConfig
{
    public string? COD_PRODUCTO { get; set; }
    public string? DES_PRODUCTO { get; set; }
}

/// <summary>Estado de linea que un usuario puede ver en el tablero de preparacion (segun sus cargos).</summary>
public class PosEstadoVisible
{
    public string COD_ESTADO_ALIAS { get; set; } = string.Empty;
    public string? DES_ESTADO { get; set; }
    public int NUM_ORDEN { get; set; }
    /// <summary>Colores del estado (ESTANDAR.ESTADOS) para la ficha del panel.</summary>
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

public class PosCargoEstadoCargo { public int COD_CARGO { get; set; } public string DES_CARGO { get; set; } = string.Empty; }
public class PosCargoEstadoProceso { public string COD_PROCESO { get; set; } = string.Empty; public string DES_PROCESO { get; set; } = string.Empty; }
public class PosCargoEstadoAsignacion { public int COD_CARGO { get; set; } public string COD_PROCESO { get; set; } = string.Empty; public string COD_ESTADO_ALIAS { get; set; } = string.Empty; }
/// <summary>Que procesos y estados ve cada cargo en el POS (COMERCIAL.POS_CARGOS_ESTADOS).</summary>
public class PosCargosEstadosConfig
{
    public List<PosCargoEstadoCargo> Cargos { get; set; } = new();
    public List<PosCargoEstadoProceso> Procesos { get; set; } = new();
    public List<PosEstadoVisible> Estados { get; set; } = new();
    public List<PosCargoEstadoAsignacion> Asignaciones { get; set; } = new();
}

/// <summary>Un motivo para anular un pedido desde la estacion (del tipo de motivo configurado).</summary>
public class PosMotivoAnulacion
{
    public short COD_TIPO_MOTIVO { get; set; }
    public short COD_MOTIVO { get; set; }
    public string DES_MOTIVO { get; set; } = string.Empty;
    public bool FLG_EXPLICAR { get; set; }
}

/// <summary>Agrega una observacion a una linea desde la estacion (panel En preparacion).</summary>
public class PosLineaObservacionDto
{
    public string COD_CLASE_OPERACION { get; set; } = "PEDBN";
    public string COD_TIPO_OPERACION { get; set; } = "RESTA";
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public short NUM_SECUENCIA { get; set; }
    public string DES_OBSERVACION { get; set; } = string.Empty;
}

/// <summary>A que cuenta bancaria va una forma de pago en una sucursal (COMERCIAL.POS_FORMAS_PAGO_CUENTAS).</summary>
public class PosFormaCuenta
{
    public string COD_SUCURSAL { get; set; } = string.Empty;
    public string? DES_SUCURSAL { get; set; }
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public string COD_BANCO { get; set; } = string.Empty;
    public string? DES_BANCO { get; set; }
    public string NUM_CUENTA_BANCARIA { get; set; } = string.Empty;
}

/// <summary>Una cuenta bancaria habilitada para elegir.</summary>
public class PosFormaCuentaCuenta
{
    public string COD_BANCO { get; set; } = string.Empty;
    public string? DES_BANCO { get; set; }
    public string NUM_CUENTA_BANCARIA { get; set; } = string.Empty;
    public string? COD_MONEDA { get; set; }
}

/// <summary>Un tramo de la tarifa de delivery por distancia: (desde, hasta] km; costo fijo + costo por km adicional sobre el inicio del tramo. COD_SUCURSAL vacio = tarifa general.</summary>
public class PosDeliveryTarifa
{
    public int NUM_TARIFA { get; set; }
    public string? COD_SUCURSAL { get; set; }
    public decimal NUM_KM_DESDE { get; set; }
    public decimal? NUM_KM_HASTA { get; set; }
    public decimal VAL_COSTO { get; set; }
    public decimal? VAL_COSTO_KM_ADICIONAL { get; set; }
}

public class PosDeliveryTarifasDto
{
    /// <summary>Sucursal de los tramos; null = tarifa general.</summary>
    public string? COD_SUCURSAL { get; set; }
    public List<PosDeliveryTarifa> Tramos { get; set; } = new();
}

public class PosDeliveryAplicarDto
{
    public short COD_UNIDAD_COMERCIAL { get; set; }
    /// <summary>Distancia en km; 0 o vacio quita el costo de delivery del pedido.</summary>
    public decimal? NUM_KM { get; set; }
    /// <summary>Ubicacion de entrega en el mapa; sin NUM_KM la distancia se calcula desde la sucursal (linea recta x factor de recorrido).</summary>
    public decimal? NUM_LATITUD { get; set; }
    public decimal? NUM_LONGITUD { get; set; }
    public string? DES_DIRECCION { get; set; }
    /// <summary>true: quita la ubicacion, el kilometraje y la linea de delivery del pedido.</summary>
    public bool QUITAR { get; set; }
}

/// <summary>Lo grabado del pedido de delivery (ubicacion de entrega, km) y el origen (coordenadas de la sucursal) con el factor de recorrido.</summary>
public class PosDeliveryUbicacion
{
    public int? NUM_PEDIDO_COMERCIAL { get; set; }
    public decimal? NUM_LATITUD_ENTREGA { get; set; }
    public decimal? NUM_LONGITUD_ENTREGA { get; set; }
    public string? DES_DIRECCION_ENTREGA { get; set; }
    public decimal? NUM_DISTANCIA_KM { get; set; }
    public decimal? NUM_LATITUD_ORIGEN { get; set; }
    public decimal? NUM_LONGITUD_ORIGEN { get; set; }
    public string? DES_SUCURSAL { get; set; }
    public decimal NUM_FACTOR_RECORRIDO { get; set; } = 1.3m;
}

public class PosDeliveryResultado
{
    public int NUM_PEDIDO_COMERCIAL { get; set; }
    public decimal? NUM_DISTANCIA_KM { get; set; }
    public decimal VAL_COSTO { get; set; }
}

/// <summary>Dashboard de ventas del POS: los 9 conjuntos de resultados de PROC_COMERCIAL_POS_DASHBOARD.</summary>
public class PosDashboard
{
    public List<PosDashKpi> Kpis { get; set; } = new();
    public List<PosDashDiaTurno> DiasTurnos { get; set; } = new();
    public List<PosDashHora> Horas { get; set; } = new();
    public List<PosDashGrupo> Grupos { get; set; } = new();
    public List<PosDashFormaPago> FormasPago { get; set; } = new();
    public List<PosDashMozo> Mozos { get; set; } = new();
    public List<PosDashPropinaDia> PropinasDia { get; set; } = new();
    public List<PosDashTipo> Tipos { get; set; } = new();
    public List<PosDashTurno> Turnos { get; set; } = new();
}
/// <summary>PERIODO 1 = el pedido, 2 = el periodo anterior de igual duracion.</summary>
public class PosDashKpi { public byte PERIODO { get; set; } public decimal VENTAS { get; set; } public int PEDIDOS { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS_CON_PROPINA { get; set; } public int PERSONAS { get; set; } public decimal VENTAS_DELIVERY_LLEVAR { get; set; } public decimal COSTO_DELIVERY { get; set; } public int DIAS { get; set; } }
public class PosDashDiaTurno { public DateTime FEC { get; set; } public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public decimal VENTAS { get; set; } public int PEDIDOS { get; set; } public int PERSONAS { get; set; } }
public class PosDashHora { public int HORA { get; set; } public decimal VENTAS_PERIODO { get; set; } public decimal VENTAS_ULTIMO_DIA { get; set; } public int PEDIDOS { get; set; } }
public class PosDashGrupo { public string? COD_GRUPO_PRODUCTO { get; set; } public string? DES_GRUPO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? DES_FAMILIA { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? DES_SUB_FAMILIA { get; set; } public decimal UNIDADES { get; set; } public decimal IMPORTE { get; set; } }
public class PosDashFormaPago { public short COD_FORMA_PAGO { get; set; } public string? DES_FORMA_PAGO { get; set; } public decimal IMPORTE { get; set; } public int COBROS { get; set; } }
public class PosDashMozo { public decimal? COD_ENTIDAD { get; set; } public string? DES_MOZO { get; set; } public int PEDIDOS { get; set; } public int PERSONAS { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } }
public class PosDashPropinaDia { public DateTime FEC { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS_CON_PROPINA { get; set; } public int PEDIDOS { get; set; } }
public class PosDashTipo { public string? TIPO { get; set; } public int PEDIDOS { get; set; } public int PERSONAS { get; set; } public decimal VENTAS { get; set; } public decimal? KM_PROMEDIO { get; set; } public decimal COSTO_DELIVERY { get; set; } }
public class PosDashTurno { public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public TimeSpan HOR_INICIO { get; set; } public TimeSpan HOR_FINAL { get; set; } }

public class PosPersonasDto { public short CAN_PERSONAS { get; set; } = 1; }
// ===== Envio de efectivo a otra caja / deposito al banco (311) =====
public class PosEnvioCaja { public string COD_CAJA { get; set; } = ""; public string? DES_CAJA { get; set; } public decimal VAL_DISPONIBLE { get; set; } public string COD_MONEDA { get; set; } = "PEN"; }
public class PosEnvioCajaDestino { public string COD_CAJA { get; set; } = ""; public string? DES_CAJA { get; set; } }
public class PosEnvioCuentaDestino { public string COD_BANCO { get; set; } = ""; public string NUM_CUENTA_BANCARIA { get; set; } = ""; public string? DES_BANCO { get; set; } public string? COD_MONEDA { get; set; } }
public class PosEnvioPorRecibir { public int NUM_ENVIO { get; set; } public string COD_CAJA_ORIGEN { get; set; } = ""; public string? DES_CAJA_ORIGEN { get; set; } public decimal VAL_IMPORTE { get; set; } public string? DES_MOTIVO { get; set; } public DateTime FEC_REGISTRO { get; set; } }
public class PosEnvioMovimiento
{
    public int NUM_ENVIO { get; set; } public DateTime FEC_REGISTRO { get; set; } public bool FLG_ENVIADO { get; set; }
    public string COD_CAJA_ORIGEN { get; set; } = ""; public string? COD_CAJA_DESTINO { get; set; } public string? DES_DESTINO { get; set; }
    public decimal VAL_IMPORTE { get; set; } public string? DES_MOTIVO { get; set; } public string COD_ESTADO_ALIAS { get; set; } = ""; public string? DES_MOTIVO_RESPUESTA { get; set; }
}
public class PosEnvioDatos
{
    public PosEnvioCaja Caja { get; set; } = new();
    public List<PosEnvioCajaDestino> Cajas { get; set; } = new();
    public List<PosEnvioCuentaDestino> Cuentas { get; set; } = new();
    public List<PosEnvioPorRecibir> PorRecibir { get; set; } = new();
    public List<PosEnvioMovimiento> Movimientos { get; set; } = new();
}
public class PosEnvioDto { public string? COD_CAJA_DESTINO { get; set; } public string? COD_BANCO_DESTINO { get; set; } public string? NUM_CUENTA_BANCARIA_DESTINO { get; set; } public decimal VAL_IMPORTE { get; set; } public string? DES_MOTIVO { get; set; } }
public class PosEnvioRespuestaDto { public string? DES_MOTIVO { get; set; } }

// ===== Productos vendidos (324) =====
public class PosProductosFiltro
{
    public string? Sucursal { get; set; } public DateTime? Desde { get; set; } public DateTime? Hasta { get; set; } public string? Turno { get; set; } public int HorDesde { get; set; } = 0; public int HorHasta { get; set; } = 23;
    public string? Moneda { get; set; } public string? Tipo { get; set; } public string? Grupo { get; set; } public string? Familia { get; set; } public string? Subfamilia { get; set; }
}
public class PosVentasPorProducto
{
    public List<PosPvTotal> Totales { get; set; } = new(); public List<PosPvDiaTurno> DiasTurnos { get; set; } = new(); public List<PosPvHora> Horas { get; set; } = new();
    public List<PosPvGrupo> Grupos { get; set; } = new(); public List<PosPvProducto> Productos { get; set; } = new(); public List<PosDashTurno> Turnos { get; set; } = new();
}
/// <summary>PERIODO 1 = el pedido, 2 = el periodo anterior de igual duracion.</summary>
public class PosPvTotal { public byte PERIODO { get; set; } public decimal IMPORTE { get; set; } public decimal UNIDADES { get; set; } public int PRODUCTOS { get; set; } public int PEDIDOS { get; set; } public int DIAS { get; set; } }
public class PosPvDiaTurno { public DateTime FEC { get; set; } public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public decimal UNIDADES { get; set; } public decimal IMPORTE { get; set; } }
public class PosPvHora { public int HORA { get; set; } public decimal UNIDADES { get; set; } public decimal IMPORTE { get; set; } public decimal IMPORTE_PROMEDIO_DIA { get; set; } }
public class PosPvGrupo
{
    public string? COD_GRUPO_PRODUCTO { get; set; } public string? DES_GRUPO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? DES_FAMILIA { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? DES_SUB_FAMILIA { get; set; }
    public decimal UNIDADES { get; set; } public decimal IMPORTE { get; set; } public decimal UNIDADES_ANTERIOR { get; set; } public decimal IMPORTE_ANTERIOR { get; set; }
}
public class PosPvProducto
{
    public string COD_PRODUCTO { get; set; } = ""; public string? DES_PRODUCTO { get; set; }
    public string? COD_GRUPO_PRODUCTO { get; set; } public string? DES_GRUPO { get; set; } public string? COD_FAMILIA_PRODUCTO { get; set; } public string? DES_FAMILIA { get; set; } public string? COD_SUB_FAMILIA_PRODUCTO { get; set; } public string? DES_SUB_FAMILIA { get; set; }
    public decimal UNIDADES { get; set; } public decimal IMPORTE { get; set; } public int PEDIDOS { get; set; } public decimal? PRECIO_PROMEDIO { get; set; } public decimal UNIDADES_ANTERIOR { get; set; } public decimal IMPORTE_ANTERIOR { get; set; }
}

// ===== Ventas y propinas por mozo y tipo de unidad comercial (326) =====
public class PosVpFiltro
{
    public string? Sucursal { get; set; } public DateTime? Desde { get; set; } public DateTime? Hasta { get; set; } public string? Turno { get; set; } public int HorDesde { get; set; } = 0; public int HorHasta { get; set; } = 23;
    public string? Moneda { get; set; } public string? TipoUnidad { get; set; } public decimal? Mozo { get; set; }
}
public class PosVpResultado
{
    public List<PosVpTotal> Totales { get; set; } = new(); public List<PosVpFila> Mozos { get; set; } = new(); public List<PosVpFila> Tipos { get; set; } = new(); public List<PosVpCruce> Cruce { get; set; } = new();
    public List<PosVpDiaTurno> DiasTurnos { get; set; } = new(); public List<PosVpHora> Horas { get; set; } = new(); public List<PosDashTurno> Turnos { get; set; } = new();
}
/// <summary>PERIODO 1 = el pedido, 2 = el periodo anterior de igual duracion.</summary>
public class PosVpTotal { public byte PERIODO { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS { get; set; } public int PEDIDOS_CON_PROPINA { get; set; } public int PERSONAS { get; set; } public int DIAS { get; set; } }
/// <summary>Una fila por mozo (COD_ENTIDAD, DES_MOZO) o por tipo de unidad comercial (COD_TIPO_UNIDAD_COMERCIAL, DES_TIPO).</summary>
public class PosVpFila
{
    public decimal? COD_ENTIDAD { get; set; } public string? DES_MOZO { get; set; } public string? COD_TIPO_UNIDAD_COMERCIAL { get; set; } public string? DES_TIPO { get; set; }
    public int PEDIDOS { get; set; } public int PERSONAS { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS_CON_PROPINA { get; set; } public decimal VENTAS_ANTERIOR { get; set; } public decimal PROPINAS_ANTERIOR { get; set; }
}
public class PosVpCruce { public decimal COD_ENTIDAD { get; set; } public string? COD_TIPO_UNIDAD_COMERCIAL { get; set; } public int PEDIDOS { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } }
public class PosVpDiaTurno { public DateTime FEC { get; set; } public string? COD_TURNO { get; set; } public string? DES_TURNO { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS { get; set; } }
public class PosVpHora { public int HORA { get; set; } public decimal VENTAS { get; set; } public decimal PROPINAS { get; set; } public int PEDIDOS { get; set; } }

// ===== Distribucion de propinas (328) =====
public class PosPropReglas
{
    public decimal TAS_MOZO { get; set; } = 100; public decimal TAS_EMPRESA { get; set; } public bool FLG_MOZO_SALDO { get; set; } public decimal VAL_PUNTOS_MOZO { get; set; } = 2;
    /// <summary>La sucursal de estas reglas (vacio = generales) y si tiene reglas propias o esta usando las generales.</summary>
    public string? COD_SUCURSAL { get; set; } public bool FLG_PROPIA { get; set; } = true;
    /// <summary>Cada cuanto se distribuyen las propinas: L libre, T por turno, D diaria, S semanal (lunes a domingo), M mensual.</summary>
    public string COD_PERIODICIDAD { get; set; } = "L";
    public List<PosPropCargo> Cargos { get; set; } = new();
}
/// <summary>El siguiente periodo por liquidar segun la periodicidad de las reglas de la sucursal.</summary>
public class PosPropPeriodo { public string COD_PERIODICIDAD { get; set; } = "L"; public DateTime FEC_DESDE { get; set; } public DateTime FEC_HASTA { get; set; } public DateTime? FEC_ULTIMA { get; set; } /* turno de la caja del cajero: el que se propone al liquidar por turno */ public string? COD_TURNO { get; set; } }
/// <summary>COD_MODO: P puntos por turno trabajado | F monto fijo por turno trabajado.</summary>
public class PosPropCargo { public int COD_CARGO { get; set; } public string? DES_CARGO { get; set; } public bool FLG_PARTICIPA { get; set; } public string COD_MODO { get; set; } = "P"; public decimal VAL_VALOR { get; set; } = 1; public int PERSONAS { get; set; } }
public class PosPropResumen
{
    public decimal VAL_PROPINAS { get; set; } public decimal VAL_MOZOS { get; set; } public decimal VAL_EMPRESA { get; set; } public decimal VAL_SALDO { get; set; } public decimal VAL_SIN_ASIGNAR { get; set; } public int PEDIDOS { get; set; }
    public decimal TAS_MOZO { get; set; } public decimal TAS_EMPRESA { get; set; } public bool FLG_MOZO_SALDO { get; set; } public decimal VAL_PUNTOS_MOZO { get; set; } public decimal VAL_ENTREGAR { get; set; }
}
public class PosPropPersona
{
    public decimal COD_ENTIDAD { get; set; } public string? DES_NOMBRE { get; set; } public int? COD_CARGO { get; set; } public string? DES_CARGO { get; set; } public bool FLG_MOZO { get; set; }
    public int VAL_UNIDADES { get; set; } public decimal VAL_PUNTOS { get; set; } public decimal VAL_PROPIA { get; set; } public decimal VAL_FIJO { get; set; } public decimal VAL_SALDO { get; set; } public decimal VAL_TOTAL { get; set; }
}
public class PosPropVistaPrevia { public PosPropResumen Resumen { get; set; } = new(); public List<PosPropPersona> Personas { get; set; } = new(); public string? COD_CAJA { get; set; } public decimal? VAL_EFECTIVO_CAJA { get; set; } }
public class PosPropLiquidarDto { public DateTime Desde { get; set; } public DateTime Hasta { get; set; } public string? Turno { get; set; } public string? Periodo { get; set; } }
public class PosPropLiquidacion
{
    public int NUM_LIQUIDACION { get; set; } public DateTime FEC_DESDE { get; set; } public DateTime FEC_HASTA { get; set; } public string? COD_TURNO { get; set; } public string? COD_PERIODO { get; set; } public string? COD_CAJA { get; set; }
    public decimal TAS_MOZO { get; set; } public decimal TAS_EMPRESA { get; set; } public bool FLG_MOZO_SALDO { get; set; } public decimal VAL_PROPINAS { get; set; } public decimal VAL_MOZOS { get; set; } public decimal VAL_EMPRESA { get; set; } public decimal VAL_SALDO { get; set; } public decimal VAL_ENTREGADO { get; set; }
    public string? COD_ESTADO_ALIAS { get; set; } public int PERSONAS { get; set; } public string? COD_USUARIO_REGISTRO { get; set; } public DateTime FEC_REGISTRO { get; set; }
}
public class PosPropHistorial { public List<PosPropLiquidacion> Liquidaciones { get; set; } = new(); public List<PosPropPersonaLiq> Detalle { get; set; } = new(); }
public class PosPropPersonaLiq : PosPropPersona { public int NUM_LIQUIDACION { get; set; } }

// ===== Gastos de caja con imagenes (330) =====
public class PosGastoCategoria { public string COD_CATEGORIA { get; set; } = ""; public string DES_CATEGORIA { get; set; } = ""; public decimal VAL_TOPE_SIN_COMPROBANTE { get; set; } public short NUM_ORDEN { get; set; } public bool FLG_ACTIVA { get; set; } = true; public string COD_TIPO_GASTO { get; set; } = "C"; public bool FLG_ES_ADMINISTRADOR { get; set; } }
/// <summary>COD_TIPO_COMPROBANTE: F factura | B boleta | N sin comprobante.</summary>
public class PosGastoDto { public string COD_CATEGORIA { get; set; } = ""; public string DES_MOTIVO { get; set; } = ""; public string? DES_PROVEEDOR { get; set; } public decimal VAL_IMPORTE { get; set; } public string COD_TIPO_COMPROBANTE { get; set; } = "N"; public string? NUM_COMPROBANTE { get; set; }
    /// <summary>Comprobante de pago (336): proveedor, serie y numero, emision y afectacion (G gravada, E exonerada, I inafecta).</summary>
    public string? NUM_RUC_PROVEEDOR { get; set; } public string? NUM_SERIE { get; set; } public string? NUM_CORRELATIVO { get; set; } public DateTime? FEC_EMISION { get; set; } public string COD_AFECTACION_IGV { get; set; } = "G";
    /// <summary>C compras (bienes), S servicios, H honorarios; null = el de la categoria. Decide la operacion de compra y el tope por turno.</summary>
    public string? COD_TIPO_GASTO { get; set; } }
public class PosGastoAnularDto { public string DES_MOTIVO { get; set; } = ""; public string? AUTORIZA_USUARIO { get; set; } public string? AUTORIZA_CLAVE { get; set; } }
public class PosGasto
{
    public int NUM_GASTO { get; set; } public string COD_CAJA { get; set; } = ""; public DateTime FEC_GASTO { get; set; } public string COD_CATEGORIA { get; set; } = ""; public string? DES_CATEGORIA { get; set; }
    public string DES_MOTIVO { get; set; } = ""; public string? DES_PROVEEDOR { get; set; } public decimal VAL_IMPORTE { get; set; } public string COD_TIPO_COMPROBANTE { get; set; } = "N"; public string? NUM_COMPROBANTE { get; set; }
    public string COD_ESTADO_ALIAS { get; set; } = "REG"; public string? DES_MOTIVO_ANULACION { get; set; } public int IMAGENES { get; set; } public string? COD_USUARIO_REGISTRO { get; set; } public bool FLG_PENDIENTE { get; set; }
    public string? NUM_RUC_PROVEEDOR { get; set; } public DateTime? FEC_EMISION { get; set; } public string? COD_AFECTACION_IGV { get; set; } public decimal? VAL_BASE_IMPONIBLE { get; set; } public decimal? VAL_IGV { get; set; } public decimal? NUM_REGISTRO_COMPRA { get; set; }
    public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; } public string COD_TIPO_GASTO { get; set; } = "C";
}
public class PosGastoImagen { public int NUM_IMAGEN { get; set; } public int NUM_GASTO { get; set; } public string? DES_NOMBRE { get; set; } }
public class PosGastosListado { public List<PosGasto> Gastos { get; set; } = new(); public List<PosGastoImagen> Imagenes { get; set; } = new(); public string? COD_CAJA { get; set; } public decimal? VAL_EFECTIVO_CAJA { get; set; } public bool FLG_ES_ADMINISTRADOR { get; set; }
    /// <summary>Topes por turno de la caja y lo gastado en el turno (compras y servicios); tope null = sin limite.</summary>
    public decimal? VAL_TOPE_COMPRAS { get; set; } public decimal? VAL_TOPE_SERVICIOS { get; set; } public decimal? VAL_GASTADO_COMPRAS { get; set; } public decimal? VAL_GASTADO_SERVICIOS { get; set; }
    public decimal? VAL_TOPE_HONORARIOS { get; set; } public decimal? VAL_GASTADO_HONORARIOS { get; set; } }

// ===== Dashboard de caja por turno (334) =====
public class PosCajaTurnosFiltro { public string? Sucursal { get; set; } public string? Caja { get; set; } public DateTime? Desde { get; set; } public DateTime? Hasta { get; set; } public string? Turno { get; set; } public bool SoloDiferencias { get; set; } /* solo para pruebas: la hora que se toma como "ahora" */ public DateTime? Ahora { get; set; } }
public class PosCajaTurnosResultado { public List<PosCajaTurno> Turnos { get; set; } = new(); public List<PosCajaMedio> Medios { get; set; } = new(); public List<PosDashTurno> TurnosFiltro { get; set; } = new(); public List<PosCajaLista> Cajas { get; set; } = new(); }
public class PosCajaLista { public string COD_CAJA { get; set; } = ""; public string? DES_CAJA { get; set; } public string? COD_SUCURSAL { get; set; } }
/// <summary>Un turno de caja: COD_ESTADO_ALIAS APE (abierto, esperado en vivo) o CLO (cerrado, con su arqueo).</summary>
public class PosCajaTurno
{
    public string COD_CAJA { get; set; } = ""; public string? DES_CAJA { get; set; } public DateTime FEC_CIERRE { get; set; } public string COD_TURNO { get; set; } = ""; public string? DES_TURNO { get; set; }
    public decimal? COD_ENTIDAD_CAJERO { get; set; } public string? DES_CAJERO { get; set; } public DateTime FEC_APERTURA { get; set; } public DateTime? FEC_CIERRE_REAL { get; set; } public string? COD_ESTADO_ALIAS { get; set; }
    public decimal VAL_SALDO_INICIAL { get; set; } public int PEDIDOS { get; set; } public decimal VAL_COBRADO { get; set; } public decimal VAL_EFECTIVO { get; set; } public decimal VAL_OTROS_MEDIOS { get; set; } public decimal VAL_PROPINAS { get; set; }
    public decimal VAL_GASTOS { get; set; } public decimal VAL_GASTOS_PENDIENTES { get; set; } public decimal VAL_ENVIADO { get; set; } public decimal VAL_RECIBIDO { get; set; } public decimal VAL_PROPINAS_ENTREGADAS { get; set; }
    public decimal VAL_OTROS_INGRESOS { get; set; } public decimal VAL_OTRAS_SALIDAS { get; set; } public decimal VAL_ESPERADO { get; set; } public decimal? VAL_CONTADO { get; set; } public decimal? VAL_DIFERENCIA { get; set; }
}
public class PosCajaMedio { public short COD_FORMA_PAGO { get; set; } public string? DES_FORMA_PAGO { get; set; } public bool FLG_EFECTIVO { get; set; } public int COBROS { get; set; } public decimal IMPORTE { get; set; } }
public class PosCajaMovimiento { public decimal NUM_OPERACION { get; set; } public string? TIPO { get; set; } public bool FLG_INGRESO { get; set; } public decimal VAL_OPERACION { get; set; } public string? DES_OBSERVACION { get; set; } public DateTime FEC_REGISTRO { get; set; } public string? COD_USUARIO_REGISTRO { get; set; } public bool FLG_ANULADO { get; set; } }
public class PosCajaArqueo { public int NUM_ARQUEO { get; set; } public DateTime FEC_ARQUEO { get; set; } public decimal VAL_SALDO_INICIAL { get; set; } public decimal VAL_EFECTIVO_COBRADO { get; set; } public decimal VAL_OTROS_INGRESOS { get; set; } public decimal VAL_OTRAS_SALIDAS { get; set; } public decimal VAL_ESPERADO { get; set; } public decimal VAL_CONTADO { get; set; } public decimal VAL_DIFERENCIA { get; set; } public string? DES_OBSERVACION { get; set; } public string? COD_USUARIO_REGISTRO { get; set; } }
public class PosCajaArqueoMedio { public short COD_FORMA_PAGO { get; set; } public string? DES_FORMA_PAGO { get; set; } public int CAN_COBROS { get; set; } public decimal VAL_SISTEMA { get; set; } public decimal? VAL_DECLARADO { get; set; } public decimal? VAL_DIFERENCIA { get; set; } }
public class PosCajaGasto { public int? NUM_GASTO { get; set; } public DateTime? FEC_GASTO { get; set; } public string? DES_CATEGORIA { get; set; } public string? DES_MOTIVO { get; set; } public decimal? VAL_IMPORTE { get; set; } public string? COD_TIPO_COMPROBANTE { get; set; } public string? NUM_COMPROBANTE { get; set; } public string? COD_ESTADO_ALIAS { get; set; } public int? IMAGENES { get; set; } }
public class PosCajaEnvio { public int? NUM_ENVIO { get; set; } public DateTime? FEC_REGISTRO { get; set; } public string? COD_CAJA_ORIGEN { get; set; } public string? COD_CAJA_DESTINO { get; set; } public string? COD_BANCO_DESTINO { get; set; } public decimal? VAL_IMPORTE { get; set; } public string? DES_MOTIVO { get; set; } public string? COD_ESTADO_ALIAS { get; set; } }
public class PosCajaTurnoDetalle
{
    public List<PosCajaMedio> Medios { get; set; } = new(); public List<PosCajaMovimiento> Movimientos { get; set; } = new(); public PosCajaArqueo? Arqueo { get; set; } public List<PosCajaArqueoMedio> ArqueoMedios { get; set; } = new();
    public List<PosCajaGasto> Gastos { get; set; } = new(); public List<PosCajaEnvio> Envios { get; set; } = new();
}

// ===== operacion de compra, topes por caja y rendicion de cuentas (338 y 339) =====
/// <summary>La operacion (clase + tipo) de COMPRAS, SERVICIOS u HONORARIOS de la configuracion general, con la tasa de IGV de su formulacion.</summary>
public class PosGastoOperacion { public string COD_TIPO_GASTO { get; set; } = "C"; public string COD_CLASE_OPERACION { get; set; } = ""; public string COD_TIPO_OPERACION { get; set; } = ""; public string? DES_TIPO_OPERACION { get; set; } public decimal TAS_IGV { get; set; } }
/// <summary>Tope por turno de una caja (COD_CAJA "*" = el general) en compras y en servicios; null = sin tope, 0 = no se admite.</summary>
public class PosGastoTope { public string COD_CAJA { get; set; } = ""; public string? DES_CAJA { get; set; } public string? COD_SUCURSAL { get; set; } public decimal? VAL_TOPE_TURNO_COMPRAS { get; set; } public decimal? VAL_TOPE_TURNO_SERVICIOS { get; set; } public decimal? VAL_TOPE_TURNO_HONORARIOS { get; set; } public bool FLG_PROPIA { get; set; } }
public class PosRendicionPendiente
{
    public int NUM_GASTO { get; set; } public string COD_CAJA { get; set; } = ""; public DateTime FEC_GASTO { get; set; } public string COD_CATEGORIA { get; set; } = ""; public string? DES_CATEGORIA { get; set; } public string DES_MOTIVO { get; set; } = ""; public string? DES_PROVEEDOR { get; set; }
    public decimal VAL_IMPORTE { get; set; } public string COD_TIPO_COMPROBANTE { get; set; } = "N"; public string? NUM_COMPROBANTE { get; set; } public string? NUM_RUC_PROVEEDOR { get; set; } public DateTime? FEC_EMISION { get; set; } public string? COD_AFECTACION_IGV { get; set; }
    public decimal? VAL_BASE_IMPONIBLE { get; set; } public decimal? VAL_IGV { get; set; } public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; } public int IMAGENES { get; set; }
    /// <summary>Con RUC y comprobante: al rendir entra al Registro de Compras.</summary>
    public bool FLG_ENTRA_COMPRAS { get; set; } public bool FLG_FALTA_IMAGEN { get; set; }
}
/// <summary>Un gasto que se rinde; los gastos sin comprobante llevan su documento de sustento: PM planilla de movilidad, DJ declaracion jurada, LC liquidacion de compra.</summary>
public class PosRendicionGastoDto { public int NUM_GASTO { get; set; } public string? COD_DOCUMENTO_SUSTENTO { get; set; } public string? DES_SUSTENTO { get; set; } }
public class PosRendicionAprobarDto { public List<PosRendicionGastoDto> Gastos { get; set; } = new(); public string? DES_OBSERVACION { get; set; } }
public class PosRendicionAnularDto { public string DES_MOTIVO { get; set; } = ""; }
public class PosRendicion
{
    public decimal NUM_RENDICION_CUENTAS { get; set; } public string? DES_RENDICION_CUENTAS { get; set; } public string? COD_CAJA { get; set; } public DateTime FEC_RENDICION_CUENTAS { get; set; } public decimal VAL_RENDICION { get; set; } public decimal VAL_RENDIDO { get; set; }
    public string? DES_OBSERVACIONES { get; set; } public string? COD_USUARIO_REGISTRO { get; set; } public string COD_ESTADO_ALIAS { get; set; } = "ABI"; public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; } public int PENDIENTES { get; set; } public string? DES_MOTIVO_ANULACION { get; set; } public int GASTOS { get; set; } public int COMPRAS { get; set; }
}
public class PosRendicionGasto
{
    public decimal NUM_RENDICION_CUENTAS { get; set; } public int NUM_SECUENCIA { get; set; } public string? COD_ESTADO_ALIAS { get; set; } public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; } public int NUM_GASTO { get; set; } public DateTime FEC_GASTO { get; set; } public string? DES_CATEGORIA { get; set; } public string DES_MOTIVO { get; set; } = ""; public string? DES_PROVEEDOR { get; set; } public decimal VAL_IMPORTE { get; set; }
    public string COD_TIPO_COMPROBANTE { get; set; } = "N"; public string? NUM_COMPROBANTE { get; set; } public decimal? VAL_BASE_IMPONIBLE { get; set; } public decimal? VAL_IGV { get; set; } public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; }
    public decimal? NUM_REGISTRO_COMPRA { get; set; } public string? COD_DOCUMENTO_SUSTENTO { get; set; } public string? DES_SUSTENTO { get; set; }
}
public class PosRendicionesListado { public List<PosRendicion> Rendiciones { get; set; } = new(); public List<PosRendicionGasto> Gastos { get; set; } = new(); }
