using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Estandar;

/// <summary>Empresa del ERP (multiempresa). A propósito NO incluye "Nombre de la aplicación":
/// ese campo sigue siendo exclusivo de ConfiguracionGeneral (DES_NOMBRE_APLICACION), que es un
/// único registro de ajustes de la app, no una empresa.</summary>
public class Empresas
{
    // Sin [Required]: al insertar el código no se digita, lo asigna el SP (correlativo de 3
    // dígitos). Al modificar lo exige EmpresasUpdateDto en la API.
    public string COD_EMPRESA { get; set; } = string.Empty;
    [Required] public string DES_NOMBRE_EMPRESA { get; set; } = string.Empty;
    public decimal? COD_ENTIDAD { get; set; }
    public string? NUM_DOCUMENTO_IDENTIDAD { get; set; }
    public string? DES_DOMICILIO_FISCAL { get; set; }
    public string? DES_REFERENCIA_FISCAL { get; set; }
    public string? COD_PAIS { get; set; }
    public string? COD_UBIGEO { get; set; }
    public string? COD_TIPO_EMPRESA { get; set; }
    public string? COD_TIPO_AUTORIZACION_COMERCIAL { get; set; }
    public byte[]? IMG_LOGO_EMPRESA { get; set; }
    public int? COD_TIPO_ESTADO { get; set; }
    public int? COD_ESTADO { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; }
    public string? COD_ESTACION_REGISTRO { get; set; }
    public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; }
    public string? COD_ESTACION_ACTUALIZACION { get; set; }
    public DateTime? FEC_ACTUALIZACION { get; set; }

    // Descripciones (join) para mostrar en grilla/dialog, no se envían al guardar
    public string? DES_NOMBRE_COMPLETO { get; set; }
    public string? DES_PAIS { get; set; }
    public string? DES_UBIGEO { get; set; }
    public string? DES_TIPO_EMPRESA { get; set; }
    public string? DES_ESTADO { get; set; }
    public string? DES_BACKCOLOR { get; set; }
    public string? DES_FORECOLOR { get; set; }
}

/// <summary>Un dominio de correo de la empresa (sub-grilla del diálogo de Empresas).</summary>
public class EmpresasDominiosCorreo
{
    public int COD_EMPRESA_DOMINIO { get; set; }
    public string COD_EMPRESA { get; set; } = string.Empty;
    [Required] public string DES_DOMINIO_EMPRESA { get; set; } = string.Empty;
}
