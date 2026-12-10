using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using Item = KONSolutions.Shared.Models.Comercial.EspecificacionesItemsTecnicosTreeList;

/// <summary>Registro por matriz: estructura heredada, filas con datos dependientes (marca → modelo), columnas de tallas, precio replicado, resolución de productos y validación de stock.</summary>
public class PedidoMatrizDialogTests : TestContext
{
    class H : HttpMessageHandler
    {
        public RcPedidoMatriz? Guardado; public bool ColoresDiseno; public string Modo = "STK"; public int Stock = 100; public bool Existe = true; public string? CuerpoResolver; public string? UrlResolver; public bool ClienteSinEspecs;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method == HttpMethod.Post && (u.Contains("/registro-comercial/resolver") || u.Contains("/registro-comercial/crear-productos")))
            {
                UrlResolver = u; CuerpoResolver = await r.Content!.ReadAsStringAsync(ct);
                var dto = System.Text.Json.JsonSerializer.Deserialize<RcResolverDto>(CuerpoResolver, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
                return Json(dto.CELDAS.Select(c => new RcCeldaResuelta { ID = c.ID, COD_PRODUCTO = Existe || u.Contains("crear-productos") ? "P" + c.ID : null, DES_PRODUCTO = "Zapatilla", COD_UNIDAD_MEDIDA = "PAR", NUM_COINCIDENCIAS = Existe ? 1 : 0, FLG_CONTROL_STOCK = Modo == "STK", CAN_STOCK_DISPONIBLE = Stock, FLG_CREADO = u.Contains("crear-productos") }).ToList());
            }
            if (ColoresDiseno && u.Contains("/disenos-colores")) return Json(new { Success = true, Data = new[] { new { COD_ESPECIFICACION_TECNICA = "00001", COD_ITEM_TECNICO = 2 } } });
            if (Guardado is not null && u.Contains("/registro-comercial/pedido/")) return Json(new { Success = true, Data = Guardado });
            object data = u.Contains("/loadcombos") ? new ProductosLoadCombosResult { Grupos = { new() { Id = "00004", Texto = "CALZADO" } } }
                : u.Contains("/familias-producto?") ? new List<object> { new { COD_FAMILIA_PRODUCTO = "00000", DES_FAMILIA_PRODUCTO = "GENERICO" }, new { COD_FAMILIA_PRODUCTO = "00005", DES_FAMILIA_PRODUCTO = "DEPORTIVO" } }
                : u.Contains("/sub-familias-producto?") ? new List<object> { new { COD_SUB_FAMILIA_PRODUCTO = "00000", DES_SUB_FAMILIA_PRODUCTO = "GENERICO" }, new { COD_SUB_FAMILIA_PRODUCTO = "00006", DES_SUB_FAMILIA_PRODUCTO = "RUNNING" } }
                : u.Contains("/registro-comercial/estructura") ? Estructura()
                : u.Contains("/disenos-version/combobox") ? new List<ComboboxItem> { new() { Id = "1", Texto = "1 - Inicial" }, new() { Id = "2", Texto = "2 - Ajustada" } }
                : u.EndsWith("/disenos/combobox") ? new List<ComboboxItem> { new() { Id = "D1", Texto = "Polo básico" } }
                : u.Contains("treelist?codEntidad") ? Habilitados(ClienteSinEspecs)
                : u.Contains("treelist-por-especificacion") ? Items(u)
                : new List<object>();
            return Json(new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o is IEnumerable<RcCeldaResuelta> ? new { Success = true, Data = o } : o) };
        RcEstructura Estructura() => new()
        {
            NUM_NIVEL = 3, FLG_FAMILIA_CONCRETA = Modo != "", FLG_CONTROL_STOCK = Modo == "STK", FLG_PRODUCCION_A_PEDIDO_INMEDIATO = Modo == "INM", FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = Modo == "PRG",
            ESPECIFICACIONES =
            {
                new() { COD_ESPECIFICACION_TECNICA = "00001", DES_ESPECIFICACION_TECNICA = "MARCAS", COD_TIPO_REGISTRO_DATOS = "DAT", COD_GRUPO_ESPECIFICACION_TECNICA = 1, DES_GRUPO_ESPECIFICACION_TECNICA = "Calzado", NUM_ORDEN_PRESENTACION = 1 },
                new() { COD_ESPECIFICACION_TECNICA = "00002", DES_ESPECIFICACION_TECNICA = "MODELOS", COD_ESPECIFICACION_TECNICA_PADRE = "00001", COD_TIPO_REGISTRO_DATOS = "DAT", COD_GRUPO_ESPECIFICACION_TECNICA = 1, DES_GRUPO_ESPECIFICACION_TECNICA = "Calzado", NUM_ORDEN_PRESENTACION = 2 },
                new() { COD_ESPECIFICACION_TECNICA = "00003", DES_ESPECIFICACION_TECNICA = "TALLAS", COD_TIPO_REGISTRO_DATOS = "COL", COD_GRUPO_ESPECIFICACION_TECNICA = 1, DES_GRUPO_ESPECIFICACION_TECNICA = "Calzado", NUM_ORDEN_PRESENTACION = 3 }
            }
        };
        static object Habilitados(bool ninguno)
        {
            Item I(string cod, bool h) => new() { COD_KEY = cod, COD_KEY_TYPE = "2", COD_ITEM = cod, FLG_HABILITADO = h };
            return ninguno ? new List<Item>() : new List<Item> { I("1", true), I("2", false), I("10", true), I("11", false), I("20", false), I("36", true), I("37", true), I("38", false) };
        }
        static object Items(string u)
        {
            Item I(string cod, string des, string? padre = null) => new() { COD_KEY = cod, COD_KEY_TYPE = "2", COD_ITEM = cod, DES_KEY = des, COD_ITEM_FATHER = padre };
            return u.Contains("codEspecificacionTecnica=00001") ? new List<Item> { new() { COD_KEY = "1", COD_KEY_TYPE = "2", COD_ITEM = "1", DES_KEY = "ALLICE", DES_COLOR = "#00AEC7" }, I("2", "GIUSEPPI") }
                 : u.Contains("codEspecificacionTecnica=00002") ? new List<Item> { I("10", "SOFIA", "1"), I("11", "MALENA", "1"), I("20", "HAN", "2") }
                 : new List<Item> { I("36", "36"), I("37", "37"), I("38", "38") };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }

    async Task<(IRenderedComponent<MudDialogProvider> prov, Task<IDialogReference> dlg)> Abre(decimal? cliente = null)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        var t = prov.InvokeAsync(() => ds.ShowAsync<PedidoMatrizDialog>("Agregar por matriz", new DialogParameters { ["CodEntidad"] = cliente }, new DialogOptions { MaxWidth = MaxWidth.ExtraExtraLarge, FullWidth = true }));
        await Espera(() => prov.FindAll(".pm").Count == 1);
        return (prov, t);
    }

    static async Task Elige(IRenderedComponent<MudDialogProvider> prov)
    {
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        prov.Find("[data-campo='generico']").Change(true);   // especificaciones genéricas del grupo: la familia y sub familia reales van por fila
        await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        // registro genérico: la familia y la sub familia reales se eligen en la fila
        if (prov.FindAll("[data-campo='familia-real']").Count == 1)
        {
            prov.Find("[data-campo='familia-real']").Change("00005");
            await Espera(() => prov.FindAll("[data-campo='sub-real'] option").Count > 1);
            prov.Find("[data-campo='sub-real']").Change("00006");
        }
    }

    [Fact]
    public async Task ElegidoElGrupo_MuestraLaMatrizHeredadaConTallasEnColumnas()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        Assert.Contains("Estructura heredada del nivel grupo", prov.Find("[data-aviso='estructura']").TextContent);
        Assert.Equal(new[] { "Familia", "Sub familia", "MARCAS", "MODELOS", "Diseño", "Versión", "Precio", "36", "37", "38", "Total", "Importe", "Modo" }, prov.FindAll("[data-tabla='matriz-1'] thead th").Select(t => t.TextContent.Trim()).Where(t => t.Length > 0).ToArray());
    }

    [Fact]
    public async Task ElModelo_SoloOfreceLosDeLaMarcaElegida()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        prov.Find("[data-campo='esp-00001']").Change("1");
        Assert.Equal(new[] { "", "SOFIA", "MALENA" }, prov.FindAll("[data-campo='esp-00002'] option").Select(o => o.TextContent.Trim()).ToArray());
        prov.Find("[data-campo='esp-00001']").Change("2");
        Assert.Equal(new[] { "", "HAN" }, prov.FindAll("[data-campo='esp-00002'] option").Select(o => o.TextContent.Trim()).ToArray());
    }

    [Fact]
    public async Task MismoPrecio_ReplicaElPrecioEnTodasLasTallas()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        prov.FindAll("[data-campo='precio']")[0].Change("10.5");
        Assert.All(prov.FindAll("[data-campo='precio']"), p => Assert.Equal("10.5", p.GetAttribute("value")));
    }

    [Fact]
    public async Task Agregar_DevuelveUnaLineaPorCeldaConSuProducto()
    {
        var (prov, t) = await Abre(); await Elige(prov);
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='cantidad']")[2].Change("12"); prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click();
        var r = await (await t).Result;
        Assert.False(r!.Canceled); var l = Assert.IsType<List<PedidoMatrizLinea>>(r.Data);
        Assert.Equal(2, l.Count); Assert.Equal(6, l[0].CAN_PRODUCTO); Assert.Equal(12, l[1].CAN_PRODUCTO); Assert.All(l, x => Assert.Equal(89, x.PRE_UNITARIO)); Assert.Equal("PAR", l[0].COD_UNIDAD_MEDIDA);
        Assert.Contains("\"E\":\"00003\"", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"I\":36", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase);   // el par de la talla viaja en cada celda
    }

    [Fact]
    public async Task DisenoYVersionPorFila_ViajanEnLaCeldaYEnLaLinea_ConCheckParaRepetirEnTodasLasFilas()
    {
        var (prov, t) = await Abre(); await Elige(prov);
        prov.Find("[data-accion='agregar-fila']").Click();
        Assert.True(prov.Find("[data-campo='mismo-diseno']").HasAttribute("checked"));
        prov.FindAll("[data-campo='diseno']")[0].Change("D1");
        await Espera(() => prov.FindAll("[data-campo='version'] option").Count > 1);
        prov.FindAll("[data-campo='version']")[0].Change("2");
        Assert.Equal("D1", prov.FindAll("[data-campo='diseno']")[1].GetAttribute("value") ?? prov.FindAll("[data-campo='diseno'] option[selected]")[1].GetAttribute("value"));   // se repite en la otra fila
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click();
        var r = await (await t).Result; var l = Assert.IsType<List<PedidoMatrizLinea>>(r!.Data);
        Assert.Equal("D1", l[0].COD_DISENO); Assert.Equal(2, l[0].NUM_VERSION);
        Assert.Contains("\"DIS\":\"D1\"", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"VER\":2", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoYaIngresado_VaEnLaMismaMatrizQueLasFilasNuevas_ConLosMismosTotales()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        RcPedidoValor V(string esp, string tipo, int item, string des, string desEsp) => new() { NUM_SECUENCIA = 1, COD_ESPECIFICACION_TECNICA = esp, DES_ESPECIFICACION_TECNICA = desEsp, COD_TIPO_REGISTRO_DATOS = tipo, COD_GRUPO_ESPECIFICACION_TECNICA = 1, DES_GRUPO_ESPECIFICACION_TECNICA = "Calzado", COD_ITEM_TECNICO = item, DES_ITEM_TECNICO = des };
        var g = new RcPedidoMatriz(); g.LINEAS.Add(new RcPedidoLinea { NUM_SECUENCIA = 1, CAN_PRODUCTO = 4, PRE_UNITARIO = 50 });
        g.VALORES.AddRange(new[] { V("00001", "DAT", 1, "ALLICE", "MARCAS"), V("00002", "DAT", 10, "GIUSEPPI", "MODELOS"), V("00003", "COL", 36, "36", "TALLAS") });
        _h.Guardado = g; var cambios = new List<PedidoMatrizVista.VistaCambio>();
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m).Add(x => x.GrupoFijo, "00004").Add(x => x.Clase, "VNTAS").Add(x => x.Tipo, "PED").Add(x => x.Num, 9m).Add(x => x.Editable, true)
            .Add(x => x.OnCambio, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<PedidoMatrizVista.VistaCambio>(this, v => cambios.Add(v))));
        await Espera(() => c.FindAll("[data-fila-guardada]").Count == 1);
        Assert.Single(c.FindAll("[data-tabla='matriz-1']"));                                  // una sola matriz
        Assert.Empty(c.FindAll("[data-tabla='vista-1']"));                                    // ya no hay otra tabla para lo ingresado
        Assert.Equal("4", c.Find("[data-fila-guardada] [data-campo='guardada-cantidad']").GetAttribute("value"));
        Assert.Contains("200.00", c.Find("[data-fila-guardada]").TextContent);                // importe 4 x 50
        Assert.Contains("200.00", c.Find("[data-importe-total]").TextContent);                // el total general suma lo ingresado
        c.Find("[data-fila-guardada] [data-campo='guardada-cantidad']").Change("6");
        Assert.Equal(new PedidoMatrizVista.VistaCambio(1, 6, null), Assert.Single(cambios));  // se modifica desde la misma matriz
    }

    [Fact]
    public async Task ConDisenoYVersion_LosColoresSonLosDeSusVariantes_YSeLimpiaLoQueYaNoVale()
    {
        // los colores de las variantes de la versión (script 386) usan aquí la especificación 00001: la versión 2 de D1 solo admite el ítem 2
        _h.ColoresDiseno = true;
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m).Add(x => x.GrupoFijo, "00004"));
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        c.Find("[data-campo='esp-00001']").Change("1");                                                                          // sin diseño: no restringe
        Assert.Equal(new[] { "", "ALLICE", "GIUSEPPI" }, c.FindAll("[data-campo='esp-00001'] option").Select(o => o.TextContent.Trim()).ToArray());
        c.FindAll("[data-campo='diseno']")[0].Change("D1"); await Espera(() => c.FindAll("[data-campo='version'] option").Count > 1);
        c.FindAll("[data-campo='version']")[0].Change("2");
        await Espera(() => c.FindAll("[data-campo='esp-00001'] option").Count == 2);
        Assert.Equal(new[] { "", "GIUSEPPI" }, c.FindAll("[data-campo='esp-00001'] option").Select(o => o.TextContent.Trim()).ToArray());   // solo lo permitido por la versión
        Assert.True(string.IsNullOrEmpty(c.Find("[data-campo='esp-00001']").GetAttribute("value")));                                           // y se limpió lo que ya no vale
    }

    [Fact]
    public async Task StockInsuficiente_NoAgregaYMarcaLaCelda()
    {
        _h.Stock = 5; var (prov, _) = await Abre(); await Elige(prov);
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click(); await Espera(() => prov.FindAll("[data-celda-error]").Count == 1);
        Assert.Contains("Stock insuficiente", prov.Find("[data-celda-error]").TextContent); Assert.Contains("1 celda", prov.Find("[data-error='pm']").TextContent);
    }

    [Fact]
    public async Task ProductoInexistenteOSinPrecioOSinDato_SeMarcan()
    {
        _h.Existe = false; var (prov, _) = await Abre(); await Elige(prov);
        prov.FindAll("[data-campo='cantidad']")[0].Change("6");                       // sin marca ni modelo
        prov.Find("[data-accion='agregar']").Click(); await Espera(() => prov.FindAll("[data-celda-error]").Count == 1);
        Assert.Contains("Elige MARCAS", prov.Find("[data-celda-error]").TextContent);
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.Find("[data-accion='agregar']").Click(); await Espera(() => prov.Markup.Contains("Falta el precio"));
        prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click(); await Espera(() => prov.Markup.Contains("No existe en el catálogo"));
    }

    [Fact]
    public async Task FamiliaDePedidoInmediatoOProgramado_NoEntraPorAhora()
    {
        _h.Modo = "INM"; var (prov, _) = await Abre(); await Elige2(prov);
        Assert.Single(prov.FindAll("[data-aviso='inmediato']")); Assert.Empty(prov.FindAll("[data-bloque]")); Assert.True(prov.Find("[data-accion='agregar']").HasAttribute("disabled"));
    }
    static async Task Elige2(IRenderedComponent<MudDialogProvider> prov)
    {
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Familia de producto").Instance.ValueChanged.InvokeAsync("00000"));
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Sub familia de producto").Instance.ValueChanged.InvokeAsync("00000"));
        await Espera(() => prov.FindAll("[data-aviso]").Count >= 1 && prov.FindAll("[data-aviso='elige']").Count == 0);
    }

    static async Task EligeConcreta(IRenderedComponent<MudDialogProvider> prov)
    {
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Familia de producto").Instance.ValueChanged.InvokeAsync("00005"));
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Sub familia de producto").Instance.ValueChanged.InvokeAsync("00006"));
        await Espera(() => prov.FindAll("[data-aviso]").Count >= 1 && prov.FindAll("[data-aviso='elige']").Count == 0);
    }

    [Fact]
    public async Task Programado_SinClienteNoSePuedeRegistrar()
    {
        _h.Modo = "PRG"; var (prov, _) = await Abre(); await EligeConcreta(prov);
        Assert.Single(prov.FindAll("[data-aviso='sin-cliente']")); Assert.True(prov.Find("[data-accion='agregar']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Programado_OfreceSoloLasEspecificacionesHabilitadasDelCliente()
    {
        _h.Modo = "PRG"; var (prov, _) = await Abre(77); await EligeConcreta(prov); await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        Assert.Single(prov.FindAll("[data-aviso='programado']"));
        Assert.Equal(new[] { "", "ALLICE" }, prov.FindAll("[data-campo='esp-00001'] option").Select(o => o.TextContent.Trim()).ToArray());     // GIUSEPPI no esta habilitada para el cliente
        prov.Find("[data-campo='esp-00001']").Change("1");
        Assert.Equal(new[] { "", "SOFIA" }, prov.FindAll("[data-campo='esp-00002'] option").Select(o => o.TextContent.Trim()).ToArray());
        Assert.Equal(new[] { "36", "37" }, prov.FindAll("[data-tabla='matriz-1'] thead th").Select(t => t.TextContent.Trim()).Where(t => t is "36" or "37" or "38").ToArray());
    }

    [Fact]
    public async Task Programado_ClienteSinEspecificacionesRegistradas_MuestraTodasConAviso()
    {
        _h.Modo = "PRG"; _h.ClienteSinEspecs = true; var (prov, _) = await Abre(77); await EligeConcreta(prov); await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        Assert.Contains("no tiene registradas", prov.Find("[data-aviso='programado']").TextContent);
        Assert.Equal(3, prov.FindAll("[data-campo='esp-00001'] option").Count);
    }

    [Fact]
    public async Task Programado_AlAgregarCreaLosProductosYDevuelveLasLineasSinValidarStock()
    {
        _h.Modo = "PRG"; _h.Stock = 0; var (prov, t) = await Abre(77); await EligeConcreta(prov); await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='precio']")[0].Change("95");
        prov.Find("[data-accion='agregar']").Click();
        var r = await (await t).Result; var l = Assert.IsType<List<PedidoMatrizLinea>>(r!.Data);
        Assert.Single(l); Assert.Equal(6, l[0].CAN_PRODUCTO); Assert.Equal(95, l[0].PRE_UNITARIO);
        Assert.EndsWith("/registro-comercial/crear-productos", _h.UrlResolver);
    }

    [Fact]
    public async Task ConRegistroGenerico_LaFamiliaYSubFamiliaRealesSeEligenPorFilaYViajanEnLaConsulta()
    {
        _h.Modo = "PRG"; var (prov, t) = await Abre(77); await Elige(prov);   // 00000 / 00000: la fila trae sus combos y ya eligió DEPORTIVO / RUNNING
        Assert.Single(prov.FindAll("[data-aviso='generico']"));
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click();
        var r = await (await t).Result;
        Assert.False(r!.Canceled);
        Assert.Contains("crear-productos", _h.UrlResolver); Assert.Contains("\"coD_FAMILIA_PRODUCTO\":\"00005\"", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"coD_SUB_FAMILIA_PRODUCTO\":\"00006\"", _h.CuerpoResolver, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConRegistroGenerico_SinFamiliaRealNoSeAgrega()
    {
        var (prov, _) = await Abre(77);
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        prov.Find("[data-campo='generico']").Change(true);   // especificaciones genéricas del grupo: la familia y sub familia reales van por fila
        await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        prov.Find("[data-campo='esp-00001']").Change("1"); prov.Find("[data-campo='esp-00002']").Change("10");
        prov.FindAll("[data-campo='cantidad']")[0].Change("6"); prov.FindAll("[data-campo='precio']")[0].Change("89");
        prov.Find("[data-accion='agregar']").Click();
        await Espera(() => prov.Markup.Contains("Elige la familia"));
        Assert.Contains("Elige la familia", prov.Markup); Assert.Null(_h.CuerpoResolver);
    }

    [Fact]
    public async Task EnPestana_SinDialogo_MuestraLaMatrizYLosBotonesDeItemNuevo()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m));
        await Espera(() => c.FindAll(".pm").Count >= 1);
        var combos = () => c.FindComponents<AriaCombo<ComboboxItem>>();
        await c.InvokeAsync(() => combos().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        await c.InvokeAsync(() => combos().First(x => x.Instance.Label == "Familia de producto").Instance.ValueChanged.InvokeAsync("00000"));
        await c.InvokeAsync(() => combos().First(x => x.Instance.Label == "Sub familia de producto").Instance.ValueChanged.InvokeAsync("00000"));
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        Assert.NotNull(c.Find("[data-accion='grabar-fila']"));
        Assert.Equal(new[] { "nuevo-item-00001", "nuevo-item-00002", "nuevo-item-00003" }, c.FindAll("[data-nuevo-item] button").Select(b => b.GetAttribute("data-accion")).ToArray());
    }

    [Fact]
    public async Task SinElCheckGenerico_SeEligeFamiliaYSubFamiliaConcretasYNoHayCombosPorFila()
    {
        var (prov, _) = await Abre();
        prov.Find("[data-campo='generico']").Change(false);   // por defecto viene marcado
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        await Espera(() => c().Any(x => x.Instance.Label == "Familia de producto"));
        // las familias del combo son las reales: no ofrece 00000
        Assert.DoesNotContain(c().First(x => x.Instance.Label == "Familia de producto").Instance.Items, x => x.Id == "00000");
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Familia de producto").Instance.ValueChanged.InvokeAsync("00005"));
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Sub familia de producto").Instance.ValueChanged.InvokeAsync("00006"));
        await Espera(() => prov.FindAll("[data-bloque]").Count == 1);
        Assert.Empty(prov.FindAll("[data-campo='familia-real']"));
    }

    [Fact]
    public async Task ConElCheckGenerico_LosCombosDeFamiliaQuedanALaDerechaDelCheckYSeAplicanATodasLasFilas()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        var c = () => prov.FindComponents<AriaCombo<ComboboxItem>>();
        Assert.Contains(c(), x => x.Instance.Label == "Familia de producto"); Assert.Single(prov.FindAll("[data-campo='familia-real']"));
        prov.Find("[data-campo='misma-familia']").Change(false);
        await prov.InvokeAsync(() => c().First(x => x.Instance.Label == "Familia de producto").Instance.ValueChanged.InvokeAsync("00005"));
        Assert.Equal("00005", prov.Find("[data-campo='familia-real']").GetAttribute("value") ?? prov.Find("[data-campo='familia-real'] option[selected]").GetAttribute("value"));
    }

    [Fact]
    public async Task ConMismoPrecio_ElPrecioEsUnoSoloAntesDeLasTallas_ConoSinMarcarVaAlLadoDeCadaCantidad()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        Assert.Single(prov.FindAll("[data-campo='precio']"));                          // mismo precio (por defecto): un solo precio, al inicio
        prov.Find("[data-campo='mismo-precio']").Change(false);
        Assert.Equal(prov.FindAll("[data-campo='cantidad']").Count, prov.FindAll("[data-campo='precio']").Count);   // sin marcar: uno por talla, al lado de la cantidad
        Assert.Empty(prov.FindAll("tr.pre"));
    }

    [Fact]
    public async Task EnPestana_CadaFilaNuevaTrae_GrabarYCancelar_YUnaFilaDeTotalesAlineadaConLasTallas()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        List<PedidoMatrizLinea>? recibidas = null;
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m).Add(x => x.OnLineas, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<List<PedidoMatrizLinea>>(this, l => recibidas = l)));
        await Espera(() => c.FindAll(".pm").Count >= 1);
        var combos = () => c.FindComponents<AriaCombo<ComboboxItem>>();
        await c.InvokeAsync(() => combos().First(x => x.Instance.Label == "Grupo de producto").Instance.ValueChanged.InvokeAsync("00004"));
        c.Find("[data-campo='generico']").Change(true);
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        c.Find("[data-campo='familia-real']").Change("00005"); await Espera(() => c.FindAll("[data-campo='sub-real'] option").Count > 1); c.Find("[data-campo='sub-real']").Change("00006");
        c.Find("[data-campo='esp-00001']").Change("1"); c.Find("[data-campo='esp-00002']").Change("10");
        c.FindAll("[data-campo='cantidad']")[0].Change("6"); c.FindAll("[data-campo='cantidad']")[2].Change("12"); c.FindAll("[data-campo='precio']")[0].Change("89");
        Assert.Empty(c.FindAll("[data-accion='agregar']"));                                   // los botones de abajo ya no están: cada fila graba la suya
        Assert.Equal("18", c.Find("[data-total-fila]").TextContent.Trim());                  // total de la fila
        Assert.Equal(3, c.FindAll("tr[data-totales] .tv").Count);                              // un total por talla, alineado con su cantidad
        c.Find("[data-accion='grabar-fila']").Click();
        await Espera(() => recibidas is not null);
        Assert.Equal(2, recibidas!.Count);
        Assert.Single(c.FindAll("[data-fila]"));                                              // la fila grabada se quitó y queda una nueva vacía
        c.Find("[data-accion='cancelar-fila']").Click();
        Assert.Single(c.FindAll("[data-fila]"));
    }

    async Task<IRenderedComponent<PedidoMatrizDialog>> Inline(string? g, string? f, string? sub)
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m).Add(x => x.GrupoFijo, g).Add(x => x.FamiliaFijo, f).Add(x => x.SubFijo, sub));
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        return c;
    }

    [Fact]
    public async Task ElCheckGenericoVieneMarcadoPorDefecto()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true));
        await Espera(() => c.FindAll(".pm").Count >= 1);
        Assert.True(c.Find("[data-campo='generico']").HasAttribute("checked"));
    }

    [Fact]
    public async Task ConPoConGrupoFamiliaYSubFamilia_LaMatrizLosTomaYNoSePuedenCambiar_ConElCheckGenericoMarcado()
    {
        var c = await Inline("00004", "00005", "00006");
        Assert.True(c.Find("[data-campo='generico']").HasAttribute("checked"));                 // sigue marcado por defecto
        var combos = c.FindComponents<AriaCombo<ComboboxItem>>();
        Assert.All(combos, x => Assert.True(x.Instance.Disabled));                              // grupo, familia y sub familia fijos
        Assert.Equal("00005", combos.First(x => x.Instance.Label == "Familia de producto").Instance.Value);
        Assert.Equal("00006", combos.First(x => x.Instance.Label == "Sub familia de producto").Instance.Value);
        Assert.True(c.Find("[data-campo='familia-real']").HasAttribute("disabled"));            // tampoco se cambian por fila
    }

    [Fact]
    public async Task ConPoCompleta_SiSeDesmarcaElCheck_SeVeLaEstructuraDeEsaSubFamilia_SinCombosPorFila()
    {
        var c = await Inline("00004", "00005", "00006");
        c.Find("[data-campo='generico']").Change(false);
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        Assert.Empty(c.FindAll("[data-campo='familia-real']"));
        Assert.All(c.FindComponents<AriaCombo<ComboboxItem>>(), x => Assert.True(x.Instance.Disabled));
    }

    [Fact]
    public async Task ConPoSoloConGrupo_ElGrupoEsFijoYLaFamiliaYSubFamiliaSeEligenPorFila()
    {
        var c = await Inline("00004", null, null);
        Assert.Single(c.FindAll("[data-campo='familia-real']"));
        Assert.True(c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Grupo de producto").Instance.Disabled);
        Assert.False(c.Find("[data-campo='generico']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task UnItemDeColor_MuestraSuColorEnLaListaYEnElValorElegido()
    {
        var (prov, _) = await Abre(); await Elige(prov);
        var opciones = prov.FindAll("[data-campo='esp-00001'] option");
        Assert.Contains("#00AEC7", opciones.First(o => o.TextContent == "ALLICE").GetAttribute("style"), StringComparison.OrdinalIgnoreCase);
        Assert.True(string.IsNullOrEmpty(opciones.First(o => o.TextContent == "GIUSEPPI").GetAttribute("style")));   // sin color: sin estilo
        prov.Find("[data-campo='esp-00001']").Change("1");
        Assert.Contains("#00AEC7", prov.Find("[data-campo='esp-00001']").GetAttribute("style"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConPoConItemsAsignados_LaMatrizSoloOfreceLosAsignadosQueEstanDisponibles()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudDialogProvider>();
        // la PO tiene asignadas la marca 1 (habilitada para el cliente), la 2 (NO habilitada) y la 99 (no existe); de las tallas no tiene ninguna asignada
        var asignadas = new List<PoEspecificacion> { new() { COD_ESPECIFICACION_TECNICA = "00001", COD_ITEM_TECNICO = 1 }, new() { COD_ESPECIFICACION_TECNICA = "00001", COD_ITEM_TECNICO = 2 }, new() { COD_ESPECIFICACION_TECNICA = "00001", COD_ITEM_TECNICO = 99 } };
        var c = RenderComponent<PedidoMatrizDialog>(p => p.Add(x => x.Inline, true).Add(x => x.CodEntidad, 5m).Add(x => x.GrupoFijo, "00004").Add(x => x.PoEspecificaciones, asignadas));
        await Espera(() => c.FindAll("[data-bloque]").Count == 1);
        Assert.Equal(new[] { "", "ALLICE" }, c.FindAll("[data-campo='esp-00001'] option").Select(o => o.TextContent.Trim()).ToArray());   // solo la marca asignada y disponible
        Assert.True(c.FindAll("[data-campo='cantidad']").Count > 0);                                                                         // las tallas (sin asignación en la PO) siguen completas
        // la matriz viene completa: una fila ya armada por cada combinación de lo asignado (aquí una sola marca), sin elegirla una por una
        Assert.Single(c.FindAll("tr[data-fila]"));
        Assert.Equal("1", c.Find("[data-campo='esp-00001']").GetAttribute("value"));
    }
}
