using System.Globalization;
using System.Text;
using QRCoder;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>
/// QR dinamico de las billeteras (Yape, Plin...). La plantilla es la cadena del QR del comercio (formato EMV interoperable: 00 version, 01 estatico/dinamico, 26-51 cuenta, 52 categoria,
/// 53 moneda, 58 pais, 59 nombre, 60 ciudad, 63 CRC). Se le pone el monto (campo 54), se marca como dinamico (01 = 12) y se recalcula el CRC16. Si trae {MONTO} solo se reemplaza el importe.
/// </summary>
public static class PosQr
{
    public static string FormatoMonto(decimal monto) => Math.Round(monto, 2).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Cadena del QR para cobrar @monto con la plantilla del comercio; null si no hay plantilla, el monto no es valido o la plantilla no es una cadena EMV.</summary>
    public static string? Dinamico(string? plantilla, decimal monto)
    {
        if (string.IsNullOrWhiteSpace(plantilla) || monto <= 0 || FormatoMonto(monto).Length > 13) return null;
        var p = plantilla.Trim();
        if (p.Contains("{MONTO}", StringComparison.Ordinal)) return p.Replace("{MONTO}", FormatoMonto(monto), StringComparison.Ordinal);
        var campos = Campos(p);
        if (campos is null || campos.Count == 0 || campos[0].Tag != "00") return null;
        var sb = new List<(string Tag, string Valor)>();
        var puesto = false;
        foreach (var (tag, valor) in campos)
        {
            if (tag == "63" || tag == "54") continue;
            if (!puesto && string.CompareOrdinal(tag, "54") > 0) { sb.Add(("54", FormatoMonto(monto))); puesto = true; }
            sb.Add((tag, tag == "01" ? "12" : valor));
        }
        if (!puesto) sb.Add(("54", FormatoMonto(monto)));
        var cuerpo = new StringBuilder();
        foreach (var (tag, valor) in sb) cuerpo.Append(tag).Append(valor.Length.ToString("00", CultureInfo.InvariantCulture)).Append(valor);
        cuerpo.Append("6304");
        return cuerpo + Crc16(cuerpo.ToString());
    }

    /// <summary>Campos TLV del primer nivel (etiqueta de 2, largo de 2); null si la cadena no cuadra.</summary>
    public static List<(string Tag, string Valor)>? Campos(string s)
    {
        var r = new List<(string, string)>();
        var i = 0;
        while (i < s.Length)
        {
            if (i + 4 > s.Length || !EsDigitos(s, i, 4) || !int.TryParse(s.AsSpan(i + 2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var largo) || i + 4 + largo > s.Length) return null;
            r.Add((s.Substring(i, 2), s.Substring(i + 4, largo)));
            i += 4 + largo;
        }
        return r;
    }

    private static bool EsDigitos(string s, int desde, int n) { for (var k = desde; k < desde + n; k++) if (s[k] < '0' || s[k] > '9') return false; return true; }

    /// <summary>CRC16-CCITT (polinomio 0x1021, valor inicial 0xFFFF) en 4 hexadecimales mayusculas, como pide el QR EMV.</summary>
    public static string Crc16(string texto)
    {
        ushort crc = 0xFFFF;
        foreach (var b in Encoding.UTF8.GetBytes(texto))
        {
            crc ^= (ushort)(b << 8);
            for (var k = 0; k < 8; k++) crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc.ToString("X4", CultureInfo.InvariantCulture);
    }

    /// <summary>El QR como imagen SVG (texto) lista para mostrar.</summary>
    public static string Svg(string contenido)
    {
        using var gen = new QRCodeGenerator();
        using var datos = gen.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(datos).GetGraphic(4);
    }
}
