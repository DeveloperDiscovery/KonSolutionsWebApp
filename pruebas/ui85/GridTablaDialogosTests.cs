using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Las grillas de dialogos y subgrillas pasadas a GridTabla se dibujan con su registro y recuerdan su clave.</summary>
public class GridTablaDialogosTests : TestContext
{
    /// <summary>Todo GET responde un registro vacio: la fila mas dificil para una celda.</summary>
    class Servidor : HttpMessageHandler
    {
        public object Fila = new { };
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = (object)(r.Method == HttpMethod.Get ? new object[] { Fila } : true) }) });
    }

    Servidor _srv = new();
    IRenderedComponent<MudDialogProvider> Prepara()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton(new HttpClient(_srv) { BaseAddress = new Uri("http://x/") });
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddScoped<GrillaLayoutService>(); Services.AddScoped<NotificacionesAprobacionesService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        return RenderComponent<MudDialogProvider>();
    }

    async Task<IRenderedComponent<MudDialogProvider>> Abre<T>(DialogParameters p, object? fila = null) where T : Microsoft.AspNetCore.Components.IComponent
    {
        if (fila is not null) _srv.Fila = fila;
        var prov = Prepara();
        var ds = Services.GetRequiredService<IDialogService>();
        await prov.InvokeAsync(() => ds.ShowAsync<T>("t", p, new DialogOptions { MaxWidth = MaxWidth.Large }));
        prov.WaitForState(() => prov.FindAll("tbody tr").Count > 0, TimeSpan.FromSeconds(5));
        return prov;
    }

    [Fact]
    public async Task OrdenesDeCompra_SeDibujanEnGridTablaConSuBoton()
    {
        var p = await Abre<RegistroCompraPedidosDialog>(new DialogParameters { ["NumRegistro"] = 5m });
        Assert.NotEmpty(p.FindAll("[data-resizable-grid='registro-compra-pedidos-dialog']"));
        Assert.NotEmpty(p.FindAll("[data-accion='asociar']"));
    }

    [Fact]
    public async Task OrdenesDeVenta_SeDibujanEnGridTabla()
    {
        var p = await Abre<ComercialRegistroVentaPedidosDialog>(new DialogParameters { ["NumRegistro"] = 5m });
        Assert.NotEmpty(p.FindAll("[data-resizable-grid='comercial-registro-venta-pedidos-dialog']"));
    }

    [Fact]
    public async Task EstadoDeLasOrdenes_SeVeConElColorDeLaBd()
    {
        var p = await Abre<RegistroCompraPedidosDialog>(new DialogParameters { ["NumRegistro"] = 5m }, new { DES_ESTADO = "APROBADO", DES_BACKCOLOR = "#d4edda", DES_FORECOLOR = "#155724" });
        var chip = p.Find("tbody tr span[style*='border-radius']");
        Assert.Equal("APROBADO", chip.TextContent.Trim()); Assert.Contains("#d4edda", chip.GetAttribute("style")); Assert.Contains("#155724", chip.GetAttribute("style"));
    }

    [Fact]
    public void SubgrillaDeSeries_SeDibujaEnGridTabla()
    {
        Prepara();
        var c = RenderComponent<SucursalSeriesComprobanteSubgrilla>(p => p.Add(x => x.CodSucursal, "01").Add(x => x.DesSucursal, "Central").Add(x => x.CodTipoComprobantePago, "01").Add(x => x.DesTipoComprobantePago, "Factura"));
        c.WaitForState(() => c.FindAll("tbody tr").Count > 0, TimeSpan.FromSeconds(5));
        Assert.NotEmpty(c.FindAll("[data-resizable-grid='sucursal-series-comprobante']"));
    }
}
