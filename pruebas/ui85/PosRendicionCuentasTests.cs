using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Rendicion de cuentas de los gastos de caja (solo administrador): pendientes, validaciones antes de aprobar, sustento de los gastos sin comprobante, rendiciones hechas y anulacion.</summary>
public class PosRendicionCuentasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public List<string> Urls = new(); public string? NoAdmin;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (NoAdmin is not null) return Json(HttpStatusCode.BadRequest, new { Success = false, Message = NoAdmin });
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); return Json(HttpStatusCode.OK, new { Success = true, Data = 7 }); }
            object data = u.Contains("/rendiciones/pendientes") ? Pend() : Hechas();
            return Json(HttpStatusCode.OK, new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(HttpStatusCode c, object o) => new(c) { Content = JsonContent.Create(o) };
        static List<PosRendicionPendiente> Pend() => new()
        {
            new() { NUM_GASTO = 1, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 9, 12, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Verduras", DES_PROVEEDOR = "Mercado Central SAC", VAL_IMPORTE = 11.8m, COD_TIPO_COMPROBANTE = "F", NUM_COMPROBANTE = "F001-123", NUM_RUC_PROVEEDOR = "20999999990", FEC_EMISION = new DateTime(2026, 12, 6), COD_AFECTACION_IGV = "G", VAL_BASE_IMPONIBLE = 10, VAL_IGV = 1.8m, COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "CMLBI", IMAGENES = 1, FLG_ENTRA_COMPRAS = true },
            new() { NUM_GASTO = 2, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 10, 5, 0), COD_CATEGORIA = "MOV", DES_CATEGORIA = "Movilidad", DES_MOTIVO = "Taxi", VAL_IMPORTE = 14, COD_TIPO_COMPROBANTE = "N" },
            new() { NUM_GASTO = 3, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 11, 0, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Hielo", VAL_IMPORTE = 18, COD_TIPO_COMPROBANTE = "B", NUM_COMPROBANTE = "B001-4412", FLG_FALTA_IMAGEN = true },
            new() { NUM_GASTO = 4, COD_CAJA = "CAJA2", FEC_GASTO = new DateTime(2026, 12, 7, 12, 0, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Bolsas", VAL_IMPORTE = 5, COD_TIPO_COMPROBANTE = "B", NUM_COMPROBANTE = "B002-9", IMAGENES = 1 },
        };
        static PosRendicionesListado Hechas() => new()
        {
            Rendiciones = { new() { NUM_RENDICION_CUENTAS = 7, DES_RENDICION_CUENTAS = "Rendicion", COD_CAJA = "CAJA1", FEC_RENDICION_CUENTAS = new DateTime(2026, 12, 8), VAL_RENDICION = 25.8m, VAL_RENDIDO = 25.8m, GASTOS = 2, COMPRAS = 1, COD_ESTADO_ALIAS = "APR" }, new() { NUM_RENDICION_CUENTAS = 6, COD_CAJA = "CAJA1", FEC_RENDICION_CUENTAS = new DateTime(2026, 12, 1), VAL_RENDICION = 10, VAL_RENDIDO = 10, GASTOS = 1, COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulada", DES_MOTIVO_ANULACION = "error" } },
            Gastos = { new() { NUM_RENDICION_CUENTAS = 7, NUM_GASTO = 1, DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Verduras", VAL_IMPORTE = 11.8m, COD_TIPO_COMPROBANTE = "F", NUM_COMPROBANTE = "F001-123", VAL_BASE_IMPONIBLE = 10, VAL_IGV = 1.8m, COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "CMLBI", NUM_REGISTRO_COMPRA = 12 },
                       new() { NUM_RENDICION_CUENTAS = 7, NUM_GASTO = 2, DES_CATEGORIA = "Movilidad", DES_MOTIVO = "Taxi", VAL_IMPORTE = 14, COD_TIPO_COMPROBANTE = "N", COD_DOCUMENTO_SUSTENTO = "PM", DES_SUSTENTO = "Planilla de diciembre" } }
        };
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosRendicionCuentas>> Dibuja(bool enPos = false)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosRendicionCuentas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "REN").Add(x => x.EnPos, enPos));
        await Espera(() => c.FindAll("[data-tabla='pendientes']").Count == 1 || c.FindAll("[data-error]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_ListaLosPendientesConSuComprobanteYSiEntranACompras()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "1", "2", "3", "4" }, c.FindAll("[data-tabla='pendientes'] tr[data-gasto]").Select(e => e.GetAttribute("data-gasto")!).ToArray());
        Assert.Contains("CMPRS · CMLBI", c.Find("tr[data-gasto='1'] [data-compras='1']").TextContent); Assert.Contains("RUC 20999999990", c.Find("tr[data-gasto='1']").TextContent);
        Assert.Contains("Sin comprobante", c.Find("tr[data-gasto='2']").TextContent); Assert.Contains("falta imagen", c.Find("tr[data-gasto='3']").TextContent); Assert.Contains("Sin RUC", c.Find("tr[data-gasto='4']").TextContent);
        Assert.Empty(c.FindAll("tr[data-gasto='1'] [data-campo='sust-doc']")); Assert.Single(c.FindAll("tr[data-gasto='2'] [data-campo='sust-doc']"));
    }

    [Fact]
    public async Task Aprobar_ConLosGastosDeUnaCajaYElSustentoEnviaLaRendicion()
    {
        var c = await Dibuja();
        c.Find("tr[data-gasto='1'] [data-campo='sel']").Change(true); c.Find("tr[data-gasto='2'] [data-campo='sel']").Change(true);
        Assert.Equal("2", c.Find("[data-resumen='n']").TextContent); Assert.Contains("25.80", c.Find("[data-resumen='total']").TextContent.Replace(",", ".")); Assert.Equal("1", c.Find("[data-resumen='compras']").TextContent);
        Assert.Contains("sustento", c.Find("[data-problema]").TextContent); Assert.NotNull(c.Find("[data-accion='aprobar']").GetAttribute("disabled"));         // el gasto sin comprobante no tiene sustento
        c.Find("tr[data-gasto='2'] [data-campo='sust-doc']").Change("PM"); c.Find("tr[data-gasto='2'] [data-campo='sust-des']").Change("Planilla de diciembre");
        Assert.Single(c.FindAll("[data-listo]")); Assert.Null(c.Find("[data-accion='aprobar']").GetAttribute("disabled"));
        c.Find("[data-accion='aprobar']").Click(); await Espera(() => _h.Escrituras.Count == 1 && c.FindAll("[data-ok]").Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/pos/rendiciones?porPermisos=true", _h.Escrituras[0].Url);
        var cu = _h.Escrituras[0].Cuerpo; Assert.Contains("\"PM\"", cu); Assert.Contains("Planilla de diciembre", cu); Assert.Contains("1", cu); Assert.Contains("Rendición 7 generada", c.Find("[data-ok]").TextContent);
    }

    [Fact]
    public async Task Aprobar_NoDejaConCajasDistintasNiConUnComprobanteSinImagen()
    {
        var c = await Dibuja();
        c.Find("tr[data-gasto='1'] [data-campo='sel']").Change(true); c.Find("tr[data-gasto='4'] [data-campo='sel']").Change(true);
        Assert.Contains("una sola caja", c.Find("[data-problema]").TextContent); Assert.NotNull(c.Find("[data-accion='aprobar']").GetAttribute("disabled"));
        c.Find("tr[data-gasto='4'] [data-campo='sel']").Change(false); c.Find("tr[data-gasto='3'] [data-campo='sel']").Change(true);
        Assert.Contains("sin la imagen", c.Find("[data-problema]").TextContent); Assert.Empty(_h.Escrituras);
    }

    [Fact]
    public async Task RendicionesHechas_ListaDetalleYAnulaConMotivo()
    {
        var c = await Dibuja(); c.Find("[data-tab='hechas']").Click(); await Espera(() => c.FindAll("[data-tabla='rendiciones']").Count == 1); c.Render();
        Assert.Equal(2, c.FindAll("[data-tabla='rendiciones'] tr[data-rendicion]").Count); Assert.Contains("Anulada", c.Find("tr[data-rendicion='6']").TextContent); Assert.Empty(c.FindAll("tr[data-rendicion='6'] [data-accion='anular']"));
        c.Find("tr[data-rendicion='7'] [data-accion='detalle']").Click(); Assert.Contains("Registro 12 · CMPRS CMLBI", c.Find("tr[data-detalle='7']").TextContent); Assert.Contains("Planilla de movilidad: Planilla de diciembre", c.Find("tr[data-detalle='7']").TextContent);
        c.Find("tr[data-rendicion='7'] [data-accion='anular']").Click(); c.Find("[data-campo='motivo-anular']").Change("Se rindió por error"); c.Find("[data-accion='confirmar-anular']").Click();
        await Espera(() => _h.Escrituras.Count == 1); Assert.EndsWith("/pos/rendiciones/7/anular?porPermisos=true", _h.Escrituras[0].Url); Assert.Contains("Se rindi", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task SiNoEsAdministrador_MuestraElMensajeDelServidor()
    {
        _h.NoAdmin = "Solo un administrador rinde cuentas."; var c = await Dibuja();
        Assert.Contains("Solo un administrador", c.Find("[data-error]").TextContent);
    }

    [Fact]
    public async Task FueraDelPos_RindeQuienTienePermisoDeLaOpcion_YDentroDelPosSoloElAdministrador()
    {
        await Dibuja(); Assert.Contains(_h.Urls, u => u.Contains("/rendiciones/pendientes") && u.Contains("porPermisos=true"));          // la pantalla del menu: el permiso de la opcion
    }

    [Fact]
    public async Task EnLaPestanaDelPos_NoPideElPermisoDeLaOpcion()
    {
        var c = await Dibuja(true); Assert.Contains(_h.Urls, u => u.Contains("/rendiciones/pendientes")); Assert.DoesNotContain(_h.Urls, u => u.Contains("porPermisos"));
        c.Find("tr[data-gasto='2'] [data-campo='sel']").Change(true); c.Find("tr[data-gasto='2'] [data-campo='sust-doc']").Change("DJ"); c.Find("tr[data-gasto='2'] [data-campo='sust-des']").Change("Taxi");
        c.Find("[data-accion='aprobar']").Click(); await Espera(() => _h.Escrituras.Count == 1); Assert.EndsWith("/pos/rendiciones", _h.Escrituras[0].Url);
    }
}
