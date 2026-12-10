using System.Globalization;
using KONSolutions.Shared.Models.Comercial;
using Microsoft.AspNetCore.Components;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosDashboardVentas
{
    // ---- graficos (SVG armado en C#: en Razor la etiqueta <text> es especial dentro de bloques de codigo) ----
    private static string E(string? t) => System.Net.WebUtility.HtmlEncode(t ?? "");
    private static string Txt(double x, double y, string anchor, string contenido, bool valor = false, string estilo = "") => $"<text x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\"{(valor ? " class=\"val\"" : "")}{(estilo == "" ? "" : $" style=\"{estilo}\"")}>{E(contenido)}</text>";
    private static string Grilla(IEnumerable<decimal> ticks, decimal max, double l, double r, double t, double h, double b, int w) =>
        string.Concat(ticks.Select(v => { var y = t + (h - t - b) * (1 - (double)(v / max)); return $"<line x1=\"{F(l)}\" x2=\"{F(w - r)}\" y1=\"{F(y)}\" y2=\"{F(y)}\" stroke=\"currentColor\" stroke-opacity=\".12\"/>" + Txt(l - 6, y + 4, "end", Corto(v)); }));

    private MarkupString SvgDias()
    {
        var dias = DiasAgrupados(); var cols = TurnosEnDatos(); var max = Techo(dias.Count == 0 ? 0 : dias.Max(x => x.Total));
        const double W = 720, H = 270, L = 48, B = 28, T = 14, R = 8; var bw = (W - L - R) / Math.Max(dias.Count, 1); var paso = Math.Max(1, (int)Math.Ceiling((dias.Count > 12 ? 40 : 56) / bw));   // una etiqueta de eje cada "paso" dias para que no se pisen
        var sb = new System.Text.StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Ventas por día apiladas por turno\" data-chart=\"dias\">");
        sb.Append(Grilla(Ticks(max), max, L, R, T, H, B, (int)W));
        for (var i = 0; i < dias.Count; i++)
        {
            var d = dias[i]; var x = L + i * bw + bw * .18; var w = bw * .64; decimal acc = 0;
            for (var ci = 0; ci < cols.Count; ci++)
            {
                var v = d.PorTurno.GetValueOrDefault(cols[ci].Codigo); if (v <= 0) continue;
                var y0 = T + (H - T - B) * (1 - (double)((acc + v) / max)); var h = (H - T - B) * (double)(v / max);
                sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y0)}\" width=\"{F(w)}\" height=\"{F(Math.Max(h - 1, 0))}\" rx=\"2\" fill=\"{Color(ci)}\"><title>{E(d.Fec.ToString("ddd dd/MM", Cul))} · {E(cols[ci].Nombre)}: {E(M(v))}</title></rect>");
                acc += v;
            }
            if (bw >= 36 || d.Total == dias.Max(z => z.Total)) sb.Append(Txt(x + w / 2, T + (H - T - B) * (1 - (double)(d.Total / max)) - 5, "middle", Corto(d.Total), true));
            if (i % paso == 0) sb.Append(Txt(x + w / 2, H - 9, "middle", d.Fec.ToString(dias.Count > 12 ? "dd/MM" : "ddd dd", Cul)));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }

    private MarkupString SvgHoras()
    {
        var hs = _d!.Horas; var max = Techo(hs.Count == 0 ? 0 : Math.Max(hs.Max(x => x.VENTAS_ULTIMO_DIA), hs.Max(x => x.VENTAS_PERIODO / Math.Max(_dias, 1))));
        const double W = 360, H = 270, L = 40, B = 28, T = 14, R = 10; double h0 = hs.Count == 0 ? 10 : hs.Min(x => x.HORA), h1 = hs.Count == 0 ? 23 : Math.Max(hs.Max(x => x.HORA), h0 + 1);
        double X(int hora) => L + (hora - h0) / (h1 - h0) * (W - L - R); double Y(decimal v) => T + (H - T - B) * (1 - (double)(v / max));
        string Ruta(Func<PosDashHora, decimal> f) => string.Join(" ", hs.Select((x, i) => (i == 0 ? "M" : "L") + F(X(x.HORA)) + " " + F(Y(f(x)))));
        var sb = new System.Text.StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Ventas por hora, último día contra promedio\" data-chart=\"horas\">");
        sb.Append(Grilla(Ticks(max), max, L, R, T, H, B, (int)W));
        var pasoH = Math.Max(1, (int)Math.Ceiling(hs.Count * 30 / (W - L - R)));   // etiquetas de hora sin pisarse
        foreach (var x in hs.Where((x, i) => i % pasoH == 0)) sb.Append(Txt(X(x.HORA), H - 9, "middle", x.HORA + "h"));
        sb.Append($"<path d=\"{Ruta(x => x.VENTAS_PERIODO / Math.Max(_dias, 1))}\" fill=\"none\" stroke=\"#9aa8b8\" stroke-width=\"2\" stroke-dasharray=\"4 3\"/>");
        sb.Append($"<path d=\"{Ruta(x => x.VENTAS_ULTIMO_DIA)}\" fill=\"none\" stroke=\"#2a6f9e\" stroke-width=\"2.5\"/>");
        var pico = hs.Count == 0 ? null : hs.OrderByDescending(x => x.VENTAS_ULTIMO_DIA).First();
        if (pico is not null && pico.VENTAS_ULTIMO_DIA > 0) sb.Append($"<circle cx=\"{F(X(pico.HORA))}\" cy=\"{F(Y(pico.VENTAS_ULTIMO_DIA))}\" r=\"4.5\" fill=\"#2a6f9e\"/>" + (X(pico.HORA) < W * .6 ? Txt(X(pico.HORA) + 9, Y(pico.VENTAS_ULTIMO_DIA) + 4, "start", $"{pico.HORA}h · {Corto(pico.VENTAS_ULTIMO_DIA)}", true) : Txt(X(pico.HORA) - 9, Y(pico.VENTAS_ULTIMO_DIA) + 4, "end", $"{pico.HORA}h · {Corto(pico.VENTAS_ULTIMO_DIA)}", true)));
        return new MarkupString(sb.Append("</svg>").ToString());
    }

    private MarkupString SvgDona(decimal total)
    {
        const double Ro = 70, Ri = 44, Cx = 80, Cy = 80; double ang = -Math.PI / 2;
        var sb = new System.Text.StringBuilder("<svg viewBox=\"0 0 160 160\" width=\"160\" role=\"img\" aria-label=\"Ventas por forma de pago\" data-chart=\"pagos\">");
        for (var i = 0; i < _d!.FormasPago.Count; i++)
        {
            var p = _d.FormasPago[i]; var a = total == 0 ? 0 : (double)(p.IMPORTE / total) * 2 * Math.PI; var a2 = ang + Math.Min(a, 2 * Math.PI - 0.0001); var lg = a > Math.PI ? 1 : 0;
            double P(double r, double an, bool x) => x ? Cx + r * Math.Cos(an) : Cy + r * Math.Sin(an);
            sb.Append($"<path d=\"M{F(P(Ro, ang, true))} {F(P(Ro, ang, false))} A{Ro} {Ro} 0 {lg} 1 {F(P(Ro, a2, true))} {F(P(Ro, a2, false))} L{F(P(Ri, a2, true))} {F(P(Ri, a2, false))} A{Ri} {Ri} 0 {lg} 0 {F(P(Ri, ang, true))} {F(P(Ri, ang, false))}Z\" fill=\"{Color(i)}\" stroke=\"var(--paper,#fff)\" stroke-width=\"2\"><title>{E(p.DES_FORMA_PAGO)}: {E(M(p.IMPORTE))}</title></path>");
            ang = a2;
        }
        sb.Append(Txt(80, 78, "middle", Corto(total), true, "font-size:14px;")).Append(Txt(80, 94, "middle", "cobrado"));
        return new MarkupString(sb.Append("</svg>").ToString());
    }

    private MarkupString SvgPropinas()
    {
        var pd = _d!.PropinasDia; var max = pd.Count == 0 ? 1 : Math.Max(pd.Max(x => x.PROPINAS), 1); const double W = 300, H = 120, B = 20, T = 10; var bw = W / Math.Max(pd.Count, 1);
        var sb = new System.Text.StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" style=\"flex:1;min-width:200px;max-width:420px;\" role=\"img\" aria-label=\"Propinas por día\" data-chart=\"propinas\">");
        for (var i = 0; i < pd.Count; i++)
        {
            var h = (H - B - T) * (double)(pd[i].PROPINAS / max); var x = i * bw + bw * .2;
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(H - B - h)}\" width=\"{F(bw * .6)}\" height=\"{F(h)}\" rx=\"2\" fill=\"#e9a23b\"><title>{E(pd[i].FEC.ToString("dd/MM", Cul))}: {E(M(pd[i].PROPINAS))}</title></rect>");
            sb.Append(Txt(x + bw * .3, H - 6, "middle", pd[i].FEC.ToString(pd.Count > 12 ? "dd" : "ddd", Cul)));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }

}
