using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

public class PosModificadoresReglasTests
{
    static PosModificadorOpcion O(string g, string c, string d, decimal pre = 0, byte min = 0, byte max = 1, bool def = false)
        => new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = g, DES_GRUPO_MODIFICADOR = g == "COC" ? "Punto de coccion" : "Adicionales", NUM_MINIMO = min, NUM_MAXIMO = max, COD_MODIFICADOR = c, DES_MODIFICADOR = d, VAL_PRECIO = pre, FLG_DEFECTO = def };
    static List<PosModificadorOpcion> Ops() => new() { O("COC", "PM", "Punto medio", 0, 1, 1, true), O("COC", "BC", "Bien cocido", 0, 1, 1), O("ADI", "SB", "Salsa BBQ", 3, 0, 2), O("ADI", "XC", "Extra carne", 5, 0, 2), O("ADI", "XQ", "Extra queso", 2, 0, 2) };

    [Fact] public void Grupos_AgrupaYDicenLaRegla()
    {
        var g = PosReglas.Grupos(Ops()); Assert.Equal(new[] { "COC", "ADI" }, g.Select(x => x.Cod).ToArray());
        Assert.True(g[0].Obligatorio); Assert.Equal("obligatorio, elige 1", g[0].Regla); Assert.False(g[1].Obligatorio); Assert.Equal("hasta 2", g[1].Regla);
        Assert.Equal("elige de 1 a 3", PosReglas.Grupos(new[] { O("X", "a", "a", 0, 1, 3) })[0].Regla);
    }
    [Fact] public void Defectos_SonLasOpcionesMarcadas_SinPasarDelMaximo()
    {
        var d = PosReglas.Defectos(Ops()); Assert.Single(d); Assert.Equal("PM", d[0].COD_MODIFICADOR);
        var muchas = new List<PosModificadorOpcion> { O("G", "a", "a", 0, 0, 1, true), O("G", "b", "b", 0, 0, 1, true) }; Assert.Single(PosReglas.Defectos(muchas));
    }
    [Fact] public void Alternar_UnGrupoDeUnaReemplaza_YUnoDeVariasNoPasaDelMaximo_YSeDesmarca()
    {
        var ops = Ops(); var sel = PosReglas.Defectos(ops);
        sel = PosReglas.Alternar(ops, sel, "COC", "BC"); Assert.Single(sel); Assert.Equal("BC", sel[0].COD_MODIFICADOR);                            // reemplaza
        sel = PosReglas.Alternar(ops, sel, "ADI", "SB"); sel = PosReglas.Alternar(ops, sel, "ADI", "XC"); sel = PosReglas.Alternar(ops, sel, "ADI", "XQ");
        Assert.Equal(2, sel.Count(x => x.COD_GRUPO_MODIFICADOR == "ADI")); Assert.False(PosReglas.Elegida(sel, "ADI", "XQ"));                             // el tercero no entra
        sel = PosReglas.Alternar(ops, sel, "ADI", "SB"); Assert.False(PosReglas.Elegida(sel, "ADI", "SB"));                                              // se desmarca
        Assert.Equal(sel.Count, PosReglas.Alternar(ops, sel, "NOEXISTE", "x").Count);
    }
    [Fact] public void Faltantes_Recargo_YTexto()
    {
        var ops = Ops(); Assert.Equal(new[] { "Punto de coccion" }, PosReglas.Faltantes(ops, new List<PosModificadorSelDto>()));
        var sel = new List<PosModificadorSelDto> { new() { COD_GRUPO_MODIFICADOR = "COC", COD_MODIFICADOR = "PM" }, new() { COD_GRUPO_MODIFICADOR = "ADI", COD_MODIFICADOR = "SB" }, new() { COD_GRUPO_MODIFICADOR = "ADI", COD_MODIFICADOR = "XC" } };
        Assert.True(PosReglas.OpcionesCompletas(ops, sel)); Assert.Equal(8m, PosReglas.RecargoDe(ops, sel));
        Assert.Equal("Punto medio, + Salsa BBQ (+3.00), + Extra carne (+5.00)", PosReglas.TextoOpciones(ops, sel));
    }
    [Fact] public void Agregar_ConOpciones_PartePorLosDefectos_SumaSoloSiSonLasMismas_YElImporteLlevaElRecargo()
    {
        var plato = new PosCartaItem { COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", PRE_UNITARIO = 38 }; var l = new List<PosLineaPendiente>(); var ops = new List<PosModificadorOpcion> { O("COC", "PM", "Punto medio", 1, 1, 1, true) };
        PosReglas.Agregar(l, plato, ops); PosReglas.Agregar(l, plato, ops); Assert.Single(l); Assert.Equal(2, l[0].Cantidad); Assert.Equal(1m, l[0].Recargo); Assert.Equal(78m, l[0].Importe);   // (38 + 1) x 2
        l[0].Opciones.Clear(); PosReglas.Agregar(l, plato, ops); Assert.Equal(2, l.Count);                                                                                                   // la que cambio de opciones va aparte
    }
    [Fact] public void PendientesCompletos_YPuedeOpciones()
    {
        var ops = Ops(); var l = new List<PosLineaPendiente> { new() { COD_PRODUCTO = "A1" } };
        Assert.False(PosReglas.PendientesCompletos(l, ops)); l[0].Opciones = PosReglas.Defectos(ops); Assert.True(PosReglas.PendientesCompletos(l, ops)); Assert.True(PosReglas.PendientesCompletos(new[] { new PosLineaPendiente { COD_PRODUCTO = "ZZ" } }, ops));
        Assert.True(PosReglas.PuedeOpciones(new PosCuentaLinea { COD_ESTADO_ALIAS = "ENV" }, true)); Assert.False(PosReglas.PuedeOpciones(new PosCuentaLinea { COD_ESTADO_ALIAS = "SER" }, true)); Assert.False(PosReglas.PuedeOpciones(new PosCuentaLinea { COD_ESTADO_ALIAS = "ANU" }, true)); Assert.False(PosReglas.PuedeOpciones(new PosCuentaLinea { COD_ESTADO_ALIAS = "ENV" }, false));
    }
    [Fact] public void SeleccionDeJson_YAgregarObservacion()
    {
        Assert.Equal(2, PosReglas.SeleccionDeJson("[{\"COD_GRUPO_MODIFICADOR\":\"A\",\"COD_MODIFICADOR\":\"b\"},{\"COD_GRUPO_MODIFICADOR\":\"C\",\"COD_MODIFICADOR\":\"d\"}]").Count); Assert.Empty(PosReglas.SeleccionDeJson(null)); Assert.Empty(PosReglas.SeleccionDeJson("no es json"));
        Assert.Equal("sin sal", PosReglas.AgregarObservacion(null, "sin sal")); Assert.Equal("a, b", PosReglas.AgregarObservacion("a", "b")); Assert.Equal("a, b", PosReglas.AgregarObservacion("a, b", "B")); Assert.Equal("a", PosReglas.AgregarObservacion("a", "  "));
    }
}

/// <summary>Pantalla de configuracion de los modificadores: grupos, opciones, a que platos se ofrecen y observaciones rapidas; se guarda todo junto.</summary>
public class PosModificadoresPantallaTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string M, string U, JsonElement? B)> Calls = new();
        public string? Falla;
        public PosModConfig Cfg = new()
        {
            Grupos = { new() { COD_GRUPO_MODIFICADOR = "COC", DES_GRUPO_MODIFICADOR = "Punto de coccion", NUM_MINIMO = 1, NUM_MAXIMO = 1, NUM_ORDEN = 1 } },
            Opciones = { new() { COD_GRUPO_MODIFICADOR = "COC", COD_MODIFICADOR = "PM", DES_MODIFICADOR = "Punto medio", NUM_ORDEN = 1, FLG_DEFECTO = true }, new() { COD_GRUPO_MODIFICADOR = "COC", COD_MODIFICADOR = "BC", DES_MODIFICADOR = "Bien cocido", NUM_ORDEN = 2 } },
            Asignaciones = { new() { COD_GRUPO_MODIFICADOR = "COC", COD_GRUPO_PRODUCTO = "24", DES_ALCANCE = "PLATOS" } },
            Observaciones = { new() { NUM_OBSERVACION = 1, DES_OBSERVACION = "sin cebolla", NUM_ORDEN = 1 } },
        };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
            Calls.Add((r.Method.Method, u, body));
            if (r.Method == HttpMethod.Put)
            {
                if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = new PosModConfigGuardado { GRUPOS = 2, OPCIONES = 3, ASIGNACIONES = 1, OBSERVACIONES = 1 } }) };
            }
            object data = u.Contains("modificadores/config") ? Cfg : u.Contains("productos/combobox") ? new[] { new ComboboxItem { Id = "PAL01", Texto = "PALTA" }, new ComboboxItem { Id = "QUE01", Texto = "QUESO" } } : u.Contains("unidades-medida/combobox") ? new[] { new ComboboxItem { Id = "KGM", Texto = "KILOGRAMO" }, new ComboboxItem { Id = "GRM", Texto = "GRAMO" } } : u.Contains("matriz-productos/GRU") ? new[] { new MatrizProductoFila { COD_GRUPO_PRODUCTO = "24", DES_NIVEL = "PLATOS" } } : u.Contains("matriz-productos/FAM") ? new[] { new MatrizProductoFila { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00001", DES_NIVEL = "ENTRADAS" } } : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }
    H _h = new(); IRenderedComponent<MudSnackbarProvider> _snack = default!;
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    static JsonElement Prop(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    async Task<IRenderedComponent<PosModificadores>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosModificadores>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSMOD")); await Espera(() => c.FindAll("[data-tabla='grupos'] tbody tr").Count == 1); c.Render(); return c;     // el menu pasa CodAplicacion y CodOpcionAplicacion
    }

    [Fact]
    public async Task OpcionConProducto_PrecioDelCatalogo_CantidadYUnidad_SeGuardan()
    {
        var c = await Dibuja();
        var fila = "[data-tabla='opciones'] tr[data-opcion='PM']";
        Assert.True(c.Find(fila + " [data-campo='opcion-cantidad']").HasAttribute("disabled")); Assert.True(c.Find(fila + " [data-campo='opcion-unidad']").HasAttribute("disabled"));   // sin producto no hay cantidad ni unidad
        Assert.NotNull(c.Find(fila + " [data-campo='opcion-precio']"));                                                                                                        // y el precio es propio
        c.Find(fila + " [data-campo='opcion-producto']").Change("PAL01");
        Assert.NotNull(c.Find(fila + " [data-campo='opcion-precio']")); Assert.Contains("catálogo", c.Find(fila + " [data-precio-catalogo='PM']").TextContent);                        // con producto el precio sigue editable: con 0 se cobra el del catalogo
        c.Find(fila + " [data-campo='opcion-precio']").Change("4.5"); Assert.Contains("se cobra el escrito", c.Find(fila + " [data-precio-catalogo='PM']").TextContent);
        Assert.False(c.Find(fila + " [data-campo='opcion-cantidad']").HasAttribute("disabled")); Assert.Equal("PALTA", c.Find(fila + " [data-producto-des='PM']").TextContent.Trim());
        c.Find(fila + " [data-campo='opcion-cantidad']").Change("0.5"); c.Find(fila + " [data-campo='opcion-unidad']").Change("KGM");
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var op = Prop(_h.Calls.Single(x => x.M == "PUT").B!.Value, "opciones").EnumerateArray().First(o => Prop(o, "COD_MODIFICADOR").GetString() == "PM");
        Assert.Equal("PAL01", Prop(op, "COD_PRODUCTO_CONSUMO").GetString()); Assert.Equal(0.5m, Prop(op, "CAN_CONSUMO").GetDecimal()); Assert.Equal(4.5m, Prop(op, "VAL_PRECIO").GetDecimal()); Assert.Equal("KGM", Prop(op, "COD_UNIDAD_MEDIDA").GetString());
        c.Find(fila + " [data-campo='opcion-producto']").Change("");                                                                                                          // quitar el producto limpia cantidad y unidad
        Assert.NotNull(c.Find(fila + " [data-campo='opcion-precio']")); Assert.True(c.Find(fila + " [data-campo='opcion-cantidad']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task ElCodigoDeProducto_QueNoEstaEnLaLista_SeAcepta_YSiElServidorNoLoConserva_SeAvisa()
    {
        var c = await Dibuja(); var fila = "[data-tabla='opciones'] tr[data-opcion='PM']";
        c.Find(fila + " [data-campo='opcion-producto']").Change("ZZ999"); Assert.False(c.Find(fila + " [data-campo='opcion-cantidad']").HasAttribute("disabled"));
        c.Find("[data-accion='guardar']").Click(); await Espera(() => c.FindAll("[data-error='mod']").Count == 1);      // la base de la prueba devuelve la configuracion sin producto
        Assert.Contains("282", c.Find("[data-error='mod']").TextContent);
    }

    [Fact]
    public async Task LaUnidadGuardada_SeMuestraElegida_AunqueVengaConEspacios_YSiNoEstaEnLaLista()
    {
        _h.Cfg.Opciones[0].COD_PRODUCTO_CONSUMO = "PAL01"; _h.Cfg.Opciones[0].CAN_CONSUMO = 150; _h.Cfg.Opciones[0].COD_UNIDAD_MEDIDA = "GRM ";          // el servidor devuelve la unidad con espacios (char)
        _h.Cfg.Opciones[1].COD_PRODUCTO_CONSUMO = "QUE01"; _h.Cfg.Opciones[1].CAN_CONSUMO = 1; _h.Cfg.Opciones[1].COD_UNIDAD_MEDIDA = "NIU";           // una unidad que no esta en la lista
        var c = await Dibuja();
        string Elegida(string op) => c.Find($"[data-tabla='opciones'] tr[data-opcion='{op}'] [data-campo='opcion-unidad']").GetAttribute("value") ?? "";
        Assert.Equal("GRM", Elegida("PM")); Assert.Equal("NIU", Elegida("BC"));
        c.Find("[data-tabla='opciones'] tr[data-opcion='PM'] [data-campo='opcion-cantidad']").Change("200");                                                // un cambio cualquiera habilita Guardar
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var ops = Prop(_h.Calls.Single(x => x.M == "PUT").B!.Value, "opciones").EnumerateArray().ToList(); Assert.All(ops.Where(o => Prop(o, "COD_PRODUCTO_CONSUMO").ValueKind == JsonValueKind.String), o => Assert.NotEqual(JsonValueKind.Null, Prop(o, "COD_UNIDAD_MEDIDA").ValueKind));
    }

    [Fact]
    public async Task CargaLaConfiguracion_ConLasOpcionesDelGrupoElegido_YSinCambios()
    {
        var c = await Dibuja();
        Assert.Contains("Sin cambios", c.Find("[data-cambios='1']").TextContent); Assert.True(c.Find("[data-accion='guardar']").HasAttribute("disabled"));
        Assert.Equal(2, c.FindAll("[data-tabla='opciones'] tbody tr").Count); Assert.Single(c.FindAll("[data-tabla='observaciones'] tbody tr")); Assert.Single(c.FindAll("[data-tabla='asignaciones'] tbody tr"));
        Assert.Equal("PLATOS", c.Find("[data-tabla='asignaciones'] tbody tr td:nth-child(6)").TextContent.Trim());
    }

    [Fact]
    public async Task EditarYAgregar_MarcaCambios_Y_Guardar_EnviaTodoJunto()
    {
        var c = await Dibuja();
        c.Find("[data-accion='agregar-grupo']").Click(); Assert.Contains("Hay cambios", c.Find("[data-cambios='1']").TextContent); Assert.Equal(2, c.FindAll("[data-tabla='grupos'] tbody tr").Count);
        c.Find("[data-accion='agregar-opcion']").Click(); Assert.Single(c.FindAll("[data-tabla='opciones'] tbody tr"));                       // el grupo nuevo quedo elegido
        c.Find("[data-tabla='opciones'] [data-campo='opcion-precio']").Change("3.5");
        c.Find("[data-tabla='grupos'] tr[data-grupo='COC']").Click(); c.Find("[data-tabla='grupos'] tr[data-grupo='COC'] [data-campo='grupo-max']").Change("3");
        Assert.Equal(2, c.FindAll("[data-tabla='opciones'] tbody tr").Count);
        c.Find("[data-accion='agregar-observacion']").Click(); c.FindAll("[data-campo='obs-texto']").Last().Change("bien frio");
        c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var put = _h.Calls.Single(x => x.M == "PUT"); Assert.EndsWith("/pos/modificadores/config", put.U);
        var b = put.B!.Value; Assert.Equal(2, Prop(b, "grupos").GetArrayLength()); Assert.Equal(3, Prop(b, "opciones").GetArrayLength()); Assert.Equal(2, Prop(b, "observaciones").GetArrayLength());
        Assert.Equal(3, Prop(Prop(b, "grupos")[0], "NUM_MAXIMO").GetInt32());
        Assert.Contains(Prop(b, "opciones").EnumerateArray(), o => Prop(o, "VAL_PRECIO").GetDecimal() == 3.5m);
        await Espera(() => _snack.Markup.Contains("Guardado"));
    }

    [Fact]
    public async Task ElMinimoNoPasaDelMaximo_Y_QuitarUnGrupoQuitaSusOpcionesYAsignaciones()
    {
        var c = await Dibuja();
        c.Find("[data-campo='grupo-min']").Change("5"); Assert.Equal("5", c.Find("[data-campo='grupo-max']").GetAttribute("value"));            // el maximo sube con el minimo
        c.Find("[data-campo='grupo-max']").Change("2"); Assert.Equal("2", c.Find("[data-campo='grupo-min']").GetAttribute("value"));            // y el minimo baja con el maximo
        c.Find("[data-accion='quitar-grupo']").Click();
        Assert.Empty(c.FindAll("[data-tabla='grupos'] tbody tr")); Assert.Empty(c.FindAll("[data-tabla='asignaciones'] tbody tr")); Assert.NotEmpty(c.FindAll("[data-aviso='elige-grupo']"));
    }

    [Fact]
    public async Task LaAsignacionElige_GrupoDeProductos_Familia_YElProductoSePuedeEscribir()
    {
        var c = await Dibuja();
        Assert.True(c.Find("[data-campo='asg-sub']").HasAttribute("disabled"));
        c.Find("[data-campo='asg-fam']").Change("00001"); Assert.False(c.Find("[data-campo='asg-sub']").HasAttribute("disabled"));
        c.Find("[data-campo='asg-gp']").Change(""); Assert.True(c.Find("[data-campo='asg-fam']").HasAttribute("disabled"));                      // sin grupo de productos no hay familia
        c.Find("[data-campo='asg-producto']").Change("GAS0001"); c.Find("[data-accion='guardar']").Click(); await Espera(() => _h.Calls.Any(x => x.M == "PUT"));
        var a = Prop(_h.Calls.Single(x => x.M == "PUT").B!.Value, "asignaciones")[0]; Assert.Equal("GAS0001", Prop(a, "COD_PRODUCTO").GetString()); Assert.Equal(JsonValueKind.Null, Prop(a, "COD_GRUPO_PRODUCTO").ValueKind);
    }

    [Fact]
    public async Task SiLaApiRechaza_MuestraElMensaje_YConservaLosCambios_Y_DescartarRecarga()
    {
        var c = await Dibuja(); _h.Falla = "En un grupo el minimo no puede pasar del maximo.";
        c.Find("[data-accion='agregar-grupo']").Click(); c.Find("[data-accion='guardar']").Click(); await Espera(() => c.FindAll("[data-error='mod']").Count == 1); c.Render();
        Assert.Contains("minimo no puede pasar", c.Find("[data-error='mod']").TextContent); Assert.Contains("Hay cambios", c.Find("[data-cambios='1']").TextContent);
        c.Find("[data-accion='descartar']").Click(); await Espera(() => c.FindAll("[data-tabla='grupos'] tbody tr").Count == 1); c.Render();
        Assert.Contains("Sin cambios", c.Find("[data-cambios='1']").TextContent);
    }
}
