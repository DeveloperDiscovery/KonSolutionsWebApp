using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosCajaTurnos
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private readonly string[] _periodos = { "Hoy", "Ayer", "7 días", "Este mes", "Fechas" };
    private string _periodo = "7 días", _turno = "", _sucursal = "", _caja = "", _abierto = ""; private bool _soloDif, _cargando; private string? _error;
    private DateTime _desde = DateTime.Today.AddDays(-6), _hasta = DateTime.Today;
    private PosCajaTurnosResultado? _d; private PosCajaTurnoDetalle? _det;
    private List<PosDashTurno> _turnos = new(); private List<PosCajaLista> _cajas = new(); private List<ComboboxItem> _sucursales = new();

    protected override async Task OnInitializedAsync()
    {
        _sucursales = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.SucursalesCombobox) ?? new();
        await CargarAsync();
    }

    private async Task ElegirPeriodo(string p)
    {
        _periodo = p; var hoy = DateTime.Today;
        switch (p)
        {
            case "Hoy": _desde = _hasta = hoy; break;
            case "Ayer": _desde = _hasta = hoy.AddDays(-1); break;
            case "7 días": _desde = hoy.AddDays(-6); _hasta = hoy; break;
            case "Este mes": _desde = new DateTime(hoy.Year, hoy.Month, 1); _hasta = hoy; break;
            default: return;
        }
        await CargarAsync();
    }
    private async Task FechaCambio(object? v, bool desde)
    {
        if (!DateTime.TryParse(v?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)) return;
        if (desde) _desde = f.Date; else _hasta = f.Date;
        _periodo = "Fechas";
        if (_desde > _hasta) { _error = "La fecha desde no puede pasar de la fecha hasta."; return; }
        await CargarAsync();
    }
    private async Task ElegirTurno(string t) { _turno = t; await CargarAsync(); }

    private async Task<T?> Llamar<T>(string url) where T : class
    {
        try
        {
            var resp = await Http.GetAsync(url); ApiResponse<T>? r = null;
            try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo cargar ({(int)resp.StatusCode})."; return null; }
            return r.Data;
        }
        catch (Exception ex) { _error = ex.Message; return null; }
    }

    private async Task CargarAsync()
    {
        _cargando = true; _error = null; _abierto = ""; _det = null;
        try
        {
            string P(string n, string? v) => string.IsNullOrEmpty(v) ? "" : $"&{n}={Uri.EscapeDataString(v)}";
            var url = $"{ApiRoutes.Comercial.Pos}/caja/turnos?desde={_desde:yyyy-MM-dd}&hasta={_hasta:yyyy-MM-dd}&soloDiferencias={_soloDif.ToString().ToLowerInvariant()}" + P("sucursal", _sucursal) + P("caja", _caja) + P("turno", _turno);
            var d = await Llamar<PosCajaTurnosResultado>(url); if (d is null) return;
            _d = d; if (d.TurnosFiltro.Count > 0) _turnos = d.TurnosFiltro; _cajas = d.Cajas;
        }
        finally { _cargando = false; }
    }

    private static string Clave(PosCajaTurno t) => $"{t.COD_CAJA}|{t.FEC_CIERRE:yyyy-MM-dd}|{t.COD_TURNO}";
    private async Task VerDetalle(PosCajaTurno t)
    {
        var clave = Clave(t); if (_abierto == clave) { _abierto = ""; _det = null; return; }
        var det = await Llamar<PosCajaTurnoDetalle>($"{ApiRoutes.Comercial.Pos}/caja/turnos/detalle?caja={Uri.EscapeDataString(t.COD_CAJA)}&fecha={t.FEC_CIERRE:yyyy-MM-dd}&turno={Uri.EscapeDataString(t.COD_TURNO)}");
        if (det is not null) { _det = det; _abierto = clave; }
    }

    private static string M(decimal v) => "S/ " + v.ToString("N2", Cul);
    private static string MS(decimal v) => (v > 0 ? "+" : v < 0 ? "−" : "") + "S/ " + Math.Abs(v).ToString("N2", Cul);
    private static string Pct(decimal a, decimal b) => b == 0 ? "0%" : (a / b * 100).ToString("0.#", Cul) + "%";
    private static string Clase(decimal dif) => dif > 0 ? "ct-pos" : dif < 0 ? "ct-neg" : "";
    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Corto(decimal v) => Math.Abs(v) >= 1000 ? (v / 1000m).ToString("0.#", Cul) + " mil" : v.ToString("0", Cul);
    private static decimal Techo(decimal max) { if (max <= 0) return 1; var p = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)max))); var n = Math.Ceiling(max / p * 2) / 2 * p; return n <= 0 ? 1 : n; }

    // ---- graficos (SVG armado en C#: en Razor la etiqueta <text> es especial dentro de bloques de codigo) ----
    private static string E(string? t) => System.Net.WebUtility.HtmlEncode(t ?? "");
    private static string Txt(double x, double y, string anchor, string contenido, bool valor = false) => $"<text x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\"{(valor ? " class=\"val\"" : "")}>{E(contenido)}</text>";

    private MarkupString SvgVentas()
    {
        var dias = _d!.Turnos.GroupBy(t => t.FEC_CIERRE.Date).OrderBy(g => g.Key).Select(g => (Fec: g.Key, Efe: g.Sum(x => x.VAL_EFECTIVO), Otr: g.Sum(x => x.VAL_OTROS_MEDIOS))).ToList();
        var max = Techo(dias.Count == 0 ? 0 : dias.Max(d => d.Efe + d.Otr));
        const double W = 720, H = 250, L = 52, B = 28, T = 14, R = 8; var bw = (W - L - R) / Math.Max(dias.Count, 1); var paso = Math.Max(1, (int)Math.Ceiling((dias.Count > 12 ? 40 : 56) / bw));
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Ventas por día en efectivo y otros medios\" data-chart=\"ventas\">");
        foreach (var v in new[] { 0m, max / 2, max }) { var y = T + (H - T - B) * (1 - (double)(v / max)); sb.Append($"<line x1=\"{F(L)}\" x2=\"{F(W - R)}\" y1=\"{F(y)}\" y2=\"{F(y)}\" stroke=\"currentColor\" stroke-opacity=\".12\"/>" + Txt(L - 6, y + 4, "end", Corto(v))); }
        for (var i = 0; i < dias.Count; i++)
        {
            var d = dias[i]; var x = L + i * bw + bw * .18; var w = bw * .64; var hE = (H - T - B) * (double)(d.Efe / max); var hO = (H - T - B) * (double)(d.Otr / max);
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(H - B - hE)}\" width=\"{F(w)}\" height=\"{F(hE)}\" rx=\"2\" fill=\"#2a6f9e\"><title>{E(d.Fec.ToString("ddd dd/MM", Cul))} · efectivo {E(M(d.Efe))}</title></rect>");
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(H - B - hE - hO)}\" width=\"{F(w)}\" height=\"{F(hO)}\" rx=\"2\" fill=\"#2a9d8f\"><title>{E(d.Fec.ToString("ddd dd/MM", Cul))} · otros medios {E(M(d.Otr))}</title></rect>");
            if (bw >= 36 || (d.Efe + d.Otr) == dias.Max(z => z.Efe + z.Otr)) sb.Append(Txt(x + w / 2, H - B - hE - hO - 5, "middle", Corto(d.Efe + d.Otr), true));
            if (i % paso == 0) sb.Append(Txt(x + w / 2, H - 9, "middle", d.Fec.ToString(dias.Count > 12 ? "dd/MM" : "ddd dd", Cul)));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }

    private MarkupString SvgDiferencias(List<PosCajaTurno> cerr)
    {
        var lista = cerr.OrderBy(t => t.FEC_CIERRE).ThenBy(t => t.COD_TURNO).ToList(); var max = Techo(lista.Max(t => Math.Abs(t.VAL_DIFERENCIA ?? 0)));
        const double W = 720, H = 220, L = 52, B = 30, T = 14, R = 8; var bw = (W - L - R) / Math.Max(lista.Count, 1); var cero = T + (H - T - B) / 2; var half = (H - T - B) / 2; var paso = Math.Max(1, (int)Math.Ceiling(46 / bw));
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Diferencia de arqueo por turno\" data-chart=\"diferencias\">");
        foreach (var v in new[] { -max, 0m, max }) { var y = cero - half * (double)(v / max); sb.Append($"<line x1=\"{F(L)}\" x2=\"{F(W - R)}\" y1=\"{F(y)}\" y2=\"{F(y)}\" stroke=\"currentColor\" stroke-opacity=\"{(v == 0 ? ".35" : ".12")}\"/>" + Txt(L - 6, y + 4, "end", v == 0 ? "0" : (v > 0 ? "+" : "−") + Corto(Math.Abs(v)))); }
        for (var i = 0; i < lista.Count; i++)
        {
            var t = lista[i]; var dif = t.VAL_DIFERENCIA ?? 0; var x = L + i * bw + bw * .2; var w = bw * .6; var h = half * (double)(Math.Abs(dif) / max);
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(dif >= 0 ? cero - h : cero)}\" width=\"{F(w)}\" height=\"{F(Math.Max(h, dif == 0 ? 1 : 0))}\" rx=\"2\" fill=\"{(dif > 0 ? "#1f8a4c" : dif < 0 ? "#c0392b" : "#9aa8b8")}\"><title>{E(t.FEC_CIERRE.ToString("dd/MM", Cul))} {E(t.DES_TURNO)} · {E(MS(dif))}</title></rect>");
            if (dif != 0 && (bw >= 40 || Math.Abs(dif) == lista.Max(z => Math.Abs(z.VAL_DIFERENCIA ?? 0)))) sb.Append(Txt(x + w / 2, dif > 0 ? cero - h - 5 : cero + h + 12, "middle", MS(dif).Replace("S/ ", ""), true));
            if (i % paso == 0) sb.Append(Txt(x + w / 2, H - 10, "middle", t.FEC_CIERRE.ToString("dd/MM", Cul)));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }
}
