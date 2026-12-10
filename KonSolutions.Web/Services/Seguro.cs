namespace KONSolutions.Web.Services;

/// <summary>
/// Operaciones de «mejor esfuerzo» que pueden fallar sin que importe a la pantalla (llamar a JS cuando el circuito ya se cerró, guardar una preferencia en localStorage,
/// leer el cuerpo de un error): el fallo no se muestra al usuario, pero tampoco se traga en silencio. Se deja constancia en la consola del navegador.
/// Para errores que SÍ importan se usa el mecanismo estándar: ErrorLogService + ErrorDialogHelper / ErrorSqlDialog.
/// </summary>
public static class Seguro
{
    public static void Ignorar(Exception ex, string? contexto = null)
        => Console.Error.WriteLine($"[ignorado]{(string.IsNullOrEmpty(contexto) ? "" : " " + contexto)} {ex.GetType().Name}: {ex.Message}");
}
