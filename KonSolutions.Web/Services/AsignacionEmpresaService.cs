using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Seguridad;

namespace KONSolutions.Web.Services;

/// <summary>
/// Asignación (escritura) de Empresas a Roles: SEGURIDAD.ROLES_USUARIO_EMPRESAS.
/// Permite listar empresas de un rol, agregar y quitar — mismo patrón que
/// AsignacionRolService (Rol-Usuario), cambiando el lado "hijo" por Empresa.
/// </summary>
public class AsignacionEmpresaService
{
    private readonly HttpClient _http;
    private readonly ErrorLogService _errorLog;

    public AsignacionEmpresaService(HttpClient http, ErrorLogService errorLog)
    { _http = http; _errorLog = errorLog; }

    /// <summary>Empresas asignadas a un rol.</summary>
    public async Task<List<EmpresaAsignada>> GetEmpresasDeRolAsync(string codRol)
    {
        try
        {
            var r = await _http.GetFromJsonAsync<ApiResponse<List<EmpresaAsignada>>>(
                $"{ApiRoutes.Seguridad.RolesUsuarioEmpresasPorRol}/{Uri.EscapeDataString(codRol)}");
            return r?.Data ?? new();
        }
        catch (Exception ex) { await _errorLog.LogAsync(ex, "AsignacionEmpresa", nameof(GetEmpresasDeRolAsync)); return new(); }
    }

    /// <summary>Asigna una empresa a un rol.</summary>
    public async Task<(bool ok, string msg)> AsignarAsync(string codRol, string codEmpresa)
    {
        var dto = new { COD_ROL_USUARIO = codRol, COD_EMPRESA = codEmpresa };
        return await Escribir(() => _http.PostAsJsonAsync(ApiRoutes.Seguridad.RolesUsuarioEmpresas, dto));
    }

    /// <summary>Quita una empresa de un rol.</summary>
    public async Task<(bool ok, string msg)> QuitarAsync(string codRol, string codEmpresa)
        => await Escribir(() => _http.DeleteAsync(
            $"{ApiRoutes.Seguridad.RolesUsuarioEmpresas}/{Uri.EscapeDataString(codRol)}/{Uri.EscapeDataString(codEmpresa)}"));

    private async Task<(bool, string)> Escribir(Func<Task<HttpResponseMessage>> accion)
    {
        try
        {
            var resp = await accion();
            var raw = await resp.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(raw))
            {
                if (resp.IsSuccessStatusCode) return (true, "Operación realizada.");
                var msgVacio = ApiErrorHelper.ExtraerMensaje("", "", (int)resp.StatusCode);
                await _errorLog.LogRechazoAsync(msgVacio, "AsignacionEmpresa", "ESCRIBIR");
                return (false, msgVacio);
            }

            ApiResponse<WriteResult>? r = null;
            try
            {
                r = System.Text.Json.JsonSerializer.Deserialize<ApiResponse<WriteResult>>(raw,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (System.Text.Json.JsonException) { /* cuerpo no es ApiResponse; se maneja abajo */ }

            if (r is not null && r.Success)
                return (true, string.IsNullOrWhiteSpace(r.Message) ? "Operación realizada." : r.Message);

            if (resp.IsSuccessStatusCode && r is null) return (true, "Operación realizada.");

            var msg = ApiErrorHelper.ExtraerMensaje(raw, r?.Message ?? "", (int)resp.StatusCode);
            await _errorLog.LogRechazoAsync(msg, "AsignacionEmpresa", "ESCRIBIR");
            return (false, msg);
        }
        catch (Exception ex) { await _errorLog.LogAsync(ex, "AsignacionEmpresa", "ESCRIBIR"); return (false, ex.Message); }
    }
}
