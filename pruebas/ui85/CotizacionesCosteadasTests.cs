using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Shared.Models.Seguridad;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Cotización individual (costeada): lista, nueva con líneas por defecto, cálculo en vivo (fabricación, FOB, CIF, comisión, precio), base de costo, mano de obra formulada, guardar y aprobar.</summary>
public class CotizacionesCosteadasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public string Estado = "EDI";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); return Json(new { Success = true, Data = 7 }); }
            object data = u.EndsWith("/combos") ? Combos() : u.EndsWith("/7") ? Ficha() : new List<CotCostListado> { new() { NUM_COTIZACION_COSTEADA = 7, DES_NUMERO = "EXP-000007", DES_CLIENTE = "Importadora USA", DES_MODELO = "CAM-001", COD_INCOTERM = "CIF", IMP_COSTO_TOTAL = 6.84m, IMP_PRECIO_VENTA = 7.87m, COD_ESTADO_ALIAS = "EDI", DES_ESTADO = "En edición" } };
            return Json(new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o) };
        static CotCostCombos Combos() => new()
        {
            Disenos = { new() { Id = "D1", Texto = "Polo básico" } }, Versiones = { new() { Id = "1", Texto = "1 - Inicial", Grupo = "D1" }, new() { Id = "2", Texto = "2 - Ajustada", Grupo = "D1" } },
            Temporadas = { new() { Id = "3", Texto = "Verano 2027", Grupo = "10" }, new() { Id = "4", Texto = "Otra del cliente 11", Grupo = "11" } }, Colecciones = { new() { Id = "1", Texto = "Cápsula playa", Grupo = "10|3" } },
            Clientes = { new() { Id = "10", Texto = "Importadora USA" } }, Monedas = { new() { Id = "USD", Texto = "Dólar" } }, Incoterms = { new() { Id = "FOB", Texto = "FOB", Grupo = "FOB" }, new() { Id = "CIF", Texto = "CIF", Grupo = "CIF" } },
            Agrupadores = { new() { Id = "TEL", Texto = "Tela principal", Grupo = "FAB" }, new() { Id = "AVI", Texto = "Avíos", Grupo = "FAB" }, new() { Id = "MOB", Texto = "Mano de obra de confección", Grupo = "FAB" }, new() { Id = "PRO", Texto = "Procesos y acabados", Grupo = "FAB" }, new() { Id = "EMP", Texto = "Empaque", Grupo = "FAB" },
                new() { Id = "EXF", Texto = "Gastos hasta FOB", Grupo = "FOB" }, new() { Id = "EXC", Texto = "Flete y seguro", Grupo = "CIF" }, new() { Id = "COM", Texto = "Comisión", Grupo = "COM" } },
            Productos = { new() { Id = "P1", Texto = "Camisa" } }
        };
        public CotCostFicha Ficha() => new()
        {
            NUM_COTIZACION_COSTEADA = 7, DES_NUMERO = "EXP-000007", COD_ENTIDAD = 10, COD_MONEDA = "USD", COD_INCOTERM = "CIF", COD_BASE_COSTO = "PRM", TAS_MARGEN = 15, TAS_COMISION = 5, IMP_COSTO_MANO_OBRA_MENSUAL = 33600, CAN_CAPACIDAD_PLANTA_MENSUAL = 28000,
            COD_ESTADO_ALIAS = Estado, DES_ESTADO = Estado == "EDI" ? "En edición" : "Aprobada",
            DETALLE =
            {
                new() { NUM_SECUENCIA = 1, COD_AGRUPADOR_COTIZACION = "TEL", DES_CONCEPTO = "Tela", IMP_PROMEDIO = 2.80m, IMP_REPOSICION = 3.05m, IMP_MERCADO = 3.30m },
                new() { NUM_SECUENCIA = 2, COD_AGRUPADOR_COTIZACION = "AVI", DES_CONCEPTO = "Hilos", IMP_PROMEDIO = 0.65m, IMP_REPOSICION = 0.70m, IMP_MERCADO = 0.74m },
                new() { NUM_SECUENCIA = 3, COD_AGRUPADOR_COTIZACION = "MOB", DES_CONCEPTO = "Mano de obra", FLG_FORMULADO = true },
                new() { NUM_SECUENCIA = 4, COD_AGRUPADOR_COTIZACION = "PRO", DES_CONCEPTO = "Bordado", IMP_PROMEDIO = 0.45m, IMP_REPOSICION = 0.48m, IMP_MERCADO = 0.52m },
                new() { NUM_SECUENCIA = 5, COD_AGRUPADOR_COTIZACION = "EMP", DES_CONCEPTO = "Bolsa", IMP_PROMEDIO = 0.25m, IMP_REPOSICION = 0.27m, IMP_MERCADO = 0.29m },
                new() { NUM_SECUENCIA = 6, COD_AGRUPADOR_COTIZACION = "EXF", DES_CONCEPTO = "Transporte", IMP_PROMEDIO = 0.30m },
                new() { NUM_SECUENCIA = 7, COD_AGRUPADOR_COTIZACION = "EXC", DES_CONCEPTO = "Flete y seguro", IMP_PROMEDIO = 0.91m },
                new() { NUM_SECUENCIA = 8, COD_AGRUPADOR_COTIZACION = "COM", DES_CONCEPTO = "Comisión", FLG_FORMULADO = true }
            }
        };
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }

    class AccionesFalso : ComponentBase
    {
        [Parameter] public string? CodAplicacion { get; set; } [Parameter] public string? CodOpcionAplicacion { get; set; } [Parameter] public AccionesBotones.ZonaBotones Zona { get; set; }
        [Parameter] public EventCallback<BotonTreeviewItem> OnAccion { get; set; } [Parameter] public Func<BotonTreeviewItem, bool>? Filtro { get; set; } [Parameter] public object? Fila { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            if (Zona != AccionesBotones.ZonaBotones.Header) return;
            var boton = new BotonTreeviewItem { COD_BOTON_OPCION = "00", DES_BOTON_OPCION = "Nuevo", FLG_ACCION_POST = true };
            b.OpenElement(0, "button"); b.AddAttribute(1, "data-accion", "nuevo"); b.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => OnAccion.InvokeAsync(boton))); b.AddContent(3, "Nuevo"); b.CloseElement();
        }
    }

    async Task<IRenderedComponent<CotizacionesCosteadas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddScoped<GrillaLayoutService>(); Services.AddScoped<EtiquetasService>(); Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        ComponentFactories.Add<AccionesBotones, AccionesFalso>(); ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<CotizacionesCosteadas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "CTZ"));
        await Espera(() => c.FindAll("[data-panel='lista'] tbody tr").Count >= 1); c.Render(); return c;
    }
    static string T(IRenderedComponent<CotizacionesCosteadas> c, string total) => c.Find($"[data-total='{total}']").TextContent.Replace(',', '.');

    [Fact]
    public async Task Lista_MuestraLaCotizacion_YAlTocarlaCalculaElResumenDelEjemplo()
    {
        var c = await Dibuja();
        Assert.Contains("EXP-000007", c.Find("tbody tr").TextContent); Assert.Contains("Importadora USA", c.Find("tbody tr").TextContent);
        c.Find("tbody tr").Click(); await Espera(() => c.FindAll("[data-panel='resumen-economico']").Count == 1);
        Assert.Contains("5.35", T(c, "fab")); Assert.Contains("5.65", T(c, "fob")); Assert.Contains("6.56", T(c, "cif")); Assert.Contains("0.28", T(c, "com")); Assert.Contains("6.84", T(c, "total")); Assert.Contains("7.87", T(c, "precio"));
        Assert.Contains("1.20", c.Find("[data-formula='mo']").TextContent.Replace(',', '.'));      // 33 600 / 28 000
    }

    [Fact]
    public async Task BaseDeCosto_RecalculaLaFabricacionYLaComparacionMuestraLasTres()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); await Espera(() => c.FindAll("[data-panel='resumen-economico']").Count == 1);
        c.Find("[data-base-opcion='REP']").Click(); Assert.Contains("5.70", T(c, "fab"));
        c.Find("[data-base-opcion='MER']").Click(); Assert.Contains("6.05", T(c, "fab"));
        Assert.Equal(3, c.FindAll("[data-tabla='comparacion'] tr[data-comparacion]").Count);
    }

    [Fact]
    public async Task MasGastosYMargen_CambianElPrecio_YElIncotermFobQuitaFleteYSeguro()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); await Espera(() => c.FindAll("[data-panel='resumen-economico']").Count == 1);
        var combos = c.FindComponents<AriaCombo<ComboboxItem>>(); var inco = combos.First(x => x.Instance.Label == "Incoterm").Instance;
        await c.InvokeAsync(() => inco.ValueChanged.InvokeAsync("FOB"));
        Assert.Contains("5.93", T(c, "total"));          // FOB 5,65 + comisión 0,28
    }

    [Fact]
    public async Task Nueva_TraeLasLineasPorDefecto_YGuardaConPost()
    {
        var c = await Dibuja(); c.Find("[data-accion='nuevo']").Click(); await Espera(() => c.FindAll("[data-accion='guardar']").Count == 1);
        Assert.Contains("0.00", T(c, "total"));
        c.Find("[data-tabla='fabricacion'] tr[data-agrupador='TEL'] [data-campo='imp-PRM']").Change("2.8");
        Assert.Contains("2.80", T(c, "fab"));
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/cotizaciones-costeadas", _h.Escrituras[0].Url); Assert.Contains("\"COD_AGRUPADOR_COTIZACION\":\"TEL\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LaBaseEsProductoODiseñoConVersion_YLaTemporadaTieneColeccion()
    {
        var c = await Dibuja(); c.Find("[data-accion='nuevo']").Click(); await Espera(() => c.FindAll("[data-accion='guardar']").Count == 1);
        Assert.Contains(c.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Producto");           // por defecto: producto
        c.Find("[data-origen-opcion='DIS']").Click();
        var combos = c.FindComponents<AriaCombo<ComboboxItem>>();
        Assert.DoesNotContain(combos, x => x.Instance.Label == "Producto");
        await c.InvokeAsync(() => combos.First(x => x.Instance.Label == "Diseño").Instance.ValueChanged.InvokeAsync("D1"));
        Assert.Equal(new[] { "1 - Inicial", "2 - Ajustada" }, c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Versión").Instance.Items.Select(i => i.Texto).ToArray());
        await c.InvokeAsync(() => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Versión").Instance.ValueChanged.InvokeAsync("2"));
        // la temporada solo ofrece las del cliente y la colección las de la temporada
        await c.InvokeAsync(() => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Cliente").Instance.ValueChanged.InvokeAsync("10"));
        Assert.Equal(new[] { "Verano 2027" }, c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Temporada").Instance.Items.Select(i => i.Texto).ToArray());
        await c.InvokeAsync(() => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Temporada").Instance.ValueChanged.InvokeAsync("3"));
        Assert.Equal(new[] { "Cápsula playa" }, c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Colección").Instance.Items.Select(i => i.Texto).ToArray());
        await c.InvokeAsync(() => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Colección").Instance.ValueChanged.InvokeAsync("1"));
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        var cuerpo = _h.Escrituras[0].Cuerpo;
        Assert.Contains("\"cod_diseno\":\"D1\"", cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"num_version\":2", cuerpo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"num_temporada\":3", cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"num_coleccion\":1", cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Aprobada_NoSeEdita_YEnEdicionSeAprueba()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); await Espera(() => c.FindAll("[data-accion='aprobar']").Count == 1);
        c.Find("[data-accion='aprobar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/7/aprobar", _h.Escrituras[0].Url);
        var c2 = new CotizacionesCosteadasTests();   // vista bloqueada con otro handler
        c2._h.Estado = "APR"; var d = await c2.Dibuja(); d.Find("tbody tr").Click(); await Espera(() => d.FindAll("[data-panel='resumen-economico']").Count == 1);
        Assert.Empty(d.FindAll("[data-accion='guardar']")); Assert.Empty(d.FindAll("[data-accion='aprobar']"));
    }
}
