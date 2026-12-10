using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Estandar;

/// <summary>ESTANDAR.TURNOS_TRABAJO: turno de trabajo (horario) que se asigna en la programacion de turnos.</summary>
public class TurnosTrabajo
{
    [Required] public string COD_TURNO { get; set; } = string.Empty;
    [Required] public string DES_TURNO { get; set; } = string.Empty;
    public TimeSpan? HOR_INICIO { get; set; }
    public TimeSpan? HOR_FINAL { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public string? COD_ESTACION_REGISTRO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; }
    public string? COD_ESTACION_ACTUALIZACION { get; set; }
    public DateTime? FEC_ACTUALIZACION { get; set; }
}
