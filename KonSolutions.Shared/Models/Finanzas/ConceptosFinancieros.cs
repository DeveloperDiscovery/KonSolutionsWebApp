using System;
using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Finanzas;

// ===== Tipos de conceptos financieros y conceptos financieros (script 363): módulo padre-hijo como Tipos de Estados y Estados =====
public class TipoConceptoFinanciero
{
    public string COD_TIPO_CONCEPTO_FINANCIERO { get; set; } = ""; public string? DES_TIPO_CONCEPTO_FINANCIERO { get; set; }
    /// <summary>Cuántos conceptos tiene el tipo.</summary>
    public int CONCEPTOS { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; } public string? COD_ESTACION_REGISTRO { get; set; } public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; } public string? COD_ESTACION_ACTUALIZACION { get; set; } public DateTime? FEC_ACTUALIZACION { get; set; }
}
public class TipoConceptoFinancieroDto
{
    [Required, StringLength(3)] public string COD_TIPO_CONCEPTO_FINANCIERO { get; set; } = "";
    [Required, StringLength(50)] public string DES_TIPO_CONCEPTO_FINANCIERO { get; set; } = "";
}
/// <summary>Un concepto financiero de un tipo: con la clase y el tipo de operación (el comprobante de la rendición entra al Registro de Compras con ellos), la cuenta contable, el centro de costo y el producto de gasto.</summary>
public class ConceptoFinanciero
{
    public string COD_TIPO_CONCEPTO_FINANCIERO { get; set; } = ""; public string COD_CONCEPTO_FINANCIERO { get; set; } = ""; public string? DES_CONCEPTO_FINANCIERO { get; set; }
    public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; } public string? DES_TIPO_OPERACION { get; set; }
    public string? COD_CUENTA_CONTABLE { get; set; } public string? COD_CENTRO_COSTO { get; set; } public string? COD_PRODUCTO_GASTO { get; set; } public decimal? VAL_TOPE_SIN_COMPROBANTE { get; set; } public short? NUM_ORDEN { get; set; } public bool FLG_POS { get; set; }
    public int? COD_TIPO_ESTADO { get; set; } public int? COD_ESTADO { get; set; } public string? COD_ESTADO_ALIAS { get; set; } public string? DES_ESTADO { get; set; } public string? DES_BACKCOLOR { get; set; } public string? DES_FORECOLOR { get; set; }
    public string? COD_USUARIO_REGISTRO { get; set; } public string? COD_ESTACION_REGISTRO { get; set; } public DateTime? FEC_REGISTRO { get; set; }
    public string? COD_USUARIO_ACTUALIZACION { get; set; } public string? COD_ESTACION_ACTUALIZACION { get; set; } public DateTime? FEC_ACTUALIZACION { get; set; }
}
public class ConceptoFinancieroDto
{
    [Required, StringLength(3)] public string COD_TIPO_CONCEPTO_FINANCIERO { get; set; } = ""; [Required, StringLength(3)] public string COD_CONCEPTO_FINANCIERO { get; set; } = "";
    [Required, StringLength(50)] public string DES_CONCEPTO_FINANCIERO { get; set; } = "";
    public string? COD_CLASE_OPERACION { get; set; } public string? COD_TIPO_OPERACION { get; set; } public string? COD_CUENTA_CONTABLE { get; set; } public string? COD_CENTRO_COSTO { get; set; } public string? COD_PRODUCTO_GASTO { get; set; } public decimal? VAL_TOPE_SIN_COMPROBANTE { get; set; } public short? NUM_ORDEN { get; set; } public bool FLG_POS { get; set; }
    public int? COD_TIPO_ESTADO { get; set; } public int? COD_ESTADO { get; set; }
}
