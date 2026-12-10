using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Shared.Models.Seguridad;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Cotización individual (costeada) de una prenda de exportación (script 369).</summary>
public partial class CotizacionesCosteadas
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private readonly (string, string)[] _bases = { ("PRM", "Costo promedio (Planta)"), ("REP", "Costo de reposición"), ("MER", "Costo de mercado") };
    private CotCostCombos _c = new(); private List<CotCostListado> _lista = new(); private CotCostFicha? _f;
    private string? _error, _ok; private bool _cargando, _enviando; private int _pestana, _pestanaPrincipal;

    protected override async Task OnInitializedAsync() { await CargarCombosAsync(); await CargarAsync(); }

    private string Alias => _f?.COD_ESTADO_ALIAS ?? "EDI";
    private bool Bloqueada => Alias != "EDI";
    private string Base => _f?.COD_BASE_COSTO ?? "PRM";
    private string Moneda => _f?.COD_MONEDA ?? "";
    private static string M(decimal v) => v.ToString("N2", Cul);
    private decimal Margen => _f?.TAS_MARGEN ?? 0;
    private string TramoTexto => Tramo() == "CIF" ? "CIF" : "FOB";

    private IReadOnlyList<GridColumna<CotCostListado>>? _columnasCache;
    private IReadOnlyList<GridColumna<CotCostListado>> _columnas => _columnasCache ??= new List<GridColumna<CotCostListado>>
    {
        new() { Titulo = "N°", Campo = "DES_NUMERO", Texto = x => x.DES_NUMERO, Orden = x => x.NUM_COTIZACION_COSTEADA, Ancho = "120px" },
        new() { Titulo = "Cliente", Campo = "DES_CLIENTE", Texto = x => x.DES_CLIENTE },
        new() { Titulo = "Modelo", Campo = "DES_MODELO", Texto = x => x.DES_MODELO },
        new() { Titulo = "Destino", Campo = "DES_DESTINO", Texto = x => x.DES_DESTINO },
        new() { Titulo = "Incoterm", Campo = "COD_INCOTERM", Texto = x => x.COD_INCOTERM, Ancho = "100px" },
        new() { Titulo = "Fecha", Texto = x => x.FEC_COTIZACION?.ToString("dd/MM/yyyy"), Orden = x => x.FEC_COTIZACION ?? DateTime.MinValue },
        new() { Titulo = "Costo total", Texto = x => x.IMP_COSTO_TOTAL is { } v ? M(v) : "", Orden = x => x.IMP_COSTO_TOTAL ?? 0, Alineacion = GridAlineacion.Derecha },
        new() { Titulo = "Precio de venta", Texto = x => x.IMP_PRECIO_VENTA is { } v ? M(v) : "", Orden = x => x.IMP_PRECIO_VENTA ?? 0, Alineacion = GridAlineacion.Derecha },
        new() { Titulo = "Estado", Texto = x => x.DES_ESTADO ?? "En edición", Celda = x => b => { b.OpenElement(0, "span"); b.AddAttribute(1, "data-estado", x.COD_ESTADO_ALIAS); b.OpenComponent<EstadoChip>(2); b.AddAttribute(3, "Estado", x.DES_ESTADO ?? "En edición"); b.AddAttribute(4, "BackColor", x.DES_BACKCOLOR); b.AddAttribute(5, "ForeColor", x.DES_FORECOLOR); b.CloseComponent(); b.CloseElement(); } },
    };

    // ===== llamadas =====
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

    // base de costo: producto o diseño/versión; temporada → colección del cliente (script 383)
    private bool _modoDiseno;
    private bool EsDiseno => _modoDiseno || !string.IsNullOrEmpty(_f?.COD_DISENO);
    private void CambiarOrigen(bool diseno) { _modoDiseno = diseno; if (_f is null) return; if (diseno) _f.COD_PRODUCTO = null; else { _f.COD_DISENO = null; _f.NUM_VERSION = null; } }
    private List<ComboboxItem> VersionesDe => _c.Versiones.Where(v => v.Grupo == _f?.COD_DISENO).ToList();
    private List<ComboboxItem> TemporadasDe => _c.Temporadas.Where(t => t.Grupo == _f?.COD_ENTIDAD?.ToString("0")).ToList();
    private List<ComboboxItem> ColeccionesDe => _c.Colecciones.Where(c => c.Grupo == $"{_f?.COD_ENTIDAD?.ToString("0")}|{_f?.NUM_TEMPORADA}").ToList();

    private async Task CargarCombosAsync() { var c = await Llamar<CotCostCombos>(HttpMethod.Get, ApiRoutes.Comercial.CotizacionesCosteadasCombos); if (c is not null) _c = c; }
    private async Task CargarAsync() { _cargando = true; _error = null; var l = await Llamar<List<CotCostListado>>(HttpMethod.Get, ApiRoutes.Comercial.CotizacionesCosteadas); if (l is not null) _lista = l; _cargando = false; }

    private async Task AbrirAsync(int num, bool editar)
    {
        _error = _ok = null; var f = await Llamar<CotCostFicha>(HttpMethod.Get, ApiRoutes.Comercial.CotizacionesCosteadasPorId(num)); if (f is null) return;
        foreach (var l in f.DETALLE) l.COD_TIPO_AGRUPADOR = TipoDe(l);
        _f = f; _modoDiseno = false; _pestana = 0; _pestanaPrincipal = 1;
    }

    private void CerrarFicha() { _f = null; _pestanaPrincipal = 0; _error = null; }

    private void Nueva()
    {
        _error = _ok = null;
        var f = new CotCostFicha { COD_MONEDA = _c.Monedas.Any(m => m.Id == "USD") ? "USD" : _c.Monedas.FirstOrDefault()?.Id, COD_INCOTERM = _c.Incoterms.FirstOrDefault(i => i.Id == "CIF")?.Id ?? _c.Incoterms.FirstOrDefault()?.Id,
            FEC_COTIZACION = DateTime.Today, COD_BASE_COSTO = "PRM", TAS_MARGEN = 15, TAS_COMISION = 5 };
        string Ag(string tipo, string cod) => _c.Agrupadores.Any(a => a.Id == cod) ? cod : (_c.Agrupadores.FirstOrDefault(a => a.Grupo == tipo)?.Id ?? cod);
        void L(string ag, string conc, string det = "", bool form = false) => f.DETALLE.Add(new CotCostLinea { NUM_SECUENCIA = f.DETALLE.Count + 1, COD_AGRUPADOR_COTIZACION = ag, DES_CONCEPTO = conc, DES_DETALLE = det, FLG_FORMULADO = form, IMP_PROMEDIO = 0, IMP_REPOSICION = 0, IMP_MERCADO = 0 });
        L(Ag("FAB", "TEL"), "Tela principal", "Tintorería absorbe tejeduría, hilandería y lavado de tela"); L(Ag("FAB", "AVI"), "Avíos"); L(Ag("FAB", "MOB"), "Mano de obra de confección", "Tarifado: corte y confección (formulada)", true);
        L(Ag("FAB", "PRO"), "Procesos y acabados"); L(Ag("FAB", "EMP"), "Empaque");
        L(Ag("FOB", "EXF"), "Transporte interno", "Fábrica – Puerto"); L(Ag("FOB", "EXF"), "Gastos de aduana", "Despacho y trámites"); L(Ag("FOB", "EXF"), "Gastos portuarios", "Terminal y manipuleo");
        L(Ag("CIF", "EXC"), "Flete internacional"); L(Ag("CIF", "EXC"), "Seguro internacional", "Seguro de carga");
        L(Ag("COM", "COM"), "Comisión de venta al broker", "Sobre el valor FOB", true);
        foreach (var l in f.DETALLE) l.COD_TIPO_AGRUPADOR = TipoDe(l);
        _f = f; _modoDiseno = false; _pestana = 0; _pestanaPrincipal = 1;
    }

    private async Task GuardarAsync()
    {
        if (_f is null) return; _error = _ok = null; _enviando = true;
        try
        {
            var nuevo = _f.NUM_COTIZACION_COSTEADA is null;
            var r = nuevo ? await Llamar<object>(HttpMethod.Post, ApiRoutes.Comercial.CotizacionesCosteadas, _f) : await Llamar<object>(HttpMethod.Put, ApiRoutes.Comercial.CotizacionesCosteadasPorId(_f.NUM_COTIZACION_COSTEADA!.Value), _f);
            if (r is null) return;
            var n = r is System.Text.Json.JsonElement je && je.ValueKind == System.Text.Json.JsonValueKind.Number ? je.GetInt32() : int.Parse(r.ToString() ?? "0", CultureInfo.InvariantCulture);
            await AbrirAsync(n, true); await CargarAsync(); _ok = "Cotización guardada.";
        }
        finally { _enviando = false; }
    }

    private async Task AprobarAsync()
    {
        if (_f?.NUM_COTIZACION_COSTEADA is not { } n) return; _error = _ok = null; _enviando = true;
        try { if (await Llamar<object>(HttpMethod.Post, ApiRoutes.Comercial.CotizacionesCosteadasAprobar(n)) is null) return; await AbrirAsync(n, false); await CargarAsync(); _ok = "Cotización aprobada."; }
        finally { _enviando = false; }
    }

    private async Task AnularAsync()
    {
        if (_f?.NUM_COTIZACION_COSTEADA is not { } n) return; await AnularNumAsync(n, true);
    }

    private async Task AnularNumAsync(int n, bool recargarFicha)
    {
        _error = _ok = null; _enviando = true;
        try { if (await Llamar<object>(HttpMethod.Delete, ApiRoutes.Comercial.CotizacionesCosteadasPorId(n)) is null) return; if (recargarFicha) await AbrirAsync(n, false); await CargarAsync(); _ok = "Cotización anulada."; }
        finally { _enviando = false; }
    }

    // ===== botones del menú =====
    private static string Metodo(BotonTreeviewItem b) => (b.DES_METODO ?? "").Trim();
    private static bool EsMetodo(BotonTreeviewItem b, string n) => string.Equals(Metodo(b), n, StringComparison.OrdinalIgnoreCase);
    private Task OnAccionHeader(BotonTreeviewItem b)
    {
        if (b.FLG_ACCION_POST == true || EsMetodo(b, "Nuevo")) { Nueva(); return Task.CompletedTask; }
        _error = $"El botón \"{b.DES_BOTON_OPCION ?? b.COD_BOTON_OPCION}\" todavía no tiene una acción conectada en esta pantalla."; return Task.CompletedTask;
    }
    private async Task OnAccionGrilla(CotCostListado r, BotonTreeviewItem b)
    {
        var n = r.NUM_COTIZACION_COSTEADA;
        if (b.FLG_ACCION_DELETE == true || EsMetodo(b, "Anular")) { await AnularNumAsync(n, false); return; }
        if (b.FLG_ACCION_PUT == true || b.FLG_ACCION_GET == true) { await AbrirAsync(n, b.FLG_ACCION_PUT == true); return; }
        _error = $"El botón \"{b.DES_BOTON_OPCION ?? b.COD_BOTON_OPCION}\" todavía no tiene una acción conectada en esta pantalla.";
    }

    // ===== líneas =====
    private string TipoDe(CotCostLinea l) => _c.Agrupadores.FirstOrDefault(a => a.Id == l.COD_AGRUPADOR_COTIZACION)?.Grupo ?? l.COD_TIPO_AGRUPADOR ?? "FAB";
    private string NombreAgrupador(string cod) => _c.Agrupadores.FirstOrDefault(a => a.Id == cod)?.Texto ?? cod;
    private string PrimerAgrupador(string tipo) => _c.Agrupadores.FirstOrDefault(a => a.Grupo == tipo)?.Id ?? "";
    private void AgregarLinea(string agrupador)
    {
        if (_f is null || string.IsNullOrEmpty(agrupador)) return;
        _f.DETALLE.Add(new CotCostLinea { NUM_SECUENCIA = (_f.DETALLE.Count == 0 ? 0 : _f.DETALLE.Max(x => x.NUM_SECUENCIA)) + 1, COD_AGRUPADOR_COTIZACION = agrupador, COD_TIPO_AGRUPADOR = TipoDe(new CotCostLinea { COD_AGRUPADOR_COTIZACION = agrupador }), IMP_PROMEDIO = 0, IMP_REPOSICION = 0, IMP_MERCADO = 0 });
    }
    private void QuitarLinea(CotCostLinea l) => _f?.DETALLE.Remove(l);

    private static decimal? Dec(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    private void PonerValor(CotCostLinea l, string b, object? v)
    {
        var d = Dec(v) ?? 0;
        if (b == "PRM") { var igualR = (l.IMP_REPOSICION ?? 0) == 0 || l.IMP_REPOSICION == l.IMP_PROMEDIO; var igualM = (l.IMP_MERCADO ?? 0) == 0 || l.IMP_MERCADO == l.IMP_PROMEDIO; l.IMP_PROMEDIO = d; if (igualR) l.IMP_REPOSICION = d; if (igualM) l.IMP_MERCADO = d; }
        else if (b == "REP") l.IMP_REPOSICION = d; else l.IMP_MERCADO = d;
    }
    private static void PonerUnico(CotCostLinea l, object? v) { var d = Dec(v) ?? 0; l.IMP_PROMEDIO = d; l.IMP_REPOSICION = d; l.IMP_MERCADO = d; }

    // ===== cálculos (los mismos del SP; el servidor recalcula al guardar) =====
    private decimal ManoObra => (_f?.CAN_CAPACIDAD_PLANTA_MENSUAL ?? 0) > 0 && _f?.IMP_COSTO_MANO_OBRA_MENSUAL is { } mo ? Math.Round(mo / _f!.CAN_CAPACIDAD_PLANTA_MENSUAL!.Value, 4) : 0;
    private decimal ValorBase(CotCostLinea l, string b)
    {
        if (l.FLG_FORMULADO && TipoDe(l) == "FAB" && (_f?.CAN_CAPACIDAD_PLANTA_MENSUAL ?? 0) > 0) return ManoObra;
        return b == "REP" ? l.IMP_REPOSICION ?? 0 : b == "MER" ? l.IMP_MERCADO ?? 0 : l.IMP_PROMEDIO ?? 0;
    }
    private decimal Valor(CotCostLinea l) => ValorBase(l, l.COD_BASE_COSTO ?? Base);
    private decimal Num(CotCostLinea l, string b) => Math.Round(ValorBase(l, b), 4);
    private string Tramo() => _c.Incoterms.FirstOrDefault(i => i.Id == _f?.COD_INCOTERM)?.Grupo ?? "FOB";

    private decimal Fab => _f is null ? 0 : _f.DETALLE.Where(x => TipoDe(x) == "FAB").Sum(Valor);
    private decimal GastosFob => _f is null ? 0 : _f.DETALLE.Where(x => TipoDe(x) == "FOB").Sum(x => x.IMP_PROMEDIO ?? 0);
    private decimal FleteSeguro => _f is null ? 0 : _f.DETALLE.Where(x => TipoDe(x) == "CIF").Sum(x => x.IMP_PROMEDIO ?? 0);
    private decimal Fob => Fab + GastosFob;
    private decimal Cif => Fob + FleteSeguro;
    private decimal Comision => Math.Round(Fob * (_f?.TAS_COMISION ?? 0) / 100, 2);
    private decimal CostoTotal => (Tramo() == "CIF" ? Cif : Fob) + Comision;
    private decimal Precio => Math.Round(CostoTotal * (1 + Margen / 100), 4);

    private (decimal Fab, decimal Fob, decimal Cif, decimal Com) Totales(string b)
    {
        if (_f is null) return default;
        var fab = _f.DETALLE.Where(x => TipoDe(x) == "FAB").Sum(x => ValorBase(x, b)); var fob = fab + GastosFob; var cif = fob + FleteSeguro;
        return (fab, fob, cif, Math.Round(fob * (_f.TAS_COMISION ?? 0) / 100, 2));
    }

    private IEnumerable<(string, decimal)> ResumenAgrupadores()
    {
        if (_f is null) yield break;
        foreach (var a in _c.Agrupadores.Where(a => a.Grupo == "FAB")) yield return (a.Texto, _f.DETALLE.Where(x => x.COD_AGRUPADOR_COTIZACION == a.Id).Sum(Valor));
        yield return ("Gastos hasta FOB", GastosFob); yield return ("Flete y seguro internacional", FleteSeguro); yield return ("Comisión del broker", Comision);
    }
}
