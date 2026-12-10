using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Ingenieria;
using KONSolutions.Web.Pages.Ingenieria;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using Tree = KONSolutions.Shared.Models.Comercial.EspecificacionesItemsTecnicosTreeList;

/// <summary>Variantes de un componente de diseño (script 386): el diálogo las edita y la pestaña Comparar cruza versiones contra variantes.</summary>
public class DisenosVariantesTests : TestContext
{
    class H : HttpMessageHandler
    {
        public string? CuerpoGuardar;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method == HttpMethod.Post) { CuerpoGuardar = await r.Content!.ReadAsStringAsync(ct); return Json(new { Success = true, Data = true }); }
            object data =
                u.Contains("disenos-componente-variantes") ? Variantes(u)
                : u.Contains("/treelist") ? new List<Tree> { new() { COD_KEY = "c1", COD_KEY_TYPE = "2", COD_EP = "00009", COD_ITEM = "1", DES_KEY = "ROJO", DES_COLOR = "#d61a0f" }, new() { COD_KEY = "c2", COD_KEY_TYPE = "2", COD_EP = "00009", COD_ITEM = "2", DES_KEY = "VERDE", DES_COLOR = "#2f9e44" } }
                : u.Contains("/disenos-version/combobox") ? new List<ComboboxItem> { new() { Id = "1", Texto = "1" }, new() { Id = "2", Texto = "2" } }
                : u.Contains("/disenos-estructura/") ? Estructura(u)
                : new List<ComboboxItem> { new() { Id = "P1", Texto = "Tela rayada" } };
            return Json(new { Success = true, Data = data });
        }
        static List<DisenoComponenteVariante> Variantes(string u)
        {
            var v2 = u.Contains("numVersion=2");
            var l = new List<DisenoComponenteVariante> { new() { COD_SECTOR_PRODUCTO = "S1", COD_COMPONENTE_PRODUCTO = "TELAP", COD_VARIANTE = 1, DES_VARIANTE = "Tela roja entera", NUM_ORDEN = 1, FLG_PRINCIPAL = true, COLORES = { new() { COD_ESPECIFICACION_TECNICA = "00009", COD_ITEM_TECNICO = 1, DES_ITEM_TECNICO = "ROJO", DES_COLOR = "#d61a0f" } } },
                new() { COD_SECTOR_PRODUCTO = "S1", COD_COMPONENTE_PRODUCTO = "TELAP", COD_VARIANTE = 2, DES_VARIANTE = "Tela rayada", NUM_ORDEN = 2, COLORES = { new() { COD_ESPECIFICACION_TECNICA = "00009", COD_ITEM_TECNICO = 2, DES_ITEM_TECNICO = "VERDE" } },
                    INSUMOS = { new() { COD_PRODUCTO_COMPONENTE = "P1", DES_PRODUCTO = "Tela rayada", COD_UNIDAD_MEDIDA = "KGM", CAN_CONSUMO = 1.5m, TAS_MERMA = 4, PRE_UNITARIO = v2 ? 18m : 17.6m } } } };
            return l;
        }
        static List<DisenosEstructuraNodo> Estructura(string u)
        {
            var v = u.Contains("/2?") ? 2 : 1; var consumo = v == 2 ? 1.45m : 1.5m; var costo = Math.Round(consumo * 1.04m * 16.5322m, 2);
            return new() {
                new() { ID = 1, TIPO_NODO = "VER", COD_DISENO = "D1", NUM_VERSION = v, DESCRIPCION = "POLO", COSTO_TOTAL = 27.03m + (costo - 25.79m) },
                new() { ID = 2, PARENT_ID = 1, TIPO_NODO = "SEC", COD_DISENO = "D1", NUM_VERSION = v, COD_SECTOR_PRODUCTO = "S1", DESCRIPCION = "Sector" },
                new() { ID = 3, PARENT_ID = 2, TIPO_NODO = "COM", COD_DISENO = "D1", NUM_VERSION = v, COD_SECTOR_PRODUCTO = "S1", COD_COMPONENTE_PRODUCTO = "TELAP", DESCRIPCION = "Tela principal", COSTO_TOTAL = costo },
                new() { ID = 4, PARENT_ID = 3, TIPO_NODO = "INS", COD_DISENO = "D1", NUM_VERSION = v, COD_SECTOR_PRODUCTO = "S1", COD_COMPONENTE_PRODUCTO = "TELAP", COD_PRODUCTO_COMPONENTE = "P0", DESCRIPCION = "Pique rojo", COD_UNIDAD_MEDIDA = "KGM", CAN_CONSUMO = consumo, TAS_MERMA = 4, PRE_UNITARIO = 16.5322m, COSTO_TOTAL = costo } };
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o) };
    }

    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        return h;
    }
    static async Task Espera(Func<bool> cond) { for (var i = 0; i < 100 && !cond(); i++) await Task.Delay(20); Assert.True(cond(), "no llegó"); }

    [Fact]
    public async Task Dialogo_MuestraLasVariantes_LaPrincipalSinInsumosPropios_YGuardaElOrdenColoresEInsumos()
    {
        var h = Prepara(); RenderComponent<MudPopoverProvider>(); var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        _ = prov.InvokeAsync(() => ds.ShowAsync<DisenosComponenteVariantesDialog>("Variantes", new DialogParameters { ["CodDiseno"] = "D1", ["NumVersion"] = 1, ["CodSector"] = "S1", ["CodComponente"] = "TELAP", ["DesComponente"] = "Tela principal" }));
        await Espera(() => prov.FindAll("[data-variante]").Count == 2);
        Assert.Contains("Principal", prov.Find("[data-variante='0']").TextContent);
        Assert.Empty(prov.FindAll("[data-variante='0'] [data-insumo-var]"));                  // la principal usa los insumos del componente
        Assert.Single(prov.FindAll("[data-variante='1'] [data-insumo-var]"));                 // la otra trae los suyos
        prov.Find("[data-variante='1'] [data-campo='var-ruta']").Change("RT0000031");
        prov.Find("[data-variante='1'] [data-campo='var-color-agregar']").Change("00009:1");   // se le agrega ROJO
        prov.Find("[data-accion='guardar-variantes']").Click(); await Espera(() => h.CuerpoGuardar is not null);
        var c = h.CuerpoGuardar!;
        Assert.Contains("\"DES_VARIANTE\":\"Tela roja entera\"", c, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_RUTA_PRODUCCION\":\"RT0000031\"", c, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"COD_PRODUCTO_COMPONENTE\":\"P1\"", c, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_COMPONENTE_PRODUCTO\":\"TELAP\"", c, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Dialogo_UnaVarianteSinNombre_NoSeGuarda()
    {
        var h = Prepara(); RenderComponent<MudPopoverProvider>(); var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        _ = prov.InvokeAsync(() => ds.ShowAsync<DisenosComponenteVariantesDialog>("Variantes", new DialogParameters { ["CodDiseno"] = "D1", ["NumVersion"] = 1, ["CodSector"] = "S1", ["CodComponente"] = "TELAP" }));
        await Espera(() => prov.FindAll("[data-variante]").Count == 2);
        prov.Find("[data-accion='var-agregar']").Click(); await Espera(() => prov.FindAll("[data-variante]").Count == 3);
        prov.Find("[data-accion='guardar-variantes']").Click(); await Espera(() => prov.FindAll("[data-error='variantes']").Count == 1);
        Assert.Null(h.CuerpoGuardar);
    }

    [Fact]
    public async Task Comparar_CruzaVersionesYVariantes_MarcaLoQueCambio_YCalculaElCostoPorVariante()
    {
        Prepara();
        var c = RenderComponent<DisenosVersionesComparar>(p => p.Add(x => x.CodDiseno, "D1").Add(x => x.NumVersion, 2));
        await Espera(() => c.FindAll("[data-tabla='comparar']").Count == 1);
        Assert.Equal(new[] { "Tela roja entera", "Tela rayada" }, c.FindAll("[data-fila-var]").Select(f => f.GetAttribute("data-fila-var")).ToArray());
        // referencia = v2 (la actual); v1 es la otra: la roja cambió el consumo (1.45 → 1.50) y la rayada cambió el precio (18 → 17.6)
        var celdas = c.FindAll("[data-fila-var='Tela roja entera'] [data-celda]"); Assert.Equal("", celdas[0].GetAttribute("data-estado")); Assert.Equal("chg", celdas[1].GetAttribute("data-estado"));
        Assert.Equal("chg", c.FindAll("[data-fila-var='Tela rayada'] [data-celda]")[1].GetAttribute("data-estado"));
        // costo de la prenda: la fila principal es la raíz de cada versión; la rayada cambia solo el componente que la tiene
        Assert.Contains("26.", c.Find("[data-prenda=''] [data-costo='2']").TextContent);
        var rayada = c.Find("[data-prenda='Tela rayada'] [data-costo='2']").TextContent; Assert.Matches(@"\d+\.\d\d", rayada);
        c.Find("[data-campo='solo-diferencias']").Change(true);
    }
}
