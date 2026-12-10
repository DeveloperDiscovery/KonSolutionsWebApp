using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Services;
using KONSolutions.Shared.Models.Estandar;
using ItemsTreeModel = KONSolutions.Shared.Models.Comercial.EspecificacionesItemsTecnicosTreeList;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Una línea que sale de la matriz: el producto del catálogo de una celda con su cantidad y precio.</summary>
public class PedidoMatrizLinea
{
    public string COD_PRODUCTO { get; set; } = ""; public string? DES_PRODUCTO { get; set; } public string? COD_UNIDAD_MEDIDA { get; set; }
    public decimal CAN_PRODUCTO { get; set; } public decimal PRE_UNITARIO { get; set; }
    /// <summary>Diseño y versión elegidos en la fila de la matriz (opcionales).</summary>
    public string? COD_DISENO { get; set; } public int? NUM_VERSION { get; set; }
}

public partial class PedidoMatrizDialog
{
    [CascadingParameter] private MudBlazor.MudDialogInstance? MudDialog { get; set; }
    /// <summary>Dentro de la pestaña "Ingreso por matriz" del documento (no como diálogo): al agregar entrega las líneas por OnLineas y deja la matriz limpia para seguir.</summary>
    [Parameter] public bool Inline { get; set; }

    // ===== lo ya ingresado, dentro de la misma matriz =====
    /// <summary>El documento cuyas líneas ya ingresadas se muestran (y se modifican) en la misma matriz, arriba de las filas nuevas.</summary>
    [Parameter] public string Clase { get; set; } = ""; [Parameter] public string Tipo { get; set; } = ""; [Parameter] public decimal Num { get; set; }
    /// <summary>Cambia cuando cambian las líneas del documento: se vuelve a leer lo ingresado.</summary>
    [Parameter] public int Version { get; set; }
    [Parameter] public bool Editable { get; set; }
    [Parameter] public EventCallback<PedidoMatrizVista.VistaCambio> OnCambio { get; set; }
    private List<PedidoMatrizVista.VistaBloque> _guardado = new(); private string _guardadoClave = "";
    private List<int> GruposMostrados => _bloques.Select(b => b.Grupo).ToList();
    private PedidoMatrizVista.VistaBloque? GuardadoDe(Bloque b) => _guardado.FirstOrDefault(g => g.Grupo == b.Grupo);
    private static string? ClaveGuardada(PedidoMatrizVista.VistaBloque vb, ColumnaMatriz c) => vb.Columnas.FirstOrDefault(x => x.Etiqueta == c.Etiqueta)?.Clave;
    private decimal GuardadoColumna(Bloque b, int ci) => GuardadoDe(b) is { } vb && ClaveGuardada(vb, b.Columnas[ci]) is { } k ? vb.TotalColumna(k) : 0;
    private decimal GuardadoTotal(Bloque b) => GuardadoDe(b)?.Total ?? 0;
    private decimal GuardadoImporte(Bloque b) => GuardadoDe(b)?.Importe ?? 0;
    private async Task CargarGuardadoAsync()
    {
        var k = $"{Clase}|{Tipo}|{Num}|{Version}"; if (k == _guardadoClave) return; _guardadoClave = k;
        if (Num <= 0) { _guardado = new(); return; }
        var r = await Http.SafeGetAsync<RcPedidoMatriz>($"{ApiRoutes.Comercial.RegistroComercialPedido}/{Uri.EscapeDataString(Clase)}/{Uri.EscapeDataString(Tipo)}/{Num.ToString(Inv)}");
        _guardado = r is null ? new() : PedidoMatrizVista.Armar(r).Item1;
    }
    private async Task CambiarCantidadGuardadaAsync(int sec, object? v) { if (Dec(v) is { } d && d >= 0) await OnCambio.InvokeAsync(new PedidoMatrizVista.VistaCambio(sec, d, null)); }
    /// <summary>Un precio para toda la fila ya ingresada: se aplica a cada una de sus líneas.</summary>
    private async Task CambiarPrecioGuardadoAsync(PedidoMatrizVista.VistaFila fila, object? v)
    {
        if (Dec(v) is not { } d || d <= 0) return;
        foreach (var sec in fila.Celdas.Values.SelectMany(c => c.Secuencias).ToList()) await OnCambio.InvokeAsync(new PedidoMatrizVista.VistaCambio(sec, null, d));
    }
    [Parameter] public EventCallback<List<PedidoMatrizLinea>> OnLineas { get; set; }
    /// <summary>El cliente del pedido: en pedido programado las especificaciones que se ofrecen son las habilitadas para él.</summary>
    [Parameter] public decimal? CodEntidad { get; set; }
    private bool _sinEspecsCliente;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private List<ComboboxItem> _grupos = new(), _familias = new(), _subFamilias = new();
    private string? _grupo, _familia, _sub, _error; private bool _trabajando;
    private RcEstructura? _estructura; private readonly List<Bloque> _bloques = new();
    private readonly Dictionary<string, List<ItemsTreeModel>> _items = new();
    private readonly Dictionary<int, RcCeldaResuelta> _res = new(); private readonly Dictionary<int, string> _msg = new();

    public class FilaMatriz { public string? Fam, Sub; public string? Dis; public int? Ver; public Dictionary<string, string> Sel = new(); public Dictionary<int, decimal?> Can = new(), Pre = new(); public bool MismoPrecio = true; }
    public class ColumnaMatriz { public string Etiqueta = ""; public List<RcPar> Pares = new(); }
    public class Bloque { public int Grupo; public string Titulo = ""; public List<RcEspecificacion> Filas = new(), Cols = new(); public List<ColumnaMatriz> Columnas = new(); public List<FilaMatriz> Rows = new(); }

    /// <summary>STK controla stock, INM pedido inmediato, PRG pedido programado; vacío si la familia no es una concreta.</summary>
    private static string ModoDe(RcEstructura? e) => e is null || !e.FLG_FAMILIA_CONCRETA ? "" : e.FLG_PRODUCCION_A_PEDIDO_INMEDIATO ? "INM" : e.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO ? "PRG" : e.FLG_CONTROL_STOCK ? "STK" : "";
    private string Modo => ModoDe(_estructura);

    // ===== familia y sub familia reales por fila (cuando el Registro Comercial es genérico: 00000) =====
    /// <summary>Con el check "Especificaciones genéricas" la estructura es la del grupo (00000 / 00000) y la familia y sub familia reales se eligen en cada fila; sin él se elige una familia y sub familia concretas y se ve su estructura.</summary>
    private bool _generico = true;   // por defecto se trabaja con la estructura genérica del grupo
    /// <summary>Grupo, familia y sub familia de la purchase order del pedido: si la PO los tiene, la matriz los toma y no se pueden cambiar.</summary>
    [Parameter] public string? GrupoFijo { get; set; }
    [Parameter] public string? FamiliaFijo { get; set; }
    [Parameter] public string? SubFijo { get; set; }
    private string _fijoAplicado = "";
    /// <summary>Especificaciones técnicas asignadas a la PO del pedido (script 382): por cada especificación que la PO tiene asignada, la matriz ofrece solo esos ítems; las especificaciones sin asignación quedan como siempre.</summary>
    [Parameter] public List<KONSolutions.Shared.Models.Comercial.PoEspecificacion>? PoEspecificaciones { get; set; }
    private string _poEspecAplicado = "";
    /// <summary>Claves de los ítems que el cliente tiene HABILITADOS en su Registro de Especificaciones Técnicas Comerciales (null si no se pudo leer o no hay cliente).</summary>
    private HashSet<string>? _habCliente;

    // ===== colores del diseño / versión (script 386) =====
    // Los colores que ofrece la matriz para una fila con diseño y versión son los de las variantes de esa versión; sin diseño, o si la versión no tiene variantes, no se restringe.
    private readonly Dictionary<string, List<DisenoVarianteColorLite>> _coloresDiseno = new();
    public class DisenoVarianteColorLite { public string COD_ESPECIFICACION_TECNICA { get; set; } = ""; public int COD_ITEM_TECNICO { get; set; } }
    private async Task CargarColoresDisenoAsync(string? dis, int? ver)
    {
        if (string.IsNullOrEmpty(dis) || ver is null) return; var k = $"{dis}|{ver}"; if (_coloresDiseno.ContainsKey(k)) return;
        _coloresDiseno[k] = await Http.SafeGetAsync<List<DisenoVarianteColorLite>>($"{ApiRoutes.Comercial.DisenosColores}?codDiseno={Uri.EscapeDataString(dis)}&numVersion={ver}") ?? new();
    }
    private bool ColorPermitido(FilaMatriz? fila, string specColor, string? itemColor)
    {
        if (fila?.Dis is null || fila.Ver is null || !_coloresDiseno.TryGetValue($"{fila.Dis}|{fila.Ver}", out var cols)) return true;
        var delSpec = cols.Where(c => c.COD_ESPECIFICACION_TECNICA == specColor).ToList();
        return delSpec.Count == 0 || delSpec.Any(c => c.COD_ITEM_TECNICO.ToString(Inv) == itemColor);
    }
    /// <summary>Quita de la fila los colores elegidos que el diseño y versión actuales no permiten.</summary>
    private void LimpiarColoresNoPermitidos(Bloque b, FilaMatriz fila)
    {
        foreach (var sp in b.Filas.ToList())
            if (fila.Sel.TryGetValue(sp.COD_ESPECIFICACION_TECNICA, out var v) && !string.IsNullOrEmpty(v) && !ColorPermitido(fila, sp.COD_ESPECIFICACION_TECNICA, v)) fila.Sel.Remove(sp.COD_ESPECIFICACION_TECNICA);
    }
    private bool GenFam => _generico;
    private bool GenSub => _generico;
    private bool Generico => _generico;
    // con el check, la familia y sub familia de arriba son las "generales": se aplican a todas las filas (cada fila puede cambiarlas); sin el check definen la estructura
    private string? _famGen, _subGen;
    private string? FamEnc => _generico ? _famGen : _familia;
    private string? SubEnc => _generico ? _subGen : _sub;
    private IEnumerable<ComboboxItem> SubsEnc => _generico ? SubsDe(_famGen) : SubReales;
    private async Task CambiarFamEncAsync(string? v)
    {
        if (!_generico) { await CambiarFamiliaAsync(v); return; }
        _famGen = string.IsNullOrEmpty(v) ? null : v; _subGen = null; await CargarSubsAsync(_famGen);
        foreach (var b in _bloques) foreach (var f in b.Rows) { f.Fam = _famGen; f.Sub = null; }
        _res.Clear(); _msg.Clear();
    }
    private async Task CambiarSubEncAsync(string? v)
    {
        if (!_generico) { await CambiarSubAsync(v); return; }
        _subGen = string.IsNullOrEmpty(v) ? null : v;
        foreach (var b in _bloques) foreach (var f in b.Rows) f.Sub = _subGen;
        if (_famGen is { } fa && _subGen is { } su) await EstructuraDeAsync(fa, su);
        _res.Clear(); _msg.Clear();
    }
    private IEnumerable<ComboboxItem> SubReales => _subFamilias.Where(x => x.Id != "00000");

    private async Task CambiarGenericoAsync(bool v)
    {
        _generico = v; _familia = _sub = null; _famGen = _subGen = null; _subFamilias = new(); _estructura = null; _bloques.Clear(); _res.Clear(); _msg.Clear(); _error = null;
        if (!string.IsNullOrEmpty(GrupoFijo)) { await AplicarFijoAsync(); return; }
        if (v && !string.IsNullOrEmpty(_grupo)) { _familia = _sub = "00000"; await CargarEstructuraAsync(); }
    }
    private bool _mismaFam = true;

    // ===== diseño y versión por fila =====
    private bool _mismoDiseno = true;
    private List<ComboboxItem> _disenos = new();
    private readonly Dictionary<string, List<ComboboxItem>> _versPorDis = new();
    private List<ComboboxItem> VersDe(string? dis) => dis is not null && _versPorDis.TryGetValue(dis, out var l) ? l : new();
    private async Task CargarDisenosAsync() { if (_disenos.Count == 0) _disenos = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Ingenieria.DisenosCombobox) ?? new(); }
    private async Task CargarVersionesAsync(string? dis)
    {
        if (string.IsNullOrEmpty(dis) || _versPorDis.ContainsKey(dis)) return;
        _versPorDis[dis] = await Http.SafeGetAsync<List<ComboboxItem>>($"{ApiRoutes.Ingenieria.DisenosVersionCombobox}?codDiseno={Uri.EscapeDataString(dis)}") ?? new();
    }
    private void CopiarDisenoAFilas(FilaMatriz src) { foreach (var b in _bloques) foreach (var f in b.Rows) { f.Dis = src.Dis; f.Ver = src.Ver; } }
    private async Task CambiarDisenoFilaAsync(FilaMatriz f, string? v)
    {
        f.Dis = string.IsNullOrEmpty(v) ? null : v; f.Ver = null; await CargarVersionesAsync(f.Dis);
        if (f.Dis is not null && VersDe(f.Dis) is { Count: 1 } uno && int.TryParse(uno[0].Id, out var n)) f.Ver = n;   // una sola versión: se elige sola
        if (_mismoDiseno) CopiarDisenoAFilas(f);
        await AplicarColoresDisenoAsync();
        _res.Clear(); _msg.Clear();
    }
    private async Task CambiarVersionFilaAsync(FilaMatriz f, string? v) { f.Ver = int.TryParse(v, out var n) ? n : null; if (_mismoDiseno) CopiarDisenoAFilas(f); await AplicarColoresDisenoAsync(); _res.Clear(); _msg.Clear(); }
    private async Task AplicarColoresDisenoAsync() { foreach (var b in _bloques) foreach (var f in b.Rows) { await CargarColoresDisenoAsync(f.Dis, f.Ver); LimpiarColoresNoPermitidos(b, f); } }
    private void CambiarMismoDiseno(bool v) { _mismoDiseno = v; if (v && _bloques.FirstOrDefault()?.Rows.FirstOrDefault() is { } f) CopiarDisenoAFilas(f); }
    private readonly Dictionary<string, List<ComboboxItem>> _subsPorFam = new();
    private readonly Dictionary<string, RcEstructura> _estPorClave = new();
    private IEnumerable<ComboboxItem> FamReales => _familias.Where(x => x.Id != "00000");
    private string? FamDe(FilaMatriz f) => GenFam ? f.Fam : _familia;
    private string? SubDe(FilaMatriz f) => GenSub ? f.Sub : _sub;
    private IEnumerable<ComboboxItem> SubsDe(string? fam) => GenFam ? (fam is not null && _subsPorFam.TryGetValue(fam, out var l) ? l : new()) : _subFamilias.Where(x => x.Id != "00000");
    private static string Clave(string? f, string? s) => $"{f}|{s}";
    private string ModoFila(FilaMatriz f) => FamDe(f) is { } fa && SubDe(f) is { } su && _estPorClave.TryGetValue(Clave(fa, su), out var e) ? ModoDe(e) : "";

    private async Task CargarSubsAsync(string? fam)
    {
        if (string.IsNullOrEmpty(fam) || string.IsNullOrEmpty(_grupo) || _subsPorFam.ContainsKey(fam)) return;
        var l = await Http.SafeGetAsync<List<SubLite>>($"{ApiRoutes.Estandar.SubFamiliasProducto}?codGrupoProducto={Uri.EscapeDataString(_grupo)}&codFamiliaProducto={Uri.EscapeDataString(fam)}") ?? new();
        _subsPorFam[fam] = l.Select(x => new ComboboxItem { Id = x.COD_SUB_FAMILIA_PRODUCTO.Trim(), Texto = x.DES_SUB_FAMILIA_PRODUCTO }).Where(x => x.Id != "00000").ToList();
    }

    /// <summary>La estructura (modo de la familia incluido) de una familia y sub familia concretas; se guarda para no repetir la consulta.</summary>
    private async Task<RcEstructura?> EstructuraDeAsync(string fam, string sub)
    {
        var k = Clave(fam, sub);
        if (_estPorClave.TryGetValue(k, out var e)) return e;
        e = await Http.SafeGetAsync<RcEstructura>($"{ApiRoutes.Comercial.RegistroComercialEstructura}?grupo={Uri.EscapeDataString(_grupo ?? "")}&familia={Uri.EscapeDataString(fam)}&sub={Uri.EscapeDataString(sub)}");
        if (e is not null) _estPorClave[k] = e;
        return e;
    }

    private void CopiarAFilas(FilaMatriz src) { foreach (var b in _bloques) foreach (var f in b.Rows) { f.Fam = src.Fam; f.Sub = src.Sub; } }
    private async Task CambiarFamFilaAsync(FilaMatriz f, string? v)
    {
        f.Fam = string.IsNullOrEmpty(v) ? null : v; f.Sub = null; await CargarSubsAsync(f.Fam);
        if (_mismaFam) CopiarAFilas(f);
        _res.Clear(); _msg.Clear();
    }
    private async Task CambiarSubFilaAsync(FilaMatriz f, string? v)
    {
        f.Sub = string.IsNullOrEmpty(v) ? null : v;
        if (_mismaFam) CopiarAFilas(f);
        if (FamDe(f) is { } fa && f.Sub is { } su) await EstructuraDeAsync(fa, su);
        _res.Clear(); _msg.Clear();
    }
    private async Task CambiarMismaAsync(bool v) { _mismaFam = v; if (v && _bloques.FirstOrDefault()?.Rows.FirstOrDefault() is { } f) CopiarAFilas(f); await Task.CompletedTask; }
    private FilaMatriz NuevaFila() { var n = new FilaMatriz { Fam = _generico ? _famGen : null, Sub = _generico ? _subGen : null }; if (_mismaFam && _bloques.FirstOrDefault()?.Rows.FirstOrDefault() is { } f) { n.Fam = f.Fam; n.Sub = f.Sub; } if (_mismoDiseno && _bloques.FirstOrDefault()?.Rows.FirstOrDefault() is { } d) { n.Dis = d.Dis; n.Ver = d.Ver; } return n; }

    private bool Habilitada => _estructura is { NUM_NIVEL: > 0 } && Modo != "INM" && _bloques.Any(b => b.Columnas.Count > 0) && (Modo != "PRG" || CodEntidad is not null);

    protected override async Task OnInitializedAsync()
    {
        var lc = await Http.SafeGetAsync<ProductosLoadCombosResult>(ApiRoutes.Estandar.ProductosLoadcombos);
        _grupos = lc?.Grupos ?? new();
    }

    protected override async Task OnParametersSetAsync()
    {
        await CargarGuardadoAsync();
        var poClave = string.Join(",", (PoEspecificaciones ?? new()).Select(x => $"{x.COD_ESPECIFICACION_TECNICA}:{x.COD_ITEM_TECNICO}"));
        if (poClave != _poEspecAplicado) { _poEspecAplicado = poClave; if (_estructura is not null) await RecargarItemsYColumnasAsync(); }
        var clave = $"{GrupoFijo}|{FamiliaFijo}|{SubFijo}";
        if (clave == _fijoAplicado) return;
        _fijoAplicado = clave;
        if (string.IsNullOrEmpty(GrupoFijo)) return;   // sin PO (o PO sin grupo): se vuelve a poder elegir, sin tocar lo ya elegido
        if (_grupos.Count == 0) { var lc = await Http.SafeGetAsync<ProductosLoadCombosResult>(ApiRoutes.Estandar.ProductosLoadcombos); _grupos = lc?.Grupos ?? new(); }
        _generico = true;   // por defecto la estructura genérica; el usuario puede desmarcarla y la PO sigue fijando grupo, familia y sub familia
        await AplicarFijoAsync();
    }

    /// <summary>Aplica lo que fija la PO. Con el check genérico: estructura del grupo y la familia / sub familia de la PO como las "generales" de todas las filas;
    /// sin el check: la estructura propia de esa familia y sub familia. Si la PO solo trae el grupo, la familia y sub familia siguen por fila.</summary>
    private async Task AplicarFijoAsync()
    {
        if (string.IsNullOrEmpty(GrupoFijo)) return;
        var completa = !string.IsNullOrEmpty(FamiliaFijo) && !string.IsNullOrEmpty(SubFijo);
        await CambiarGrupoAsync(GrupoFijo);
        if (!completa) return;
        if (_generico)
        {
            _famGen = FamiliaFijo; await CargarSubsAsync(FamiliaFijo); _subGen = SubFijo;
            foreach (var b in _bloques) foreach (var f in b.Rows) { f.Fam = _famGen; f.Sub = _subGen; }
            await EstructuraDeAsync(FamiliaFijo!, SubFijo!);   // el modo (stock / programado) de esa familia, para la columna Modo
        }
        else
        {
            _familia = FamiliaFijo; await CambiarFamiliaAsync(FamiliaFijo);
            _sub = SubFijo; await CambiarSubAsync(SubFijo);
        }
    }

    private sealed class FamiliaLite { public string COD_FAMILIA_PRODUCTO { get; set; } = ""; public string DES_FAMILIA_PRODUCTO { get; set; } = ""; }
    private sealed class SubLite { public string COD_SUB_FAMILIA_PRODUCTO { get; set; } = ""; public string DES_SUB_FAMILIA_PRODUCTO { get; set; } = ""; }

    private async Task CambiarGrupoAsync(string? v)
    {
        _grupo = v; _familia = _sub = null; _familias = new(); _subFamilias = new(); _subsPorFam.Clear(); _estructura = null; _bloques.Clear();
        if (string.IsNullOrEmpty(v)) return;
        var f = await Http.SafeGetAsync<List<FamiliaLite>>($"{ApiRoutes.Estandar.FamiliasProducto}?codGrupoProducto={Uri.EscapeDataString(v)}") ?? new();
        _familias = f.Select(x => new ComboboxItem { Id = x.COD_FAMILIA_PRODUCTO.Trim(), Texto = x.DES_FAMILIA_PRODUCTO }).ToList();
        if (_generico) { _familia = _sub = "00000"; await CargarEstructuraAsync(); }
    }

    private async Task CambiarFamiliaAsync(string? v)
    {
        _familia = v; _sub = null; _subFamilias = new(); _estructura = null; _bloques.Clear();
        if (string.IsNullOrEmpty(v) || string.IsNullOrEmpty(_grupo)) return;
        var s = await Http.SafeGetAsync<List<SubLite>>($"{ApiRoutes.Estandar.SubFamiliasProducto}?codGrupoProducto={Uri.EscapeDataString(_grupo)}&codFamiliaProducto={Uri.EscapeDataString(v)}") ?? new();
        _subFamilias = s.Select(x => new ComboboxItem { Id = x.COD_SUB_FAMILIA_PRODUCTO.Trim(), Texto = x.DES_SUB_FAMILIA_PRODUCTO }).ToList();
    }

    private async Task CambiarSubAsync(string? v) { _sub = v; if (!string.IsNullOrEmpty(v)) await CargarEstructuraAsync(); }

    private async Task CargarEstructuraAsync()
    {
        _error = null; _estructura = null; _bloques.Clear(); _res.Clear(); _msg.Clear(); _estPorClave.Clear();
        var url = $"{ApiRoutes.Comercial.RegistroComercialEstructura}?grupo={Uri.EscapeDataString(_grupo ?? "")}&familia={Uri.EscapeDataString(_familia ?? "")}&sub={Uri.EscapeDataString(_sub ?? "")}";
        var e = await Http.SafeGetAsync<RcEstructura>(url);
        if (e is null) { _error = "No se pudo leer la estructura del Registro Comercial."; return; }
        _estructura = e;
        if (!GenFam && !GenSub) _estPorClave[Clave(_familia, _sub)] = e;
        if (e.NUM_NIVEL == 0 || Modo == "INM") return;
        await CargarItemsAsync(e); await CargarDisenosAsync();
        foreach (var g in e.ESPECIFICACIONES.GroupBy(s => s.COD_GRUPO_ESPECIFICACION_TECNICA ?? 0))
        {
            var lista = g.OrderBy(s => s.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ToList();
            var b = new Bloque { Grupo = g.Key, Titulo = lista.First().DES_GRUPO_ESPECIFICACION_TECNICA ?? "Registro comercial", Filas = lista.Where(s => s.COD_TIPO_REGISTRO_DATOS is "FIL" or "DAT").ToList(), Cols = lista.Where(s => s.COD_TIPO_REGISTRO_DATOS == "COL").ToList() };
            b.Columnas = Columnas(b.Cols); b.Rows.Add(new FilaMatriz { Fam = _generico ? _famGen : _familia, Sub = _generico ? _subGen : _sub });
            PrecargarFilasDePo(b);
            _bloques.Add(b);
        }
    }

    /// <summary>Los ítems de cada especificación (catálogo + los del cliente); se vuelve a llamar al registrar un ítem nuevo desde la matriz.</summary>
    private async Task CargarItemsAsync(RcEstructura e)
    {
        // los ítems de cada especificación (los mismos que usa el simulador de Asignación de Especificaciones Técnicas)
        var tareas = e.ESPECIFICACIONES.Select(s => s.COD_ESPECIFICACION_TECNICA).Distinct().Select(async cod =>
        {
            var lista = await Http.SafeGetAsync<List<ItemsTreeModel>>($"{ApiRoutes.Ingenieria.EspecificacionesItemsTecnicosTreelistPorEspecificacion}?codEspecificacionTecnica={Uri.EscapeDataString(cod)}") ?? new();
            return (cod, Items: lista.Where(i => i.COD_KEY_TYPE == "2").OrderBy(i => i.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ToList());
        });
        foreach (var (cod, items) in await Task.WhenAll(tareas)) _items[cod] = items;
        // pedido programado: solo lo que el cliente tiene habilitado (Registro de Especificaciones Técnicas Comerciales por entidad)
        _sinEspecsCliente = false;
        _habCliente = null;
        if (CodEntidad is { } ent)
        {
            var arbol = await Http.SafeGetAsync<List<ItemsTreeModel>>($"{ApiRoutes.Ingenieria.EspecificacionesItemsTecnicosTreelist}?codEntidad={ent.ToString(Inv)}") ?? new();
            _habCliente = arbol.Where(i => i.COD_KEY_TYPE == "2" && i.FLG_HABILITADO == true).Select(i => i.COD_KEY).ToHashSet();
            if (Modo == "PRG")
            {
                var habilitados = arbol.Where(i => i.COD_KEY_TYPE == "2" && i.FLG_HABILITADO == true).Select(i => i.COD_KEY).ToHashSet();
                if (habilitados.Count == 0) _sinEspecsCliente = true;
                else
                    foreach (var k in _items.Keys.ToList())
                    {
                        // solo se filtra lo que el cliente administra (sus colores, tallas, marcas...); una especificación genérica (ej. usuarios de prenda) que no está en su registro se ofrece completa
                        var claves = _items[k].Select(i => i.COD_KEY).ToHashSet();
                        var delCliente = arbol.Any(a => a.COD_KEY_TYPE == "2" && (a.COD_EP == k || claves.Contains(a.COD_KEY)));
                        if (delCliente) _items[k] = _items[k].Where(i => habilitados.Contains(i.COD_KEY)).ToList();
                    }
            }
            // lo que el cliente tiene registrado y el catálogo general no trae (colores, tallas...)
            foreach (var k in _items.Keys.ToList()) _items[k] = ItemsClienteHelper.Unir(_items[k], ItemsClienteHelper.DeEspecificacion(arbol, k));
        }
        FiltrarPorPo();
    }

    /// <summary>Con una PO que tiene especificaciones asignadas, cada especificación asignada solo ofrece los ítems de la PO.</summary>
    private void FiltrarPorPo()
    {
        if (PoEspecificaciones is not { Count: > 0 }) return;
        foreach (var k in _items.Keys.ToList())
        {
            var asignados = PoEspecificaciones.Where(x => x.COD_ESPECIFICACION_TECNICA == k && x.COD_ITEM_TECNICO.HasValue).Select(x => x.COD_ITEM_TECNICO!.Value.ToString(Inv)).ToHashSet();
            // solo los asignados a la PO que además estén habilitados para el cliente (los disponibles)
            if (asignados.Count > 0) _items[k] = _items[k].Where(i => i.COD_ITEM is not null && asignados.Contains(i.COD_ITEM) && (_habCliente is not { Count: > 0 } || _habCliente.Contains(i.COD_KEY))).ToList();
        }
    }

    private const int MaxFilasPo = 400;

    /// <summary>Con una PO con especificaciones asignadas, la matriz se muestra completa: una fila por cada combinación de lo asignado
    /// (marca, modelo, color...; el modelo solo con su marca) y las tallas como columnas. Solo si el bloque aún no tiene nada digitado.</summary>
    private void PrecargarFilasDePo(Bloque b)
    {
        if (PoEspecificaciones is not { Count: > 0 }) return;
        if (b.Rows.Any(r => r.Sel.Values.Any(v => !string.IsNullOrEmpty(v)) || r.Can.Values.Any(v => v.HasValue) || r.Pre.Values.Any(v => v.HasValue))) return;
        var asignadas = PoEspecificaciones.Where(x => x.COD_ITEM_TECNICO.HasValue).Select(x => x.COD_ESPECIFICACION_TECNICA).ToHashSet();
        // los padres antes que sus hijos; solo las especificaciones de fila que la PO tiene asignadas y que tienen ítems
        var specs = new List<RcEspecificacion>();
        var pend = b.Filas.Where(f => asignadas.Contains(f.COD_ESPECIFICACION_TECNICA) && _items.TryGetValue(f.COD_ESPECIFICACION_TECNICA, out var l) && l.Count > 0).ToList();
        while (pend.Count > 0)
        {
            var listo = pend.Where(f => string.IsNullOrEmpty(f.COD_ESPECIFICACION_TECNICA_PADRE) || !pend.Any(o => o.COD_ESPECIFICACION_TECNICA == f.COD_ESPECIFICACION_TECNICA_PADRE)).ToList();
            if (listo.Count == 0) listo = pend.ToList();
            specs.AddRange(listo); foreach (var x in listo) pend.Remove(x);
        }
        if (specs.Count == 0) return;
        var combos = new List<Dictionary<string, string>> { new() };
        foreach (var sp in specs)
        {
            var items = _items[sp.COD_ESPECIFICACION_TECNICA];
            var nuevas = new List<Dictionary<string, string>>();
            foreach (var c in combos)
            {
                var padre = sp.COD_ESPECIFICACION_TECNICA_PADRE;
                var ofrece = !string.IsNullOrEmpty(padre) && c.TryGetValue(padre, out var pv) && !string.IsNullOrEmpty(pv) ? items.Where(i => i.COD_ITEM_FATHER == pv).ToList() : items;
                
                if (ofrece.Count == 0) { nuevas.Add(c); continue; }
                foreach (var it in ofrece.Where(i => i.COD_ITEM is not null)) nuevas.Add(new Dictionary<string, string>(c) { [sp.COD_ESPECIFICACION_TECNICA] = it.COD_ITEM! });
            }
            combos = nuevas.Take(MaxFilasPo).ToList();
        }
        b.Rows.Clear();
        foreach (var c in combos) b.Rows.Add(new FilaMatriz { Fam = _generico ? _famGen : _familia, Sub = _generico ? _subGen : _sub, Sel = c });
    }

    /// <summary>Las columnas: las combinaciones de los ítems de las especificaciones de tipo columna (una sola, por ejemplo las tallas, es lo normal).</summary>
    private List<ColumnaMatriz> Columnas(List<RcEspecificacion> cols)
    {
        var res = new List<ColumnaMatriz> { new() };
        foreach (var c in cols)
        {
            var items = _items.TryGetValue(c.COD_ESPECIFICACION_TECNICA, out var l) ? l : new();
            if (items.Count == 0) return new();
            res = res.SelectMany(r => items.Where(i => int.TryParse(i.COD_ITEM, out _)).Select(i => new ColumnaMatriz { Etiqueta = (r.Etiqueta.Length == 0 ? "" : r.Etiqueta + " / ") + i.DES_KEY, Pares = r.Pares.Concat(new[] { new RcPar { E = c.COD_ESPECIFICACION_TECNICA, I = int.Parse(i.COD_ITEM!) } }).ToList() })).ToList();
        }
        return cols.Count == 0 ? new() : res;
    }

    // ===== ítems nuevos desde la matriz =====
    [Inject] private MudBlazor.IDialogService DialogService { get; set; } = default!;

    /// <summary>Registra un ítem nuevo de una especificación (marca, modelo, color, talla...) para el cliente del documento, con el mismo diálogo de Registro de Especificaciones Técnicas Comerciales.
    /// Una especificación dependiente (modelo → marca) necesita la marca elegida en alguna fila. La matriz conserva lo digitado: solo se recargan los ítems y las columnas se reubican por su etiqueta.</summary>
    private async Task NuevoItemAsync(Bloque b, RcEspecificacion spec)
    {
        if (CodEntidad is not { } ent) { _error = "Para registrar ítems hace falta el cliente del documento."; return; }
        var nodo = new ItemsTreeModel { COD_KEY_TYPE = "1", COD_KEY = spec.COD_ESPECIFICACION_TECNICA, COD_EP = spec.COD_ESPECIFICACION_TECNICA, DES_KEY = spec.DES_ESPECIFICACION_TECNICA };
        if (!string.IsNullOrEmpty(spec.COD_ESPECIFICACION_TECNICA_PADRE))
        {
            var padre = spec.COD_ESPECIFICACION_TECNICA_PADRE;
            var fila = b.Rows.FirstOrDefault(r => r.Sel.TryGetValue(padre, out var v) && !string.IsNullOrEmpty(v));
            var codItem = fila?.Sel[padre];
            if (fila is null || codItem is null) { _error = $"Elige primero {b.Filas.FirstOrDefault(f => f.COD_ESPECIFICACION_TECNICA == padre)?.DES_ESPECIFICACION_TECNICA ?? "el dato del que depende"} en una fila para registrar un {spec.DES_ESPECIFICACION_TECNICA_SINGULAR ?? spec.DES_ESPECIFICACION_TECNICA}."; return; }
            var it = _items.TryGetValue(padre, out var l) ? l.FirstOrDefault(x => x.COD_ITEM == codItem) : null;
            nodo.FLG_IS_CHILDREN = true; nodo.COD_KEY = "E" + spec.COD_ESPECIFICACION_TECNICA.PadLeft(5, '0'); nodo.COD_EP = padre; nodo.COD_ITEM = codItem; nodo.DES_ITEM = it?.DES_KEY;
            nodo.DES_EP = b.Filas.FirstOrDefault(f => f.COD_ESPECIFICACION_TECNICA == padre)?.DES_ESPECIFICACION_TECNICA;
        }
        _error = null;
        var dlg = await DialogService.ShowAsync<EspecificacionesItemsTecnicosDialog>($"Nuevo {spec.DES_ESPECIFICACION_TECNICA_SINGULAR ?? "ítem"}",
            new MudBlazor.DialogParameters { ["Item"] = nodo, ["CodEntidad"] = ent, ["Modo"] = KONSolutions.Shared.Models.CrudModo.Create }, new MudBlazor.DialogOptions { CloseOnEscapeKey = true, MaxWidth = MudBlazor.MaxWidth.Medium, FullWidth = true });
        var r = await dlg.Result;
        if (r is null || r.Canceled || _estructura is null) return;
        await RecargarItemsYColumnasAsync();
        _res.Clear(); _msg.Clear();
    }

    // ===== color de los ítems de color =====
    /// <summary>El color CSS del ítem (DES_COLOR: "#RRGGBB", "RRGGBB" o un nombre de color) o null si no tiene.</summary>
    private static string? ColorCss(ItemsTreeModel? it)
    {
        var c = it?.DES_COLOR?.Trim();
        if (string.IsNullOrEmpty(c)) return null;
        if (c.StartsWith('#')) return c.Length is 4 or 5 or 7 or 9 && c.Skip(1).All(Uri.IsHexDigit) ? c : null;
        if (c.Length is 6 or 8 && c.All(Uri.IsHexDigit)) return "#" + c;
        return c.All(char.IsLetter) ? c.ToLowerInvariant() : null;
    }

    /// <summary>Fondo del color del ítem y texto blanco o negro según su luminosidad; vacío si no es de color.</summary>
    private static string EstiloColor(ItemsTreeModel? it)
    {
        var c = ColorCss(it);
        if (c is null) return "";
        var fg = "#fff";
        if (c.StartsWith('#') && c.Length >= 7 && int.TryParse(c.AsSpan(1, 6), System.Globalization.NumberStyles.HexNumber, Inv, out var rgb))
        {
            var r = (rgb >> 16) & 255; var g = (rgb >> 8) & 255; var b = rgb & 255;
            fg = (0.299 * r + 0.587 * g + 0.114 * b) > 150 ? "#111" : "#fff";
        }
        else if (c is "white" or "yellow" or "lightyellow" or "beige" or "ivory" or "silver" or "lightgray" or "lightgrey" or "pink" or "gold" or "khaki") fg = "#111";
        return $"background-color:{c} !important;color:{fg} !important;";
    }

    /// <summary>Vuelve a leer los ítems (nuevos del cliente, o los asignados a la PO) y reubica las columnas por su etiqueta sin perder lo digitado.</summary>
    private async Task RecargarItemsYColumnasAsync()
    {
        if (_estructura is null) return;
        var antes = _bloques.ToDictionary(x => x.Grupo, x => x.Columnas.Select(c => c.Etiqueta).ToList());
        await CargarItemsAsync(_estructura);
        foreach (var bl in _bloques)
        {
            bl.Columnas = Columnas(bl.Cols);
            PrecargarFilasDePo(bl);
            if (!antes.TryGetValue(bl.Grupo, out var viejas)) continue;
            foreach (var f in bl.Rows)
            {
                var can = new Dictionary<int, decimal?>(); var pre = new Dictionary<int, decimal?>();
                for (var oi = 0; oi < viejas.Count; oi++)
                {
                    var ni = bl.Columnas.FindIndex(c => c.Etiqueta == viejas[oi]); if (ni < 0) continue;
                    if (f.Can.TryGetValue(oi, out var cv)) can[ni] = cv; if (f.Pre.TryGetValue(oi, out var pv)) pre[ni] = pv;
                }
                f.Can = can; f.Pre = pre;
            }
        }
    }

    // ===== filas =====
    private void CambiarSel(Bloque b, FilaMatriz fila, string esp, string? valor)
    {
        fila.Sel[esp] = valor ?? "";
        // al cambiar el padre se limpian sus dependientes (en cadena): lo elegido ya puede no pertenecer al nuevo padre
        var pend = new Queue<string>(new[] { esp });
        while (pend.Count > 0) { var p = pend.Dequeue(); foreach (var h in b.Filas.Where(f => f.COD_ESPECIFICACION_TECNICA_PADRE == p)) { fila.Sel.Remove(h.COD_ESPECIFICACION_TECNICA); pend.Enqueue(h.COD_ESPECIFICACION_TECNICA); } }
        LimpiarColoresNoPermitidos(b, fila);
        _res.Clear(); _msg.Clear();
    }

    private static string Texto(Dictionary<int, decimal?> d, int ci) => d.TryGetValue(ci, out var v) && v is { } x ? x.ToString("0.##", Inv) : "";
    private static decimal? Dec(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, Inv, out var d) ? d : null;
    private void PonerCan(FilaMatriz f, int ci, object? v) { f.Can[ci] = Dec(v); _res.Clear(); _msg.Clear(); }
    /// <summary>Al marcar «mismo precio» el primer precio escrito se copia a todas las tallas de la fila; al desmarcarlo cada talla conserva el suyo.</summary>
    private void CambiarMismoPrecio(FilaMatriz f, bool v)
    {
        f.MismoPrecio = v;
        if (v) { var d = f.Pre.Values.FirstOrDefault(x => x is > 0); foreach (var k in f.Pre.Keys.Concat(Enumerable.Range(0, 64)).Distinct().ToList()) f.Pre[k] = d; }
        _res.Clear(); _msg.Clear();
    }
    /// <summary>Con «mismo precio» marcado, el precio que se escribe en una talla se copia a todas las de la fila.</summary>
    private void PonerPre(FilaMatriz f, int ci, object? v)
    {
        var d = Dec(v); f.Pre[ci] = d;
        if (f.MismoPrecio) foreach (var k in f.Pre.Keys.Concat(Enumerable.Range(0, 64)).Distinct().ToList()) f.Pre[k] = d;
    }

    private int IdCelda(Bloque b, int fi, int ci) => (_bloques.IndexOf(b) + 1) * 1_000_000 + fi * 1000 + ci;
    private void Cancelar() { if (MudDialog is not null) MudDialog.Cancel(); else _ = LimpiarAsync(); }
    private async Task LimpiarAsync() { _res.Clear(); _msg.Clear(); _error = null; if (!string.IsNullOrEmpty(_sub)) await CargarEstructuraAsync(); StateHasChanged(); }

    /// <summary>Importe de la fila: cantidad × precio de cada talla.</summary>
    private static decimal ImporteFila(FilaMatriz f) => f.Can.Sum(kv => (kv.Value ?? 0) * (f.Pre.TryGetValue(kv.Key, out var p) ? p ?? 0 : 0));
    private static decimal TotalFila(FilaMatriz f) => f.Can.Values.Sum(v => v ?? 0);
    private static decimal TotalColumna(Bloque b, int ci) => b.Rows.Sum(r => r.Can.TryGetValue(ci, out var v) ? v ?? 0 : 0);
    private void CancelarFila(Bloque b, FilaMatriz f) { b.Rows.Remove(f); if (b.Rows.Count == 0) b.Rows.Add(NuevaFila()); _res.Clear(); _msg.Clear(); _error = null; }

    private Task AgregarAsync() => AgregarFilaAsync(null);

    /// <summary>Con una fila, graba solo las celdas de esa fila (botón Grabar del final de la línea); sin ella, todas las de la matriz.</summary>
    private async Task AgregarFilaAsync(FilaMatriz? solo)
    {
        _error = null; _msg.Clear(); _res.Clear(); _trabajando = true;
        try
        {
            var celdas = new List<RcCelda>(); var datos = new Dictionary<int, (decimal Can, decimal Pre)>(); var destino = new Dictionary<int, (string Fam, string Sub)>(); var disVer = new Dictionary<int, (string? Dis, int? Ver)>();
            foreach (var b in _bloques)
                for (var fi = 0; fi < b.Rows.Count; fi++)
                {
                    var fila = b.Rows[fi];
                    if (solo is not null && fila != solo) continue;
                    for (var ci = 0; ci < b.Columnas.Count; ci++)
                    {
                        if (!(fila.Can.TryGetValue(ci, out var can) && can is > 0)) continue;
                        var id = IdCelda(b, fi, ci);
                        var fam = FamDe(fila); var sub = SubDe(fila);
                        if (string.IsNullOrEmpty(fam) || fam == "00000") { _msg[id] = "Elige la familia"; continue; }
                        if (string.IsNullOrEmpty(sub) || sub == "00000") { _msg[id] = "Elige la sub familia"; continue; }
                        var falta = b.Filas.FirstOrDefault(f => !fila.Sel.TryGetValue(f.COD_ESPECIFICACION_TECNICA, out var s) || string.IsNullOrEmpty(s));
                        if (falta is not null) { _msg[id] = $"Elige {falta.DES_ESPECIFICACION_TECNICA}"; continue; }
                        if (!string.IsNullOrEmpty(fila.Dis) && fila.Ver is null) { _msg[id] = "Elige la versión del diseño"; continue; }
                        var pre = fila.Pre.TryGetValue(ci, out var p) ? p ?? 0 : 0;
                        if (pre <= 0) { _msg[id] = "Falta el precio"; continue; }
                        datos[id] = (can.Value, pre); destino[id] = (fam, sub); disVer[id] = (fila.Dis, fila.Dis is null ? null : fila.Ver);
                        celdas.Add(new RcCelda { ID = id, DIS = fila.Dis, VER = fila.Dis is null ? null : fila.Ver, VALORES = b.Filas.Select(f => new RcPar { E = f.COD_ESPECIFICACION_TECNICA, I = int.Parse(fila.Sel[f.COD_ESPECIFICACION_TECNICA]) }).Concat(b.Columnas[ci].Pares).ToList() });
                    }
                }
            if (celdas.Count == 0 && _msg.Count == 0) { _error = "Escribe la cantidad de al menos una celda."; return; }
            // una consulta por cada familia y sub familia reales: el producto, el modo (stock / programado) y el stock salen de esa familia
            foreach (var g in celdas.GroupBy(c => destino[c.ID]))
            {
                var est = await EstructuraDeAsync(g.Key.Fam, g.Key.Sub); var modo = ModoDe(est);
                if (modo == "INM") { foreach (var c in g) _msg[c.ID] = "Pedido inmediato: no entra aquí"; continue; }
                if (modo == "PRG" && CodEntidad is null) { foreach (var c in g) _msg[c.ID] = "Elige primero el cliente del pedido"; continue; }
                var resp = await Http.PostAsJsonAsync(modo == "PRG" ? ApiRoutes.Comercial.RegistroComercialCrearProductos : ApiRoutes.Comercial.RegistroComercialResolver, new RcResolverDto { COD_GRUPO_PRODUCTO = _grupo ?? "", COD_FAMILIA_PRODUCTO = g.Key.Fam, COD_SUB_FAMILIA_PRODUCTO = g.Key.Sub, CELDAS = g.ToList() });
                var r = await resp.Content.ReadFromJsonAsync<ApiResponse<List<RcCeldaResuelta>>>();
                if (!resp.IsSuccessStatusCode || r is null || !r.Success) { _error = r?.Message is { Length: > 0 } m ? m : (modo == "PRG" ? "No se pudieron crear los productos de la matriz." : "No se pudo buscar los productos de la matriz."); return; }
                foreach (var x in r.Data ?? new())
                {
                    _res[x.ID] = x; var (can, _) = datos[x.ID];
                    if (x.COD_PRODUCTO is null) _msg[x.ID] = "No existe en el catálogo";
                    else if (x.NUM_COINCIDENCIAS > 1) _msg[x.ID] = $"{x.NUM_COINCIDENCIAS} productos coinciden";
                    else if (x.FLG_PRODUCCION_A_PEDIDO_INMEDIATO) _msg[x.ID] = "Pedido inmediato: no entra aquí";
                    else if (x.FLG_CONTROL_STOCK && can > x.CAN_STOCK_DISPONIBLE) _msg[x.ID] = $"Stock insuficiente: disponible {x.CAN_STOCK_DISPONIBLE.ToString("0.##", Inv)}";
                }
            }
            if (_msg.Count > 0) { _error = $"Hay {_msg.Count} celda(s) por corregir (se marcan en rojo)."; return; }
            var lineas = _res.Values.Select(x => new PedidoMatrizLinea { COD_PRODUCTO = x.COD_PRODUCTO!, DES_PRODUCTO = x.DES_PRODUCTO, COD_UNIDAD_MEDIDA = x.COD_UNIDAD_MEDIDA, CAN_PRODUCTO = datos[x.ID].Can, PRE_UNITARIO = datos[x.ID].Pre, COD_DISENO = disVer[x.ID].Dis, NUM_VERSION = disVer[x.ID].Ver }).ToList();
            if (MudDialog is not null) MudDialog.Close(MudBlazor.DialogResult.Ok(lineas));
            else if (solo is not null)
            {
                await OnLineas.InvokeAsync(lineas);
                foreach (var bl in _bloques) if (bl.Rows.Remove(solo) && bl.Rows.Count == 0) bl.Rows.Add(NuevaFila());
                _res.Clear(); _msg.Clear();
            }
            else { await OnLineas.InvokeAsync(lineas); await LimpiarAsync(); }
        }
        catch (Exception ex) { _error = ex.Message; await ErrorLog.LogAsync(ex, nameof(PedidoMatrizDialog), nameof(AgregarAsync)); }
        finally { _trabajando = false; }
    }
}
