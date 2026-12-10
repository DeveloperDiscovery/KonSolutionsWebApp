using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosProductosVendidos
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private static readonly string[] Paleta = { "#2a6f9e", "#2a9d8f", "#e9a23b", "#8e6bbf", "#9aa8b8", "#c0392b", "#6a994e" };
    private readonly string[] _periodos = { "Hoy", "Ayer", "7 días", "Este mes", "Fechas" };
    private readonly (string, string)[] _tipos = { ("", "Todos"), ("SALON", "Salón"), ("DELIVERY", "Delivery"), ("PARA LLEVAR", "Para llevar") };
    private string _periodo = "7 días", _turno = "", _tipo = "", _sucursal = "", _moneda = "PEN", _grupo = "", _familia = "", _sub = "", _tab = "dashboard", _medida = "i", _buscar = "", _orden = "importe";
    private bool _desc = true, _masFiltros, _cargando;
    private int _horD = 0, _horH = 23;
    private string? _error;
    private DateTime _desde = DateTime.Today.AddDays(-6), _hasta = DateTime.Today;
    private PosVentasPorProducto? _d;
    private List<PosDashTurno> _turnos = new();
    private List<ComboboxItem> _sucursales = new(), _monedas = new();
    private readonly HashSet<string> _abiertos = new();
    // clasificaciones que ya se vieron (sirven para los combos aunque un filtro deje un solo grupo)
    private readonly Dictionary<(string, string, string), (string, string, string)> _clasif = new();
    private double _zoom = 1.0; private const string ZoomClave = "pos_productos_vendidos_zoom";

    private string RangoTexto => $"Del {_desde:dd/MM/yyyy} al {_hasta:dd/MM/yyyy}{(string.IsNullOrEmpty(_turno) ? "" : " · " + (_turnos.FirstOrDefault(t => t.COD_TURNO == _turno)?.DES_TURNO ?? _turno))} · {_moneda}";

    protected override async Task OnInitializedAsync()
    {
        try { var v = await LocalStorage.GetItemAsync<string>(ZoomClave); if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && z >= 0.5 && z <= 1.5) _zoom = Math.Round(z, 2); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
        _sucursales = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.SucursalesCombobox) ?? new();
        _monedas = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.MonedasCombobox) ?? new();
        if (_monedas.Count > 0 && !_monedas.Any(m => m.Id.Trim() == _moneda)) _moneda = _monedas[0].Id.Trim();
        await CargarAsync();
    }

    private async Task CambiarZoom(double? delta)
    {
        _zoom = delta is null ? 1.0 : Math.Clamp(Math.Round(_zoom + delta.Value, 1), 0.5, 1.5);
        try { await LocalStorage.SetItemAsync(ZoomClave, _zoom.ToString(CultureInfo.InvariantCulture)); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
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
    private async Task ElegirTipo(string t) { _tipo = t; await CargarAsync(); }

    private async Task CargarAsync()
    {
        _cargando = true; _error = null;
        try
        {
            string P(string n, string? v) => string.IsNullOrEmpty(v) ? "" : $"&{n}={Uri.EscapeDataString(v)}";
            var url = $"{ApiRoutes.Comercial.Pos}/productos-vendidos?desde={_desde:yyyy-MM-dd}&hasta={_hasta:yyyy-MM-dd}&horDesde={_horD}&horHasta={_horH}&moneda={Uri.EscapeDataString(_moneda)}"
                + P("sucursal", _sucursal) + P("turno", _turno) + P("tipo", _tipo) + P("grupo", _grupo) + P("familia", _familia) + P("subfamilia", _sub);
            var resp = await Http.GetAsync(url);
            ApiResponse<PosVentasPorProducto>? r = null;
            try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<PosVentasPorProducto>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success || r.Data is null) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo cargar el reporte ({(int)resp.StatusCode})."; return; }
            _d = r.Data; if (_d.Turnos.Count > 0) _turnos = _d.Turnos;
            foreach (var g in _d.Grupos) _clasif[(g.COD_GRUPO_PRODUCTO ?? "", g.COD_FAMILIA_PRODUCTO ?? "", g.COD_SUB_FAMILIA_PRODUCTO ?? "")] = (g.DES_GRUPO ?? g.COD_GRUPO_PRODUCTO ?? "", g.DES_FAMILIA ?? g.COD_FAMILIA_PRODUCTO ?? "", g.DES_SUB_FAMILIA ?? g.COD_SUB_FAMILIA_PRODUCTO ?? "");
        }
        catch (Exception ex) { _error = ex.Message; }
        finally { _cargando = false; }
    }

    // ---- clasificaciones para los filtros ----
    private record Opc(string Cod, string Des);
    private IEnumerable<Opc> Grupos() => _clasif.GroupBy(c => c.Key.Item1).Select(g => new Opc(g.Key, g.First().Value.Item1)).OrderBy(o => o.Des);
    private IEnumerable<Opc> Familias() => _clasif.Where(c => c.Key.Item1 == _grupo).GroupBy(c => c.Key.Item2).Select(g => new Opc(g.Key, g.First().Value.Item2)).OrderBy(o => o.Des);
    private IEnumerable<Opc> Subfamilias() => _clasif.Where(c => c.Key.Item1 == _grupo && c.Key.Item2 == _familia).Select(c => new Opc(c.Key.Item3, c.Value.Item3)).OrderBy(o => o.Des);

    // ---- reporte por producto ----
    private IEnumerable<PosPvProducto> Productos()
    {
        if (_d is null) return Enumerable.Empty<PosPvProducto>();
        var q = _d.Productos.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(_buscar)) q = q.Where(p => (p.DES_PRODUCTO ?? "").Contains(_buscar, StringComparison.OrdinalIgnoreCase) || (p.DES_FAMILIA ?? "").Contains(_buscar, StringComparison.OrdinalIgnoreCase) || (p.DES_SUB_FAMILIA ?? "").Contains(_buscar, StringComparison.OrdinalIgnoreCase) || p.COD_PRODUCTO.Contains(_buscar, StringComparison.OrdinalIgnoreCase));
        Func<PosPvProducto, object> clave = _orden switch
        {
            "producto" => p => p.DES_PRODUCTO ?? "", "familia" => p => (p.DES_FAMILIA ?? "") + "/" + (p.DES_SUB_FAMILIA ?? ""), "unidades" => p => p.UNIDADES, "pedidos" => p => p.PEDIDOS,
            "variacion" => p => p.IMPORTE_ANTERIOR == 0 ? decimal.MinValue : (p.IMPORTE - p.IMPORTE_ANTERIOR) / p.IMPORTE_ANTERIOR, _ => p => p.IMPORTE
        };
        return _desc ? q.OrderByDescending(clave) : q.OrderBy(clave);
    }
    private void Ordenar(string col) { if (_orden == col) _desc = !_desc; else { _orden = col; _desc = col is not ("producto" or "familia"); } }
    private string Flecha(string col) => _orden == col ? (_desc ? " ▼" : " ▲") : "";

    private async Task ExportarCsv()
    {
        static string C(string? t) => "\"" + (t ?? "").Replace("\"", "\"\"") + "\"";
        static string N(decimal v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        var sb = new StringBuilder("Codigo,Producto,Grupo,Familia,Subfamilia,Unidades,Importe,Pedidos,Precio promedio,Unidades anteriores,Importe anterior\r\n");
        foreach (var f in Productos())
            sb.Append($"{C(f.COD_PRODUCTO)},{C(f.DES_PRODUCTO)},{C(f.DES_GRUPO)},{C(f.DES_FAMILIA)},{C(f.DES_SUB_FAMILIA)},{N(f.UNIDADES)},{N(f.IMPORTE)},{f.PEDIDOS},{(f.PRECIO_PROMEDIO is { } p ? N(p) : "")},{N(f.UNIDADES_ANTERIOR)},{N(f.IMPORTE_ANTERIOR)}\r\n");
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        await JS.InvokeVoidAsync("blobViewer.descargar", bytes, $"productos-vendidos-{_desde:yyyyMMdd}-{_hasta:yyyyMMdd}.csv", "text/csv");
    }

    // ---- arbol grupo / familia / subfamilia ----
    private void Alternar(string clave) { if (!_abiertos.Remove(clave)) _abiertos.Add(clave); }
    private RenderFragment Fila(int nivel, string clave, string? nombre, decimal unidades, decimal importe, decimal anterior, decimal total, bool conHijos, bool abierto) => __b =>
    {
        var medida = _medida == "i" ? importe : unidades; var pct = total == 0 ? 0 : (double)(medida / total) * 100;
        __b.OpenElement(0, "tr"); __b.AddAttribute(1, "class", "pv-l" + nivel); __b.AddAttribute(2, "data-fila", clave);
        __b.OpenElement(3, "td");
        if (conHijos) { __b.OpenElement(4, "button"); __b.AddAttribute(5, "type", "button"); __b.AddAttribute(6, "class", "pv-tog"); __b.AddAttribute(7, "aria-expanded", abierto ? "true" : "false"); __b.AddAttribute(8, "data-alternar", clave); __b.AddAttribute(9, "onclick", EventCallback.Factory.Create(this, () => Alternar(clave))); __b.AddContent(10, nombre); __b.CloseElement(); }
        else { __b.OpenElement(11, "span"); __b.AddAttribute(12, "class", "pv-leaf"); __b.CloseElement(); __b.AddContent(13, nombre); }
        __b.CloseElement();
        __b.AddMarkupContent(14, $"<td>{unidades.ToString("N0", Cul)}</td><td>{M(importe)}</td><td>{DeltaCorto(importe, anterior).Value}</td><td><div style='display:flex;align-items:center;gap:8px'><div class='pv-bar'><div style='width:{F(pct)}%;background:{Color(nivel == 0 ? 0 : nivel == 1 ? 1 : 2)}'></div></div><span style='min-width:44px;text-align:right'>{Pct(medida, total)}</span></div></td>");
        __b.CloseElement();
    };

    // ---- formato ----
    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private string M(decimal v) => (_moneda == "USD" ? "US$ " : "S/ ") + v.ToString("N0", Cul);
    private string M2(decimal v) => (_moneda == "USD" ? "US$ " : "S/ ") + v.ToString("N2", Cul);
    private static string Corto(decimal v) => v >= 1000 ? (v / 1000m).ToString("0.#", Cul) + " mil" : v.ToString("0", Cul);
    private static string Pct(decimal a, decimal b) => b == 0 ? "0%" : (a / b * 100).ToString("0.#", Cul) + "%";
    private static string Color(int i) => Paleta[i % Paleta.Length];
    private static decimal Techo(decimal max) { if (max <= 0) return 1; var p = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)max))); var n = Math.Ceiling(max / p * 2) / 2 * p; return n <= 0 ? 1 : n; }
    private static IEnumerable<decimal> Ticks(decimal max) => new[] { 0m, max / 4, max / 2, max * 3 / 4, max };
    private MarkupString Delta(decimal actual, decimal? previo)
    {
        if (previo is null || previo == 0) return new MarkupString("<span style='opacity:.6'>sin período previo</span>");
        var p = (actual - previo.Value) / previo.Value * 100;
        return new MarkupString($"<span class='{(p >= 0 ? "pv-up" : "pv-down")}'>{(p >= 0 ? "▲" : "▼")} {Math.Abs(p).ToString("0.#", Cul)}%</span> vs. período anterior");
    }
    private MarkupString Delta(int actual, int? previo) => Delta((decimal)actual, previo is null ? null : (decimal?)previo);
    private static MarkupString DeltaCorto(decimal actual, decimal previo)
    {
        if (previo == 0) return new MarkupString(actual == 0 ? "—" : "<span style='opacity:.6'>nuevo</span>");
        var p = (actual - previo) / previo * 100;
        return new MarkupString($"<span class='{(p >= 0 ? "pv-up" : "pv-down")}'>{(p >= 0 ? "▲" : "▼")} {Math.Abs(p).ToString("0.#", Cul)}%</span>");
    }

    // ---- graficos (SVG armado en C#: en Razor la etiqueta <text> es especial dentro de bloques de codigo) ----
    private static string E(string? t) => System.Net.WebUtility.HtmlEncode(t ?? "");
    private static string Txt(double x, double y, string anchor, string contenido, bool valor = false) => $"<text x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\"{(valor ? " class=\"val\"" : "")}>{E(contenido)}</text>";
    private static string Grilla(decimal max, double l, double r, double t, double h, double b, int w) =>
        string.Concat(Ticks(max).Select(v => { var y = t + (h - t - b) * (1 - (double)(v / max)); return $"<line x1=\"{F(l)}\" x2=\"{F(w - r)}\" y1=\"{F(y)}\" y2=\"{F(y)}\" stroke=\"currentColor\" stroke-opacity=\".12\"/>" + Txt(l - 6, y + 4, "end", Corto(v)); }));

    private record TurnoCol(string Codigo, string Nombre);
    private List<TurnoCol> TurnosEnDatos() => _d is null ? new() : _d.DiasTurnos.GroupBy(x => x.COD_TURNO ?? "").OrderBy(g => g.Key == "" ? "~" : g.Key).Select(g => new TurnoCol(g.Key, string.IsNullOrEmpty(g.Key) ? "Sin turno" : (g.First().DES_TURNO ?? g.Key))).ToList();

    private MarkupString SvgDias()
    {
        var dias = _d!.DiasTurnos.GroupBy(x => x.FEC.Date).OrderBy(g => g.Key).Select(g => (Fec: g.Key, PorTurno: g.GroupBy(x => x.COD_TURNO ?? "").ToDictionary(x => x.Key, x => x.Sum(y => y.IMPORTE)))).ToList();
        var cols = TurnosEnDatos(); var totales = dias.Select(d => d.PorTurno.Values.Sum()).ToList(); var max = Techo(totales.Count == 0 ? 0 : totales.Max());
        const double W = 720, H = 270, L = 48, B = 28, T = 14, R = 8; var bw = (W - L - R) / Math.Max(dias.Count, 1); var paso = Math.Max(1, (int)Math.Ceiling((dias.Count > 12 ? 40 : 56) / bw));
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Ventas por día apiladas por turno\" data-chart=\"dias\">");
        sb.Append(Grilla(max, L, R, T, H, B, (int)W));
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
            if (bw >= 36 || totales[i] == totales.Max()) sb.Append(Txt(x + w / 2, T + (H - T - B) * (1 - (double)(totales[i] / max)) - 5, "middle", Corto(totales[i]), true));
            if (i % paso == 0) sb.Append(Txt(x + w / 2, H - 9, "middle", d.Fec.ToString(dias.Count > 12 ? "dd/MM" : "ddd dd", Cul)));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }

    private MarkupString SvgHoras()
    {
        var hs = _d!.Horas; var max = Techo(hs.Count == 0 ? 0 : hs.Max(x => x.IMPORTE_PROMEDIO_DIA));
        const double W = 360, H = 270, L = 40, B = 28, T = 14, R = 10; var n = Math.Max(hs.Count, 1); var bw = (W - L - R) / n;
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Ventas promedio por hora\" data-chart=\"horas\">");
        sb.Append(Grilla(max, L, R, T, H, B, (int)W));
        var pasoH = Math.Max(1, (int)Math.Ceiling(34 / bw)); var pico = hs.Count == 0 ? 0 : hs.Max(x => x.IMPORTE_PROMEDIO_DIA);
        for (var i = 0; i < hs.Count; i++)
        {
            var x = L + i * bw + bw * .15; var w = bw * .7; var h = (H - T - B) * (double)(hs[i].IMPORTE_PROMEDIO_DIA / max);
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(H - B - h)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"2\" fill=\"#2a6f9e\"><title>{hs[i].HORA}h: {E(M(hs[i].IMPORTE_PROMEDIO_DIA))} por día · {hs[i].UNIDADES:N0} unidades en el período</title></rect>");
            if (hs[i].IMPORTE_PROMEDIO_DIA == pico && pico > 0) sb.Append(Txt(x + w / 2 < W * .6 ? x : x + w, H - B - h - 5, x + w / 2 < W * .6 ? "start" : "end", $"{hs[i].HORA}h · {Corto(hs[i].IMPORTE_PROMEDIO_DIA)}", true));
            if (i % pasoH == 0) sb.Append(Txt(x + w / 2, H - 9, "middle", hs[i].HORA + "h"));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }
}
