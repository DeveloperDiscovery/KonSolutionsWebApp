using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components.Forms;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosGastos
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private const long MaxImagen = 8 * 1024 * 1024;
    private readonly (string, string)[] _tipos = { ("F", "Factura"), ("B", "Boleta"), ("N", "Sin comprobante") };
    private readonly (string, string)[] _afectaciones = { ("G", "Gravada (IGV 18%)"), ("E", "Exonerada"), ("I", "Inafecta") };
    private readonly (string, string)[] _filtros = { ("todos", "Todos"), ("pen", "Pendientes"), ("con", "Con comprobante") };
    private string _tab = "gastos", _filtro = "todos", _tipo = "B", _cat = "", _imp = "", _mot = "", _prov = "", _ruc = "", _emi = DateTime.Today.ToString("yyyy-MM-dd"), _serie = "", _corr = "", _afec = "G";
    private bool _cargando, _enviando; private string? _error, _ok;
    private PosGastosListado? _l; private List<PosGastoCategoria> _cats = new(); private bool _admin;
    private readonly List<IBrowserFile> _archivos = new();
    private readonly (string, string)[] _clases = { ("C", "Compra de bienes"), ("S", "Servicio"), ("H", "Honorarios") };
    private string? _tg; private List<PosGastoOperacion> _ops = new(); private List<PosGastoTope> _topes = new();
    private int? _anulando; private string _motAnular = "", _admUsuario = "", _admClave = ""; private string? _visor;

    protected override async Task OnInitializedAsync() { await CargarCategoriasAsync(); await CargarOperacionesAsync(); await CargarAsync(); }

    private async Task CargarOperacionesAsync() { var o = await Llamar<List<PosGastoOperacion>>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/gastos/operaciones"); if (o is not null) _ops = o; }
    private async Task CargarTopesAsync() { var t = await Llamar<List<PosGastoTope>>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/gastos/topes"); if (t is not null) _topes = t; }
    /// <summary>Compra o servicio: lo que eligió el cajero o, si no, el de la categoría.</summary>
    private string TipoGasto() => _tg ?? _cats.FirstOrDefault(c => c.COD_CATEGORIA == _cat)?.COD_TIPO_GASTO ?? "C";
    private PosGastoOperacion? OperacionActual() => _ops.FirstOrDefault(o => o.COD_TIPO_GASTO == TipoGasto());
    /// <summary>Honorarios se sustentan con recibo por honorarios; compras y servicios con factura o boleta.</summary>
    private (string, string)[] TiposComprobante() => TipoGasto() == "H" ? new[] { ("R", "Recibo por honorarios"), ("N", "Sin comprobante") } : _tipos;
    private void AjustarTipoComprobante() { var h = TipoGasto() == "H"; if (h && (_tipo == "F" || _tipo == "B")) _tipo = "R"; else if (!h && _tipo == "R") _tipo = "B"; }
    private void CambiarTipoGasto(string tg) { _tg = tg; AjustarTipoComprobante(); }
    private static string Tope(decimal? gastado, decimal? tope) => tope is null ? $"{M(gastado ?? 0)} (sin tope)" : $"{M(gastado ?? 0)} de {M(tope.Value)}";
    private static string Fmt(decimal? v) => v?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
    private static decimal? NumN(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
    private async Task GuardarTopesAsync() { _error = _ok = null; var r = await Llamar<object>(HttpMethod.Put, $"{ApiRoutes.Comercial.Pos}/gastos/topes", _topes); if (r is null) return; _ok = "Topes guardados."; await CargarTopesAsync(); }

    private void CambiarTab(string t) { _tab = t; _error = _ok = null; if (t == "categorias") { _ = CargarCategoriasAsync(); _ = CargarTopesAsync(); } }

    private async Task<T?> Llamar<T>(HttpMethod metodo, string url, object? cuerpo = null, HttpContent? contenido = null) where T : class
    {
        try
        {
            using var req = new HttpRequestMessage(metodo, url); if (contenido is not null) req.Content = contenido; else if (cuerpo is not null) req.Content = JsonContent.Create(cuerpo);
            var resp = await Http.SendAsync(req); ApiResponse<T>? r = null;
            try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo completar la operación ({(int)resp.StatusCode})."; return null; }
            return r.Data;
        }
        catch (Exception ex) { _error = ex.Message; return null; }
    }

    private async Task CargarCategoriasAsync()
    {
        var c = await Llamar<List<PosGastoCategoria>>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/gastos/categorias"); if (c is null) return;
        _cats = c; _admin = c.Any(x => x.FLG_ES_ADMINISTRADOR);
        if (string.IsNullOrEmpty(_cat) || _cats.All(x => x.COD_CATEGORIA != _cat)) _cat = _cats.FirstOrDefault(x => x.FLG_ACTIVA)?.COD_CATEGORIA ?? "";
    }

    private async Task CargarAsync()
    {
        _cargando = true;
        try { var l = await Llamar<PosGastosListado>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/gastos"); if (l is not null) _l = l; }
        finally { _cargando = false; }
    }

    private IEnumerable<PosGasto> Filtrados() => _l is null ? Enumerable.Empty<PosGasto>() : _l.Gastos.Where(g => _filtro == "todos" || (_filtro == "pen" ? g.FLG_PENDIENTE : g.COD_ESTADO_ALIAS == "REG" && !g.FLG_PENDIENTE));

    private string Ayuda()
    {
        var tope = _cats.FirstOrDefault(c => c.COD_CATEGORIA == _cat)?.VAL_TOPE_SIN_COMPROBANTE ?? 0;
        if (_tipo == "N") return tope == 0 ? "Esta categoría no admite gastos sin comprobante." : $"Sin comprobante: tope de {M(tope)} por gasto en esta categoría. Queda como pendiente para la rendición de cuentas.";
        if (_tipo == "F" && string.IsNullOrWhiteSpace(_ruc)) return "La factura necesita el RUC del proveedor: con él se registra el comprobante en compras.";
        return _archivos.Count == 0 ? "Puedes registrar el gasto ahora y subir la imagen después: queda como pendiente de comprobante." : $"{_archivos.Count} imagen(es) adjunta(s): el gasto quedará con comprobante.";
    }

    private void ElegirArchivos(InputFileChangeEventArgs e) { foreach (var f in e.GetMultipleFiles(10)) _archivos.Add(f); }

    private async Task RegistrarAsync()
    {
        _error = _ok = null;
        if (!decimal.TryParse(_imp.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var imp) || imp <= 0) { _error = "El importe debe ser mayor que cero."; return; }
        if (string.IsNullOrWhiteSpace(_mot)) { _error = "Escribe el motivo del gasto."; return; }
        _enviando = true;
        try
        {
            var dto = new PosGastoDto { COD_CATEGORIA = _cat, DES_MOTIVO = _mot.Trim(), DES_PROVEEDOR = _prov, VAL_IMPORTE = imp, COD_TIPO_COMPROBANTE = _tipo, NUM_RUC_PROVEEDOR = _tipo == "N" ? null : _ruc, NUM_SERIE = _tipo == "N" ? null : _serie, NUM_CORRELATIVO = _tipo == "N" ? null : _corr, FEC_EMISION = _tipo != "N" && DateTime.TryParse(_emi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fe) ? fe : null, COD_AFECTACION_IGV = _afec, COD_TIPO_GASTO = TipoGasto() };
            var num = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/gastos", dto); if (num is null) return;
            var n = int.Parse(num.ToString()!);
            if (_tipo != "N" && _archivos.Count > 0) { await SubirAsync(n, _archivos); }
            _ok = _error is null ? "Gasto registrado: salió del efectivo de la caja." : null;
            _mot = _prov = _ruc = _serie = _corr = _imp = ""; _tg = null; AjustarTipoComprobante(); _archivos.Clear();
            await CargarAsync();
        }
        finally { _enviando = false; }
    }

    private async Task SubirAsync(int numGasto, IEnumerable<IBrowserFile> archivos)
    {
        using var form = new MultipartFormDataContent();
        foreach (var a in archivos)
        {
            if (a.Size > MaxImagen) { _error = $"{a.Name} pesa más de 8 MB."; return; }
            var sc = new StreamContent(a.OpenReadStream(MaxImagen)); sc.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(string.IsNullOrEmpty(a.ContentType) ? "image/jpeg" : a.ContentType);
            form.Add(sc, "archivos", a.Name);
        }
        await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/gastos/{numGasto}/imagenes", contenido: form);
    }

    private async Task AdjuntarAsync(int numGasto, InputFileChangeEventArgs e)
    {
        _error = _ok = null; await SubirAsync(numGasto, e.GetMultipleFiles(10));
        if (_error is null) _ok = "Imagen guardada."; await CargarAsync();
    }

    private async Task VerImagenAsync(PosGastoImagen i)
    {
        try
        {
            var resp = await Http.GetAsync($"{ApiRoutes.Comercial.Pos}/gastos/imagenes/{i.NUM_IMAGEN}");
            if (!resp.IsSuccessStatusCode) { _error = "No se pudo abrir la imagen."; return; }
            var tipo = resp.Content.Headers.ContentType?.MediaType ?? "image/jpeg"; var bytes = await resp.Content.ReadAsByteArrayAsync();
            _visor = $"data:{tipo};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception ex) { _error = ex.Message; }
    }

    private void AbrirAnular(int num) { _anulando = _anulando == num ? null : num; _motAnular = _admUsuario = _admClave = ""; }
    private async Task AnularAsync()
    {
        if (_anulando is not { } num) return; _error = _ok = null;
        var dto = new PosGastoAnularDto { DES_MOTIVO = _motAnular, AUTORIZA_USUARIO = _l?.FLG_ES_ADMINISTRADOR == true ? null : _admUsuario, AUTORIZA_CLAVE = _l?.FLG_ES_ADMINISTRADOR == true ? null : _admClave };
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Comercial.Pos}/gastos/{num}/anular", dto); if (r is null) return;
        _anulando = null; _ok = "Gasto anulado: el efectivo volvió a la caja."; await CargarAsync();
    }

    private async Task GuardarCategoriasAsync()
    {
        _error = _ok = null; var r = await Llamar<object>(HttpMethod.Put, $"{ApiRoutes.Comercial.Pos}/gastos/categorias", _cats); if (r is null) return;
        _ok = "Categorías guardadas."; await CargarCategoriasAsync();
    }

    private static decimal Num(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;
    private static string M(decimal v) => "S/ " + v.ToString("N2", Cul);
}
