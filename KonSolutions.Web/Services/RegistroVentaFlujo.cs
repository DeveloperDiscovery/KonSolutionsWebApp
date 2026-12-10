using System.Net.Http.Json;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Microsoft.JSInterop;
using MudBlazor;

namespace KONSolutions.Web.Services;

/// <summary>
/// Las acciones de un comprobante del Registro de Ventas: emitir, generar el XML, enviar a SUNAT, bajar el CDR o el PDF, hacer una nota y anular.
/// Las usan la lista (botones de la fila) y el documento (botones del pie): con una sola copia las dos pantallas hacen lo mismo. Cada botón del menú se reconoce por su DES_METODO
/// (lo deja el script 206). Qué botón corresponde a qué estado lo dice <see cref="Motivo"/>; la base y la API vuelven a exigir cada regla.
/// </summary>
public sealed class RegistroVentaFlujo
{
    private readonly HttpClient _http;
    private readonly ISnackbar _snackbar;
    private readonly ErrorLogService _errorLog;
    private readonly IDialogService _dialogs;
    private readonly IJSRuntime _js;
    private readonly string _pagina;

    public RegistroVentaFlujo(HttpClient http, ISnackbar snackbar, ErrorLogService errorLog, IDialogService dialogs, IJSRuntime js, string pagina)
    { _http = http; _snackbar = snackbar; _errorLog = errorLog; _dialogs = dialogs; _js = js; _pagina = pagina; }

    public const string Emitir = "Emitir", GenerarXml = "GenerarXml", EnviarSunat = "EnviarSunat", Cdr = "Cdr", Pdf = "Pdf", Nota = "Nota", Anular = "Anular", DesdePedido = "DesdePedido";

    /// <summary>¿El botón es de los que actúan sobre un comprobante?</summary>
    public static bool EsDeFlujo(string? metodo) => (metodo ?? "").Trim() is Emitir or GenerarXml or EnviarSunat or Cdr or Pdf or Nota or Anular;

    /// <summary>Por qué el botón no se puede usar con el comprobante en ese estado; null = se puede (o no es un botón de flujo).</summary>
    public static string? Motivo(string? metodo, string? estado)
    {
        var e = (estado ?? "BOR").Trim().ToUpperInvariant();
        return (metodo ?? "").Trim() switch
        {
            Emitir => e == "BOR" ? null : "Solo se emite un comprobante en borrador.",
            GenerarXml or EnviarSunat => e is "EMI" or "REC" ? null : "Solo un comprobante emitido o rechazado por SUNAT se genera y se envía.",
            Cdr => e is "ACE" or "REC" or "EMI" ? null : "Todavía no hay constancia de SUNAT.",
            Pdf => e != "BOR" ? null : "Emite el comprobante para tener su PDF.",
            Nota => e is "EMI" or "ACE" ? null : "Solo se hacen notas sobre un comprobante emitido o aceptado.",
            Anular => e is "EMI" or "ACE" or "REC" ? null : "Un borrador no se anula: se elimina.",
            _ => null
        };
    }

    /// <summary>Ejecuta la acción. Devuelve (algo cambió, comprobante nuevo que conviene abrir).</summary>
    public async Task<(bool Cambio, decimal? Abrir)> EjecutarAsync(string? metodo, ComercialRegistroVenta it, ComercialRegistroVentaCombos combos)
    {
        var m = (metodo ?? "").Trim();
        if (Motivo(m, it.COD_ESTADO_ALIAS) is { } motivo) { await ErrorDialogHelper.MostrarAvisoAsync(motivo, _dialogs, _pagina); return (false, null); }
        try
        {
            switch (m)
            {
                case Emitir: return (await EmitirAsync(it), null);
                case GenerarXml: return (await GenerarXmlAsync(it), null);
                case EnviarSunat: return (await EnviarSunatAsync(it), null);
                case Cdr: await DescargarAsync($"{it.NUM_REGISTRO:0}/cdr", $"CDR-{it.NUM_COMPROBANTE_PAGO}.zip"); return (false, null);
                case Pdf: await DescargarAsync($"{it.NUM_REGISTRO:0}/pdf", $"{it.NUM_COMPROBANTE_PAGO}.pdf"); return (false, null);
                case Nota: return await NotaAsync(it, combos);
                case Anular: return (await AnularAsync(it), null);
                default:
                    await ErrorDialogHelper.MostrarAvisoAsync($"El botón \"{m}\" todavía no tiene una acción conectada en esta pantalla.", _dialogs, _pagina, "Acción pendiente");
                    return (false, null);
            }
        }
        catch (Exception ex)
        {
            await _errorLog.LogAsync(ex, _pagina, nameof(EjecutarAsync));
            await ErrorDialogHelper.MostrarAvisoAsync("No se pudo completar la acción. Ver detalle en el log de errores.", _dialogs, _pagina);
            return (false, null);
        }
    }

    private string Url(decimal num, string accion) => $"{ApiRoutes.Comercial.RegistroVentas}/{num:0}/{accion}";

    private async Task<bool> EmitirAsync(ComercialRegistroVenta it)
    {
        var resp = await _http.PutAsJsonAsync(Url(it.NUM_REGISTRO, "emitir"), new { });
        if (!resp.IsSuccessStatusCode) { await ErrorDialogHelper.MostrarAsync(resp, _errorLog, _dialogs, _pagina, nameof(EmitirAsync), "No se pudo emitir el comprobante"); return false; }
        _snackbar.Add("Comprobante emitido.", Severity.Success);
        return true;
    }

    private async Task<bool> GenerarXmlAsync(ComercialRegistroVenta it)
    {
        var resp = await _http.PutAsync(Url(it.NUM_REGISTRO, "generar-xml"), null);
        if (!resp.IsSuccessStatusCode) { await ErrorDialogHelper.MostrarAsync(resp, _errorLog, _dialogs, _pagina, nameof(GenerarXmlAsync), "No se pudo generar el XML"); return false; }
        var r = await resp.Content.ReadFromJsonAsync<ApiResponse<ComercialRegistroVentaXml>>();
        if (r?.Data is null) return false;
        await _js.InvokeVoidAsync("appConfig.download", r.Data.NOMBRE_ARCHIVO, Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(r.Data.XML)));
        _snackbar.Add($"XML firmado generado: {r.Data.NOMBRE_ARCHIVO}", Severity.Success);
        return true;
    }

    private async Task<bool> EnviarSunatAsync(ComercialRegistroVenta it)
    {
        _snackbar.Add("Enviando a SUNAT...", Severity.Info);
        var resp = await _http.PutAsync(Url(it.NUM_REGISTRO, "enviar-sunat"), null);
        if (!resp.IsSuccessStatusCode) { await ErrorDialogHelper.MostrarAsync(resp, _errorLog, _dialogs, _pagina, nameof(EnviarSunatAsync), "No se pudo enviar a SUNAT"); return false; }
        var r = await resp.Content.ReadFromJsonAsync<ApiResponse<ComercialSunatResultado>>();
        var x = r?.Data; if (x is null) return true;
        var texto = $"{x.Resultado switch { "ACE" => "ACEPTADO por SUNAT", "REC" => "RECHAZADO por SUNAT", "ENV" => "Enviado", "PRO" => "SUNAT aún procesa el lote", _ => "No se pudo completar el envío (puedes reintentar)" }}{(string.IsNullOrWhiteSpace(x.Codigo) ? "" : $" · {x.Codigo}")}{(string.IsNullOrWhiteSpace(x.Descripcion) ? "" : $" · {x.Descripcion}")}";
        _snackbar.Add(texto, x.Resultado is "ACE" or "ENV" ? Severity.Success : x.Resultado is "PRO" or "ERR" ? Severity.Warning : Severity.Error);
        return true;
    }

    private async Task DescargarAsync(string ruta, string nombre)
    {
        var resp = await _http.GetAsync($"{ApiRoutes.Comercial.RegistroVentas}/{ruta}");
        if (!resp.IsSuccessStatusCode) { await ErrorDialogHelper.MostrarAsync(resp, _errorLog, _dialogs, _pagina, nameof(DescargarAsync)); return; }
        await _js.InvokeVoidAsync("appConfig.download", nombre, Convert.ToBase64String(await resp.Content.ReadAsByteArrayAsync()));
    }

    private async Task<(bool, decimal?)> NotaAsync(ComercialRegistroVenta it, ComercialRegistroVentaCombos combos)
    {
        var dlg = await _dialogs.ShowAsync<ComercialRegistroVentaNotaDialog>($"Nota sobre {it.NUM_COMPROBANTE_PAGO}",
            new DialogParameters { ["Origen"] = it, ["Combos"] = combos }, new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, BackdropClick = false, CloseOnEscapeKey = false });
        var res = await dlg.Result;
        if (res is { Canceled: false }) return (true, res.Data is decimal n && n > 0 ? n : null);
        return (false, null);
    }

    private async Task<bool> AnularAsync(ComercialRegistroVenta it)
    {
        var dlg = await _dialogs.ShowAsync<ComercialRegistroVentaAnularDialog>($"Anular {it.NUM_COMPROBANTE_PAGO}",
            new DialogParameters { ["NumRegistro"] = it.NUM_REGISTRO }, new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, BackdropClick = false, CloseOnEscapeKey = false });
        return (await dlg.Result) is { Canceled: false };
    }
}
