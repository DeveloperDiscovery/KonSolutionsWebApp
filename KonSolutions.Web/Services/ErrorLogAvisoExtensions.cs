using MudBlazor;

namespace KONSolutions.Web.Services;

/// <summary>
/// Tratamiento estándar de una excepción inesperada que se avisa con un Snackbar: queda registrada en el log de errores (ErrorLogService) y el usuario ve un mensaje claro y
/// uniforme, no el texto técnico de la excepción. Para errores que devuelve el servidor (SQL, validaciones) se usa ErrorDialogHelper / ErrorSqlDialog.
/// </summary>
public static class ErrorLogAvisoExtensions
{
    public static async Task AvisarAsync(this ErrorLogService log, ISnackbar snackbar, Exception ex, string pagina, string metodo, string? queSeIntentaba = null)
    {
        await log.LogAsync(ex, pagina, metodo);
        var prefijo = string.IsNullOrWhiteSpace(queSeIntentaba) ? "No se pudo completar la operación" : queSeIntentaba.TrimEnd('.', ':');
        snackbar.Add(prefijo + ". El detalle quedó en el log de errores.", Severity.Error);
    }
}
