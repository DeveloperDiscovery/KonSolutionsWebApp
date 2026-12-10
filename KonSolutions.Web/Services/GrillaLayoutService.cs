using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using Microsoft.JSInterop;

namespace KONSolutions.Web.Services;

/// <summary>
/// Layout de las grillas guardado en la BD por usuario (anchos de columna, alto, orden y filtros).
/// Al iniciar sesión <see cref="CargarAsync"/> trae todo y lo entrega al JS (gridColumnas.js), que aplica los anchos y avisa de cada cambio.
/// Las grillas con estado propio (GridTabla: orden y filtros) leen y escriben por <see cref="Obtener"/> y <see cref="GuardarAsync"/>.
/// </summary>
public sealed class GrillaLayoutService : IAsyncDisposable
{
    /// <summary>Prefijo de las claves de orden y filtros de GridTabla (el JS usa 'kon.grid.cols.' para anchos y alto).</summary>
    public const string PrefijoEstado = "kon.grid.estado.";

    private sealed class Fila { public string COD_GRILLA { get; set; } = ""; public string DES_LAYOUT { get; set; } = ""; }

    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly ErrorLogService _errorLog;
    private readonly Dictionary<string, string> _cache = new();
    private DotNetObjectReference<GrillaLayoutService>? _ref;

    public GrillaLayoutService(HttpClient http, IJSRuntime js, ErrorLogService errorLog)
    { _http = http; _js = js; _errorLog = errorLog; }

    /// <summary>Lo guardado para <paramref name="clave"/>, o null si el usuario no lo ha cambiado.</summary>
    public string? Obtener(string clave) => _cache.TryGetValue(clave, out var v) ? v : null;

    /// <summary>Trae el layout del usuario, lo entrega al JS y lo deja en memoria. Si falla, las grillas siguen con su caché local.</summary>
    public async Task CargarAsync()
    {
        try
        {
            var r = await _http.GetFromJsonAsync<ApiResponse<List<Fila>>>(ApiRoutes.Estandar.GrillasLayout);
            _cache.Clear();
            foreach (var f in r?.Data ?? new List<Fila>()) _cache[f.COD_GRILLA] = f.DES_LAYOUT;
            _ref ??= DotNetObjectReference.Create(this);
            await _js.InvokeVoidAsync("konGridLayout.iniciar", _ref);
            await _js.InvokeVoidAsync("konGridLayout.cargar", _cache);
        }
        catch (Exception ex) { await _errorLog.LogAsync(ex, "GrillaLayout", nameof(CargarAsync)); }
    }

    /// <summary>Guarda (o borra, si <paramref name="valor"/> es null) la preferencia de una grilla. Lo llama el JS y GridTabla.</summary>
    [JSInvokable]
    public async Task GuardarAsync(string clave, string? valor)
    {
        try
        {
            if (valor is null)
            {
                _cache.Remove(clave);
                await _http.DeleteAsync($"{ApiRoutes.Estandar.GrillasLayout}?grilla={Uri.EscapeDataString(clave)}");
            }
            else
            {
                _cache[clave] = valor;
                await _http.PutAsJsonAsync(ApiRoutes.Estandar.GrillasLayout, new Fila { COD_GRILLA = clave, DES_LAYOUT = valor });
            }
        }
        catch (Exception ex) { await _errorLog.LogAsync(ex, "GrillaLayout", nameof(GuardarAsync)); }
    }

    /// <summary>Borra todo el layout del usuario (el botón «restablecer todo» de gridColumnas.js).</summary>
    [JSInvokable]
    public async Task RestablecerTodoAsync()
    {
        try { _cache.Clear(); await _http.DeleteAsync(ApiRoutes.Estandar.GrillasLayout); }
        catch (Exception ex) { await _errorLog.LogAsync(ex, "GrillaLayout", nameof(RestablecerTodoAsync)); }
    }

    /// <summary>Al cerrar sesión: vacía la caché local del navegador para que otro usuario no herede estos anchos.</summary>
    public async Task OlvidarAsync()
    {
        _cache.Clear();
        try { await _js.InvokeVoidAsync("konGridLayout.olvidar"); } catch (JSException) { } catch (InvalidOperationException) { }
    }

    public ValueTask DisposeAsync() { _ref?.Dispose(); return ValueTask.CompletedTask; }
}
