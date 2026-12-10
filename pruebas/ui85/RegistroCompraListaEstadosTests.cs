using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>La lista del Registro de Compras muestra el estado del tipo de operacion, el estado de pago y la conciliacion (script 211).</summary>
public class RegistroCompraListaEstadosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            object data = u.Contains("aplicaciones-opciones") ? new { DES_PARAMETRO = "COD_CLASE_OPERACION = 'CMPRS'" }
                : u.Contains("/loadcombos") ? new { TIPOS_OPERACION = new[] { new { COD_TIPO_OPERACION = "C1", DES_TIPO_OPERACION = "Compra" } } }
                : u.Contains("registro-compras/proveedores") ? new[] { new { Id = "5", Texto = "PROVEEDOR UNO · 20123456786" } }
                : u.Contains("registro-compras") ? new[]
                {
                    new { NUM_REGISTRO = 1m, COD_TIPO_OPERACION = "C1", DES_TIPO_OPERACION = "Compra", DES_ENTIDAD = "PROVEEDOR UNO", NUM_COMPROBANTE_PAGO = "F001-00000001", VAL_TOTAL = 118m, COD_MONEDA = "PEN",
                        COD_ESTADO_ALIAS_CONCILIACION = "REG", DES_ESTADO_CONCILIACION = "Registrado", DES_ESTADO = "Ingresado", DES_BACKCOLOR = "#0000ff", DES_FORECOLOR = "#ffffff", DES_ESTADO_PAGO = "Sin pagar", DES_BACKCOLOR_PAGO = "#ffcc00", DES_FORECOLOR_PAGO = "#000000" },
                    new { NUM_REGISTRO = 2m, COD_TIPO_OPERACION = "C1", DES_TIPO_OPERACION = "Compra", DES_ENTIDAD = "PROVEEDOR DOS", NUM_COMPROBANTE_PAGO = "F001-00000002", VAL_TOTAL = 50m, COD_MONEDA = "PEN",
                        COD_ESTADO_ALIAS_CONCILIACION = "REG", DES_ESTADO_CONCILIACION = "Registrado", DES_ESTADO = (string?)null, DES_BACKCOLOR = (string?)null, DES_FORECOLOR = (string?)null, DES_ESTADO_PAGO = (string?)null, DES_BACKCOLOR_PAGO = (string?)null, DES_FORECOLOR_PAGO = (string?)null }
                }
                : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }

    H _h = new();
    IRenderedComponent<RegistroCompras> Dibuja()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<AccessLogService>(); Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>();
        ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<RegistroCompras>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("PROVEEDOR UNO"), TimeSpan.FromSeconds(5));
        return c;
    }

    [Fact]
    public void LaLista_MuestraEstadoPagoYConciliacion_ConSusColores()
    {
        var c = Dibuja();
        var titulos = c.FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains(titulos, x => x.StartsWith("Estado"));
        Assert.Contains(titulos, x => x.StartsWith("Pago"));
        Assert.Contains(titulos, x => x.StartsWith("Conciliación"));
        var estado = c.Find("[data-celda='estado-tipo']");
        Assert.Equal("Ingresado", estado.TextContent.Trim());
        Assert.Contains("background-color:#0000ff", estado.GetAttribute("style"));
        var pago = c.Find("[data-celda='estado-pago']");
        Assert.Equal("Sin pagar", pago.TextContent.Trim());
        Assert.Contains("background-color:#ffcc00", pago.GetAttribute("style"));
        Assert.Equal("Registrado", c.Find("[data-estado='REG']").TextContent.Trim());     // la conciliacion sigue como estaba
        Assert.Contains("PROVEEDOR DOS", c.Markup);                                        // una fila sin estado de tipo ni de pago no rompe
    }

    [Fact]
    public void ElFiltroDelEncabezadoEstadoPasaAConciliacion()
    {
        var c = Dibuja();
        Assert.Equal(1, c.FindComponents<AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().Count(x => x.Instance.Label == "Conciliación"));
    }

    [Fact]
    public void LosFiltros_FechasDeHoyPorDefecto_ProveedorYEstado()
    {
        var c = Dibuja(); var hoy = DateTime.Today.ToString("yyyy-MM-dd");
        Assert.Contains(DateTime.Today.ToString("dd/MM/yyyy"), c.Markup);                                                                                                                  // las dos fechas arrancan en hoy
        Assert.Contains(_h.Urls, u => u.Contains("registro-compras?") && u.Contains($"FEC_DESDE={hoy}") && u.Contains($"FEC_HASTA={hoy}") && u.Contains("COD_TIPO_FECHA=R"));           // la lista arranca con el dia de hoy
        Assert.Contains(_h.Urls, u => u.Contains("registro-compras/proveedores"));                                                                                              // el combo de proveedores
        Assert.Contains("Proveedor", c.Find("[data-filtros-compras]").TextContent); Assert.Contains("Estado", c.Find("[data-filtros-compras]").TextContent); Assert.Contains("Fecha por", c.Find("[data-filtros-compras]").TextContent);
    }
}
