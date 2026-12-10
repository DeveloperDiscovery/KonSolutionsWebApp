using KONSolutions.Shared.Models.Finanzas;
using MudBlazor;

namespace KONSolutions.Web.Pages.Finanzas;

/// <summary>Lo que pide cada movimiento de una letra (la base y la API vuelven a exigirlo todo).</summary>
public sealed record LetraPide(bool Cuenta, bool Voucher, bool Importe, bool Intereses, bool Comision, bool Itf, bool Endosatario, bool Renovacion, bool Justificacion);

/// <summary>Reglas de pantalla de Letras por Cobrar (LPCOB) y Letras por Pagar (LPPAG).</summary>
public static class LetrasCambioReglas
{
    public const string Tabla = "FINANZAS.LETRAS_CAMBIO";
    public const string Modificar = "Modificar";
    public const string PorCobrar = "LPCOB", PorPagar = "LPPAG";

    public static string Titulo(string clase) => clase == PorPagar ? "Letras por Pagar" : "Letras por Cobrar";

    public static string TextoEstado(string? e) => (e ?? "").Trim().ToUpperInvariant() switch
    {
        "GIR" => "Girada", "ACE" => "Aceptada (en cartera)", "COB" => "En cobranza", "DSC" => "En descuento", "GAR" => "En garantía", "END" => "Endosada",
        "DEV" => "Devuelta (impaga)", "PRT" => "Protestada", "REN" => "Renovada", "PAG" => "Pagada", "ANU" => "Anulada", _ => e ?? ""
    };

    public static Color ColorEstado(string? e) => (e ?? "").Trim().ToUpperInvariant() switch
    {
        "GIR" => Color.Default, "ACE" => Color.Info, "COB" or "DSC" or "GAR" or "END" => Color.Primary, "DEV" or "PRT" => Color.Error, "PAG" => Color.Success, "REN" => Color.Secondary, "ANU" => Color.Default, _ => Color.Default
    };

    public static string TextoAccion(string? a) => (a ?? "").Trim().ToUpperInvariant() switch
    {
        "GIR" => "Giro", "ACE" => "Aceptación", "COB" => "Envío a cobranza", "DSC" => "Descuento", "GAR" => "Garantía", "LIB" => "Liberación de garantía", "END" => "Endoso",
        "PAG" => "Pago", "DEV" => "Devolución", "PRT" => "Protesto", "REN" => "Renovación", "ANU" => "Anulación", _ => a ?? ""
    };

    /// <summary>Los estados en los que ya no hay movimientos.</summary>
    public static bool EsFinal(string? e) => (e ?? "").Trim().ToUpperInvariant() is "PAG" or "ANU" or "REN";

    // Botones de flujo del documento (zona Dialog del menu, se reconocen por DES_METODO): cada uno es una accion de la letra.
    private static readonly Dictionary<string, string> _metodos = new(StringComparer.Ordinal)
    {
        ["Aceptar"] = "ACE", ["Cobranza"] = "COB", ["Descontar"] = "DSC", ["Garantia"] = "GAR", ["LiberarGarantia"] = "LIB", ["Endosar"] = "END",
        ["Pagar"] = "PAG", ["Devolver"] = "DEV", ["Protestar"] = "PRT", ["Renovar"] = "REN", ["Anular"] = "ANU"
    };

    /// <summary>La accion (ACE, COB, DSC...) que hace el boton de flujo; null si no es un boton de flujo.</summary>
    public static string? AccionDeMetodo(string? metodo) => _metodos.TryGetValue((metodo ?? "").Trim(), out var a) ? a : null;

    public static bool EsDeFlujo(string? metodo) => AccionDeMetodo(metodo) is not null;

    /// <summary>Que botones de la fila de la lista se ven: Modificar solo en una letra recien girada.</summary>
    public static bool BotonAplica(bool put, string? estado) => !put || (estado ?? "GIR").Trim().ToUpperInvariant() == "GIR";

    /// <summary>Por que el boton de flujo no se puede usar con la letra en ese estado; null = se puede (o no es un boton de flujo). Las transiciones son las de la base.</summary>
    public static string? Motivo(string? metodo, string? estado, LetraCombos c)
    {
        var a = AccionDeMetodo(metodo);
        if (a is null) return null;
        var e = (estado ?? "GIR").Trim().ToUpperInvariant();
        if (c.TRANSICIONES.Any(x => x.COD_ACCION == a && x.COD_ESTADO_ORIGEN == e)) return null;
        return EsFinal(e) ? $"Una letra {TextoEstado(e).ToLowerInvariant()} ya no tiene movimientos." : $"Con la letra en estado \"{TextoEstado(e)}\" no se puede registrar: {TextoAccion(a).ToLowerInvariant()}.";
    }

    /// <summary>Se anexan o quitan facturas solo en una letra girada o aceptada.</summary>
    public static bool AceptaFacturas(string? estado) => (estado ?? "").Trim().ToUpperInvariant() is "GIR" or "ACE";

    /// <summary>Lo primero que falta para anexar una factura (null = se puede).</summary>
    public static string? FaltaAnexar(decimal canjeado, decimal disponible, decimal yaAnexado, decimal nominal)
    {
        if (canjeado <= 0) return "El importe a canjear debe ser mayor a cero.";
        if (canjeado > disponible) return "El importe supera lo que le queda disponible a la factura.";
        if (yaAnexado + canjeado > nominal) return "Lo canjeado supera el valor nominal de la letra.";
        return null;
    }

    /// <summary>Tipos de Caja y Bancos que se ofrecen: el de la accion (DSC entra, DEV sale) o el del sentido de la clase (cobrar entra, pagar sale).</summary>
    public static List<LetraTipoBanco> TiposBanco(string accion, string clase, LetraCombos c)
    {
        var ingreso = accion switch { "DSC" => true, "DEV" => false, _ => clase != PorPagar };
        return c.TIPOS_BANCO.Where(t => t.FLG_INGRESO == ingreso).ToList();
    }

    /// <summary>Plata que mueve el movimiento: pagar o cobrar desde cartera, cobranza, devuelta o protestada; descuento; devolucion.</summary>
    public static bool MueveBanco(string accion, string? estado) => accion is "DSC" or "DEV" || (accion == "PAG" && (estado ?? "").Trim().ToUpperInvariant() is "ACE" or "COB" or "DEV" or "PRT");

    public static LetraPide Pide(string? accion, string? estado)
    {
        var a = (accion ?? "").Trim().ToUpperInvariant();
        var banco = MueveBanco(a, estado);
        return new LetraPide(
            Cuenta: banco || a == "COB", Voucher: banco, Importe: a == "PAG" && banco, Intereses: a is "DSC" or "REN", Comision: a is "DSC" or "DEV" or "PRT" or "REN", Itf: a == "DSC",
            Endosatario: a == "END", Renovacion: a == "REN", Justificacion: a == "ANU");
    }

    /// <summary>Neto que abona el banco en un descuento.</summary>
    public static decimal Neto(decimal saldo, decimal? intereses, decimal? comision, decimal? itf) => saldo - (intereses ?? 0) - (comision ?? 0) - (itf ?? 0);

    /// <summary>Lo primero que falta para registrar el movimiento (null = completo).</summary>
    public static string? Falta(string? accion, string? estado, decimal saldo, DateTime? vencimiento, LetraMovimientoDto d)
    {
        var a = (accion ?? "").Trim().ToUpperInvariant();
        var p = Pide(a, estado);
        if (d.FEC_MOVIMIENTO is null) return "Indica la fecha del movimiento.";
        if (p.Cuenta && (string.IsNullOrWhiteSpace(d.COD_BANCO) || string.IsNullOrWhiteSpace(d.NUM_CUENTA_BANCARIA))) return "Elige la cuenta bancaria.";
        if (a is "DSC" or "DEV" && string.IsNullOrWhiteSpace(d.COD_TIPO_OPERACION_BANCO)) return "Elige el tipo de operación de Caja y Bancos.";
        if (p.Voucher && (d.NUM_OPERACION_BANCARIA is null or <= 0)) return "Indica el número de operación bancaria (voucher).";
        if (p.Importe && (d.VAL_IMPORTE is null or <= 0)) return "El importe debe ser mayor a cero.";
        if (p.Importe && d.VAL_IMPORTE > saldo) return "El importe supera el saldo de la letra.";
        if (a == "DSC" && Neto(saldo, d.VAL_INTERESES, d.VAL_COMISION, d.VAL_ITF) <= 0) return "Los intereses, la comisión y el ITF dejan el neto en cero o menos.";
        if (a == "PRT" && vencimiento is { } v && d.FEC_MOVIMIENTO <= v) return "Solo se protesta una letra vencida: la fecha debe ser posterior al vencimiento.";
        if (p.Endosatario && d.COD_ENTIDAD_ENDOSATARIO is null or 0) return "Elige la entidad a la que se endosa.";
        if (p.Renovacion && string.IsNullOrWhiteSpace(d.NUM_LETRA_CAMBIO_NUEVA)) return "Indica el número de la letra nueva.";
        if (p.Renovacion && (d.FEC_VENCIMIENTO_NUEVO is null || d.FEC_VENCIMIENTO_NUEVO <= d.FEC_MOVIMIENTO)) return "El nuevo vencimiento debe ser posterior a la fecha de la renovación.";
        if (p.Justificacion && string.IsNullOrWhiteSpace(d.DES_OBSERVACION)) return "Escribe la justificación de la anulación.";
        return null;
    }

    /// <summary>Lo primero que falta para grabar la cabecera de la letra (null = completa). A la vista el vencimiento lo pone la base (el dia de la emision).</summary>
    public static string? Falta(LetraGuardarDto d, bool aLaVista)
    {
        if (string.IsNullOrWhiteSpace(d.COD_TIPO_OPERACION)) return "Elige el tipo de operación de la letra.";
        if (string.IsNullOrWhiteSpace(d.COD_TIPO_LETRA)) return "Elige el tipo de letra.";
        if (string.IsNullOrWhiteSpace(d.NUM_LETRA_CAMBIO)) return "Indica el número de la letra.";
        if (d.COD_ENTIDAD is null or 0) return "Elige el cliente o proveedor.";
        if (d.FEC_EMISION is null) return "Indica la fecha de emisión.";
        if (!aLaVista && d.FEC_VENCIMIENTO is null) return "Indica la fecha de vencimiento.";
        if (!aLaVista && d.FEC_VENCIMIENTO < d.FEC_EMISION) return "El vencimiento no puede ser anterior a la emisión.";
        if (string.IsNullOrWhiteSpace(d.COD_MONEDA)) return "Elige la moneda.";
        if (d.VAL_NOMINAL is null or <= 0) return "El valor nominal debe ser mayor a cero.";
        return null;
    }
}
