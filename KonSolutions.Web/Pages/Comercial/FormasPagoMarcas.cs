using FormasPagoModel = KONSolutions.Shared.Models.Comercial.FormasPago;
using MudBlazor;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Una marca de una forma de pago (efectivo, tarjeta, transferencia…): cómo se lee y se escribe en el modelo.</summary>
public sealed record MarcaFormaPago(string Etiqueta, string Icono, Func<FormasPagoModel, bool?> Get, Action<FormasPagoModel, bool?> Set);

/// <summary>Las marcas de COMERCIAL.FORMAS_PAGO, en el orden en que se muestran. Las usan Caja y Bancos para saber qué datos pedir (script 213).</summary>
public static class FormasPagoMarcas
{
    public static readonly IReadOnlyList<MarcaFormaPago> Todas = new List<MarcaFormaPago>
    {
        new("Efectivo", Icons.Material.Filled.Payments, m => m.FLG_EFECTIVO, (m, v) => m.FLG_EFECTIVO = v),
        new("Tarjeta", Icons.Material.Filled.CreditCard, m => m.FLG_TARJETA, (m, v) => m.FLG_TARJETA = v),
        new("PayPal", Icons.Material.Filled.Public, m => m.FLG_PAYPAL, (m, v) => m.FLG_PAYPAL = v),
        new("Billetera electrónica", Icons.Material.Filled.AccountBalanceWallet, m => m.FLG_BILLETERA_ELECTRONICA, (m, v) => m.FLG_BILLETERA_ELECTRONICA = v),
        new("Letra de cambio", Icons.Material.Filled.Description, m => m.FLG_LETRA_CAMBIO, (m, v) => m.FLG_LETRA_CAMBIO = v),
        new("Depósito", Icons.Material.Filled.Savings, m => m.FLG_DEPOSITO, (m, v) => m.FLG_DEPOSITO = v),
        new("Transferencia", Icons.Material.Filled.SwapHoriz, m => m.FLG_TRANSFERENCIA, (m, v) => m.FLG_TRANSFERENCIA = v),
        new("Nota de crédito", Icons.Material.Filled.ReceiptLong, m => m.FLG_NOTA_CREDITO, (m, v) => m.FLG_NOTA_CREDITO = v),
        new("Detracción", Icons.Material.Filled.AccountBalance, m => m.FLG_DETRACCION, (m, v) => m.FLG_DETRACCION = v),
        new("Cheque", Icons.Material.Filled.EditNote, m => m.FLG_CHEQUE, (m, v) => m.FLG_CHEQUE = v),
        new("POS", Icons.Material.Filled.PointOfSale, m => m.FLG_POS, (m, v) => m.FLG_POS = v),
        new("Rendición de cuentas", Icons.Material.Filled.Receipt, m => m.FLG_RENDICION, (m, v) => m.FLG_RENDICION = v),
    };
}
