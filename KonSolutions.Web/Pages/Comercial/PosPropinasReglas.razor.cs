using System.Globalization;
using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;

namespace KONSolutions.Web.Pages.Comercial;

public partial class PosPropinasReglas
{
    [Parameter] public string CodAplicacion { get; set; } = "";
    [Parameter] public string CodOpcionAplicacion { get; set; } = "";

    private readonly (string, string)[] _periodicidades = { ("L", "Libre"), ("T", "Por turno"), ("D", "Diaria"), ("S", "Semanal"), ("M", "Mensual") };
    private bool _cargando, _todosCargos; private string _buscarCargo = ""; private string? _error, _ok;
    private PosPropReglas? _reglas; private string _sucursal = ""; private List<ComboboxItem> _sucursales = new();

    protected override async Task OnInitializedAsync() { _sucursales = await Http.SafeGetAsync<List<ComboboxItem>>(ApiRoutes.Estandar.SucursalesCombobox) ?? new(); await CargarReglasAsync(); }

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

    private async Task CargarReglasAsync() { _cargando = true; _error = null; try { var r = await Llamar<PosPropReglas>(HttpMethod.Get, $"{ApiRoutes.Comercial.Pos}/propinas/reglas" + Q()); if (r is not null) _reglas = r; } finally { _cargando = false; } }
    private async Task GuardarReglasAsync()
    {
        if (_reglas is null) return; _cargando = true; _error = _ok = null;
        try { var r = await Llamar<object>(HttpMethod.Put, $"{ApiRoutes.Comercial.Pos}/propinas/reglas" + Q(), _reglas); if (r is not null) { _ok = "Reglas guardadas."; await CargarReglasAsync(); } }
        finally { _cargando = false; }
    }
    private IEnumerable<PosPropCargo> CargosVisibles()
    {
        if (_reglas is null) return Enumerable.Empty<PosPropCargo>();
        var q = _reglas.Cargos.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(_buscarCargo)) q = q.Where(c => (c.DES_CARGO ?? "").Contains(_buscarCargo, StringComparison.OrdinalIgnoreCase));
        else if (!_todosCargos) q = q.Where(c => c.FLG_PARTICIPA);
        return q;
    }

    private string Q() => string.IsNullOrEmpty(_sucursal) ? "" : "?sucursal=" + Uri.EscapeDataString(_sucursal);
    private async Task QuitarAsync()
    {
        _error = _ok = null; var r = await Llamar<object>(HttpMethod.Delete, $"{ApiRoutes.Comercial.Pos}/propinas/reglas" + Q()); if (r is null) return;
        _ok = "La sucursal vuelve a usar las reglas generales."; await CargarReglasAsync();
    }

    private static decimal Num(object? v) => decimal.TryParse(v?.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;
}
