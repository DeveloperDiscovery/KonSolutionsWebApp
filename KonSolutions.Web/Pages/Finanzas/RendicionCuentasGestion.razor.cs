using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Finanzas;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using KONSolutions.Web.Services;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Shared.Models.Seguridad;

namespace KONSolutions.Web.Pages.Finanzas;

/// <summary>Rendición de cuentas (script 360): se abre sobre una o varias operaciones de caja o bancos ya registradas; cada comprobante se aprueba 1 a 1 y, con todos aprobados, la rendición queda aprobada.</summary>
public partial class RendicionCuentasGestion
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private static readonly CultureInfo Cul = new("es-PE");
    private readonly (string, string)[] _estados = { ("", "Todas"), ("ABI", "Abiertas"), ("APR", "Aprobadas"), ("LIQ", "Liquidadas"), ("ANU", "Anuladas") };
    private readonly (string, string)[] _periodos = { ("D", "Diario"), ("S", "Semanal"), ("M", "Mensual") };
    private readonly (string, string)[] _afectaciones = { ("G", "Gravada (IGV)"), ("E", "Exonerada"), ("I", "Inafecta") };
    private string _filtro = "ABI", _aGasto = "", _aComp = "F", _aAfec = "G", _busca = "", _motAnular = "";
    private string? _error, _ok, _nCC, _nProy, _nMotivo, _nObs, _eCC, _eProy, _eMotivo, _eObs, _aRuc, _aProv, _aSerie, _aNum, _aConcepto, _lOperacion, _lObs;
    private decimal? _aImporte; private bool _editando; private DateTime? _eLimite; private DateTime? _nLimite, _aFecha = DateTime.Today;
    private bool _cargando, _enviando, _nuevo, _asociando, _anulando; private int? _selNum;
    private const long MaxImagen = 8 * 1024 * 1024; private List<RendCtaImagen> _imgs = new(); private string? _visor;
    private bool _topes, _declarando; private RendSinCompConfig? _cfg; private string? _nCodCon, _nDesCon, _dConcepto, _dDeclara; private decimal? _dImporte; private DateTime? _dFecha = DateTime.Today;
    private IEnumerable<ComboboxItem> _conceptosActivos => (_cfg?.Conceptos ?? new()).Where(k => k.FLG_ACTIVO).Select(k => new ComboboxItem { Id = k.COD_CONCEPTO, Texto = k.DES_CONCEPTO + (k.VAL_TOPE_GASTO is { } t ? $" (tope {M(t)})" : "") });
    private int _pestana; private bool _hayFiltros; private GridTabla<RendCta>? _grid;
    private List<ComboboxItem> _estadosCombo => _estados.Select(e => new ComboboxItem { Id = e.Item1, Texto = e.Item2 }).ToList();
    private async Task LimpiarFiltrosGrilla() { _busca = ""; if (_grid is not null) await _grid.LimpiarFiltros(); }

    /// <summary>Las rendiciones que se ven: las del estado elegido y que contienen el texto buscado.</summary>
    private List<RendCta> Filtradas()
    {
        var todas = _l?.Rendiciones ?? new();
        if (string.IsNullOrWhiteSpace(_busca)) return todas;
        var t = _busca.Trim();
        return todas.Where(r => ((int)r.NUM_RENDICION_CUENTAS).ToString().Contains(t) || (r.DES_PERSONA ?? "").Contains(t, StringComparison.OrdinalIgnoreCase) || (r.DES_MOTIVO ?? "").Contains(t, StringComparison.OrdinalIgnoreCase)
            || (r.DES_CENTRO_COSTO ?? r.COD_CENTRO_COSTO ?? "").Contains(t, StringComparison.OrdinalIgnoreCase) || (r.DES_PROYECTO ?? "").Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private static string TextoEstado(string a) => a == "ABI" ? "Abierta" : a == "APR" ? "Aprobada" : a == "LIQ" ? "Liquidada" : "Anulada";
    /// <summary>Abierta o aprobada: la rendición todavía recibe comprobantes, fondos y la liquidación.</summary>
    private static bool Viva(string alias) => alias is "ABI" or "APR";

    private IReadOnlyList<GridColumna<RendCta>>? _columnasCache;
    private IReadOnlyList<GridColumna<RendCta>> _columnas => _columnasCache ??= new List<GridColumna<RendCta>>
    {
        new() { Titulo = "N°", Campo = "NUM_RENDICION_CUENTAS", Texto = x => ((int)x.NUM_RENDICION_CUENTAS).ToString(), Orden = x => x.NUM_RENDICION_CUENTAS, Ancho = "80px", Alineacion = GridAlineacion.Izquierda },
        new() { Titulo = "Persona", Campo = "DES_PERSONA", Texto = x => x.DES_PERSONA },
        new() { Titulo = "Motivo", Campo = "DES_MOTIVO", Texto = x => x.DES_MOTIVO },
        new() { Titulo = "Centro de costo / Proyecto", Texto = x => (x.DES_CENTRO_COSTO ?? x.COD_CENTRO_COSTO) + (string.IsNullOrEmpty(x.DES_PROYECTO) ? "" : " · " + x.DES_PROYECTO) },
        new() { Titulo = "Fondos", Texto = x => x.FONDOS.ToString(), Orden = x => x.FONDOS, Alineacion = GridAlineacion.Derecha },
        new() { Titulo = "Fondo", Campo = "VAL_RENDICION", Texto = x => M(x.VAL_RENDICION), Orden = x => x.VAL_RENDICION },
        new() { Titulo = "Rendido", Campo = "VAL_RENDIDO", Texto = x => M(x.VAL_RENDIDO), Orden = x => x.VAL_RENDIDO },
        new() { Titulo = "Pendiente", Campo = "VAL_PENDIENTE", Texto = x => M(x.VAL_PENDIENTE), Orden = x => x.VAL_PENDIENTE },
        new() { Titulo = "Estado", Texto = x => x.DES_ESTADO ?? TextoEstado(x.COD_ESTADO_ALIAS), Celda = x => b => { b.OpenElement(0, "span"); b.AddAttribute(1, "data-estado", x.COD_ESTADO_ALIAS); b.OpenComponent<EstadoChip>(2); b.AddAttribute(3, "Estado", x.DES_ESTADO ?? TextoEstado(x.COD_ESTADO_ALIAS)); b.AddAttribute(4, "BackColor", x.DES_BACKCOLOR); b.AddAttribute(5, "ForeColor", x.DES_FORECOLOR); b.CloseComponent(); b.CloseElement(); } },
    };

    // ── botones del menú (CRUD estándar): Nuevo en la cabecera; Consultar, Modificar, Anular y Liquidar en la fila ──
    private static string Metodo(BotonTreeviewItem b)
    {
        var m = (b.DES_METODO ?? "").Trim(); if (m.Length > 0) return m;
        return (b.DES_BOTON_OPCION ?? b.DES_ALIAS ?? "").Trim();
    }
    private static bool EsMetodo(BotonTreeviewItem b, string nombre) => string.Equals(Metodo(b), nombre, StringComparison.OrdinalIgnoreCase);

    /// <summary>Qué botones de la fila corresponden a esa rendición: cambiar, anular y liquidar solo mientras está abierta (y anular o cambiar solo sin comprobantes).</summary>
    private bool BotonAplica(string metodo, bool put, RendCta r)
    {
        var abierta = Viva(r.COD_ESTADO_ALIAS); var sinComp = PuedeCambiarDatos(r);
        if (string.Equals(metodo, "Anular", StringComparison.OrdinalIgnoreCase) || string.Equals(metodo, "Eliminar", StringComparison.OrdinalIgnoreCase)) return sinComp;
        if (string.Equals(metodo, "Liquidar", StringComparison.OrdinalIgnoreCase)) return abierta;
        if (put) return abierta;
        return true;
    }

    private async Task OnAccionHeader(BotonTreeviewItem b)
    {
        if (b.FLG_ACCION_POST == true || EsMetodo(b, "Nuevo")) { await AbrirNuevoAsync(); return; }
        if (EsMetodo(b, "Topes")) { await AbrirTopesAsync(); return; }
        _error = $"El botón \"{b.DES_BOTON_OPCION ?? b.COD_BOTON_OPCION}\" todavía no tiene una acción conectada en esta pantalla.";
    }

    private async Task OnAccionGrilla(RendCta r, BotonTreeviewItem b)
    {
        var n = (int)r.NUM_RENDICION_CUENTAS;
        // los de flujo antes que los CRUD: un botón de acción puede traer también GET o PUT marcados
        if (EsMetodo(b, "Anular") || EsMetodo(b, "Delete") || b.FLG_ACCION_DELETE == true) { await AbrirFichaAsync(n, false); _anulando = true; return; }
        if (EsMetodo(b, "Liquidar")) { await AbrirFichaAsync(n, false); return; }
        if (b.FLG_ACCION_PUT == true) { await AbrirFichaAsync(n, true); return; }
        if (b.FLG_ACCION_GET == true) { await AbrirFichaAsync(n, false); return; }
        _error = $"El botón \"{b.DES_BOTON_OPCION ?? b.COD_BOTON_OPCION}\" todavía no tiene una acción conectada en esta pantalla.";
    }

    private RendCtaCombos _c = new(); private RendCtaListado? _l; private List<RendCtaCompra> _compras = new(); private List<ComboboxItem> _opsSaldo = new(); private List<RendCtaOperacion> _opsEntrega = new(); private readonly HashSet<decimal> _nFondos = new(); private string? _fondoExtra;

    protected override async Task OnInitializedAsync()
    {
        var c = await Llamar<RendCtaCombos>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/combos"); if (c is not null) { _c = c; _aGasto = _c.Conceptos.Select(k => k.Id).FirstOrDefault(k => k == "COM") ?? _c.Conceptos.FirstOrDefault()?.Id ?? ""; }
        _cfg = await Llamar<RendSinCompConfig>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/sin-comprobante/config");
        await CargarAsync();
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

    private async Task CargarAsync()
    {
        _cargando = true;
        try { var l = await Llamar<RendCtaListado>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}" + (string.IsNullOrEmpty(_filtro) ? "" : $"?estado={_filtro}")); if (l is not null) _l = l; }
        finally { _cargando = false; }
        await CargarOpsSaldoAsync(); await CargarOpsFondoExtraAsync(); await CargarImagenesAsync();
    }
    private async Task FiltrarAsync(string f) { _filtro = f; _error = _ok = null; await CargarAsync(); }
    /// <summary>Abre la ficha de una rendición en su pestaña; con <paramref name="modificar"/> deja abierto el cambio de datos si todavía se puede.</summary>
    private async Task AbrirFichaAsync(int n, bool modificar)
    {
        _selNum = n; _nuevo = false; _asociando = _anulando = _editando = false; _error = _ok = null; _lOperacion = _lObs = null; _pestana = 1;
        await CargarOpsSaldoAsync(); await CargarOpsFondoExtraAsync(); await CargarImagenesAsync();
        if (modificar && Sel() is { } s && PuedeCambiarDatos(s)) AlternarEditar();
    }

    private void CerrarFicha() { _selNum = null; _nuevo = false; _asociando = _anulando = _editando = false; _error = _ok = null; _pestana = 0; }
    private bool PuedeCambiarDatos(RendCta s) => s.COD_ESTADO_ALIAS == "ABI" && !(_l?.Comprobantes.Any(x => x.NUM_RENDICION_CUENTAS == s.NUM_RENDICION_CUENTAS) ?? false);
    private string TituloFicha() => _nuevo ? "Nueva rendición" : $"Rendición {_selNum}";
    private RendCta? Sel() => _selNum is { } n ? _l?.Rendiciones.FirstOrDefault(r => (int)r.NUM_RENDICION_CUENTAS == n) : null;

    private static string TextoOperacion(RendCtaOperacion o) => $"N° {o.NUM_OPERACION:0} · {o.FEC_OPERACION:dd/MM/yyyy} · {M(o.VAL_OPERACION)} · {o.DES_PERSONA} · {o.DES_TIPO_OPERACION}" + (string.IsNullOrEmpty(o.DES_CAJA) ? (o.NUM_OPERACION_BANCARIA is { } nb ? $" · op. {nb:0}" : "") : " · caja " + o.DES_CAJA);

    private async Task AbrirNuevoAsync()
    {
        _nuevo = true; _selNum = null; _editando = false; _error = _ok = null; _pestana = 1; _nFondos.Clear();
        _opsEntrega = await Llamar<List<RendCtaOperacion>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/operaciones-disponibles") ?? new();
    }

    private void AlternarFondoNuevo(decimal op) { if (!_nFondos.Add(op)) _nFondos.Remove(op); }
    /// <summary>Total de los fondos marcados (para mostrarlo al elegir).</summary>
    private decimal TotalFondosNuevos() => _opsEntrega.Where(o => _nFondos.Contains(o.NUM_OPERACION)).Sum(o => o.VAL_OPERACION);

    /// <summary>Las operaciones de devolucion (ingreso) o reembolso (egreso) de la persona que se pueden asociar al liquidar la rendicion elegida.</summary>
    private async Task CargarOpsSaldoAsync()
    {
        _opsSaldo = new();
        if (Sel() is not { } s || !Viva(s.COD_ESTADO_ALIAS) || s.VAL_PENDIENTE == 0 || s.COD_ENTIDAD_RENDIDORA is null) return;
        var l = await Llamar<List<RendCtaOperacion>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/operaciones-disponibles?persona={s.COD_ENTIDAD_RENDIDORA:0}&tipoSaldo={(s.VAL_PENDIENTE > 0 ? "D" : "R")}");
        _opsSaldo = (l ?? new()).Where(o => o.VAL_OPERACION == Math.Abs(s.VAL_PENDIENTE)).Select(o => new ComboboxItem { Id = o.NUM_OPERACION.ToString("0"), Texto = TextoOperacion(o) }).ToList();
        if (_lOperacion is not null && _opsSaldo.All(x => x.Id != _lOperacion)) _lOperacion = _opsSaldo.Count == 1 ? _opsSaldo[0].Id : null;
    }

    private async Task CrearAsync()
    {
        _error = _ok = null;
        if (_nFondos.Count == 0) { _error = "Elige al menos una operación de entrega del fondo."; return; }
        if (_c.Motivos.Count > 0 && string.IsNullOrEmpty(_nMotivo)) { _error = "Elige el motivo de la rendición."; return; }
        var dto = new RendCtaCrearDto { FONDOS = _nFondos.ToList(), COD_CENTRO_COSTO = _nCC, FEC_LIMITE = _nLimite, COD_MOTIVO = int.TryParse(_nMotivo, out var cm) ? cm : null, DES_OBSERVACIONES = _nObs, NUM_PROYECTO = int.TryParse(_nProy, out var np) ? np : null };
        _enviando = true;
        try
        {
            var n = await Llamar<object>(HttpMethod.Post, ApiRoutes.Finanzas.RendicionCuentasGestion, dto); if (n is null) return;
            _ok = $"Rendición {n} abierta sobre {_nFondos.Count} fondo(s)."; _nuevo = false; _nFondos.Clear(); _nMotivo = null; _nObs = null; _nProy = null; _nCC = null; _nLimite = null; _filtro = "ABI"; await CargarAsync(); _selNum = int.Parse(n.ToString()!); _pestana = 1; await CargarOpsSaldoAsync();
        }
        finally { _enviando = false; }
    }

    /// <summary>Las imagenes (sin el archivo) de la rendicion elegida; el archivo se baja al abrir una.</summary>
    private async Task CargarImagenesAsync()
    {
        if (_selNum is not { } n) { _imgs = new(); return; }
        var l = await Llamar<List<RendCtaImagen>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/imagenes"); _imgs = l ?? new();
    }
    private async Task AdjuntarAsync(int secuencia, InputFileChangeEventArgs e)
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        using var form = new MultipartFormDataContent();
        foreach (var a in e.GetMultipleFiles(10))
        {
            if (a.Size > MaxImagen) { _error = $"{a.Name} pesa más de 8 MB."; return; }
            var sc = new StreamContent(a.OpenReadStream(MaxImagen)); sc.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(string.IsNullOrEmpty(a.ContentType) ? "image/jpeg" : a.ContentType);
            form.Add(sc, "archivos", a.Name);
        }
        try
        {
            var resp = await Http.PostAsync($"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/comprobantes/{secuencia}/imagenes", form);
            ApiResponse<object>? r = null; try { r = await resp.Content.ReadFromJsonAsync<ApiResponse<object>>(); } catch (Exception exIgn) { Seguro.Ignorar(exIgn); }
            if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : $"No se pudo subir la imagen ({(int)resp.StatusCode})."; return; }
            _ok = "Imagen guardada."; await CargarImagenesAsync();
        }
        catch (Exception ex) { _error = ex.Message; }
    }
    private async Task VerImagenAsync(RendCtaImagen i)
    {
        try
        {
            var resp = await Http.GetAsync($"{ApiRoutes.Finanzas.RendicionCuentasGestion}/imagenes/{i.NUM_IMAGEN}");
            if (!resp.IsSuccessStatusCode) { _error = "No se pudo abrir la imagen."; return; }
            var tipo = resp.Content.Headers.ContentType?.MediaType ?? "image/jpeg"; var bytes = await resp.Content.ReadAsByteArrayAsync();
            _visor = $"data:{tipo};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception ex) { _error = ex.Message; }
    }

    private async Task AbrirTopesAsync()
    {
        _topes = !_topes; _error = _ok = null;
        if (_topes) { var c = await Llamar<RendSinCompConfig>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/sin-comprobante/config"); if (c is not null) _cfg = c; }
    }
    private void AgregarConcepto()
    {
        _error = null; if (_cfg is null) return;
        var cod = (_nCodCon ?? "").Trim().ToUpperInvariant(); var des = (_nDesCon ?? "").Trim();
        if (cod.Length == 0 || des.Length == 0) { _error = "El concepto lleva código y descripción."; return; }
        if (_cfg.Conceptos.Any(k => k.COD_CONCEPTO == cod)) { _error = "Ese código de concepto ya existe."; return; }
        _cfg.Conceptos.Add(new RendSinCompConcepto { COD_CONCEPTO = cod, DES_CONCEPTO = des }); _nCodCon = _nDesCon = null;
    }
    private async Task GuardarTopesAsync()
    {
        if (_cfg is null) return; _error = _ok = null; _enviando = true;
        try
        {
            var r = await Llamar<object>(HttpMethod.Put, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/sin-comprobante/config", _cfg); if (r is null) return;
            _ok = "Topes guardados."; _topes = false;
            var c = await Llamar<RendSinCompConfig>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/sin-comprobante/config"); if (c is not null) _cfg = c;
        }
        finally { _enviando = false; }
    }
    private async Task DeclararAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null; _enviando = true;
        try
        {
            var dto = new RendCtaSinCompDto { COD_CONCEPTO = _dConcepto ?? "", FEC_GASTO = _dFecha ?? DateTime.Today, VAL_IMPORTE = _dImporte ?? 0, DES_DECLARACION = _dDeclara ?? "" };
            var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/sin-comprobante", dto); if (r is null) return;
            _ok = "Gasto sin comprobante declarado en la rendición."; _dImporte = null; _dDeclara = null; await CargarAsync();
        }
        finally { _enviando = false; }
    }

    /// <summary>El concepto elegido es de honorarios (su operación de compras es la de honorarios): se sustenta con recibo por honorarios.</summary>
    private bool EsHonorarios => _c.Conceptos.FirstOrDefault(k => k.Id == _aGasto)?.Grupo == "H";
    private void CambiarGasto(string g) { _aGasto = g; if (EsHonorarios && _aComp != "R") _aComp = "R"; else if (!EsHonorarios && _aComp == "R") _aComp = "F"; }
    private List<ComboboxItem> ComprobantesCombo() => TiposComprobante().Select(t => new ComboboxItem { Id = t.Item1, Texto = t.Item2 }).ToList();
    private List<ComboboxItem> AfectacionesCombo() => _afectaciones.Select(t => new ComboboxItem { Id = t.Item1, Texto = t.Item2 }).ToList();
    private (string, string)[] TiposComprobante() => EsHonorarios ? new[] { ("R", "Recibo por honorarios") } : new[] { ("F", "Factura"), ("B", "Boleta") };

    private async Task AgregarAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null; _enviando = true;
        try
        {
            var dto = new RendCtaComprobanteDto { COD_CONCEPTO_FINANCIERO = _aGasto, COD_TIPO_COMPROBANTE = _aComp, NUM_RUC = _aRuc, DES_PROVEEDOR = _aProv, NUM_SERIE = _aSerie ?? "", NUM_CORRELATIVO = _aNum ?? "", FEC_EMISION = _aFecha ?? DateTime.Today, VAL_IMPORTE = _aImporte ?? 0, COD_AFECTACION_IGV = _aAfec, DES_CONCEPTO = _aConcepto };
            var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/comprobantes", dto); if (r is null) return;
            _ok = "Comprobante registrado en la rendición."; _aRuc = _aProv = _aSerie = _aNum = _aConcepto = null; _aImporte = null; await CargarAsync();
        }
        finally { _enviando = false; }
    }

    // ── Proveedor: se busca entre las entidades registradas o se registra uno nuevo, como el cliente al facturar en el POS ──
    private string? _provBuscar, _provRuc, _provNombre, _provAviso; private bool _provBuscado, _provTrabajando; private List<KONSolutions.Shared.Models.Comercial.PosCliente> _provResultados = new();

    private async Task BuscarProveedorAsync()
    {
        _provTrabajando = true; _error = _provAviso = null;
        try
        {
            var q = (_provBuscar ?? "").Trim();
            _provResultados = await Llamar<List<KONSolutions.Shared.Models.Comercial.PosCliente>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/proveedores?buscar={Uri.EscapeDataString(q)}") ?? new();
            _provBuscado = true;
            if (_provResultados.FirstOrDefault(r => r.NUM_DOCUMENTO_IDENTIDAD == q) is { } exacto) { ElegirProveedor(exacto); return; }   // RUC completo y registrado: se toman sus datos
            if (_provResultados.Count == 0 && q.Length == 11 && q.All(char.IsAsciiDigit)) _provRuc = q;
        }
        finally { _provTrabajando = false; }
    }

    private void ElegirProveedor(KONSolutions.Shared.Models.Comercial.PosCliente c)
    {
        _aRuc = c.NUM_DOCUMENTO_IDENTIDAD; _aProv = c.DES_NOMBRE_COMPLETO; _provResultados = new(); _provBuscado = false; _provBuscar = _provRuc = _provNombre = null;
    }

    private async Task RegistrarProveedorAsync()
    {
        _provTrabajando = true; _error = _provAviso = null;
        try
        {
            var c = await Llamar<KONSolutions.Shared.Models.Comercial.PosCliente>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/proveedores",
                new KONSolutions.Shared.Models.Comercial.PosClienteGuardarDto { COD_TIPO_DOCUMENTO_IDENTIDAD = "2", NUM_DOCUMENTO_IDENTIDAD = (_provRuc ?? "").Trim(), DES_NOMBRE_COMPLETO = (_provNombre ?? "").Trim() });
            if (c is null) return;
            ElegirProveedor(c);
            _provAviso = c.FLG_EXISTENTE ? $"Ese RUC ya estaba registrado a nombre de {c.DES_NOMBRE_COMPLETO}: se eligió ese proveedor (no se creó otro)." : "Proveedor registrado.";
        }
        finally { _provTrabajando = false; }
    }

    private void QuitarProveedor() { _aRuc = _aProv = null; _provAviso = null; }

    private async Task AbrirAsociarAsync() { _asociando = !_asociando; if (_asociando) await CargarComprasAsync(); }
    private async Task CargarComprasAsync() { var l = await Llamar<List<RendCtaCompra>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/compras-disponibles" + (string.IsNullOrWhiteSpace(_busca) ? "" : $"?search={Uri.EscapeDataString(_busca)}")); _compras = l ?? new(); }
    private async Task AsociarAsync(decimal registro)
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/asociar", new RendCtaAsociarDto { NUM_REGISTRO = registro }); if (r is null) return;
        _ok = "Compra asociada a la rendición."; await CargarAsync(); await CargarComprasAsync();
    }
    private async Task QuitarAsync(int secuencia)
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Delete, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/comprobantes/{secuencia}"); if (r is null) return;
        _ok = "Comprobante quitado."; await CargarAsync();
    }
    /// <summary>Aprueba un comprobante (1 a 1); con todos aprobados la rendición queda aprobada.</summary>
    private async Task AprobarAsync(int secuencia, bool aprobar)
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/comprobantes/{secuencia}/{(aprobar ? "aprobar" : "desaprobar")}"); if (r is null) return;
        await CargarAsync();
        _ok = aprobar ? (Sel()?.COD_ESTADO_ALIAS == "APR" ? $"Comprobante aprobado: la rendición {n} quedó aprobada." : "Comprobante aprobado.") : "Comprobante desaprobado.";
    }
    private async Task AgregarFondoAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        if (!decimal.TryParse(_fondoExtra, NumberStyles.Any, CultureInfo.InvariantCulture, out var op)) { _error = "Elige la operación que se suma como fondo."; return; }
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/fondos", new RendCtaFondoDto { NUM_OPERACION = op }); if (r is null) return;
        _ok = "Fondo agregado a la rendición."; _fondoExtra = null; await CargarAsync(); await CargarOpsFondoExtraAsync();
    }
    private async Task QuitarFondoAsync(decimal op)
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Delete, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/fondos/{op:0}"); if (r is null) return;
        _ok = "Fondo quitado de la rendición."; await CargarAsync(); await CargarOpsFondoExtraAsync();
    }
    /// <summary>Las entregas libres de la misma persona que se pueden sumar como fondo de la rendición elegida.</summary>
    private async Task CargarOpsFondoExtraAsync()
    {
        _opsFondoExtra = new();
        if (Sel() is not { } s || !Viva(s.COD_ESTADO_ALIAS) || s.COD_ENTIDAD_RENDIDORA is null) return;
        var l = await Llamar<List<RendCtaOperacion>>(HttpMethod.Get, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/operaciones-disponibles?persona={s.COD_ENTIDAD_RENDIDORA:0}");
        _opsFondoExtra = (l ?? new()).Where(o => o.COD_MONEDA == s.COD_MONEDA).Select(o => new ComboboxItem { Id = o.NUM_OPERACION.ToString("0"), Texto = TextoOperacion(o) }).ToList();
    }
    private List<ComboboxItem> _opsFondoExtra = new();

    private async Task LiquidarAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null; _enviando = true;
        try
        {
            var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/liquidar", new RendCtaLiquidarDto { NUM_OPERACION_SALDO = decimal.TryParse(_lOperacion, NumberStyles.Any, CultureInfo.InvariantCulture, out var ops) ? ops : null, DES_OBSERVACION = _lObs }); if (r is null) return;
            _ok = $"Rendición {n} liquidada."; await CargarAsync();
        }
        finally { _enviando = false; }
    }
    /// <summary>Abre o cierra el cambio de datos de la rendición elegida (solo mientras está abierta y sin comprobantes).</summary>
    private void AlternarEditar()
    {
        if (_editando) { _editando = false; return; }
        if (Sel() is not { } s) return;
        _error = _ok = null; _eCC = s.COD_CENTRO_COSTO; _eProy = s.NUM_PROYECTO?.ToString(); _eLimite = s.FEC_LIMITE; _eMotivo = s.COD_MOTIVO?.ToString(); _eObs = s.DES_OBSERVACIONES; _editando = true;
    }

    private async Task GuardarDatosAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        if (_c.Motivos.Count > 0 && string.IsNullOrEmpty(_eMotivo)) { _error = "Elige el motivo de la rendición."; return; }
        var dto = new RendCtaModificarDto { COD_CENTRO_COSTO = _eCC, NUM_PROYECTO = int.TryParse(_eProy, out var p) ? p : null, FEC_LIMITE = _eLimite, COD_MOTIVO = int.TryParse(_eMotivo, out var m) ? m : null, DES_OBSERVACIONES = _eObs };
        _enviando = true;
        try
        {
            var r = await Llamar<object>(HttpMethod.Put, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}", dto); if (r is null) return;
            _ok = $"Datos de la rendición {n} actualizados."; _editando = false; await CargarAsync();
        }
        finally { _enviando = false; }
    }

    private async Task AnularAsync()
    {
        if (_selNum is not { } n) return; _error = _ok = null;
        var r = await Llamar<object>(HttpMethod.Post, $"{ApiRoutes.Finanzas.RendicionCuentasGestion}/{n}/anular", new RendCtaAnularDto { DES_MOTIVO = _motAnular }); if (r is null) return;
        _ok = $"Rendición {n} anulada: las operaciones de los fondos quedan libres."; _anulando = false; _motAnular = ""; await CargarAsync();
    }

        private static string M(decimal v) => "S/ " + v.ToString("N2", Cul);
}
