using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Logistica;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Services;
using Microsoft.JSInterop;

namespace KONSolutions.Web.Pages.Logistica;

public partial class LogisticaConsumoDashboard
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private static readonly string[] Paleta = { "#2a6f9e", "#2a9d8f", "#e9a23b", "#8e6bbf", "#9aa8b8", "#c0392b", "#6a994e" };
    private readonly string[] _periodos = { "Hoy", "Ayer", "7 días", "Este mes", "Fechas" };
    private readonly (string, string)[] _tipos = { ("", "Todo"), ("I", "Insumos"), ("R", "Reventa") };
    private readonly (string, string)[] _estados = { ("", "Todos"), ("CRITICO", "Por agotarse"), ("BAJO", "Bajo"), ("RIESGO", "Riesgo"), ("OK", "Bien"), ("COMPRAR", "A comprar") };
    private string _periodo = "7 días", _turno = "", _tipo = "", _sucursal = "", _almacen = "", _grupo = "", _familia = "", _sub = "", _tab = "dashboard", _estado = "";
    private int _horD = 0, _horH = 23, _base = 14, _cubrir = 7;
    private bool _soloPer, _otros, _mismoDia, _masFiltros, _cargando;
    private string? _error;
    private DateTime _desde = DateTime.Today.AddDays(-6), _hasta = DateTime.Today;
    private ConsumoDashboard? _d;
    private List<ConsumoTurno> _turnos = new();
    private List<ComboboxItem> _sucursales = new(), _almacenes = new(), _productos = new();
    private List<PerecibilidadClasificacion> _clasif = new();
    private List<Perecibilidad> _reglas = new();
    // edicion en la tabla de proyeccion
    private string? _edita; private bool _editPer; private int _editDias;
    // nueva regla
    private string _nNivel = "F", _nGrupo = "", _nFamilia = "", _nSub = ""; private bool _nPer = true; private int _nDias = 3; private ComboboxItem? _nProducto;
    private double _zoom = 1.0; private const string ZoomClave = "consumo_dashboard_zoom";

    private string RangoTexto => $"Del {_desde:dd/MM/yyyy} al {_hasta:dd/MM/yyyy}{(string.IsNullOrEmpty(_turno) ? "" : " · " + (_turnos.FirstOrDefault(t => t.COD_TURNO == _turno)?.DES_TURNO ?? _turno))}";

    protected override async Task OnInitializedAsync()
    {
        try { var v = await LocalStorage.GetItemAsync<string>(ZoomClave); if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && z >= 0.5 && z <= 1.5) _zoom = Math.Round(z, 2); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
        _sucursales = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.SucursalesCombobox) ?? new();
        _almacenes = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Logistica.AlmacenesCombobox) ?? new();
        var cl = await Llamar<List<PerecibilidadClasificacion>>(HttpMethod.Get, $"{ApiRoutes.Logistica.Consumo}/perecibilidad/clasificaciones");
        _clasif = cl?.Data ?? new(); var errClasif = cl is null ? _error : null;
        await CargarAsync();
        if (errClasif is not null && _error is null) _error = "No se pudieron cargar los grupos y familias: " + errClasif;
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

    /// <summary>Llama a la API y devuelve su respuesta; si falla, deja el motivo en _error.</summary>
    private async Task<ApiResponse<T>?> Llamar<T>(HttpMethod metodo, string url, object? cuerpo = null)
    {
        try
        {
            using var req = new HttpRequestMessage(metodo, url);
            if (cuerpo is not null) req.Content = JsonContent.Create(cuerpo);
            var resp = await Http.SendAsync(req);
            ApiResponse<T>? r = null;
            try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo completar la operación ({(int)resp.StatusCode})."; return null; }
            return r;
        }
        catch (Exception ex) { _error = ex.Message; return null; }
    }

    private async Task CargarAsync()
    {
        _cargando = true; _error = null;
        try
        {
            string P(string n, string? v) => string.IsNullOrEmpty(v) ? "" : $"&{n}={Uri.EscapeDataString(v)}";
            var url = $"{ApiRoutes.Logistica.Consumo}/dashboard?desde={_desde:yyyy-MM-dd}&hasta={_hasta:yyyy-MM-dd}&horDesde={_horD}&horHasta={_horH}&diasBase={_base}&diasCubrir={_cubrir}&soloPerecibles={_soloPer.ToString().ToLowerInvariant()}&incluirOtros={_otros.ToString().ToLowerInvariant()}&mismoDiaSemana={_mismoDia.ToString().ToLowerInvariant()}"
                + P("sucursal", _sucursal) + P("almacen", _almacen) + P("turno", _turno) + P("tipo", _tipo) + P("grupo", _grupo) + P("familia", _familia) + P("subfamilia", _sub);
            var r = await Llamar<ConsumoDashboard>(HttpMethod.Get, url);
            if (r?.Data is null) return;
            _d = r.Data; if (_d.Turnos.Count > 0) _turnos = _d.Turnos;
        }
        finally { _cargando = false; }
    }

    // ---- perecibilidad ----
    private async Task CargarReglasAsync() { var r = await Llamar<List<Perecibilidad>>(HttpMethod.Get, $"{ApiRoutes.Logistica.Consumo}/perecibilidad"); if (r?.Data is not null) _reglas = r.Data; }

    private void Editar(ConsumoProyeccion f) { _edita = f.COD_PRODUCTO; _editPer = f.FLG_PERECIBLE; _editDias = f.NUM_DIAS_VIDA_UTIL ?? 3; }
    private async Task GuardarProducto()
    {
        if (_edita is null) return; _error = null;
        var r = await Llamar<int>(HttpMethod.Put, $"{ApiRoutes.Logistica.Consumo}/perecibilidad", new PerecibilidadGuardarDto { COD_NIVEL = "P", COD_PRODUCTO = _edita, FLG_PERECIBLE = _editPer, NUM_DIAS_VIDA_UTIL = _editPer ? _editDias : null });
        if (r is null) return;
        _edita = null; await CargarAsync();
    }
    private async Task GuardarRegla()
    {
        _error = null;
        var dto = new PerecibilidadGuardarDto { COD_NIVEL = _nNivel, FLG_PERECIBLE = _nPer, NUM_DIAS_VIDA_UTIL = _nPer ? _nDias : null };
        if (_nNivel == "P") { if (_nProducto is null) { _error = "Elige el producto."; return; } dto.COD_PRODUCTO = _nProducto.Id.Trim(); }
        else
        {
            if (_nGrupo == "" || _nFamilia == "") { _error = "Elige el grupo y la familia."; return; }
            if (_nNivel == "S" && _nSub == "") { _error = "Elige la subfamilia."; return; }
            dto.COD_GRUPO_PRODUCTO = _nGrupo; dto.COD_FAMILIA_PRODUCTO = _nFamilia; if (_nNivel == "S") dto.COD_SUB_FAMILIA_PRODUCTO = _nSub;
        }
        var r = await Llamar<int>(HttpMethod.Put, $"{ApiRoutes.Logistica.Consumo}/perecibilidad", dto);
        if (r is null) return;
        await CargarReglasAsync(); await CargarAsync();
    }
    private async Task EliminarRegla(int num)
    {
        _error = null;
        var r = await Llamar<bool>(HttpMethod.Delete, $"{ApiRoutes.Logistica.Consumo}/perecibilidad/{num}");
        if (r is null) return;
        await CargarReglasAsync(); await CargarAsync();
    }
    private async Task<IEnumerable<ComboboxItem>> BuscarProducto(string texto, CancellationToken ct)
    {
        if (_productos.Count == 0) _productos = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.ProductosCombobox) ?? new();
        if (string.IsNullOrWhiteSpace(texto) || texto.Length < 2) return _productos.Take(15);
        return _productos.Where(p => p.Texto.Contains(texto, StringComparison.OrdinalIgnoreCase) || p.Id.Contains(texto, StringComparison.OrdinalIgnoreCase)).Take(30);
    }

    // ---- clasificaciones ----
    private record Opc(string Cod, string Des);
    private IEnumerable<Opc> Grupos() => _clasif.GroupBy(c => c.COD_GRUPO_PRODUCTO).Select(g => new Opc(g.Key, g.First().DES_GRUPO_PRODUCTO ?? g.Key)).OrderBy(o => o.Des);
    private IEnumerable<Opc> FamiliasDe(string grupo) => _clasif.Where(c => c.COD_GRUPO_PRODUCTO == grupo && c.COD_FAMILIA_PRODUCTO is not null).GroupBy(c => c.COD_FAMILIA_PRODUCTO!).Select(g => new Opc(g.Key, g.First().DES_FAMILIA_PRODUCTO ?? g.Key)).OrderBy(o => o.Des);
    private IEnumerable<Opc> SubfamiliasDe(string grupo, string familia) => _clasif.Where(c => c.COD_GRUPO_PRODUCTO == grupo && c.COD_FAMILIA_PRODUCTO == familia && c.COD_SUB_FAMILIA_PRODUCTO is not null).Select(c => new Opc(c.COD_SUB_FAMILIA_PRODUCTO!, c.DES_SUB_FAMILIA_PRODUCTO ?? c.COD_SUB_FAMILIA_PRODUCTO!)).OrderBy(o => o.Des);
    private IEnumerable<Opc> Familias() => FamiliasDe(_grupo);
    private IEnumerable<Opc> Subfamilias() => SubfamiliasDe(_grupo, _familia);

    // ---- proyeccion ----
    private IEnumerable<ConsumoProyeccion> Proyeccion() => _d is null ? Enumerable.Empty<ConsumoProyeccion>()
        : _d.Proyeccion.Where(p => _estado == "" || (_estado == "COMPRAR" ? p.SUGERIDO > 0 : p.COD_ESTADO == _estado));
    private static string NombreEstado(string? e) => e switch { "CRITICO" => "Por agotarse", "BAJO" => "Bajo", "RIESGO" => "Riesgo", _ => "Bien" };

    private async Task ExportarCsv()
    {
        static string C(string? t) => "\"" + (t ?? "").Replace("\"", "\"\"") + "\"";
        static string N(decimal v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        var sb = new StringBuilder("Codigo,Producto,Tipo,Unidad,Stock,Consumo diario,Cobertura dias,Reposicion dias,Perecible,Dias que dura,Sugerido,Costo,Valor sugerido,Estado\r\n");
        foreach (var f in Proyeccion())
            sb.Append($"{C(f.COD_PRODUCTO)},{C(f.DES_PRODUCTO)},{(f.TIPO == "R" ? "Reventa" : "Insumo")},{C(f.COD_UNIDAD_MEDIDA)},{N(f.STOCK)},{N(f.CONSUMO_DIARIO)},{(f.COBERTURA_DIAS is { } c ? N(c) : "")},{f.NUM_REPOSICION_DIAS},{(f.FLG_PERECIBLE ? "Si" : "No")},{f.NUM_DIAS_VIDA_UTIL},{N(f.SUGERIDO)},{N(f.COSTO)},{N(f.VAL_SUGERIDO)},{NombreEstado(f.COD_ESTADO)}\r\n");
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        await JS.InvokeVoidAsync("blobViewer.descargar", bytes, $"proyeccion-compras-{_hasta:yyyyMMdd}.csv", "text/csv");
    }

    // ---- formato ----
    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string M(decimal v) => "S/ " + v.ToString("N0", Cul);
    private static string M2(decimal v) => v == 0 ? "—" : "S/ " + v.ToString("N2", Cul);
    private static string Corto(decimal v) => v >= 1000 ? (v / 1000m).ToString("0.#", Cul) + " mil" : v.ToString("0", Cul);
    private static string Color(int i) => Paleta[i % Paleta.Length];
    private static decimal Techo(decimal max) { if (max <= 0) return 1; var p = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)max))); var n = Math.Ceiling(max / p * 2) / 2 * p; return n <= 0 ? 1 : n; }
    private static IEnumerable<decimal> Ticks(decimal max) => new[] { 0m, max / 4, max / 2, max * 3 / 4, max };
    private MarkupString Delta(decimal actual, decimal? previo)
    {
        if (previo is null || previo == 0) return new MarkupString("<span style='opacity:.6'>sin período previo</span>");
        var p = (actual - previo.Value) / previo.Value * 100;
        return new MarkupString($"<span class='{(p >= 0 ? "dc-up" : "dc-down")}'>{(p >= 0 ? "▲" : "▼")} {Math.Abs(p).ToString("0.#", Cul)}%</span> vs. período anterior");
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
        var dias = _d!.DiasTurnos.GroupBy(x => x.FEC.Date).OrderBy(g => g.Key).Select(g => (Fec: g.Key, PorTurno: g.GroupBy(x => x.COD_TURNO ?? "").ToDictionary(x => x.Key, x => x.Sum(y => y.VALOR)))).ToList();
        var cols = TurnosEnDatos(); var totales = dias.Select(d => d.PorTurno.Values.Sum()).ToList(); var max = Techo(totales.Count == 0 ? 0 : totales.Max());
        const double W = 720, H = 270, L = 48, B = 28, T = 14, R = 8; var bw = (W - L - R) / Math.Max(dias.Count, 1); var paso = Math.Max(1, (int)Math.Ceiling((dias.Count > 12 ? 40 : 56) / bw));
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Consumo por día apilado por turno\" data-chart=\"dias\">");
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
        var hs = _d!.Horas; var max = Techo(hs.Count == 0 ? 0 : hs.Max(x => x.VALOR_PROMEDIO_DIA));
        const double W = 360, H = 270, L = 40, B = 28, T = 14, R = 10; var n = Math.Max(hs.Count, 1); var bw = (W - L - R) / n;
        var sb = new StringBuilder($"<svg viewBox=\"0 0 {W} {H}\" width=\"100%\" role=\"img\" aria-label=\"Consumo promedio por hora\" data-chart=\"horas\">");
        sb.Append(Grilla(max, L, R, T, H, B, (int)W));
        var pasoH = Math.Max(1, (int)Math.Ceiling(34 / bw)); var pico = hs.Count == 0 ? 0 : hs.Max(x => x.VALOR_PROMEDIO_DIA);
        for (var i = 0; i < hs.Count; i++)
        {
            var x = L + i * bw + bw * .15; var w = bw * .7; var h = (H - T - B) * (double)(hs[i].VALOR_PROMEDIO_DIA / max);
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(H - B - h)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"2\" fill=\"#2a6f9e\"><title>{hs[i].HORA}h: {E(M(hs[i].VALOR_PROMEDIO_DIA))} por día</title></rect>");
            if (hs[i].VALOR_PROMEDIO_DIA == pico && pico > 0) sb.Append(Txt(x + w / 2 < W * .6 ? x : x + w, H - B - h - 5, x + w / 2 < W * .6 ? "start" : "end", $"{hs[i].HORA}h · {Corto(hs[i].VALOR_PROMEDIO_DIA)}", true));
            if (i % pasoH == 0) sb.Append(Txt(x + w / 2, H - 9, "middle", hs[i].HORA + "h"));
        }
        return new MarkupString(sb.Append("</svg>").ToString());
    }
}
