using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Services;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PedidoMatrizVista
{
    [Parameter] public string Clase { get; set; } = ""; [Parameter] public string Tipo { get; set; } = ""; [Parameter] public decimal Num { get; set; }
    /// <summary>Cambia cuando cambian las líneas del documento: vuelve a leer la matriz.</summary>
    [Parameter] public int Version { get; set; }
    /// <summary>Permite cambiar cantidad y precio de las líneas desde la matriz (cantidad 0 = eliminar la línea).</summary>
    [Parameter] public bool Editable { get; set; }
    /// <summary>Grupos que ya se muestran en la matriz de filas nuevas: aquí no se repiten.</summary>
    [Parameter] public List<int>? Excluir { get; set; }
    [Parameter] public EventCallback<VistaCambio> OnCambio { get; set; }

    /// <summary>Un cambio hecho en la matriz sobre la línea Secuencia: Cantidad 0 elimina la línea; Cantidad o Precio nulos no se tocan.</summary>
    public record VistaCambio(int Secuencia, decimal? Cantidad, decimal? Precio);

    private static readonly CultureInfo Cul = new("es-PE"); private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private List<VistaBloque> _bloques = new(); private int _sinMatriz; private string? _error; private bool _cargando; private string _clave = "";

    public class VistaColumna { public string Clave = ""; public string Etiqueta = ""; }
    public class VistaSpec { public string Codigo = ""; public string Descripcion = ""; public int Orden; }
    public class VistaCelda { public decimal Cantidad; public decimal? Precio; public List<int> Secuencias = new(); }
    public class VistaFila
    {
        public string Clave = ""; public string Familia = "", SubFamilia = ""; public Dictionary<string, string> Etiquetas = new(); public Dictionary<string, VistaCelda> Celdas = new();
        public decimal Total => Celdas.Values.Sum(c => c.Cantidad);
        public decimal Importe => Celdas.Values.Sum(c => c.Cantidad * (c.Precio ?? 0));
    }
    public class VistaBloque
    {
        public int Grupo; public string Titulo = ""; public int Lineas; public List<VistaSpec> Filas = new(); public List<VistaColumna> Columnas = new(); public List<VistaFila> Rows = new();
        public decimal Total => Rows.Sum(r => r.Total);
        public decimal Importe => Rows.Sum(r => r.Importe);
        public decimal TotalColumna(string clave) => Rows.Sum(r => r.Celdas.TryGetValue(clave, out var c) ? c.Cantidad : 0);
    }

    protected override async Task OnParametersSetAsync()
    {
        var clave = $"{Clase}|{Tipo}|{Num}|{Version}";
        if (clave == _clave || Num <= 0) return; _clave = clave;
        _cargando = true; _error = null;
        try
        {
            var r = await Http.GetFromJsonAsync<ApiResponse<RcPedidoMatriz>>($"{ApiRoutes.Comercial.RegistroComercialPedido}/{Uri.EscapeDataString(Clase)}/{Uri.EscapeDataString(Tipo)}/{Num.ToString(CultureInfo.InvariantCulture)}");
            if (r is null || !r.Success) _error = r?.Message ?? "No se pudo leer la matriz del documento.";
            else (_bloques, _sinMatriz) = Armar(r.Data ?? new());
        }
        catch (Exception ex) { _error = ex.Message; await ErrorLog.LogAsync(ex, nameof(PedidoMatrizVista), nameof(OnParametersSetAsync)); }
        _cargando = false;
    }

    private static decimal? Dec(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, Inv, out var d) ? d : null;
    private async Task CambiarCantidadAsync(int sec, object? v) { if (Dec(v) is { } d && d >= 0) await OnCambio.InvokeAsync(new VistaCambio(sec, d, null)); }
    private async Task CambiarPrecioAsync(int sec, object? v) { if (Dec(v) is { } d && d > 0) await OnCambio.InvokeAsync(new VistaCambio(sec, null, d)); }

    /// <summary>Agrupa las líneas por bloque (grupo de especificación del Registro Comercial de su producto): filas = familia, sub familia y los ítems de fila y dato; columnas = combinación de los ítems de columna.</summary>
    public static (List<VistaBloque>, int) Armar(RcPedidoMatriz m)
    {
        var res = new List<VistaBloque>(); var vals = m.VALORES.GroupBy(v => v.NUM_SECUENCIA).ToDictionary(g => g.Key, g => g.ToList());
        var sin = 0; var porBloque = new Dictionary<int, VistaBloque>();
        foreach (var l in m.LINEAS)
        {
            if (!vals.TryGetValue(l.NUM_SECUENCIA, out var vs) || !vs.Any(v => v.COD_TIPO_REGISTRO_DATOS == "COL")) { sin++; continue; }
            var grupo = vs.First().COD_GRUPO_ESPECIFICACION_TECNICA ?? 0;
            if (!porBloque.TryGetValue(grupo, out var b)) { b = new VistaBloque { Grupo = grupo, Titulo = vs.First().DES_GRUPO_ESPECIFICACION_TECNICA ?? "Registro comercial" }; porBloque[grupo] = b; res.Add(b); }
            b.Lineas++;
            var filas = vs.Where(v => v.COD_TIPO_REGISTRO_DATOS is "FIL" or "DAT").OrderBy(v => v.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ThenBy(v => v.COD_ESPECIFICACION_TECNICA).ToList();
            var cols = vs.Where(v => v.COD_TIPO_REGISTRO_DATOS == "COL").OrderBy(v => v.NUM_ORDEN_PRESENTACION ?? int.MaxValue).ThenBy(v => v.COD_ESPECIFICACION_TECNICA).ToList();
            foreach (var f in filas) if (b.Filas.All(x => x.Codigo != f.COD_ESPECIFICACION_TECNICA)) b.Filas.Add(new VistaSpec { Codigo = f.COD_ESPECIFICACION_TECNICA, Descripcion = f.DES_ESPECIFICACION_TECNICA ?? f.COD_ESPECIFICACION_TECNICA, Orden = f.NUM_ORDEN_PRESENTACION ?? int.MaxValue });
            var claveFila = $"{l.COD_FAMILIA_PRODUCTO}|{l.COD_SUB_FAMILIA_PRODUCTO}|" + string.Join("|", filas.Select(f => $"{f.COD_ESPECIFICACION_TECNICA}:{f.COD_ITEM_TECNICO}"));
            var claveCol = string.Join("|", cols.Select(c => $"{c.COD_ESPECIFICACION_TECNICA}:{c.COD_ITEM_TECNICO}"));
            if (b.Columnas.All(c => c.Clave != claveCol)) b.Columnas.Add(new VistaColumna { Clave = claveCol, Etiqueta = string.Join(" / ", cols.Select(c => c.DES_ITEM_TECNICO)) });
            var fila = b.Rows.FirstOrDefault(r => r.Clave == claveFila);
            if (fila is null)
            {
                fila = new VistaFila { Clave = claveFila, Familia = l.DES_FAMILIA_PRODUCTO ?? "", SubFamilia = l.DES_SUB_FAMILIA_PRODUCTO ?? "", Etiquetas = filas.ToDictionary(f => f.COD_ESPECIFICACION_TECNICA, f => f.DES_ITEM_TECNICO ?? "") };
                b.Rows.Add(fila);
            }
            if (!fila.Celdas.TryGetValue(claveCol, out var celda)) fila.Celdas[claveCol] = celda = new VistaCelda();
            celda.Cantidad += l.CAN_PRODUCTO ?? 0; celda.Precio ??= l.PRE_UNITARIO; celda.Secuencias.Add(l.NUM_SECUENCIA);
        }
        foreach (var b in res)
        {
            b.Filas = b.Filas.OrderBy(f => f.Orden).ThenBy(f => f.Codigo).ToList();
            b.Columnas = b.Columnas.OrderBy(c => decimal.TryParse(c.Etiqueta, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : decimal.MaxValue).ThenBy(c => c.Etiqueta).ToList();
        }
        return (res, sin);
    }
}
