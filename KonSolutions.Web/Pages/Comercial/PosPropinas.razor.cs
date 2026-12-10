using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosPropinas
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private readonly (string, string)[] _tabs = { ("liquidar", "Liquidar"), ("historial", "Liquidaciones hechas") };
    private readonly (string, string)[] _periodos = { ("TURNO", "Por turno"), ("DIA", "Diario"), ("SEMANA", "Semanal"), ("QUINCENA", "Quincenal"), ("MES", "Mensual") };
    private string _tab = "liquidar", _periodo = "DIA", _turno = "";
    private DateTime _desde = DateTime.Today, _hasta = DateTime.Today;
    private bool _cargando, _confirmando;
    private string? _error, _ok;
    private PosPropVistaPrevia? _v; private PosPropHistorial? _hist; private int? _abierta;
    private List<PosDashTurno> _turnos = new();

    private string RangoTexto => $"Del {_desde:dd/MM/yyyy} al {_hasta:dd/MM/yyyy}";
    private bool PuedeLiquidar => _v is not null && _v.Personas.Count > 0 && !string.IsNullOrEmpty(_v.COD_CAJA) && _v.Resumen.VAL_SIN_ASIGNAR <= 0.05m && _v.Resumen.VAL_ENTREGAR > 0 && _v.Resumen.VAL_ENTREGAR <= (_v.VAL_EFECTIVO_CAJA ?? 0);

    protected override async Task OnInitializedAsync()
    {
        var t = await Http.SafeGetAsync<PosDashboard>($"{ApiRoutes.Comercial.Pos}/dashboard?desde={DateTime.Today:yyyy-MM-dd}&hasta={DateTime.Today:yyyy-MM-dd}");
        _turnos = t?.Turnos ?? new(); if (_turnos.Count > 0) _turno = _turnos[0].COD_TURNO ?? "";
        // la periodicidad de las reglas de la sucursal (si no es libre) propone el siguiente periodo por liquidar
        _sug = await Http.SafeGetAsync<PosPropPeriodo>($"{ApiRoutes.Comercial.Pos}/propinas/periodo-sugerido?hoy={DateTime.Today:yyyy-MM-dd}");
        if (_sug is { } sg && sg.COD_PERIODICIDAD != "L") { _periodo = sg.COD_PERIODICIDAD switch { "T" => "TURNO", "D" => "DIA", "S" => "SEMANA", _ => "MES" }; _desde = sg.FEC_DESDE.Date; _hasta = sg.FEC_HASTA.Date; ElegirTurnoSugerido(); }
        await VistaPreviaAsync();
    }
    private PosPropPeriodo? _sug;
    private string PeriodicidadTexto => _sug?.COD_PERIODICIDAD switch { "T" => "por turno", "D" => "diaria", "S" => "semanal (lunes a domingo)", "M" => "mensual", _ => "" };
    private async Task UsarSugerido() { if (_sug is null || _sug.COD_PERIODICIDAD == "L") return; _periodo = _sug.COD_PERIODICIDAD switch { "T" => "TURNO", "D" => "DIA", "S" => "SEMANA", _ => "MES" }; _desde = _sug.FEC_DESDE.Date; _hasta = _sug.FEC_HASTA.Date; ElegirTurnoSugerido(); await VistaPreviaAsync(); }
    /// <summary>Por turno se abre con el turno de la caja del cajero (donde estan las propinas de hoy), no con el primero de la lista.</summary>
    private void ElegirTurnoSugerido() { if (_sug?.COD_TURNO is { Length: > 0 } t && _turnos.Any(x => x.COD_TURNO == t)) _turno = t; }

    // se espera la carga: si no, el evento termina antes y la pantalla no se vuelve a pintar cuando llegan los datos (el historial quedaba vacio)
    private async Task CambiarTab(string t)
    {
        _tab = t; _error = _ok = null; _confirmando = false;
        await (t == "historial" ? CargarHistorialAsync() : VistaPreviaAsync());
    }

    private async Task<T?> Llamar<T>(HttpMethod metodo, string url, object? cuerpo = null) where T : class
    {
        try
        {
            using var req = new HttpRequestMessage(metodo, url); if (cuerpo is not null) req.Content = JsonContent.Create(cuerpo);
            var resp = await Http.SendAsync(req); ApiResponse<T>? r = null;
            try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo completar la operación ({(int)resp.StatusCode})."; return null; }
            return r.Data;
        }
        catch (Exception ex) { _error = ex.Message; return null; }
    }

    private async Task ElegirPeriodo(string p)
    {
        _periodo = p; var hoy = DateTime.Today;
        if (_sug is { } sg && sg.COD_PERIODICIDAD != "L" && p == (sg.COD_PERIODICIDAD switch { "T" => "TURNO", "D" => "DIA", "S" => "SEMANA", _ => "MES" })) { _desde = sg.FEC_DESDE.Date; _hasta = sg.FEC_HASTA.Date; await VistaPreviaAsync(); return; }
        switch (p)
        {
            case "TURNO": case "DIA": _desde = _hasta = hoy; break;
            case "SEMANA": _desde = hoy.AddDays(-6); _hasta = hoy; break;
            case "QUINCENA": if (hoy.Day <= 15) { _desde = new DateTime(hoy.Year, hoy.Month, 1); _hasta = new DateTime(hoy.Year, hoy.Month, 15); } else { _desde = new DateTime(hoy.Year, hoy.Month, 16); _hasta = new DateTime(hoy.Year, hoy.Month, DateTime.DaysInMonth(hoy.Year, hoy.Month)); } break;
            case "MES": _desde = new DateTime(hoy.Year, hoy.Month, 1); _hasta = new DateTime(hoy.Year, hoy.Month, DateTime.DaysInMonth(hoy.Year, hoy.Month)); break;
        }
        await VistaPreviaAsync();
    }
    private async Task FechaCambio(object? v, bool desde)
    {
        if (!DateTime.TryParse(v?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)) return;
        if (desde) _desde = f.Date; else _hasta = f.Date;
        if (_desde > _hasta) { _error = "La fecha desde no puede pasar de la fecha hasta."; return; }
        await VistaPreviaAsync();
    }

    private async Task VistaPreviaAsync()
    {
        _cargando = true; _error = null; _confirmando = false;
        try
        {
            var url = $"{ApiRoutes.Comercial.Pos}/propinas/vista-previa?desde={_desde:yyyy-MM-dd}&hasta={_hasta:yyyy-MM-dd}" + (_periodo == "TURNO" && !string.IsNullOrEmpty(_turno) ? $"&turno={Uri.EscapeDataString(_turno)}" : "");
            var v = await Llamar<PosPropVistaPrevia>(HttpMethod.Get, url); if (v is not null) _v = v;
        }
        finally { _cargando = false; }
    }

    private async Task LiquidarAsync()
    {
        _cargando = true; _error = _ok = null;
        try
        {
            var dto = new PosPropLiquidarDto { Desde = _desde, Hasta = _hasta, Turno = _periodo == "TURNO" ? _turno : null, Periodo = _periodo };
            var total = _v?.Resumen.VAL_ENTREGAR ?? 0;
            var num = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/propinas/liquidar", dto);
            if (num is null) { _confirmando = false; return; }
            _ok = $"Propinas entregadas: {M(total)} salieron de tu caja."; _confirmando = false;
            await VistaPreviaAsync();
        }
        finally { _cargando = false; }
    }

    private async Task CargarHistorialAsync() { _cargando = true; _error = null; try { var h = await Llamar<PosPropHistorial>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/propinas/historial"); if (h is not null) { _hist = h; _abierta = null; } } finally { _cargando = false; } }
    private async Task VerDetalle(int num)
    {
        if (_abierta == num) { _abierta = null; return; }
        var h = await Llamar<PosPropHistorial>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/propinas/historial?numLiquidacion={num}");
        if (h is not null && _hist is not null) { _hist.Detalle = h.Detalle; _abierta = num; }
    }

    private async Task ExportarCsv()
    {
        if (_v is null) return;
        static string C(string? t) => "\"" + (t ?? "").Replace("\"", "\"\"") + "\"";
        static string N(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);
        var sb = new StringBuilder("Persona,Cargo,Turnos,Propina propia,Monto fijo,Del saldo,Total\r\n");
        foreach (var p in _v.Personas) sb.Append($"{C(p.DES_NOMBRE)},{C(p.DES_CARGO)},{p.VAL_UNIDADES},{N(p.VAL_PROPIA)},{N(p.VAL_FIJO)},{N(p.VAL_SALDO)},{N(p.VAL_TOTAL)}\r\n");
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        await JS.InvokeVoidAsync("blobViewer.descargar", bytes, $"propinas-{_desde:yyyyMMdd}-{_hasta:yyyyMMdd}.csv", "text/csv");
    }

    private string EstadoTexto() => _v is null ? "" : _v.Resumen.VAL_SIN_ASIGNAR > 0.05m ? "Reglas incompletas" : _v.Personas.Count == 0 ? "Sin propinas" : string.IsNullOrEmpty(_v.COD_CAJA) ? "Sin caja" : _v.Resumen.VAL_ENTREGAR > (_v.VAL_EFECTIVO_CAJA ?? 0) ? "Caja sin efectivo" : "Pendiente de liquidar";
    private static string M(decimal v) => "S/ " + v.ToString("N2", Cul);
    private static string Cel(decimal v) => v == 0 ? "—" : M(v);
    private static string Pct(decimal v) => v.ToString("0.##", Cul) + " %";
}
