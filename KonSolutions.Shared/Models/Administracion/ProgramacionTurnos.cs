namespace KONSolutions.Shared.Models.Administracion;

/// <summary>Una asignación de la programación de turnos (turno, zona, trabajador con sus cargos y áreas).</summary>
public class ProgramacionTurno
{
    public string COD_SUCURSAL { get; set; } = string.Empty;
    public string? DES_SUCURSAL { get; set; }
    public string COD_ZONIFICACION { get; set; } = string.Empty;
    public string? DES_ZONIFICACION { get; set; }
    public DateTime FEC_TURNO { get; set; }
    public string COD_TURNO { get; set; } = string.Empty;
    public string? DES_TURNO { get; set; }
    public TimeSpan? HOR_INICIO { get; set; }
    public TimeSpan? HOR_FINAL { get; set; }
    public decimal COD_ENTIDAD_TRABAJADOR { get; set; }
    public string? DES_NOMBRE_COMPLETO { get; set; }
    public string? COD_ALMACEN { get; set; }
    public string? DES_ALMACEN { get; set; }
    public string? COD_PROCESO { get; set; }
    public string? DES_PROCESO { get; set; }
    public string? COD_LINEA_PRODUCCION { get; set; }
    public string? DES_LINEA_PRODUCCION { get; set; }
    /// <summary>Caja del cajero programado (de ella sale la serie = punto de emision).</summary>
    public string? COD_CAJA { get; set; }
    public string? DES_CAJA { get; set; }
    public string? DES_CARGOS { get; set; }
    public string? DES_AREAS { get; set; }

    public string Horario => HOR_INICIO is TimeSpan i && HOR_FINAL is TimeSpan f ? $"{i:hh\\:mm}–{f:hh\\:mm}" : "";
}

public class ProgramacionTrabajador
{
    public decimal COD_ENTIDAD { get; set; }
    public string? DES_NOMBRE_COMPLETO { get; set; }
    public string? DES_CARGOS { get; set; }
    public string? DES_AREAS { get; set; }
    /// <summary>Su cargo es el de cajero de la configuración general: se programa con caja.</summary>
    public bool FLG_CAJERO { get; set; }
}

public class ProgramacionRol
{
    public string ROL { get; set; } = string.Empty;
    public int COD_CARGO { get; set; }
    public string? DES_CARGO { get; set; }
}

public class ProgramacionCopiarResultado
{
    public string Estado { get; set; } = "OK";
    public int Copiados { get; set; }
    public int Omitidos { get; set; }
    public int Eliminados { get; set; }
}
