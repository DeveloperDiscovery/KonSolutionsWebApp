using KONSolutions.Shared.Models.Finanzas;

namespace KONSolutions.Web.Pages.Finanzas;

/// <summary>Lo que pide cada tipo de operacion en la ficha (la base y la API vuelven a exigirlo todo).</summary>
public sealed record CajaBancosPide(bool Caja, bool Cuenta, bool Voucher, bool Entidad, bool Comprobantes, bool Importe, bool DestinoCaja, bool DestinoCuenta);

/// <summary>Una linea de comprobante por pagar elegida en la ficha.</summary>
public sealed class CajaBancosLinea
{
    public decimal NumRegistro { get; set; }
    /// <summary>Mayor que cero si la linea es una letra por pagar o por cobrar (script 225); entonces NumRegistro es 0.</summary>
    public decimal NumLetra { get; set; }
    public bool EsLetra => NumLetra > 0;
    public string Clave => EsLetra ? "L" + NumLetra.ToString("0") : "C" + NumRegistro.ToString("0");
    public string? Comprobante { get; set; }
    public decimal PorPagar { get; set; }
    public bool Elegida { get; set; }
    public decimal Importe { get; set; }
    public short? CodFormaPago { get; set; }
}

/// <summary>Reglas de pantalla compartidas por Registro de Movimientos de Caja (CAJAS) y Registro de Transacciones Bancarias (BANCO).</summary>
public static class CajaBancosReglas
{
    public const string Caja = "CAJAS", Banco = "BANCO";
    public const string Anular = "Anular", Aperturar = "Aperturar", Cerrar = "Cerrar", Liquidar = "Liquidar";
    public static readonly string[] Flujos = { Anular, Aperturar, Cerrar, Liquidar };

    public static string Titulo(string clase) => clase == Caja ? "Registro de Movimientos de Caja" : "Registro de Transacciones Bancarias";
    public static string Tabla => "FINANZAS.OPERACIONES_CAJA_BANCOS";

    /// <summary>¿El boton es de flujo (se reconoce por su DES_METODO, no por sus marcas GET/PUT)?</summary>
    public static bool EsDeFlujo(string? metodo) => Flujos.Any(f => string.Equals(f, (metodo ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Por que no se puede anular (null = se puede): solo se anula lo registrado; la contrapartida se anula con su origen.</summary>
    /// <summary>AUT: solo la contrapartida de una transferencia (relacionada) se anula desde su origen; una automatica que llega de otro modulo (POS, letras, conciliacion) se anula.</summary>
    public static string? MotivoAnular(string? estadoAlias, bool contrapartida = true) => (estadoAlias ?? "REG").Trim().ToUpperInvariant() switch
    {
        "REG" => null,
        "AUT" => contrapartida ? "Es la contrapartida de una transferencia: anula la operación de origen." : null,
        "ANU" => "La operación ya está anulada.",
        "CNT" => "La operación está contabilizada.",
        "CLO" => "La operación está cerrada con la caja: ya no se puede anular.",
        _ => "No se puede anular en este estado."
    };

    /// <summary>Que botones se ven en la fila: Anular solo si se puede; Modificar solo en estado REG (los demas, en consulta).</summary>
    /// <summary>Modificar: REGISTRADA, o AUTOMATICA de pago a entidad (que no es contrapartida) para adicionar comprobantes mientras su caja no este cerrada (CERRADO ya no se modifica).</summary>
    public static bool BotonAplica(string? metodo, bool put, string? estadoAlias, bool pagoEntidad = false, bool contrapartida = false)
    {
        if ((metodo ?? "").Trim() == Anular) return MotivoAnular(estadoAlias, contrapartida) is null;
        if (put) { var e = (estadoAlias ?? "REG").Trim().ToUpperInvariant(); return e == "REG" || (e == "AUT" && pagoEntidad && !contrapartida); }
        return true;
    }

    public static CajaBancosPide Pide(string clase, CajaBancoTipoOperacion? t)
    {
        if (t is null) return new(false, false, false, false, false, false, false, false);
        var caja = clase == Caja; var banco = clase == Banco;
        var destinoCaja = t.FLG_TRANSFERENCIA && t.COD_CLASE_OPERACION_SINCRONIZADA == Caja;
        var destinoCuenta = t.FLG_TRANSFERENCIA && t.COD_CLASE_OPERACION_SINCRONIZADA == Banco;
        // un tipo de rendicion de cuentas pide la persona, no los comprobantes por pagar aunque tenga Pago a entidad
        var comprobantes = t.FLG_PAGO_ENTIDAD && !t.FLG_RENDICION_CUENTAS;
        return new(caja, banco, banco, t.FLG_PAGO_ENTIDAD || t.FLG_RENDICION_CUENTAS, comprobantes, !comprobantes, destinoCaja, destinoCuenta);
    }

    /// <summary>Total de las lineas elegidas.</summary>
    public static decimal Total(IEnumerable<CajaBancosLinea> lineas) => Math.Round(lineas.Where(l => l.Elegida).Sum(l => l.Importe), 2);

    /// <summary>Por que no se puede guardar (null = listo). Es una ayuda de pantalla: la API y los SP lo vuelven a validar.</summary>
    public static string? Falta(string clase, CajaBancoTipoOperacion? tipo, CajaBancoGuardarDto m, IEnumerable<CajaBancosLinea> lineas)
    {
        if (tipo is null) return "Elige el tipo de operación.";
        var p = Pide(clase, tipo);
        if (m.FEC_OPERACION is null) return "Indica la fecha.";
        if (string.IsNullOrWhiteSpace(m.COD_MONEDA)) return "Elige la moneda.";
        if (p.Caja && string.IsNullOrWhiteSpace(m.COD_CAJA)) return "Elige la caja.";
        if (p.Cuenta && (string.IsNullOrWhiteSpace(m.COD_BANCO) || string.IsNullOrWhiteSpace(m.NUM_CUENTA_BANCARIA))) return "Elige la cuenta bancaria.";
        if (p.Voucher && m.NUM_OPERACION_BANCARIA is null) return "Indica el número de operación bancaria.";
        if (p.Entidad && (m.COD_ENTIDAD is null or 0)) return tipo.FLG_RENDICION_CUENTAS ? "Elige la persona que rinde." : "Elige la entidad a la que se paga.";
        if (p.Comprobantes)
        {
            var el = lineas.Where(l => l.Elegida).ToList();
            if (el.Count == 0) return "Elige al menos un comprobante a pagar.";
            if (el.Any(l => l.Importe <= 0)) return "El importe de cada comprobante debe ser mayor a cero.";
            if (el.Any(l => l.Importe > l.PorPagar)) return "Un importe supera lo que falta pagar.";
            if (el.Any(l => l.CodFormaPago is null)) return "Elige la forma de pago de cada comprobante.";
        }
        if (p.Importe && (m.VAL_OPERACION is null || m.VAL_OPERACION <= 0)) return "El importe debe ser mayor a cero.";
        if (p.DestinoCaja && string.IsNullOrWhiteSpace(m.COD_CAJA_DESTINO)) return "Elige la caja destino.";
        if (p.DestinoCuenta && (string.IsNullOrWhiteSpace(m.COD_BANCO_DESTINO) || string.IsNullOrWhiteSpace(m.NUM_CUENTA_BANCARIA_DESTINO))) return "Elige la cuenta destino.";
        return null;
    }

    /// <summary>Arma lo que se envia: el detalle solo en un pago a entidad, y el destino solo en una transferencia.</summary>
    public static CajaBancoGuardarDto Armar(string clase, CajaBancoTipoOperacion tipo, CajaBancoGuardarDto m, IEnumerable<CajaBancosLinea> lineas)
    {
        var p = Pide(clase, tipo);
        return new CajaBancoGuardarDto
        {
            NUM_OPERACION = m.NUM_OPERACION, COD_TIPO_OPERACION = tipo.COD_TIPO_OPERACION, FEC_OPERACION = m.FEC_OPERACION?.Date, COD_MONEDA = m.COD_MONEDA, FAC_TIPO_CAMBIO = m.FAC_TIPO_CAMBIO,
            COD_CAJA = p.Caja ? m.COD_CAJA : null,
            COD_BANCO = p.Cuenta ? m.COD_BANCO : null, NUM_CUENTA_BANCARIA = p.Cuenta ? m.NUM_CUENTA_BANCARIA : null, NUM_OPERACION_BANCARIA = p.Voucher ? m.NUM_OPERACION_BANCARIA : null,
            COD_ENTIDAD = p.Entidad ? m.COD_ENTIDAD : null,
            VAL_OPERACION = p.Importe ? m.VAL_OPERACION : null,
            COD_CAJA_DESTINO = p.DestinoCaja ? m.COD_CAJA_DESTINO : null,
            COD_BANCO_DESTINO = p.DestinoCuenta ? m.COD_BANCO_DESTINO : null, NUM_CUENTA_BANCARIA_DESTINO = p.DestinoCuenta ? m.NUM_CUENTA_BANCARIA_DESTINO : null,
            DES_OBSERVACION = m.DES_OBSERVACION, NUM_PROYECTO = m.NUM_PROYECTO,
            DETALLE = p.Comprobantes ? lineas.Where(l => l.Elegida).Select(l => new CajaBancoDetalleGuardarDto { NUM_REGISTRO_COMPROBANTES = l.EsLetra ? null : l.NumRegistro, NUM_LETRA = l.EsLetra ? l.NumLetra : null, COD_FORMA_PAGO = l.CodFormaPago, VAL_OPERACION = l.Importe }).ToList() : null
        };
    }
}
