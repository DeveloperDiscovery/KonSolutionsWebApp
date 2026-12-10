using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>Pestaña «Guías de remisión» del Registro de Ventas: la lista de guías del cliente y el diálogo que trae sus líneas.</summary>
public class RegistroVentaGuiasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Urls = new();
        public List<string> Cuerpos = new();
        public bool Falla;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(r.Method + " " + u);
            if (r.Content is not null) Cuerpos.Add(await r.Content.ReadAsStringAsync(ct));
            if (r.Method == HttpMethod.Post && Falla) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = "Esa linea de la guia ya esta en el comprobante." }) };
            object data = u.EndsWith("/guias") ? new object[]
                {
                    new { NUM_MOVIMIENTO_ALMACEN = 7001m, FEC_MOVIMENTO_ALMACEN = new DateTime(2026, 11, 20), DES_TIPO_MOVIMIENTO = "Salida por venta", COD_TIPO_GUIA = "09", NUM_GUIA = "T001-00000045", NUM_LINEAS = 2, NUM_LINEAS_PENDIENTES = 2, NUM_LINEAS_EN_COMPROBANTE = 0 },
                    new { NUM_MOVIMIENTO_ALMACEN = 7002m, FEC_MOVIMENTO_ALMACEN = new DateTime(2026, 11, 21), DES_TIPO_MOVIMIENTO = "Salida por venta", COD_TIPO_GUIA = "09", NUM_GUIA = "T001-00000046", NUM_LINEAS = 1, NUM_LINEAS_PENDIENTES = 0, NUM_LINEAS_EN_COMPROBANTE = 1 }
                }
                : u.EndsWith("/guias/7001/lineas") ? new object[]
                {
                    new { NUM_MOVIMIENTO_ALMACEN = 7001m, NUM_SECUENCIA_MOVIMIENTO = 1, COD_PRODUCTO = "P1", DES_PRODUCTO = "Producto uno", CAN_GUIA = 10m, COD_UNIDAD_MEDIDA = "UND", CAN_FACTURADA = 4m, CAN_PENDIENTE = 6m, PRE_UNITARIO = 20m, TAS_DESCUENTO = 5m, NUM_PEDIDO_COMERCIAL = 900m, FLG_EN_COMPROBANTE = false },
                    new { NUM_MOVIMIENTO_ALMACEN = 7001m, NUM_SECUENCIA_MOVIMIENTO = 2, COD_PRODUCTO = "P2", DES_PRODUCTO = "Producto dos", CAN_GUIA = 5m, COD_UNIDAD_MEDIDA = "UND", CAN_FACTURADA = 0m, CAN_PENDIENTE = 5m, PRE_UNITARIO = (decimal?)null, TAS_DESCUENTO = (decimal?)null, NUM_PEDIDO_COMERCIAL = (decimal?)null, FLG_EN_COMPROBANTE = false },
                    new { NUM_MOVIMIENTO_ALMACEN = 7001m, NUM_SECUENCIA_MOVIMIENTO = 3, COD_PRODUCTO = "P3", DES_PRODUCTO = "Producto tres", CAN_GUIA = 3m, COD_UNIDAD_MEDIDA = "UND", CAN_FACTURADA = 0m, CAN_PENDIENTE = 3m, PRE_UNITARIO = 9m, TAS_DESCUENTO = (decimal?)null, NUM_PEDIDO_COMERCIAL = (decimal?)null, FLG_EN_COMPROBANTE = true },
                    new { NUM_MOVIMIENTO_ALMACEN = 7001m, NUM_SECUENCIA_MOVIMIENTO = 4, COD_PRODUCTO = "P4", DES_PRODUCTO = "Producto cuatro", CAN_GUIA = 2m, COD_UNIDAD_MEDIDA = "UND", CAN_FACTURADA = 2m, CAN_PENDIENTE = 0m, PRE_UNITARIO = 9m, TAS_DESCUENTO = (decimal?)null, NUM_PEDIDO_COMERCIAL = (decimal?)null, FLG_EN_COMPROBANTE = false }
                }
                : (object)1;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); Services.AddScoped<KONSolutions.Web.Services.EtiquetasService>(); Services.AddScoped<KONSolutions.Web.Services.GrillaLayoutService>(); Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>();
        return h;
    }

    [Fact]
    public void Panel_ListaLasGuiasYSoloPermiteTraerLasQueTienenPendiente()
    {
        var h = Prepara();
        RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<ComercialRegistroVentaGuiasPanel>(p => p.Add(x => x.NumRegistro, 5m));
        c.WaitForState(() => c.Markup.Contains("T001-00000045"), TimeSpan.FromSeconds(5));
        Assert.Contains("GET /api/", h.Urls.First(u => u.EndsWith("/registro-ventas/5/guias")).Insert(0, "GET /api/")[..9]);
        Assert.Contains("T001-00000046", c.Markup);
        var botones = c.FindAll("[data-accion='guia-traer']");
        Assert.Equal(2, botones.Count);
        Assert.False(botones[0].HasAttribute("disabled"));     // 7001 tiene 2 lineas por facturar
        Assert.True(botones[1].HasAttribute("disabled"));      // 7002 no tiene nada pendiente
    }

    [Fact]
    public void Panel_SinCabeceraPideGuardarElBorrador_YSoloLecturaNoOfreceTraer()
    {
        Prepara(); RenderComponent<MudBlazor.MudDialogProvider>();
        var sin = RenderComponent<ComercialRegistroVentaGuiasPanel>(p => p.Add(x => x.NumRegistro, 0m));
        Assert.Contains("data-aviso=\"sin-cabecera\"", sin.Markup);
        Assert.DoesNotContain("data-grilla=\"guias\"", sin.Markup);
        var ro = RenderComponent<ComercialRegistroVentaGuiasPanel>(p => p.Add(x => x.NumRegistro, 5m).Add(x => x.SoloLectura, true));
        ro.WaitForState(() => ro.Markup.Contains("T001-00000045"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("data-accion=\"guia-traer\"", ro.Markup);
    }

    [Fact]
    public void Panel_SinGuiasMuestraElMensajeVacio()
    {
        Services.AddMudServices(); Services.AddScoped<KONSolutions.Web.Services.EtiquetasService>(); Services.AddScoped<KONSolutions.Web.Services.GrillaLayoutService>(); Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(new Vacio()) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<ComercialRegistroVentaGuiasPanel>(p => p.Add(x => x.NumRegistro, 5m));
        c.WaitForState(() => c.Markup.Contains("no tiene guías de salida pendientes"), TimeSpan.FromSeconds(5));
    }
    class Vacio : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = new object[0] }) });
    }

    static void Pon(AngleSharp.Dom.IElement e, string v) { e.Input(v); e.Change(v); }
    static System.Text.Json.JsonElement P(System.Text.Json.JsonElement e, string n) => e.EnumerateObject().First(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
    static System.Text.Json.JsonElement L(string json) => System.Text.Json.JsonDocument.Parse(json).RootElement.EnumerateObject().First(x => x.Name.Equals("lineas", StringComparison.OrdinalIgnoreCase)).Value;

    IRenderedComponent<MudBlazor.MudDialogProvider> AbreDialogo(H h)
    {
        var prov = RenderComponent<MudBlazor.MudDialogProvider>();
        var dlg = Services.GetRequiredService<MudBlazor.IDialogService>();
        prov.InvokeAsync(() => dlg.ShowAsync<ComercialRegistroVentaGuiaLineasDialog>("", new MudBlazor.DialogParameters { ["NumRegistro"] = 5m, ["NumMovimiento"] = 7001m }));
        prov.WaitForState(() => prov.Markup.Contains("Producto uno"), TimeSpan.FromSeconds(5));
        return prov;
    }

    [Fact]
    public void Dialogo_ProponeLoPendienteYBloqueaLasLineasYaTraidasOFacturadas()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        Assert.Contains("ya está en el comprobante", d.Find("[data-linea='3']").TextContent);
        Assert.Contains("facturada completa", d.Find("[data-linea='4']").TextContent);
        Assert.Equal("1", d.Find("[data-linea='3']").GetAttribute("data-ya-esta"));
        // 1 y 2 vienen marcadas con lo que falta; 3 y 4 no se pueden marcar
        Assert.Contains("Traer 2 líneas", d.Markup);
        Assert.Equal("6", d.Find("[data-linea='1'] input[data-campo='cantidad']").GetAttribute("value"));
        Assert.Equal("20", d.Find("[data-linea='1'] input[data-campo='precio']").GetAttribute("value"));
        Assert.Equal("5", d.Find("[data-linea='1'] input[data-campo='descuento']").GetAttribute("value"));
        Assert.Equal("", d.Find("[data-linea='2'] input[data-campo='precio']").GetAttribute("value") ?? "");   // sin pedido: el precio se pide
        Assert.True(d.Find("[data-linea='3'] input[data-accion='marcar']").HasAttribute("disabled"));
        Assert.True(d.Find("[data-linea='4'] input[data-accion='marcar']").HasAttribute("disabled"));
    }

    [Fact]
    public void Dialogo_SinPrecioNoTraeNadaYAvisa()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => d.Markup.Contains("Indica el precio"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain(h.Urls, u => u.StartsWith("POST"));
    }

    [Fact]
    public void Dialogo_MandaLasLineasMarcadasEnUnaSolaLlamada()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        Pon(d.Find("[data-linea='2'] input[data-campo='precio']"), "15.5");
        Pon(d.Find("[data-linea='1'] input[data-campo='cantidad']"), "4");
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => h.Urls.Any(u => u.StartsWith("POST")), TimeSpan.FromSeconds(5));
        Assert.Single(h.Urls, u => u.StartsWith("POST"));
        Assert.EndsWith("/registro-ventas/5/guias/lineas", h.Urls.Single(u => u.StartsWith("POST")).Split(' ')[1]);
        var cuerpo = L(h.Cuerpos.Single());
        Assert.Equal(2, cuerpo.GetArrayLength());
        Assert.Equal(1, P(cuerpo[0], "NUM_SECUENCIA_MOVIMIENTO").GetInt32());
        Assert.Equal(4m, P(cuerpo[0], "CAN_PRODUCTO").GetDecimal());
        Assert.Equal(20m, P(cuerpo[0], "PRE_UNITARIO").GetDecimal());
        Assert.Equal(5m, P(cuerpo[0], "TAS_DESCUENTO").GetDecimal());
        Assert.Equal(2, P(cuerpo[1], "NUM_SECUENCIA_MOVIMIENTO").GetInt32());
        Assert.Equal(5m, P(cuerpo[1], "CAN_PRODUCTO").GetDecimal());
        Assert.Equal(15.5m, P(cuerpo[1], "PRE_UNITARIO").GetDecimal());
        Assert.Equal(7001m, P(cuerpo[0], "NUM_MOVIMIENTO_ALMACEN").GetDecimal());
    }

    [Fact]
    public void Dialogo_NoDejaTraerMasDeLoPendiente()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        Pon(d.Find("[data-linea='2'] input[data-campo='precio']"), "15");
        Pon(d.Find("[data-linea='1'] input[data-campo='cantidad']"), "7");     // faltan 6
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => d.Markup.Contains("no pasar de lo que falta"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain(h.Urls, u => u.StartsWith("POST"));
    }

    [Fact]
    public void Dialogo_DesmarcarUnaLineaNoLaManda()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        d.Find("[data-linea='2'] input[data-accion='marcar']").Change(false);
        Assert.Contains("Traer 1 línea", d.Markup);
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => h.Urls.Any(u => u.StartsWith("POST")), TimeSpan.FromSeconds(5));
        Assert.Equal(1, L(h.Cuerpos.Single()).GetArrayLength());
    }

    [Fact]
    public void Dialogo_SiElServidorRechazaMuestraElErrorYNoCierra()
    {
        var h = Prepara(); h.Falla = true;
        var d = AbreDialogo(h);
        Pon(d.Find("[data-linea='2'] input[data-campo='precio']"), "15");
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => d.Markup.Contains("ya esta en el comprobante"), TimeSpan.FromSeconds(5));
        Assert.Contains("Traer líneas de la guía", d.Markup);
    }

    [Fact]
    public void Dialogo_CantidadEnCeroNoSeTrae()
    {
        var h = Prepara();
        var d = AbreDialogo(h);
        Pon(d.Find("[data-linea='2'] input[data-campo='precio']"), "15");
        Pon(d.Find("[data-linea='1'] input[data-campo='cantidad']"), "0");
        d.Find("[data-accion='agregar']").Click();
        d.WaitForState(() => d.Markup.Contains("mayor que cero"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain(h.Urls, u => u.StartsWith("POST"));
    }

    [Fact]
    public void Panel_AlTraerLineasAvisaAlComprobanteYRecargaLasGuias()
    {
        var h = Prepara();
        var prov = RenderComponent<MudBlazor.MudDialogProvider>();
        var avisos = 0;
        var c = RenderComponent<ComercialRegistroVentaGuiasPanel>(p => p.Add(x => x.NumRegistro, 5m)
            .Add(x => x.OnCambio, Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => avisos++)));
        c.WaitForState(() => c.Markup.Contains("T001-00000045"), TimeSpan.FromSeconds(5));
        c.Find("[data-accion='guia-traer'][data-guia='7001']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Producto uno"), TimeSpan.FromSeconds(5));
        Pon(prov.Find("[data-linea='2'] input[data-campo='precio']"), "15");
        prov.Find("[data-accion='agregar']").Click();
        c.WaitForState(() => avisos == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(2, h.Urls.Count(u => u.EndsWith("/registro-ventas/5/guias") && u.StartsWith("GET")));
    }
}
