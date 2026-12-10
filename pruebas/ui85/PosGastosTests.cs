using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Gastos de caja del POS: registro (categoria, importe, motivo, comprobante, imagenes), pendientes de comprobante, imagenes despues, visor, anulacion solo del administrador y categorias con topes.</summary>
public class PosGastosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public List<string> Urls = new(); public string? Falla; public bool Admin;
        public decimal? Efectivo = 1850; public string? Caja = "CAJA1";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (u.Contains("/gastos/imagenes/")) return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) { Headers = { ContentType = new("image/png") } } };
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : (r.Content is MultipartFormDataContent ? "multipart" : await r.Content.ReadAsStringAsync(ct)))); return Falla is not null ? Json(HttpStatusCode.BadRequest, new { Success = false, Message = Falla }) : Json(HttpStatusCode.OK, new { Success = true, Data = 41 }); }
            object data = u.Contains("/gastos/operaciones") ? Ops() : u.Contains("/gastos/topes") ? Topes() : u.Contains("/gastos/categorias") ? Cats() : u.Contains("/pos/gastos") ? Listado() : new object[0];
            return Json(HttpStatusCode.OK, new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(HttpStatusCode c, object o) => new(c) { Content = JsonContent.Create(o) };
        List<PosGastoCategoria> Cats() => new() { new() { COD_CATEGORIA = "MOV", DES_CATEGORIA = "Movilidad", VAL_TOPE_SIN_COMPROBANTE = 30, NUM_ORDEN = 1, FLG_ES_ADMINISTRADOR = Admin }, new() { COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", VAL_TOPE_SIN_COMPROBANTE = 20, NUM_ORDEN = 2, FLG_ES_ADMINISTRADOR = Admin }, new() { COD_CATEGORIA = "SER", DES_CATEGORIA = "Servicios", VAL_TOPE_SIN_COMPROBANTE = 0, NUM_ORDEN = 3, FLG_ES_ADMINISTRADOR = Admin } };
        static List<PosGastoOperacion> Ops() => new() { new() { COD_TIPO_GASTO = "C", COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "CMLBI", DES_TIPO_OPERACION = "COMPRA LOCAL DE BIENES", TAS_IGV = 18 }, new() { COD_TIPO_GASTO = "S", COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "CMLSR", DES_TIPO_OPERACION = "COMPRA LOCAL DE SERVICIOS", TAS_IGV = 18 }, new() { COD_TIPO_GASTO = "H", COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "RRHHS", DES_TIPO_OPERACION = "RECIBOS POR HONORARIOS", TAS_IGV = 0 } };
        static List<PosGastoTope> Topes() => new() { new() { COD_CAJA = "*", DES_CAJA = "General (cajas sin tope propio)", VAL_TOPE_TURNO_COMPRAS = 300, FLG_PROPIA = true }, new() { COD_CAJA = "CAJA1", DES_CAJA = "Caja 1", FLG_PROPIA = false } };
        PosGastosListado Listado() => new()
        {
            VAL_TOPE_COMPRAS = 300, VAL_GASTADO_COMPRAS = 50.5m, VAL_TOPE_SERVICIOS = null, VAL_GASTADO_SERVICIOS = 14,
            COD_CAJA = Caja, VAL_EFECTIVO_CAJA = Efectivo, FLG_ES_ADMINISTRADOR = Admin,
            Gastos =
            {
                new() { NUM_GASTO = 3, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 11, 40, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Bolsas", VAL_IMPORTE = 32.5m, COD_TIPO_COMPROBANTE = "F", NUM_COMPROBANTE = "F001-871", IMAGENES = 0, FLG_PENDIENTE = true, COD_ESTADO_ALIAS = "REG" },
                new() { NUM_GASTO = 2, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 10, 5, 0), COD_CATEGORIA = "MOV", DES_CATEGORIA = "Movilidad", DES_MOTIVO = "Taxi", VAL_IMPORTE = 14, COD_TIPO_COMPROBANTE = "N", IMAGENES = 0, FLG_PENDIENTE = true, COD_ESTADO_ALIAS = "REG" },
                new() { NUM_GASTO = 1, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 9, 12, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Hielo", DES_PROVEEDOR = "Bodega", VAL_IMPORTE = 18, COD_TIPO_COMPROBANTE = "B", NUM_COMPROBANTE = "B001-4412", IMAGENES = 1, FLG_PENDIENTE = false, COD_ESTADO_ALIAS = "REG" },
                new() { NUM_GASTO = 4, COD_CAJA = "CAJA1", FEC_GASTO = new DateTime(2026, 12, 7, 8, 30, 0), COD_CATEGORIA = "COM", DES_CATEGORIA = "Compras menores", DES_MOTIVO = "Error", VAL_IMPORTE = 99, COD_TIPO_COMPROBANTE = "B", IMAGENES = 0, FLG_PENDIENTE = false, COD_ESTADO_ALIAS = "ANU", DES_MOTIVO_ANULACION = "duplicado" }
            },
            Imagenes = { new() { NUM_IMAGEN = 7, NUM_GASTO = 1, DES_NOMBRE = "boleta-hielo.png" } }
        };
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosGastos>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosGastos>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "GAS"));
        await Espera(() => c.FindAll("[data-kpis]").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Carga_MuestraLosKpisLaListaConPendientesYLosAnuladosTachados()
    {
        var c = await Dibuja();
        Assert.Contains("1,850", c.Find("[data-kpi='efectivo']").TextContent); Assert.Contains("64.50", c.Find("[data-kpi='gastos']").TextContent.Replace(",", "."));      // 32.5 + 14 + 18 (el anulado no cuenta)
        Assert.Contains("18.00", c.Find("[data-kpi='con']").TextContent.Replace(",", ".")); Assert.Contains("46.50", c.Find("[data-kpi='pendientes']").TextContent.Replace(",", ".")); Assert.Contains("· 2", c.Find("[data-kpi='pendientes']").TextContent);
        Assert.Equal(new[] { "3", "2", "1", "4" }, c.FindAll("[data-tabla='gastos'] tr[data-gasto]").Select(e => e.GetAttribute("data-gasto")!).ToArray());
        Assert.Contains("falta imagen", c.Find("tr[data-gasto='3']").TextContent); Assert.Contains("Sin comprobante", c.Find("tr[data-gasto='2']").TextContent); Assert.Contains("ANULADO: duplicado", c.Find("tr[data-gasto='4']").TextContent);
        Assert.Empty(c.FindAll("tr[data-gasto='4'] [data-accion='anular']"));                                                          // un anulado ya no se anula
    }

    [Fact]
    public async Task Filtro_Pendientes_YConComprobante()
    {
        var c = await Dibuja();
        c.Find("[data-filtro-opcion='pen']").Click(); Assert.Equal(new[] { "3", "2" }, c.FindAll("[data-tabla='gastos'] tr[data-gasto]").Select(e => e.GetAttribute("data-gasto")!).ToArray());
        c.Find("[data-filtro-opcion='con']").Click(); Assert.Equal(new[] { "1" }, c.FindAll("[data-tabla='gastos'] tr[data-gasto]").Select(e => e.GetAttribute("data-gasto")!).ToArray());
    }

    [Fact]
    public async Task Registrar_EnviaElGastoYDespuesLasImagenes_SinComprobanteMuestraElTope()
    {
        var c = await Dibuja();
        c.Find("[data-campo='categoria']").Change("COM"); c.Find("[data-campo='importe']").Change("18,50"); c.Find("[data-campo='motivo']").Change("Hielo para la barra"); c.Find("[data-campo='proveedor']").Change("Bodega San Martin"); c.Find("[data-campo='serie']").Change("B001"); c.Find("[data-campo='numero']").Change("4412"); c.Find("[data-campo='ruc']").Change("20123456789"); c.Find("[data-afectacion-opcion='E']").Click();
        var inp = c.FindComponent<InputFile>(); inp.UploadFiles(InputFileContent.CreateFromText("foto", "boleta.png", null, "image/png"), InputFileContent.CreateFromText("foto2", "boleta2.png", null, "image/png"));
        Assert.Equal(2, c.FindAll("[data-archivos] .pg-img").Count); Assert.Contains("2 imagen", c.Find("[data-ayuda]").TextContent);
        c.Find("[data-accion='registrar']").Click(); await Espera(() => _h.Escrituras.Count == 2 && c.FindAll("[data-ok]").Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/pos/gastos", _h.Escrituras[0].Url);
        var cu = _h.Escrituras[0].Cuerpo; Assert.Contains("\"COM\"", cu); Assert.Contains("18.5", cu); Assert.Contains("Hielo para la barra", cu); Assert.Contains("\"B\"", cu); Assert.Contains("\"B001\"", cu); Assert.Contains("\"4412\"", cu); Assert.Contains("20123456789", cu); Assert.Contains("\"E\"", cu);
        Assert.EndsWith("/pos/gastos/41/imagenes", _h.Escrituras[1].Url); Assert.Equal("multipart", _h.Escrituras[1].Cuerpo);
        c.Find("[data-tipo='N']").Click(); Assert.Contains("tope de S/ 20", c.Find("[data-ayuda]").TextContent); c.Find("[data-campo='categoria']").Change("SER"); Assert.Contains("no admite gastos sin comprobante", c.Find("[data-ayuda]").TextContent);
    }

    [Fact]
    public async Task Registrar_ValidaElImporteYElMotivo_YMuestraElErrorDelApi()
    {
        var c = await Dibuja();
        c.Find("[data-accion='registrar']").Click(); Assert.Contains("importe", c.Find("[data-error]").TextContent);
        c.Find("[data-campo='importe']").Change("5"); c.Find("[data-accion='registrar']").Click(); Assert.Contains("motivo", c.Find("[data-error]").TextContent);
        c.Find("[data-campo='motivo']").Change("algo"); _h.Falla = "No hay tanto efectivo en la caja."; c.Find("[data-accion='registrar']").Click(); await Espera(() => c.Find("[data-error]").TextContent.Contains("efectivo"));
        Assert.Single(_h.Escrituras);
    }

    [Fact]
    public async Task SinCajaAperturada_NoSePuedeRegistrar()
    {
        _h.Caja = null; _h.Efectivo = null; var c = await Dibuja();
        Assert.Single(c.FindAll("[data-sin-caja]")); Assert.True(c.Find("[data-accion='registrar']").HasAttribute("disabled")); Assert.Contains("—", c.Find("[data-kpi='efectivo']").TextContent);
    }

    [Fact]
    public async Task Adjuntar_UnaImagenDespues_ALaFilaPendiente_YElVisorMuestraLaImagen()
    {
        var c = await Dibuja();
        var inputs = c.FindComponents<InputFile>(); Assert.True(inputs.Count >= 2);      // el primero es el del formulario; el segundo, el de la fila del gasto 3
        inputs[1].UploadFiles(InputFileContent.CreateFromText("x", "factura.png", null, "image/png")); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/pos/gastos/3/imagenes", _h.Escrituras[0].Url);
        c.Find("[data-imagen='7']").Click(); await Espera(() => c.FindAll("[data-visor]").Count == 1); Assert.StartsWith("data:image/png;base64,", c.Find("[data-visor] img").GetAttribute("src"));
        c.Find("[data-accion='cerrar-visor']").Click(); Assert.Empty(c.FindAll("[data-visor]"));
    }

    [Fact]
    public async Task Anular_UnCajero_NecesitaLaClaveDeUnAdministrador()
    {
        var c = await Dibuja(); c.Find("tr[data-gasto='2'] [data-accion='anular']").Click();
        Assert.Single(c.FindAll("[data-campo='adm-usuario']")); Assert.Contains("administrador", c.Find("[data-anular-fila]").TextContent);
        c.Find("[data-campo='motivo-anular']").Change("lo pago la empresa"); c.Find("[data-campo='adm-usuario']").Change("ROBERTO.VALENCIA"); c.Find("[data-campo='adm-clave']").Change("secreta");
        c.Find("[data-accion='confirmar-anular']").Click(); await Espera(() => _h.Escrituras.Count == 1 && c.FindAll("[data-ok]").Count == 1);
        Assert.EndsWith("/pos/gastos/2/anular", _h.Escrituras[0].Url); Assert.Contains("ROBERTO.VALENCIA", _h.Escrituras[0].Cuerpo); Assert.Contains("lo pago la empresa", _h.Escrituras[0].Cuerpo); Assert.Contains("volvió a la caja", c.Find("[data-ok]").TextContent);
    }

    [Fact]
    public async Task Anular_UnAdministrador_NoPideClave()
    {
        _h.Admin = true; var c = await Dibuja(); c.Find("tr[data-gasto='2'] [data-accion='anular']").Click();
        Assert.Empty(c.FindAll("[data-campo='adm-usuario']")); c.Find("[data-campo='motivo-anular']").Change("error"); c.Find("[data-accion='confirmar-anular']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.DoesNotContain("AUTORIZA_USUARIO\":\"R", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task Categorias_SoloElAdministradorLasEdita()
    {
        var c = await Dibuja(); c.Find("[data-tab='categorias']").Click(); await Espera(() => c.FindAll("[data-tabla='categorias']").Count == 1);
        Assert.True(c.Find("tr[data-categoria='COM'] [data-campo='cat-tope']").HasAttribute("disabled")); Assert.Empty(c.FindAll("[data-accion='guardar-categorias']")); Assert.Contains("Solo un administrador", c.Markup);
    }

    [Fact]
    public async Task Categorias_ElAdministradorCambiaTopes_YNoCreaCategoriasAqui()
    {
        _h.Admin = true; var c = await Dibuja(); c.Find("[data-tab='categorias']").Click(); await Espera(() => c.FindAll("[data-tabla='categorias']").Count == 1);
        c.Find("tr[data-categoria='COM'] [data-campo='cat-tope']").Change("45"); Assert.Empty(c.FindAll("[data-accion='nueva-categoria']")); Assert.Equal(3, c.FindAll("[data-tabla='categorias'] tr[data-categoria]").Count);
        c.Find("[data-accion='guardar-categorias']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("PUT", _h.Escrituras[0].Metodo); Assert.EndsWith("/gastos/categorias", _h.Escrituras[0].Url); Assert.Contains("45", _h.Escrituras[0].Cuerpo); Assert.Contains("conceptos financieros", c.Markup);
    }

    [Fact]
    public async Task Operacion_ElTipoDeGastoMuestraLaOperacionDeCompraYSuIgvYSeEnvia()
    {
        var c = await Dibuja();
        Assert.Contains("CMPRS · CMLBI", c.Find("[data-operacion]").TextContent); Assert.Contains("18%", c.Find("[data-operacion]").TextContent); Assert.Contains("formulación", c.Find("[data-operacion]").TextContent);
        c.Find("[data-svc-opcion='S']").Click(); Assert.Contains("CMPRS · CMLSR", c.Find("[data-operacion]").TextContent);
        c.Find("[data-campo='importe']").Change("20"); c.Find("[data-campo='motivo']").Change("Mantenimiento"); c.Find("[data-campo='ruc']").Change("20123456789"); c.Find("[data-campo='serie']").Change("F001"); c.Find("[data-campo='numero']").Change("55");
        c.Find("[data-accion='registrar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Contains("\"COD_TIPO_GASTO\":\"S\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Topes_ElKpiMuestraLoGastadoContraElTopeDelTurno()
    {
        var c = await Dibuja();
        var t = c.Find("[data-kpi-topes]").TextContent.Replace(",", "."); Assert.Contains("Compras S/ 50.50 de S/ 300.00", t); Assert.Contains("Servicios S/ 14.00 (sin tope)", t); Assert.Contains("Honorarios S/ 0.00 (sin tope)", t);
    }

    [Fact]
    public async Task Topes_ElAdministradorConfiguraElTopePorCajaYLoGuarda()
    {
        _h.Admin = true; var c = await Dibuja(); c.Find("[data-tab='categorias']").Click(); await Espera(() => c.FindAll("[data-tope]").Count == 2); c.Render();
        Assert.Equal(2, c.FindAll("[data-tabla='topes'] tr[data-tope]").Count); Assert.Single(c.FindAll("tr[data-tope='*'] [data-campo='tope-honorarios']")); Assert.Equal("300", c.Find("tr[data-tope='*'] [data-campo='tope-compras']").GetAttribute("value"));
        c.Find("tr[data-tope='CAJA1'] [data-campo='tope-servicios']").Change("40"); c.Find("[data-accion='guardar-topes']").Click(); await Espera(() => _h.Escrituras.Any(e => e.Url.EndsWith("/gastos/topes")));
        var w = _h.Escrituras.First(e => e.Url.EndsWith("/gastos/topes")); Assert.Equal("PUT", w.Metodo); Assert.Contains("CAJA1", w.Cuerpo); Assert.Contains("40", w.Cuerpo);
    }

    [Fact]
    public async Task Topes_ElCajeroLosVeSinPoderCambiarlos()
    {
        var c = await Dibuja(); c.Find("[data-tab='categorias']").Click(); await Espera(() => c.FindAll("[data-tope]").Count == 2); c.Render();
        Assert.Empty(c.FindAll("[data-accion='guardar-topes']")); Assert.NotNull(c.Find("tr[data-tope='*'] [data-campo='tope-compras']").GetAttribute("disabled"));
    }

    [Fact]
    public async Task Honorarios_ElTercerTipoDeGastoSeSustentaConReciboPorHonorarios()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "C", "S", "H" }, c.FindAll("[data-svc] [data-svc-opcion]").Select(e => e.GetAttribute("data-svc-opcion")!).ToArray());
        c.Find("[data-svc-opcion='H']").Click();
        Assert.Contains("CMPRS · RRHHS", c.Find("[data-operacion]").TextContent); Assert.Equal(new[] { "R", "N" }, c.FindAll("[data-tipos] [data-tipo]").Select(e => e.GetAttribute("data-tipo")!).ToArray());
        Assert.Single(c.FindAll("[data-afectacion-honorarios]")); Assert.Empty(c.FindAll("[data-afectacion]"));                       // el recibo no lleva IGV
        c.Find("[data-campo='importe']").Change("150"); c.Find("[data-campo='motivo']").Change("Honorarios del técnico"); c.Find("[data-campo='ruc']").Change("10123456789"); c.Find("[data-campo='serie']").Change("E001"); c.Find("[data-campo='numero']").Change("15");
        c.Find("[data-accion='registrar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Contains("\"COD_TIPO_GASTO\":\"H\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_TIPO_COMPROBANTE\":\"R\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }
}
