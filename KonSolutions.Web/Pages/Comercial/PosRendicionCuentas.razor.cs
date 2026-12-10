using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Services;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Rendicion de cuentas de los gastos de caja (solo administrador).</summary>
public partial class PosRendicionCuentas
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";
    /// <summary>Dentro de la pestana del POS solo un administrador rinde; en la pantalla del menu, quien tenga el permiso de la opcion.</summary>
    [Parameter] public bool EnPos { get; set; }

    private static readonly CultureInfo Cul = new("es-PE");
    private readonly (string, string)[] _docs = { ("PM", "Planilla de movilidad"), ("DJ", "Declaración jurada"), ("LC", "Liquidación de compra") };
    private string _tab = "pendientes", _caja = "", _desde = "", _hasta = "", _obs = "", _motAnular = ""; private bool _cargando, _enviando; private string? _error, _ok;
    private List<PosRendicionPendiente>? _pend; private PosRendicionesListado? _hechas; private List<string> _cajas = new();
    private readonly HashSet<int> _sel = new(); private readonly Dictionary<int, SustentoGasto> _sust = new();
    private sealed class SustentoGasto { public string Doc { get; set; } = ""; public string Des { get; set; } = ""; }
    private decimal? _abierta, _anulando;

    protected override async Task OnInitializedAsync() => await CargarPendientesAsync();

    private async Task CambiarTabAsync(string t) { _tab = t; _error = _ok = null; if (t == "hechas") await CargarHechasAsync(); else await CargarPendientesAsync(); }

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

    private async Task CargarPendientesAsync()
    {
        _cargando = true; _error = null;
        try
        {
            var q = new List<string>(); if (!EnPos) q.Add("porPermisos=true"); if (!string.IsNullOrEmpty(_caja)) q.Add("caja=" + Uri.EscapeDataString(_caja)); if (!string.IsNullOrEmpty(_desde)) q.Add("desde=" + _desde); if (!string.IsNullOrEmpty(_hasta)) q.Add("hasta=" + _hasta);
            var l = await Llamar<List<PosRendicionPendiente>>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/rendiciones/pendientes" + (q.Count > 0 ? "?" + string.Join("&", q) : ""));
            if (l is null) { _pend = null; return; }
            _pend = l; if (string.IsNullOrEmpty(_caja)) _cajas = l.Select(g => g.COD_CAJA).Distinct().OrderBy(x => x).ToList();
            _sel.RemoveWhere(n => l.All(g => g.NUM_GASTO != n));
        }
        finally { _cargando = false; }
    }

    private async Task CargarHechasAsync()
    {
        _cargando = true;
        try { var l = await Llamar<PosRendicionesListado>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/rendiciones" + (EnPos ? "" : "?porPermisos=true")); if (l is not null) _hechas = l; }
        finally { _cargando = false; }
    }

    private List<PosRendicionPendiente> Visibles() => _pend ?? new();
    private IEnumerable<PosRendicionPendiente> Seleccionados() => Visibles().Where(g => _sel.Contains(g.NUM_GASTO));
    private decimal TotalSel() => Seleccionados().Sum(g => g.VAL_IMPORTE);
    private void Marcar(int n, bool on) { if (on) _sel.Add(n); else _sel.Remove(n); }
    private SustentoGasto Sust(int n) { if (!_sust.TryGetValue(n, out var s)) _sust[n] = s = new SustentoGasto(); return s; }

    /// <summary>Lo que impide aprobar ahora: nada elegido, cajas distintas, falta la imagen de un comprobante o el sustento de un gasto sin comprobante.</summary>
    private string? Problema()
    {
        var s = Seleccionados().ToList();
        if (s.Count == 0) return "Elige los gastos que vas a rendir.";
        if (s.Select(g => g.COD_CAJA).Distinct().Count() > 1) return "Una rendición es de una sola caja: elige los gastos de una caja.";
        if (s.Any(g => g.FLG_FALTA_IMAGEN)) return "Hay facturas o boletas sin la imagen del comprobante: adjúntala en Gastos de caja antes de rendir.";
        if (s.Any(g => g.COD_TIPO_COMPROBANTE == "N" && (string.IsNullOrEmpty(Sust(g.NUM_GASTO).Doc) || string.IsNullOrWhiteSpace(Sust(g.NUM_GASTO).Des)))) return "Cada gasto sin comprobante necesita su documento de sustento y su descripción.";
        return null;
    }

    private async Task AprobarAsync()
    {
        _error = _ok = null; if (Problema() is not null) return; _enviando = true;
        try
        {
            var dto = new PosRendicionAprobarDto { DES_OBSERVACION = string.IsNullOrWhiteSpace(_obs) ? null : _obs.Trim(), Gastos = Seleccionados().Select(g => new PosRendicionGastoDto { NUM_GASTO = g.NUM_GASTO, COD_DOCUMENTO_SUSTENTO = g.COD_TIPO_COMPROBANTE == "N" ? Sust(g.NUM_GASTO).Doc : null, DES_SUSTENTO = g.COD_TIPO_COMPROBANTE == "N" ? Sust(g.NUM_GASTO).Des : null }).ToList() };
            var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/rendiciones" + (EnPos ? "" : "?porPermisos=true"), dto); if (r is null) return;
            _ok = $"Rendición {r} generada: aprueba cada gasto en Rendiciones hechas."; _sel.Clear(); _obs = ""; await CargarPendientesAsync();
        }
        finally { _enviando = false; }
    }

    /// <summary>Aprueba o desaprueba un gasto de la rendición (1 a 1); con todos aprobados la rendición queda aprobada.</summary>
    private async Task AprobarGastoAsync(decimal num, int gasto, bool aprobar)
    {
        _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/rendiciones/{num:0}/gastos/{gasto}/{(aprobar ? "aprobar" : "desaprobar")}" + (EnPos ? "" : "?porPermisos=true"));
        if (r is null) return;
        await CargarHechasAsync();
        _ok = aprobar ? (_hechas?.Rendiciones.FirstOrDefault(x => x.NUM_RENDICION_CUENTAS == num)?.COD_ESTADO_ALIAS == "APR" ? $"Gasto aprobado: la rendición {num:0} quedó aprobada." : "Gasto aprobado.") : "Gasto desaprobado.";
    }

    private void AbrirAnular(decimal num) { _anulando = _anulando == num ? null : num; _motAnular = ""; }
    private async Task AnularAsync()
    {
        if (_anulando is not { } num) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/rendiciones/{num:0}/anular" + (EnPos ? "" : "?porPermisos=true"), new PosRendicionAnularDto { DES_MOTIVO = _motAnular }); if (r is null) return;
        _anulando = null; _ok = "Rendición anulada: los gastos quedaron libres."; await CargarHechasAsync();
    }

    private string DocTxt(string cod) => _docs.FirstOrDefault(d => d.Item1 == cod).Item2 ?? cod;
    private static string M(decimal v) => "S/ " + v.ToString("N2", Cul);
}
