using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>Dibuja la lista del Registro de Ventas y el diálogo de línea: atrapa errores de dibujo (por ejemplo, un atributo que un componente no acepta), que son los que rompen la pantalla entera.</summary>
public class RegistroVentaListaTests : TestContext
{
    class H : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            object data = u.Contains("/loadcombos") ? new
                {
                    TIPOS_OPERACION = new[] { new { COD_TIPO_OPERACION = "VI", DES_TIPO_OPERACION = "Venta interna" } },
                    ESTADOS = new[] { new { COD_ESTADO_ALIAS = "BOR", DES_ESTADO = "Borrador" }, new { COD_ESTADO_ALIAS = "EMI", DES_ESTADO = "Emitido" } }
                }
                : u.Contains("/resumenes") ? new object[0]
                : u.Contains("registro-ventas") ? new[]
                {
                    new { NUM_REGISTRO = 1m, COD_TIPO_OPERACION = "VI", DES_TIPO_COMPROBANTE_PAGO = "Factura", NUM_COMPROBANTE_PAGO = "F001-00000001", DES_ENTIDAD = "CLIENTE UNO", VAL_TOTAL = 118m, COD_MONEDA = "PEN", COD_ESTADO_ALIAS = "EMI", DES_ESTADO_PAGO = "Sin pagar", DES_BACKCOLOR_PAGO = "#ffcc00", DES_FORECOLOR_PAGO = "#111111", DES_ESTADO_CONCILIACION = "Registrado", DES_BACKCOLOR_CONCILIACION = "#aaaaaa", DES_FORECOLOR_CONCILIACION = "#000000", DES_ESTADO = "Emitido" },
                    new { NUM_REGISTRO = 2m, COD_TIPO_OPERACION = "VI", DES_TIPO_COMPROBANTE_PAGO = "Boleta", NUM_COMPROBANTE_PAGO = (string?)null, DES_ENTIDAD = "CLIENTE DOS", VAL_TOTAL = 50m, COD_MONEDA = "PEN", COD_ESTADO_ALIAS = "BOR", DES_ESTADO_PAGO = (string?)null, DES_BACKCOLOR_PAGO = (string?)null, DES_FORECOLOR_PAGO = (string?)null, DES_ESTADO_CONCILIACION = (string?)null, DES_BACKCOLOR_CONCILIACION = (string?)null, DES_FORECOLOR_CONCILIACION = (string?)null, DES_ESTADO = "Borrador" }
                }
                : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }

    void Prepara()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(new H()) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<AccessLogService>(); Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>();
        ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
    }

    [Fact]
    public void LaLista_SeDibujaConSusCombosYLosComprobantes()
    {
        Prepara();
        var c = RenderComponent<ComercialRegistroVentas>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("CLIENTE UNO"), TimeSpan.FromSeconds(5));
        Assert.Contains("CLIENTE DOS", c.Markup);
        Assert.Contains("(borrador)", c.Markup);
        Assert.Equal(1, c.FindComponents<AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().Count(x => x.Instance.Label == "Tipo de operación"));
        Assert.Equal(1, c.FindComponents<AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().Count(x => x.Instance.Label == "Estado"));
    }

    [Fact]
    public void LaLista_MuestraLasColumnasPagoYConciliacionConSusColores()
    {
        Prepara();
        var c = RenderComponent<ComercialRegistroVentas>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("CLIENTE UNO"), TimeSpan.FromSeconds(5));
        var titulos = c.FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains(titulos, x => x.StartsWith("Pago"));
        Assert.Contains(titulos, x => x.StartsWith("Conciliación"));
        var pago = c.Find("[data-celda='estado-pago']");
        Assert.Equal("Sin pagar", pago.TextContent.Trim());
        Assert.Contains("background-color:#ffcc00", pago.GetAttribute("style"));
        Assert.Contains("color:#111111", pago.GetAttribute("style"));
        var conc = c.Find("[data-celda='estado-conciliacion']");
        Assert.Equal("Registrado", conc.TextContent.Trim());
        Assert.Contains("background-color:#aaaaaa", conc.GetAttribute("style"));
        Assert.Contains("CLIENTE DOS", c.Markup);                     // la fila sin pago ni conciliacion muestra un guion y no rompe
    }

    [Fact]
    public void ElDialogoDeLinea_SeDibujaNuevoYConTotal()
    {
        Prepara();
        var c = RenderComponent<MudBlazor.MudDialogProvider>();
        var dlg = Services.GetRequiredService<MudBlazor.IDialogService>();
        c.InvokeAsync(() => dlg.ShowAsync<ComercialRegistroVentaLineaDialog>("", new MudBlazor.DialogParameters { ["NumRegistro"] = 5m }));
        c.WaitForState(() => c.Markup.Contains("Nueva línea"), TimeSpan.FromSeconds(5));
        Assert.Contains("Producto", c.Markup);
        Assert.Contains("Total de la línea", c.Markup);
    }

    [Fact]
    public void ElDialogoDeLinea_CalculaDescuentoTotalYPrecio()
    {
        Prepara();
        var c = RenderComponent<MudBlazor.MudDialogProvider>();
        var dlg = Services.GetRequiredService<MudBlazor.IDialogService>();
        c.InvokeAsync(() => dlg.ShowAsync<ComercialRegistroVentaLineaDialog>("", new MudBlazor.DialogParameters { ["NumRegistro"] = 5m }));
        c.WaitForState(() => c.Markup.Contains("Descuento (importe)"), TimeSpan.FromSeconds(5));
        Assert.Contains("Total de la línea", c.Markup);
        MudBlazor.MudNumericField<decimal?> Campo(string etiqueta) => c.FindComponents<MudBlazor.MudNumericField<decimal?>>().First(x => x.Instance.Label == etiqueta).Instance;
        void Pon(string etiqueta, decimal? v) => c.InvokeAsync(() => Campo(etiqueta).ValueChanged.InvokeAsync(v));
        Pon("Cantidad", 2); Pon("Precio unitario (sin IGV)", 50);
        Assert.Equal(100m, Campo("Total de la línea").Value);
        Pon("Descuento (%)", 10);
        Assert.Equal(10m, Campo("Descuento (importe)").Value);
        Assert.Equal(90m, Campo("Total de la línea").Value);
        Pon("Descuento (importe)", 20);
        Assert.Equal(20m, Campo("Descuento (%)").Value);
        Assert.Equal(80m, Campo("Total de la línea").Value);
        Pon("Total de la línea", 60);                                  // 60 + 20 de descuento = 80 / 2 = 40 por unidad
        Assert.Equal(40m, Campo("Precio unitario (sin IGV)").Value);
    }
}

/// <summary>La ficha «Factura afectada» de una nota de crédito o de débito.</summary>
public class RegistroVentaFacturaAfectadaTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new();
        public List<string> Cuerpos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(r.Method + " " + u);
            if (r.Content is not null) Cuerpos.Add(await r.Content.ReadAsStringAsync(ct));
            object data = u.EndsWith("/factura-afectada/disponibles") ? new[] { new { NUM_REGISTRO = 9m, COD_TIPO_COMPROBANTE_PAGO = "FAC", DES_TIPO_COMPROBANTE_PAGO = "Factura", NUM_COMPROBANTE_PAGO = "F001-00000009", COD_MONEDA = "PEN", VAL_TOTAL = 118m } }
                : u.EndsWith("/registro-ventas/9") ? new
                {
                    Cabecera = new { NUM_REGISTRO = 9m, DES_TIPO_COMPROBANTE_PAGO = "Factura", NUM_COMPROBANTE_PAGO = "F001-00000009", COD_MONEDA = "PEN", VAL_TOTAL = 118m, DES_ESTADO = "Emitido" },
                    Conceptos = new object[0],
                    Lineas = new[] { new { NUM_SECUENCIA = 1, COD_PRODUCTO = "P1", DES_PRODUCTO = "Producto uno", CAN_PRODUCTO = 2m, PRE_UNITARIO = 50m, VAL_TOTAL = 100m } }
                }
                : (object)true;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    (IRenderedComponent<ComercialRegistroVentaFacturaAfectadaPanel> c, H h) Dibuja(decimal? origen, bool soloLectura = false, bool debito = false)
    {
        var h = new H();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var cab = new ComercialRegistroVenta { NUM_REGISTRO = 5, NUM_REGISTRO_ORIGEN = origen, NUM_COMPROBANTE_ORIGEN = origen is null ? null : "F001-00000009", COD_TIPO_NOTA = origen is null ? null : "01", DES_SUSTENTO_NOTA = origen is null ? null : "Anulación" };
        var c = RenderComponent<ComercialRegistroVentaFacturaAfectadaPanel>(p => p.Add(x => x.NumRegistro, 5m).Add(x => x.Cabecera, cab).Add(x => x.SoloLectura, soloLectura).Add(x => x.EsDebito, debito));
        return (c, h);
    }

    [Fact]
    public void SinFactura_OfreceLasAfectablesElTipoDeNotaYElSustento()
    {
        var (c, h) = Dibuja(null);
        c.WaitForState(() => h.Urls.Any(u => u.EndsWith("/factura-afectada/disponibles")), TimeSpan.FromSeconds(5));
        Assert.Contains("Factura o boleta afectada", c.Markup);
        Assert.Contains("Tipo de nota", c.Markup);
        Assert.Contains("Sustento de la nota", c.Markup);
        Assert.Contains("Asociar la factura afectada", c.Markup);
        Assert.True(c.Find("[data-accion='factura-afectada-asociar']").HasAttribute("disabled"));       // sin factura elegida no se puede asociar
    }

    [Fact]
    public void ConFactura_MuestraSusDatosYSusLineas()
    {
        var (c, h) = Dibuja(9m);
        c.WaitForState(() => c.Markup.Contains("Producto uno"), TimeSpan.FromSeconds(5));
        Assert.Contains("F001-00000009", c.Find("[data-campo='origen-numero']").TextContent);
        Assert.Contains("Líneas de la factura afectada", c.Markup);
        Assert.Contains("Quitar", c.Markup);
        Assert.Contains("Traer las líneas de la factura", c.Markup);
    }

    [Fact]
    public void DeSoloLectura_NoOfreceAsociarQuitarNiTraer()
    {
        var (c, _) = Dibuja(9m, soloLectura: true);
        c.WaitForState(() => c.Markup.Contains("Producto uno"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Quitar", c.Markup);
        Assert.DoesNotContain("Traer las líneas", c.Markup);
        var (c2, _) = new RegistroVentaFacturaAfectadaTests().Dibuja(null, soloLectura: true);
        Assert.Contains("no tiene factura afectada", c2.Markup);
    }

    [Fact]
    public void LosTiposDeNota_SonLosDelCatalogoSegunSeaCreditoODebito()
    {
        var (c, _) = Dibuja(null);
        var combo = c.FindComponent<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().Instance;
        Assert.Equal(13, combo.Items.Count());
        var (d, _) = new RegistroVentaFacturaAfectadaTests().Dibuja(null, debito: true);
        Assert.Equal(5, d.FindComponent<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().Instance.Items.Count());
    }
}
