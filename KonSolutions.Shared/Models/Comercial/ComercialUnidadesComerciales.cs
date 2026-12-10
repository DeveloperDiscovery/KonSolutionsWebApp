using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

/// <summary>COMERCIAL.UNIDADES_COMERCIALES: mesas/stands/lockers de una sucursal y zonificación.
/// La ubicación en el plano (NUM_POSICION_* y NUM_LONGITUD_*) va en CENTÍMETROS desde la esquina
/// superior izquierda del plano de la zonificación.</summary>
public class ComercialUnidadesComerciales
{
    /// <summary>0 / vacío al crear: el SP asigna el siguiente número.</summary>
    public short? NUM_UNIDAD_COMERCIAL { get; set; }
    [Required] public string DES_UNIDAD_COMERCIAL { get; set; } = string.Empty;
    [Required] public string COD_TIPO_UNIDAD_COMERCIAL { get; set; } = string.Empty;
    public string? COD_SUCURSAL { get; set; }
    public string? COD_ZONIFICACION { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public int? NUM_POSICION_SUPERIOR { get; set; }
    public int? NUM_POSICION_IZQUIERDA { get; set; }
    public int? NUM_LONGITUD_LARGO { get; set; }
    public int? NUM_LONGITUD_ANCHO { get; set; }
    /// <summary>Unidad de medida de la capacidad y capacidad en ella (ej. 4 personas).</summary>
    public string? COD_UNIDAD_MEDIDA { get; set; }
    public int? CAN_CAPACIDAD { get; set; }
    /// <summary>La imagen de la unidad: es la que se dibuja en el plano. La grilla solo recibe FLG_IMAGEN.</summary>
    public byte[]? IMG_PICTURE { get; set; }
    public bool FLG_IMAGEN { get; set; }

    // Solo lectura (JOINs)
    public string? DES_UNIDAD_MEDIDA { get; set; }
    public string? DES_TIPO_UNIDAD_COMERCIAL { get; set; }
    public bool FLG_MESA { get; set; }
    public bool FLG_STAND { get; set; }
    public bool FLG_LOCKER { get; set; }
    public bool FLG_HABITACION { get; set; }
    public bool FLG_STORAGE { get; set; }
    public bool FLG_DELIVERY { get; set; }
    public bool FLG_TO_TAKE_HOME { get; set; }
    public string? DES_SUCURSAL { get; set; }
    public string? DES_ZONIFICACION { get; set; }
    public string? DES_ESTADO { get; set; }

    public bool EstaUbicada => NUM_POSICION_SUPERIOR is not null && NUM_POSICION_IZQUIERDA is not null && NUM_LONGITUD_LARGO is > 0 && NUM_LONGITUD_ANCHO is > 0;
}

/// <summary>Cuerpo de PUT .../unidades-comerciales/ubicar. Todo vacío = quitar del plano.</summary>
public class ComercialUnidadesComercialesUbicar
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public int? NUM_POSICION_SUPERIOR { get; set; }
    public int? NUM_POSICION_IZQUIERDA { get; set; }
    public int? NUM_LONGITUD_LARGO { get; set; }
    public int? NUM_LONGITUD_ANCHO { get; set; }
}

/// <summary>Configuración de un locker. LN = fila con letra y columna con número (A1); NL = fila con número y columna con letra (1A).</summary>
public class ComercialLockerConfig
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public string? DES_UNIDAD_COMERCIAL { get; set; }
    public bool FLG_LOCKER { get; set; }
    public int? NUM_FILAS { get; set; }
    public int? NUM_COLUMNAS { get; set; }
    public string? COD_NOMENCLATURA_CASILLERO { get; set; }
    public int? VAL_ALTO_CENTIMETROS { get; set; }
    public int? NUM_LONGITUD_LARGO { get; set; }
    public int? NUM_LONGITUD_ANCHO { get; set; }
    public int NUM_CASILLEROS { get; set; }
}

/// <summary>Sub unidad (casillero) de un locker: COMERCIAL.SUB_UNIDADES_COMERCIALES.</summary>
public class ComercialSubUnidad
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public short COD_SUB_UNIDAD_COMERCIAL { get; set; }
    public string? DES_SUB_UNIDAD_COMERCIAL { get; set; }
    public short? COD_TIPO_ESTADO { get; set; }
    public short? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public int NUM_FILA { get; set; }
    public int NUM_COLUMNA { get; set; }
}

public class ComercialSubUnidadUpdate
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public short COD_SUB_UNIDAD_COMERCIAL { get; set; }
    public string DES_SUB_UNIDAD_COMERCIAL { get; set; } = string.Empty;
    public short? COD_TIPO_ESTADO { get; set; }
    public short? COD_ESTADO { get; set; }
}

public class ComercialLockerGenerar
{
    public short NUM_UNIDAD_COMERCIAL { get; set; }
    public int NUM_FILAS { get; set; }
    public int NUM_COLUMNAS { get; set; }
    public string COD_NOMENCLATURA_CASILLERO { get; set; } = "LN";
    public int? VAL_ALTO_CENTIMETROS { get; set; }
    public int? NUM_LONGITUD_ANCHO { get; set; }
    public int? NUM_LONGITUD_LARGO { get; set; }
}
