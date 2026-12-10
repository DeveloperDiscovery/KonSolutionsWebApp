using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KONSolutions.Shared.Models.Finanzas;
using MudBlazor;

namespace KONSolutions.Web.Pages.Finanzas;

/// <summary>Lo que se leyo de un archivo de extracto: las lineas, lo que no se pudo leer y los saldos que se deducen de la columna de saldo (si el archivo la trae).</summary>
public sealed record ExtractoLeido(List<ExtractoLineaDto> Lineas, List<string> Errores, decimal? SaldoInicial, decimal? SaldoFinal);

/// <summary>Reglas de pantalla de Conciliacion Bancaria (la base y la API vuelven a exigirlo todo). Aqui vive la lectura del CSV del banco, para probarla sin pantalla.</summary>
public static class ConciliacionBancariaReglas
{
    public const string Tabla = "FINANZAS.EXTRACTOS_BANCARIOS";
    public const string Conciliar = "Conciliar", Anular = "Anular", Cerrar = "Cerrar", Reabrir = "Reabrir";
    public const string Pendiente = "PEN", Sugerida = "SUG", Conciliada = "CON", Ignorada = "IGN";

    public static string TextoLinea(string? estado) => (estado ?? "").Trim().ToUpperInvariant() switch
    {
        Pendiente => "Pendiente", Sugerida => "Sugerida", Conciliada => "Conciliada", Ignorada => "Ignorada", _ => estado ?? ""
    };

    public static Color ColorLinea(string? estado) => (estado ?? "").Trim().ToUpperInvariant() switch
    {
        Pendiente => Color.Warning, Sugerida => Color.Info, Conciliada => Color.Success, Ignorada => Color.Default, _ => Color.Default
    };

    public static string TextoMatch(string? tipo) => (tipo ?? "").Trim().ToUpperInvariant() switch
    {
        "EXA" => "Número de operación", "MFE" => "Importe y fecha", "MAN" => "Manual", "AJU" => "Ajuste", _ => tipo ?? ""
    };

    /// <summary>Lo que se puede hacer con una linea segun su estado.</summary>
    public static bool Seleccionable(string? estado) => (estado ?? "").Trim().ToUpperInvariant() is Pendiente or Sugerida;

    /// <summary>Que botones de la fila se ven en la lista de extractos: Conciliar y Anular solo en un extracto vigente.</summary>
    public static bool BotonExtracto(string? metodo, string? estado)
    {
        var m = (metodo ?? "").Trim();
        if (m is Conciliar or Anular) return (estado ?? "REG").Trim().ToUpperInvariant() == "REG";
        return m is not (Cerrar or Reabrir);
    }

    /// <summary>Que botones de la fila se ven en la lista de conciliaciones: Cerrar solo si esta abierta, Reabrir solo si esta cerrada.</summary>
    public static bool BotonConciliacion(string? metodo, string? estado)
    {
        var e = (estado ?? "ABI").Trim().ToUpperInvariant();
        return (metodo ?? "").Trim() switch { Cerrar => e == "ABI", Reabrir => e == "CER", Conciliar or Anular => false, _ => true };
    }

    public static string TextoEstadoConciliacion(string? e) => (e ?? "").Trim().ToUpperInvariant() switch { "ABI" => "Abierta", "CER" => "Cerrada", "ANU" => "Anulada", _ => e ?? "" };
    public static string TextoEstadoExtracto(string? e) => (e ?? "").Trim().ToUpperInvariant() switch { "REG" => "Vigente", "ANU" => "Anulado", _ => e ?? "" };

    /// <summary>Diferencia entre lo que suman las lineas del banco y las operaciones elegidas (0 = cuadra).</summary>
    public static decimal Diferencia(IEnumerable<ExtractoLinea> lineas, IEnumerable<ConciliacionCandidato> operaciones)
        => Math.Round(lineas.Sum(l => l.VAL_FIRMADO) - operaciones.Sum(o => o.VAL_FIRMADO), 2);

    public static bool PuedeConciliar(IReadOnlyCollection<ExtractoLinea> lineas, IReadOnlyCollection<ConciliacionCandidato> operaciones)
        => lineas.Count > 0 && operaciones.Count > 0 && lineas.All(l => Seleccionable(l.COD_ESTADO_LINEA)) && Diferencia(lineas, operaciones) == 0;

    /// <summary>Hash del archivo (SHA-256 en hexadecimal): la base lo usa para no cargar dos veces el mismo archivo.</summary>
    public static string Hash(string texto) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((texto ?? "").Trim()))).ToLowerInvariant();

    /// <summary>Decodifica los bytes del archivo: UTF-8 y, si trae caracteres invalidos (los bancos suelen exportar en ANSI), Latin-1.</summary>
    public static string Decodificar(byte[] bytes)
    {
        var s = new UTF8Encoding(false, false).GetString(bytes).TrimStart('﻿');
        return s.Contains('�') ? Encoding.Latin1.GetString(bytes) : s;
    }

    // ── lectura del CSV ──
    public static ExtractoLeido Leer(string? texto, ConciliacionFormato f)
    {
        var lineas = new List<ExtractoLineaDto>(); var errores = new List<string>(); var saldos = new List<decimal?>();
        if (string.IsNullOrWhiteSpace(texto)) { errores.Add("El archivo está vacío."); return new(lineas, errores, null, null); }
        var sep = string.IsNullOrEmpty(f.COD_SEPARADOR) ? ';' : f.COD_SEPARADOR[0];
        var filas = texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (var i = f.NUM_FILAS_SALTAR; i < filas.Length; i++)
        {
            var fila = filas[i]; var n = i + 1;
            if (string.IsNullOrWhiteSpace(fila)) continue;
            var c = Partir(fila, sep);
            string? Col(int? k) => k is > 0 && k <= c.Count ? c[k.Value - 1].Trim() : null;
            if (!DateTime.TryParseExact(Col(f.NUM_COL_FECHA), f.DES_FORMATO_FECHA, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fec)) { errores.Add($"Fila {n}: la fecha «{Col(f.NUM_COL_FECHA)}» no tiene el formato {f.DES_FORMATO_FECHA}."); continue; }
            DateTime? fval = null;
            if (f.NUM_COL_FECHA_VALOR is > 0 && DateTime.TryParseExact(Col(f.NUM_COL_FECHA_VALOR), f.DES_FORMATO_FECHA, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fv)) fval = fv;
            decimal cargo, abono;
            if (f.NUM_COL_IMPORTE is > 0)
            {
                if (!Numero(Col(f.NUM_COL_IMPORTE), f.FLG_COMA_DECIMAL, out var imp)) { errores.Add($"Fila {n}: el importe «{Col(f.NUM_COL_IMPORTE)}» no es un número."); continue; }
                abono = imp > 0 ? imp : 0; cargo = imp < 0 ? -imp : 0;
            }
            else
            {
                if (!Numero(Col(f.NUM_COL_CARGO), f.FLG_COMA_DECIMAL, out var ca) || !Numero(Col(f.NUM_COL_ABONO), f.FLG_COMA_DECIMAL, out var ab)) { errores.Add($"Fila {n}: el cargo o el abono no es un número."); continue; }
                cargo = Math.Abs(ca); abono = Math.Abs(ab);
            }
            if (cargo == 0 && abono == 0) { errores.Add($"Fila {n}: no tiene importe (se omite)."); continue; }
            if (cargo > 0 && abono > 0) { errores.Add($"Fila {n}: trae cargo y abono a la vez."); continue; }
            decimal? saldo = null;
            if (f.NUM_COL_SALDO is > 0 && Numero(Col(f.NUM_COL_SALDO), f.FLG_COMA_DECIMAL, out var sd) && !string.IsNullOrWhiteSpace(Col(f.NUM_COL_SALDO))) saldo = sd;
            lineas.Add(new ExtractoLineaDto { FEC_MOVIMIENTO = fec, FEC_VALOR = fval, DES_GLOSA = Col(f.NUM_COL_GLOSA), NUM_OPERACION_BANCARIA = Col(f.NUM_COL_NUMERO) is { Length: > 0 } nu ? nu : null, VAL_CARGO = cargo, VAL_ABONO = abono, VAL_SALDO = saldo });
            saldos.Add(saldo);
        }
        // el archivo puede venir del mas nuevo al mas viejo: se ordena por fecha sin perder el orden del banco dentro del dia
        if (lineas.Count > 1 && lineas[0].FEC_MOVIMIENTO > lineas[^1].FEC_MOVIMIENTO) lineas.Reverse();
        decimal? ini = null, fin = null;
        if (lineas.Count > 0 && lineas[0].VAL_SALDO is { } s0) ini = s0 - (lineas[0].VAL_ABONO - lineas[0].VAL_CARGO);
        if (lineas.Count > 0 && lineas[^1].VAL_SALDO is { } s1) fin = s1;
        if (lineas.Count == 0 && errores.Count == 0) errores.Add("No se encontraron movimientos en el archivo.");
        return new(lineas, errores, ini, fin);
    }

    private static List<string> Partir(string fila, char sep)
    {
        var r = new List<string>(); var sb = new StringBuilder(); var comillas = false;
        for (var i = 0; i < fila.Length; i++)
        {
            var ch = fila[i];
            if (ch == '"') { if (comillas && i + 1 < fila.Length && fila[i + 1] == '"') { sb.Append('"'); i++; } else comillas = !comillas; }
            else if (ch == sep && !comillas) { r.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        r.Add(sb.ToString());
        return r;
    }

    /// <summary>Numero del banco: miles y decimales segun el formato, (123.45) o 123.45- como negativo, sin simbolo de moneda. Vacio = 0.</summary>
    public static bool Numero(string? t, bool comaDecimal, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(t)) return true;
        var s = t.Trim().Replace("S/", "").Replace("$", "").Replace(" ", "").Replace(" ", "");
        var neg = false;
        if (s.StartsWith('(') && s.EndsWith(')')) { neg = true; s = s[1..^1]; }
        if (s.EndsWith('-')) { neg = true; s = s[..^1]; }
        if (s.StartsWith('-')) { neg = !neg; s = s[1..]; }
        s = comaDecimal ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)) return false;
        valor = neg ? -v : v;
        return true;
    }
}
