using System.ComponentModel.DataAnnotations;

namespace KONSolutions.Shared.Models.Comercial;

public class FormasPago
{
    public int?    COD_FORMA_PAGO       { get; set; }
    [Required] public string DES_FORMA_PAGO { get; set; } = string.Empty;
    public bool?   FLG_EFECTIVO         { get; set; }
    public bool?   FLG_TARJETA             { get; set; }
    public bool?   FLG_PAYPAL              { get; set; }
    public bool?   FLG_BILLETERA_ELECTRONICA{ get; set; }
    public bool?   FLG_LETRA_CAMBIO        { get; set; }
    public bool?   FLG_DEPOSITO            { get; set; }
    public bool?   FLG_TRANSFERENCIA       { get; set; }
    public bool?   FLG_NOTA_CREDITO        { get; set; }
    public bool?   FLG_DETRACCION          { get; set; }
    public bool?   FLG_CHEQUE             { get; set; }
    public bool?   FLG_POS                { get; set; }
    public bool?   FLG_RENDICION          { get; set; }
    [Required] public string COD_FORMA_PAGO_SUNAT { get; set; } = string.Empty;
    public byte[]? IMG_ICONO            { get; set; }
    /// <summary>Cadena del QR del comercio (EMV) para el QR dinamico de las billeteras en el POS.</summary>
    public string? DES_QR_PLANTILLA     { get; set; }
}
