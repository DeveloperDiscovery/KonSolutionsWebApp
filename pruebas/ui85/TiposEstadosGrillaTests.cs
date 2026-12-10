using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>Tipos de Estados: la grilla de Estados (hija) ya usa GridTabla: la descripcion se ve, ordena y filtra.</summary>
public class TiposEstadosGrillaTests : TestContext
{
    class H : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            object data = u.Contains("estados/por-tipo") || u.Contains("/estados/tipo") ? new object[]
                {
                    new { COD_TIPO_ESTADO = 457, COD_ESTADO = 4, DES_ESTADO = "CONTABILIZADO", COD_ESTADO_ALIAS = "CNT", FLG_DEFAULT = false, NUM_ORDEN_PRESENTACION = 4, DES_BACKCOLOR = "#111111", DES_FORECOLOR = "#ffffff" },
                    new { COD_TIPO_ESTADO = 457, COD_ESTADO = 1, DES_ESTADO = "REGISTRADO", COD_ESTADO_ALIAS = "REG", FLG_DEFAULT = true, NUM_ORDEN_PRESENTACION = 1, DES_BACKCOLOR = "#faf6ac", DES_FORECOLOR = "#144063" },
                    new { COD_TIPO_ESTADO = 457, COD_ESTADO = 10, DES_ESTADO = "ANULADO", COD_ESTADO_ALIAS = "ANU", FLG_DEFAULT = false, NUM_ORDEN_PRESENTACION = 3, DES_BACKCOLOR = (string?)null, DES_FORECOLOR = (string?)null },
                }
                : u.Contains("tipos-estados") ? new object[] { new { COD_TIPO_ESTADO = 457, DES_TIPO_ESTADO = "TRANSACCIONES DE CAJA" } }
                : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }

    IRenderedComponent<TiposEstados> Dibuja()
    {
        var http = new HttpClient(new H()) { BaseAddress = new Uri("http://x/") };
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(http);
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>();
        Services.AddScoped<EstadoService>(); Services.AddScoped<LimitesService>();
        Services.AddScoped(sp => new CatalogoService<TipoEstado, TipoEstadoDto>(http, sp.GetRequiredService<AccessLogService>(), sp.GetRequiredService<ErrorLogService>(), "api/v1/estandar/tipos-estados", "ESTANDAR"));
        ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<TiposEstados>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("CONTABILIZADO"), TimeSpan.FromSeconds(5));
        return c;
    }

    [Fact]
    public void LaGrillaDeEstados_MuestraLaDescripcionConSusColores_YNoUnGuion()
    {
        var c = Dibuja();
        Assert.Contains("REGISTRADO", c.Markup);
        Assert.Contains("ANULADO", c.Markup);
        var chip = c.FindAll("span").First(s => s.TextContent.Trim() == "REGISTRADO" && (s.GetAttribute("style") ?? "").Contains("#faf6ac"));
        Assert.Contains("#144063", chip.GetAttribute("style"));
    }

    [Fact]
    public void LaGrillaDeEstados_OrdenaPorCodigoNumerico_YLosIndicadoresSeDibujan()
    {
        var c = Dibuja();
        var grilla = c.FindComponent<GridTabla<Estado>>();
        Assert.Equal(new[] { 4, 1, 10 }, grilla.Instance.Visibles.Select(e => e.COD_ESTADO!.Value).ToArray());
        c.Find("[data-columna='1'] .eo-titulo").Click();                         // Cód
        Assert.Equal(new[] { 1, 4, 10 }, grilla.Instance.Visibles.Select(e => e.COD_ESTADO!.Value).ToArray());   // 4 antes que 10
        Assert.Equal(3, c.FindAll("[data-indicador='Default']").Count);
        Assert.Single(c.FindAll("[data-indicador='Default'][data-activo='1']"));                // solo el REGISTRADO es el por defecto
    }

    [Fact]
    public async Task ElFiltroDeLaGrilla_AvisaAlBotonLimpiarFiltrosDeLaCabecera()
    {
        var c = Dibuja();
        var grilla = c.FindComponent<GridTabla<Estado>>();
        await c.InvokeAsync(() => grilla.FindComponents<FiltroExcelColumna<Estado>>()[2].Instance.ValoresActivosChanged.InvokeAsync(new HashSet<string> { "REGISTRADO" }));
        Assert.Single(grilla.Instance.Visibles);
        var limpiar = c.FindComponents<GridClearFiltersButton>().Last();
        Assert.True(limpiar.Instance.HasFilters);
        await c.InvokeAsync(() => limpiar.Instance.OnClear.InvokeAsync());
        Assert.Equal(3, grilla.Instance.Visibles.Count);
    }
}
