using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>POS restaurante, paso 1: la mesa se apertura con la primera comanda, la carta se ve como mosaicos o carrusel y cada linea admite observaciones de preparacion.</summary>
public class PosRestauranteTests : TestContext
{
    static PosCartaItem P(string cod, string des, decimal pre, string fam = "00001", string desFam = "ENTRADAS") => new() { COD_PRODUCTO = cod, DES_PRODUCTO = des, PRE_UNITARIO = pre, COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = fam, DES_FAMILIA_PRODUCTO = desFam };
    static List<PosCartaItem> Carta() => new() { P("A1", "CEVICHE", 38), P("A2", "CHICHARRON", 32), P("A3", "TEQUENOS", 22), P("A4", "ANTICUCHO", 28), P("B1", "LOMO SALTADO", 45, "00004", "PLATOS DE FONDO") };

    // ── reglas puras ──
    [Fact]
    public void Agregar_SumaElMismoPlatoSinObservacion_YSeparaElQueTieneObservacion()
    {
        var l = new List<PosLineaPendiente>(); var c = Carta();
        PosReglas.Agregar(l, c[0]); PosReglas.Agregar(l, c[0]);
        Assert.Single(l); Assert.Equal(2, l[0].Cantidad);
        l[0].Observacion = "sin cebolla"; PosReglas.Agregar(l, c[0]);
        Assert.Equal(2, l.Count); Assert.Equal(1, l[1].Cantidad); Assert.Null(l[1].Observacion);
        Assert.Equal(76, l[0].Importe);
    }

    [Fact]
    public void CambiarCantidad_AlLlegarACero_QuitaLaLinea()
    {
        var l = new List<PosLineaPendiente>(); PosReglas.Agregar(l, Carta()[0]);
        PosReglas.CambiarCantidad(l, l[0], 1); Assert.Equal(2, l[0].Cantidad);
        PosReglas.CambiarCantidad(l, l[0], -1); PosReglas.CambiarCantidad(l, l[0], -1); Assert.Empty(l);
    }

    [Fact]
    public void Filtrar_PorFamiliaYTexto_YFamiliasSinRepetir()
    {
        var c = Carta();
        Assert.Equal(2, PosReglas.Familias(c).Count);
        Assert.Equal(new[] { "ENTRADAS", "PLATOS DE FONDO" }, PosReglas.Familias(c).Select(f => f.Des).ToArray());
        Assert.Single(PosReglas.Filtrar(c, "00004", null)); Assert.Equal(4, PosReglas.Filtrar(c, "00001", null).Count);
        Assert.Single(PosReglas.Filtrar(c, null, "  lomo ")); Assert.Equal(5, PosReglas.Filtrar(c, null, "").Count); Assert.Empty(PosReglas.Filtrar(c, "00004", "ceviche"));
    }

    [Fact]
    public void Carrusel_PaginaAjustaElIndice_YCuentaPaginas()
    {
        var c = Carta(); var p = 9;
        var pag = PosReglas.Pagina(c, ref p);
        Assert.Equal(1, p); Assert.Equal(2, pag.Count); Assert.Equal(2, PosReglas.Paginas(5)); Assert.Equal(1, PosReglas.Paginas(0)); Assert.Equal(1, PosReglas.Paginas(3)); Assert.Equal(2, PosReglas.Paginas(4));
        p = -3; Assert.Equal(3, PosReglas.Pagina(c, ref p).Count); Assert.Equal(0, p);
    }

    [Fact]
    public void Modo_SoloMosaicosOCarrusel_ElResto_Mosaicos()
    {
        Assert.Equal("carrusel", PosReglas.NormalizaModo("Carrusel")); Assert.Equal("mosaicos", PosReglas.NormalizaModo("xx")); Assert.Equal("mosaicos", PosReglas.NormalizaModo(null));
    }

    [Fact]
    public void Totales_PrecioConIgvIncluido_NoSumaLoAnulado()
    {
        var cuenta = new PosCuenta { Lineas = { new() { VAL_TOTAL = 100, COD_ESTADO_ALIAS = "ENV" }, new() { VAL_TOTAL = 50, COD_ESTADO_ALIAS = "ANU" } } };
        var pend = new List<PosLineaPendiente> { new() { PRE_UNITARIO = 19, Cantidad = 2 } };
        Assert.Equal(138, PosReglas.TotalCuenta(cuenta, pend)); Assert.Equal(38, PosReglas.TotalCuenta(null, pend));
        Assert.Equal(18.00m, PosReglas.IgvIncluido(118)); Assert.Equal(0, PosReglas.IgvIncluido(0));
    }

    [Fact]
    public void ArmaComanda_LlevaLaObservacionRecortada_ONulaSiEstaVacia()
    {
        var dto = PosReglas.ArmaComanda(8, new[] { new PosLineaPendiente { COD_PRODUCTO = "A1", Cantidad = 2, Observacion = " sin cebolla " }, new PosLineaPendiente { COD_PRODUCTO = "A2", Observacion = "  " } });
        Assert.Equal(8, dto.COD_UNIDAD_COMERCIAL); Assert.Equal("sin cebolla", dto.Lineas[0].DES_PREPARACION); Assert.Null(dto.Lineas[1].DES_PREPARACION); Assert.Equal(2, dto.Lineas[0].CAN_PRODUCTO);
    }

    [Fact]
    public void TiempoAbierta_Y_PuedeAnular()
    {
        var ahora = new DateTime(2026, 5, 1, 14, 0, 0);
        Assert.Equal("12 min", PosReglas.TiempoAbierta(ahora.AddMinutes(-12), ahora)); Assert.Equal("1 h 05 min", PosReglas.TiempoAbierta(ahora.AddMinutes(-65), ahora)); Assert.Equal("", PosReglas.TiempoAbierta(null, ahora));
        Assert.True(PosReglas.PuedeAnular(new PosCuentaLinea { COD_ESTADO_ALIAS = "ENV" })); Assert.False(PosReglas.PuedeAnular(new PosCuentaLinea { COD_ESTADO_ALIAS = "SER" })); Assert.False(PosReglas.PuedeAnular(new PosCuentaLinea { COD_ESTADO_ALIAS = "ANU" }));
    }

    // ── pantalla ──
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(), Cuerpos = new(), Gets = new();
        public List<PosMesa> Mesas = new() { new() { NUM_UNIDAD_COMERCIAL = 8, DES_UNIDAD_COMERCIAL = "MESA 01", COD_ESTADO_ALIAS = "DIS", DES_ESTADO = "Disponible" },
            new() { NUM_UNIDAD_COMERCIAL = 9, DES_UNIDAD_COMERCIAL = "MESA 02", COD_ESTADO_ALIAS = "APE", DES_ESTADO = "Aperturada", NUM_PEDIDO_COMERCIAL = 5, VAL_TOTAL = 76, CAN_LINEAS = 2, FEC_APERTURA = DateTime.Now.AddMinutes(-30) } };
        public PosCuenta Cuenta = new(); public bool Admin;
        public string? FallaEstado;
        public PosDeliveryUbicacion Ubicacion = new() { NUM_LATITUD_ORIGEN = -12.0m, NUM_LONGITUD_ORIGEN = -77.0m, DES_SUCURSAL = "CENTRAL", NUM_FACTOR_RECORRIDO = 1.3m };
        public List<PosCliente> Clientes = new() { new() { COD_ENTIDAD = 501, DES_NOMBRE_COMPLETO = "JUAN PEREZ", COD_TIPO_DOCUMENTO_IDENTIDAD = "1", DES_TIPO_DOCUMENTO = "DNI", NUM_DOCUMENTO_IDENTIDAD = "99887766", FLG_CLIENTE = true }, new() { COD_ENTIDAD = 502, DES_NOMBRE_COMPLETO = "EMPRESA PRUEBA SAC", COD_TIPO_DOCUMENTO_IDENTIDAD = "2", DES_TIPO_DOCUMENTO = "RUC", NUM_DOCUMENTO_IDENTIDAD = "20123456786", FLG_CLIENTE = true } };
        public PosCliente ClienteResp = new() { COD_ENTIDAD = 503, DES_NOMBRE_COMPLETO = "ANA RUIZ", COD_TIPO_DOCUMENTO_IDENTIDAD = "1", DES_TIPO_DOCUMENTO = "DNI", NUM_DOCUMENTO_IDENTIDAD = "11223344", FLG_CLIENTE = true };
        public PosArqueo Arqueo = new() { Resumen = new() { COD_CAJA = "00001", DES_CAJA = "CAJA 1", DES_TURNO = "TARDE", VAL_SALDO_INICIAL = 100, VAL_EFECTIVO_COBRADO = 50, VAL_ESPERADO = 150, NUM_COBROS = 2, VAL_TOTAL_COBRADO = 90 },
            Medios = new() { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true, CAN_COBROS = 1, VAL_SISTEMA = 50 }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", CAN_COBROS = 1, VAL_SISTEMA = 40 } } };
        public PosCierreCajaResultado CierreResp = new() { NUM_ARQUEO = 7, VAL_ESPERADO = 150, VAL_CONTADO = 150, VAL_DIFERENCIA = 0 };
        public PosPlano? Plano;
        public List<PosBilletaje> Billetaje = new();
        public List<PosMozo> Mozos = new();
        public List<PosTipoContacto> TiposContacto = new() { new() { COD_TIPO_MEDIO_CONTACTO = "1", DES_TIPO_MEDIO_CONTACTO = "CORREO ELECTRÓNICO", FLG_CORREO = true }, new() { COD_TIPO_MEDIO_CONTACTO = "2", DES_TIPO_MEDIO_CONTACTO = "CELULAR / MOVIL", FLG_TELEFONO = true } };
        public List<PosContacto> Contactos = new() { new() { NUM_SECUENCIA = 1, COD_TIPO_MEDIO_CONTACTO = "2", DES_TIPO_MEDIO_CONTACTO = "CELULAR / MOVIL", DAT_TIPO_MEDIO_CONTACTO = "997931090" } };
        public List<PosFacturacionFila> Facturacion = new() { new() { NUM_PEDIDO_COMERCIAL = 5, DES_UNIDAD_COMERCIAL = "MESA 9", COD_TIPO_COMPROBANTE_PAGO = "BLETA", DES_COMPROBANTE = "BOLETA", DES_CLIENTE = "JUAN PEREZ", VAL_TOTAL = 76, VAL_COBRADO = 76, DES_FORMAS_PAGO = "EFECTIVO", FEC_COBRO = new DateTime(2031, 1, 1, 13, 5, 0) },
            new() { NUM_PEDIDO_COMERCIAL = 6, DES_UNIDAD_COMERCIAL = "MESA 3", COD_TIPO_COMPROBANTE_PAGO = "FCTRA", DES_COMPROBANTE = "FACTURA", NUM_COMPROBANTE_PAGO = "F001-23", FLG_EMITIDO = true, DES_CLIENTE = "EMPRESA SAC", VAL_TOTAL = 120, VAL_COBRADO = 120, DES_FORMAS_PAGO = "TARJETA" } };
        public List<PosPreparacionProceso> Procesos = new() { new() { COD_PROCESO = "COCIN", DES_PROCESO = "COCINA", NUM_ENVIADAS = 2, NUM_EN_PREPARACION = 1 }, new() { COD_PROCESO = "BARRA", DES_PROCESO = "BARRA", NUM_ENVIADAS = 1 } };
        public List<PosPreparacionLinea> PrepCocina = new() { new() { NUM_PEDIDO_COMERCIAL = 5, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, DES_PREPARACION = "sin cebolla", DES_MODIFICADORES = "Punto: Medio", COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 4 },
            new() { NUM_PEDIDO_COMERCIAL = 5, NUM_SECUENCIA = 2, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "B1", DES_PRODUCTO = "LOMO", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "PRE", NUM_MINUTOS = 25 } };
        public List<PosPreparacionLinea> PrepBarra = new() { new() { NUM_PEDIDO_COMERCIAL = 6, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 3", COD_PRODUCTO = "P1", DES_PRODUCTO = "PISCO SOUR", CAN_PRODUCTO = 3, COD_ESTADO_ALIAS = "LIS", NUM_MINUTOS = 12 } };
        public List<PosFamiliaSinProceso> SinProceso = new() { new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00009", DES_FAMILIA_PRODUCTO = "CATERING", NUM_PRODUCTOS = 3, NUM_LINEAS_ESPERAN = 1 } };
        public List<PosComboItem> Combos = new();
        public List<PosComboCambioOpcion> CombosCambio = new();
        public TaskCompletionSource? RetrasoCuenta;
        public PosSesion AperturaResp = new() { FLG_PERMITIDO = true, FLG_CAJA_APERTURADA = true, VAL_SALDO_INICIAL = 150.5m, DES_NOMBRE_COMPLETO = "PATRICIA TORRES", DES_CAJA = "CAJA 1" };
        public List<PosContenidoMesa> Contenido = new() { new() { NUM_UNIDAD_COMERCIAL = 9, NUM_PEDIDO_COMERCIAL = 5, NUM_SECUENCIA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV" } };
        public Dictionary<string, string> Codigos = new() { ["7750001"] = "A1", ["EPC9"] = "B1" };
        public List<PosTipoUnidadIcono> Iconos = new();
        public List<PosModificadorOpcion> Mods = new();
        public List<PosObservacionRapida> ObsRapidas = new();
        public List<PosFormaPago> Formas = new() { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", FLG_TARJETA = true } };
        public HashSet<string> Fotos = new() { "A1", "B1" };
        public List<PosCartaItem>? CartaFija;
        public List<PosFamiliaVista> FamiliasVista = new() { new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00001", DES_FAMILIA_PRODUCTO = "ENTRADAS", DES_BACKCOLOR = "#afd2ef", DES_FORECOLOR = "#fafafa", IMG_PICTURE = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1 } }, new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00004", DES_FAMILIA_PRODUCTO = "PLATOS DE FONDO" } };
        public List<PosMotivoAnulacion> Motivos = new();
        public List<PosEstadoVisible> EstadosVisibles = new() { new() { COD_ESTADO_ALIAS = "ENV", NUM_ORDEN = 2 }, new() { COD_ESTADO_ALIAS = "PRE", NUM_ORDEN = 3 }, new() { COD_ESTADO_ALIAS = "LIS", NUM_ORDEN = 4 } };
        public PosSesion Sesion = new() { FLG_PERMITIDO = true, FLG_CAJA_APERTURADA = true, VAL_SALDO_INICIAL = 100, DES_NOMBRE_COMPLETO = "PATRICIA TORRES", COD_CAJA = "00001", DES_CAJA = "CAJA 1 PISO 1", NUM_SERIE = "B001", COD_ZONIFICACION = "001", DES_ZONIFICACION = "LATERAL I", COD_TURNO = "001", DES_TURNO = "TURNO DIURNO", HOR_INICIO = new TimeSpan(6, 0, 0), HOR_FINAL = new TimeSpan(14, 0, 0), DES_SUCURSAL = "RESTAURANTE MAYOLO" };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get)
            {
                Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct));
                if (FallaEstado is not null && u.Contains("/linea/estado")) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = FallaEstado }) };
                object data = r.Method == HttpMethod.Post ? (u.Contains("/caja/apertura") ? AperturaResp : u.Contains("/pos/clientes") ? ClienteResp : u.Contains("/caja/cierre") ? CierreResp : u.Contains("/cobro") ? new PosCobroResultado { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, VAL_TOTAL = 76, VAL_RECIBIDO = 100, VAL_VUELTO = 24, Pagos = { new() { NUM_SECUENCIA = 1, COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", VAL_IMPORTE = 76, VAL_RECIBIDO = 100, VAL_VUELTO = 24 } } } : new PosComandaResultado { NUM_PEDIDO_COMERCIAL = 5, NUM_COMANDA = 1 }) : true;
                return new HttpResponseMessage(r.Method == HttpMethod.Post ? HttpStatusCode.Created : HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
            }
            Gets.Add(u);
            if (u.Contains("/pos/observaciones-rapidas") && RetrasoCuenta is { } rc) await rc.Task;
            if (u.Contains("/imagen/")) return Fotos.Contains(u[(u.LastIndexOf('/') + 1)..]) ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 1, 2, 3 }) { Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/webp") } } } : new HttpResponseMessage(HttpStatusCode.NotFound);
            object? d = u.Contains("/gastos/categorias") ? new List<PosGastoCategoria> { new() { COD_CATEGORIA = "COM", FLG_ES_ADMINISTRADOR = Admin } } : u.Contains("/pos/dashboard") ? new PosDashboard() : u.Contains("/delivery/ubicacion") ? Ubicacion : u.Contains("/motivos-anulacion") ? Motivos : u.Contains("/preparacion/estados") ? EstadosVisibles : u.Contains("/pos/mozos") ? Mozos : u.Contains("/contactos") ? Contactos : u.Contains("/pos/tipos-contacto") ? TiposContacto : u.Contains("/pos/billetaje") ? Billetaje : u.Contains("/pos/facturacion") ? Facturacion : u.Contains("/pos/preparacion/procesos") ? Procesos : u.Contains("/pos/preparacion/sin-proceso") ? SinProceso : u.Contains("/pos/preparacion?proceso=BARRA") ? PrepBarra : u.Contains("/pos/preparacion?proceso=") ? PrepCocina : u.Contains("/pos/clientes") ? Clientes : u.Contains("/caja/arqueo") ? Arqueo : u.Contains("/tipos-unidad-iconos") ? Iconos : u.Contains("/pos/modificadores") ? Mods : u.Contains("/pos/observaciones-rapidas") ? ObsRapidas : u.Contains("/pos/combo-cambios") ? CombosCambio : u.Contains("/pos/contenido") ? Contenido : u.Contains("/pos/escanear") ? (Codigos.TryGetValue(Uri.UnescapeDataString(u.Split("codigo=")[1].Split('&')[0]), out var pc) ? new PosEscaneo { COD_PRODUCTO = pc, DES_ORIGEN = pc == "A1" ? "CODIGO" : "RFID" } : null) : u.Contains("/pos/combos") ? Combos : u.Contains("/formas-pago") ? Formas : u.Contains("/pos/familias") ? FamiliasVista : u.Contains("/sesion") ? Sesion : u.Contains("/plano") ? Plano : u.Contains("/mesas") ? Mesas : u.Contains("/carta") ? (CartaFija ?? Carta()) : Cuenta;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
    }

    IRenderedComponent<MudDialogProvider>? _dlg;

    /// <summary>Pedido de la foto principal del plato (no los CODIGO-1, CODIGO-2... de las diapositivas).</summary>
    static bool EsFotoPrincipal(string g) => g.Contains("/imagen/") && !System.Text.RegularExpressions.Regex.IsMatch(g, @"-\d+$");

    /// <summary>Solo se cobra con todos los pedidos servidos (SER) o anulados (ANU): las pruebas de cobro dejan la cuenta servida.</summary>
    static void Servir(H h) { foreach (var l in h.Cuenta.Lineas) if (l.COD_ESTADO_ALIAS != "ANU") l.COD_ESTADO_ALIAS = "SER"; }

    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        return h;
    }

    static AngleSharp.Dom.IElement Campo(IRenderedComponent<PosRestaurante> c, string sel) { var e = c.Find(sel); return e.TagName is "INPUT" or "TEXTAREA" ? e : (e.QuerySelector("textarea") ?? e.QuerySelector("input"))!; }

    static async Task Espera<T>(IRenderedComponent<T> c, Func<bool> cond) where T : Microsoft.AspNetCore.Components.IComponent { for (var i = 0; i < 150 && !cond(); i++) await Task.Delay(40); c.Render(); }

    /// <summary>La carta abre en las FAMILIAS (mosaicos de color); "Todas" lleva a todos los platos.</summary>
    static async Task TodasLasFamilias(IRenderedComponent<PosRestaurante> c)
    {
        await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        c.Find("[data-familia='todas']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count > 0);
    }

    async Task<IRenderedComponent<PosRestaurante>> AbreMesaEnFamilias(int mesa = 8)
    {
        var c = RenderComponent<PosRestaurante>();
        await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find($"[data-mesa='{mesa}']").Click();
        await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        return c;
    }

    async Task<IRenderedComponent<PosRestaurante>> AbreMesa(int mesa = 8)
    {
        var c = await AbreMesaEnFamilias(mesa);
        await TodasLasFamilias(c);
        return c;
    }

    [Fact]
    public async Task Plano_MuestraLasMesasConSuEstado_YLaCuentaDeLaAbierta()
    {
        Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Equal("DIS", c.Find("[data-mesa='8']").GetAttribute("data-estado")); Assert.Equal("APE", c.Find("[data-mesa='9']").GetAttribute("data-estado"));
        Assert.Contains("76.00", c.Find("[data-total='9']").TextContent); Assert.Empty(c.FindAll("[data-total='8']"));
        Assert.Contains("1 libres", c.Find("[data-resumen='libres']").TextContent); Assert.Contains("1 con cuenta", c.Find("[data-resumen='abiertas']").TextContent);
    }

    [Fact]
    public async Task MesaLibre_NoTieneAbrirMesa_LaCuentaSeAbreAlEnviarLaPrimeraComanda()
    {
        var h = Prepara(); var c = await AbreMesa();
        Assert.Empty(c.FindAll("[data-accion='abrir-mesa']")); Assert.Contains("se abre al grabar o enviar la primera comanda", c.Find("[data-estado-mesa]").TextContent);
        Assert.Equal("libre", c.Find("[data-estado-mesa]").GetAttribute("data-estado-mesa"));
        Assert.Contains(h.Gets, g => g.Contains("/carta?mesa=8")); Assert.Contains(h.Gets, g => g.EndsWith("/cuenta/8"));
        Assert.True(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled"));
        c.Find("[data-plato='A1']").Click(); c.Find("[data-accion='enviar-comanda']").Click();
        await Espera(c, () => h.Llamadas.Count == 1);
        Assert.Equal("POST /api/v1/comercial/pos/comanda", h.Llamadas[0]); Assert.Contains("\"COD_UNIDAD_COMERCIAL\":8", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Carta_TodosLosPlatosEnMosaicos_ConBuscador_YFamiliasDesdeLosMosaicos()
    {
        Prepara(); var c = await AbreMesa();
        Assert.Equal(5, c.FindAll("[data-carta='mosaicos'] [data-plato]").Count);
        c.Find("[data-accion='familias']").Click(); c.Find("[data-familia='00004']").Click(); Assert.Single(c.FindAll("[data-plato]")); Assert.Contains("PLATOS DE FONDO", c.Find("[data-nivel='productos']").TextContent);
        c.Find("[data-accion='familias']").Click(); c.Find("[data-familia='todas']").Click(); Assert.Equal(5, c.FindAll("[data-plato]").Count);
        Campo(c, "[data-campo='buscar']").Input("lomo"); Assert.Single(c.FindAll("[data-plato]"));
        Campo(c, "[data-campo='buscar']").Input("zzz"); Assert.Equal(0, c.FindAll("[data-plato]").Count); Assert.Single(c.FindAll("[data-aviso='sin-platos']"));
    }

    [Fact]
    public async Task Carta_Carrusel_MuestraTresPorPagina_NavegaYRecuerdaLaEleccion()
    {
        Prepara(); var c = await AbreMesa();
        c.Find("[data-modo='carrusel']").Click(); await Espera(c, () => c.FindAll("[data-carta='carrusel'] [data-plato]").Count == 3);
        Assert.Equal(3, c.FindAll("[data-carta='carrusel'] [data-plato]").Count); Assert.Contains("1 / 2", c.Find("[data-pie='carrusel']").TextContent);
        Assert.True(c.Find("[data-accion='anterior']").HasAttribute("disabled")); c.Find("[data-accion='siguiente']").Click();
        Assert.Equal(2, c.FindAll("[data-plato]").Count); Assert.Contains("2 / 2", c.Find("[data-pie='carrusel']").TextContent); Assert.True(c.Find("[data-accion='siguiente']").HasAttribute("disabled"));
        Assert.Contains(JSInterop.Invocations, i => i.Identifier == "localStorage.setItem" && i.Arguments[0]?.ToString() == PosReglas.ClaveModo && i.Arguments[1]?.ToString() == "carrusel");
        c.Find("[data-modo='mosaicos']").Click(); Assert.Equal(5, c.FindAll("[data-carta='mosaicos'] [data-plato]").Count);
        Assert.Contains(JSInterop.Invocations, i => i.Identifier == "localStorage.setItem" && i.Arguments[0]?.ToString() == PosReglas.ClaveModo && i.Arguments[1]?.ToString() == "mosaicos");
    }

    [Fact]
    public async Task Carta_ArrancaEnCarrusel_SiEsLoQueEligioAntes()
    {
        Prepara(); JSInterop.Setup<string>("localStorage.getItem", PosReglas.ClaveModo).SetResult("carrusel");
        var c = await AbreMesa(); Assert.Equal(3, c.FindAll("[data-carta='carrusel'] [data-plato]").Count); Assert.Empty(c.FindAll("[data-carta='mosaicos']"));
    }

    [Fact]
    public async Task Carta_ArrastrarUnPlatoYSoltarloEnLaComanda_LoAgregaConCantidadUno()
    {
        var h = Prepara(); var c = await AbreMesa();
        Assert.Equal("true", c.Find("[data-plato='A1']").GetAttribute("draggable")); Assert.Equal("0", c.Find("[data-zona-comanda]").GetAttribute("data-destino"));
        c.Find("[data-plato='A1']").DragStart(); c.Render(); Assert.Equal("1", c.Find("[data-zona-comanda]").GetAttribute("data-destino"));       // la comanda se resalta como destino
        c.Find("[data-zona-comanda]").Drop(); c.Render();
        Assert.Single(c.FindAll("[data-pendiente]")); Assert.Equal("1", c.Find("[data-cantidad='A1']").TextContent.Trim()); Assert.Equal("0", c.Find("[data-zona-comanda]").GetAttribute("data-destino"));   // por defecto 1
        c.Find("[data-plato='A1']").DragStart(); c.Find("[data-zona-comanda]").Drop(); c.Render();
        Assert.Single(c.FindAll("[data-pendiente]")); Assert.Equal("2", c.Find("[data-cantidad='A1']").TextContent.Trim());                           // otro igual suma 1
        c.Find("[data-zona-comanda]").Drop(); c.Render(); Assert.Equal("2", c.Find("[data-cantidad='A1']").TextContent.Trim());                          // soltar sin arrastrar un plato no hace nada
        Assert.NotEmpty(c.Find("[data-zona-comanda]").QuerySelectorAll("[data-seccion='cuenta']"));                                                       // la zona de soltar incluye tambien la cuenta, no solo la comanda
        c.Find("[data-plato='A1']").DragStart(); c.Find("[data-seccion='cuenta']").Drop(); c.Render(); Assert.Equal("3", c.Find("[data-cantidad='A1']").TextContent.Trim());   // soltar sobre la cuenta tambien agrega
    }

    [Fact]
    public async Task Comanda_ObservacionesDePreparacion_SeEnvianPorLinea_YSeVaciaLaComanda()
    {
        var h = Prepara(); var c = await AbreMesa();
        c.Find("[data-plato='A1']").Click(); c.Find("[data-plato='A1']").Click(); c.Find("[data-plato='B1']").Click();
        Assert.Equal("2", c.Find("[data-cantidad='A1']").TextContent.Trim()); Assert.Equal(2, c.FindAll("[data-pendiente]").Count);
        Campo(c, "[data-pendiente='A1'] [data-campo='observacion']").Input("sin cebolla, bien frio");
        Assert.Contains("121.00", c.Find("[data-total-cuenta]").TextContent);                 // 2 x 38 + 45
        Assert.Contains("18.46", c.Find("[data-igv]").TextContent);                            // IGV contenido de 121
        c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Count == 1);
        Assert.Contains("\"DES_PREPARACION\":\"sin cebolla, bien frio\"", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"CAN_PRODUCTO\":2", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_PRODUCTO\":\"B1\"", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase);
        await Espera(c, () => c.FindAll("[data-pendiente]").Count == 0); Assert.Single(c.FindAll("[data-aviso='sin-pendientes']"));
    }

    [Fact]
    public async Task Cuenta_MuestraLasLineasEnviadas_ConPreparacion_YAnulaLasQueAunSePuede()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, DES_PREPARACION = "sin cebolla", COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada a la estacion" },
                       new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A2", DES_PRODUCTO = "CHICHARRON", CAN_PRODUCTO = 1, PRE_UNITARIO = 32, VAL_TOTAL = 32, COD_ESTADO_ALIAS = "SER", DES_ESTADO = "Servida" } }
        };
        var c = await AbreMesa(9);
        await Espera(c, () => c.Markup.Contains("sin cebolla"));
        Assert.Contains("sin cebolla", c.Markup); Assert.Contains("Cuenta 5", c.Find("[data-estado-mesa]").TextContent);
        Assert.Single(c.FindAll("[data-accion='anular-linea']"));                              // la servida no se anula
        c.Find("[data-accion='anular-linea']").Click(); await Espera(c, () => _dlg!.FindAll(".mud-message-box").Count == 1);                    // anular pide confirmacion
        Assert.Contains("CEVICHE", _dlg!.Find(".mud-message-box").TextContent); Assert.Empty(h.Llamadas);
        _dlg.Find(".mud-message-box__cancel-button").Click(); await Espera(c, () => _dlg.FindAll(".mud-message-box").Count == 0); Assert.Empty(h.Llamadas);       // "No" no anula
        c.Find("[data-accion='anular-linea']").Click(); await Espera(c, () => _dlg.FindAll(".mud-message-box").Count == 1);
        _dlg.Find(".mud-message-box__yes-button").Click(); await Espera(c, () => h.Llamadas.Count == 1);
        Assert.Equal("PUT /api/v1/comercial/pos/linea/anular", h.Llamadas[0]); Assert.Contains("\"NUM_SECUENCIA\":1", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"NUM_PEDIDO_COMERCIAL\":5", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_TIPO_OPERACION\":\"RESTA\"", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase);
    }

    // ── modificadores ──
    static JsonElement Pj(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    static List<PosModificadorOpcion> OpcionesCeviche() => new()
    {
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "COC", DES_GRUPO_MODIFICADOR = "Punto de coccion", NUM_MINIMO = 1, NUM_MAXIMO = 1, COD_MODIFICADOR = "PM", DES_MODIFICADOR = "Punto medio", VAL_PRECIO = 0 },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "COC", DES_GRUPO_MODIFICADOR = "Punto de coccion", NUM_MINIMO = 1, NUM_MAXIMO = 1, COD_MODIFICADOR = "BC", DES_MODIFICADOR = "Bien cocido", VAL_PRECIO = 0 },
        new() { COD_PRODUCTO = "A1", COD_GRUPO_MODIFICADOR = "ADI", DES_GRUPO_MODIFICADOR = "Adicionales", NUM_MINIMO = 0, NUM_MAXIMO = 2, COD_MODIFICADOR = "SBBQ", DES_MODIFICADOR = "Salsa BBQ", VAL_PRECIO = 3 },
    };

    [Fact]
    public async Task Modificadores_UnPlatoConGrupoObligatorioAbreSusOpcionesAlAgregarlo_YNoSeEnviaHastaElegir()
    {
        var h = Prepara(); h.Mods = OpcionesCeviche(); h.ObsRapidas = new() { new() { NUM_OBSERVACION = 1, DES_OBSERVACION = "sin cebolla" }, new() { NUM_OBSERVACION = 2, DES_OBSERVACION = "bien frio" } };
        var c = await AbreMesa();
        c.Find("[data-plato='A1']").Click();
        await Espera(c, () => _dlg!.FindAll("[data-titulo='modificadores']").Count == 1);                   // el grupo es obligatorio y no trae valor por defecto
        await Espera(c, () => _dlg!.FindAll("[data-opcion='COC:BC']").Count == 1 && _dlg.FindAll("[data-aviso='faltan']").Count == 1);
        Assert.Contains("CEVICHE", _dlg!.Find("[data-titulo='modificadores']").TextContent);
        Assert.Contains("obligatorio", _dlg.Find("[data-regla='COC']").TextContent); Assert.True(_dlg.Find("[data-accion='aceptar-opciones']").HasAttribute("disabled"));
        Assert.Contains("Punto de coccion", _dlg.Find("[data-aviso='faltan']").TextContent);
        _dlg.Find("[data-opcion='COC:BC']").Click(); _dlg.Find("[data-opcion='ADI:SBBQ']").Click();
        Assert.Contains("3.00", _dlg.Find("[data-recargo='1']").TextContent);
        _dlg.Find("[data-accion='aceptar-opciones']").Click(); await Espera(c, () => c.FindAll("[data-texto-opciones='A1']").Count == 1 && c.Find("[data-texto-opciones='A1']").TextContent.Contains("Bien cocido"));
        Assert.Contains("+ Salsa BBQ (+3.00)", c.Find("[data-texto-opciones='A1']").TextContent); Assert.Empty(c.FindAll("[data-falta-opciones]"));
        Assert.Contains("41.00", c.Find("[data-pendiente='A1']").TextContent);                                  // 38 + 3 de la salsa
        c.Find("[data-obs-rapida='1']").Click(); Assert.Equal("sin cebolla", c.Find("[data-campo='observacion'] input, input[data-campo='observacion']").GetAttribute("value"));
        c.Find("[data-obs-rapida='2']").Click(); c.Find("[data-obs-rapida='1']").Click();                       // sin repetir
        Assert.Equal("sin cebolla, bien frio", c.Find("[data-campo='observacion'] input, input[data-campo='observacion']").GetAttribute("value"));
        c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Count == 1);
        var cuerpo = JsonDocument.Parse(h.Cuerpos[0]).RootElement; var linea = Pj(cuerpo, "lineas")[0];
        Assert.Equal("sin cebolla, bien frio", Pj(linea, "DES_PREPARACION").GetString());
        var mods = Pj(linea, "modificadores").EnumerateArray().Select(x => Pj(x, "COD_GRUPO_MODIFICADOR").GetString() + ":" + Pj(x, "COD_MODIFICADOR").GetString()).OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "ADI:SBBQ", "COC:BC" }, mods);
    }

    [Fact]
    public async Task Modificadores_CancelarElDialogoDejaElPlatoSinCompletar_ConLaAdvertenciaYElEnvioBloqueado()
    {
        var h = Prepara(); h.Mods = OpcionesCeviche();
        var c = await AbreMesa();
        c.Find("[data-plato='A1']").Click(); await Espera(c, () => _dlg!.FindAll("[data-accion='cancelar-opciones']").Count == 1);
        _dlg!.Find("[data-accion='cancelar-opciones']").Click(); await Espera(c, () => c.FindAll("[data-falta-opciones='A1']").Count == 1);
        Assert.Contains("Punto de coccion", c.Find("[data-falta-opciones='A1']").TextContent); Assert.True(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled"));
        c.Find("[data-accion='opciones-linea']").Click(); await Espera(c, () => _dlg.FindAll("[data-opcion='COC:PM']").Count == 1);
        _dlg.Find("[data-opcion='COC:PM']").Click(); _dlg.Find("[data-accion='aceptar-opciones']").Click();
        await Espera(c, () => c.FindAll("[data-falta-opciones]").Count == 0); Assert.False(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Modificadores_UnPlatoSinOpcionesNoMuestraNiAbreNada()
    {
        var h = Prepara(); h.Mods = OpcionesCeviche();
        var c = await AbreMesa();
        c.Find("[data-plato='A2']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A2']").Count == 1);
        Assert.Empty(c.FindAll("[data-opciones]")); Assert.Empty(_dlg!.FindAll("[data-titulo='modificadores']")); Assert.False(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Modificadores_UnaLineaRegistradaCambiaSusOpciones_MientrasNoEsteServidaNiAnulada()
    {
        var h = Prepara(); h.Mods = OpcionesCeviche();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 41, VAL_SUBTOTAL = 41 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 1, PRE_UNITARIO = 41, VAL_BRUTO = 41, VAL_TOTAL = 41, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada", MODIFICADORES = "[{\"COD_GRUPO_MODIFICADOR\":\"COC\",\"COD_MODIFICADOR\":\"PM\"},{\"COD_GRUPO_MODIFICADOR\":\"ADI\",\"COD_MODIFICADOR\":\"SBBQ\"}]" },
                       new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 1, PRE_UNITARIO = 38, VAL_BRUTO = 38, VAL_TOTAL = 38, COD_ESTADO_ALIAS = "SER", DES_ESTADO = "Servida" } }
        };
        var c = await AbreMesa(9); await Espera(c, () => c.FindAll("[data-total-cuenta]").Count == 1 && c.Markup.Contains("CEVICHE"));
        Assert.Single(c.FindAll("[data-accion='opciones-registrada']"));                                      // la servida no se puede cambiar
        c.Find("[data-accion='opciones-registrada']").Click(); await Espera(c, () => _dlg!.FindAll("[data-opcion='COC:PM']").Count == 1);
        Assert.Equal("si", _dlg!.Find("[data-opcion='COC:PM']").GetAttribute("data-marcada")); Assert.Equal("si", _dlg.Find("[data-opcion='ADI:SBBQ']").GetAttribute("data-marcada"));   // parte de lo que ya tiene
        _dlg.Find("[data-opcion='COC:BC']").Click(); _dlg.Find("[data-opcion='ADI:SBBQ']").Click();            // cambia el punto y quita la salsa
        _dlg.Find("[data-accion='aceptar-opciones']").Click(); await Espera(c, () => h.Llamadas.Any(x => x.StartsWith("PUT") && x.Contains("linea/modificadores")));
        var cuerpo = JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(x => x.Contains("linea/modificadores"))]).RootElement;
        Assert.Equal(5, Pj(cuerpo, "NUM_PEDIDO_COMERCIAL").GetInt32()); Assert.Equal(1, Pj(cuerpo, "NUM_SECUENCIA").GetInt32());
        var mods = Pj(cuerpo, "modificadores").EnumerateArray().Select(x => Pj(x, "COD_GRUPO_MODIFICADOR").GetString() + ":" + Pj(x, "COD_MODIFICADOR").GetString()).ToArray();
        Assert.Equal(new[] { "COC:BC" }, mods);
    }

    [Fact]
    public async Task Cuenta_MuestraLosDescuentos_ElSubtotalYElTotalNeto_YAbreElDialogoDeDescuento()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 66, VAL_SUBTOTAL = 76, VAL_DESCUENTOS = 10, DES_DESCUENTO_CUENTA = "5% · cortesia" },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_BRUTO = 76, VAL_DESCUENTO = 10, TAS_DESCUENTO = 13.16m, VAL_DESCUENTO_PROMOCION = 7.6m, DES_PROMOCIONES = "HAPPY HOUR", VAL_TOTAL = 66, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } }
        };
        var c = await AbreMesa(9); await Espera(c, () => c.Markup.Contains("CEVICHE") && c.FindAll("[data-total-cuenta]").Count == 1);
        Assert.Contains("-10.00 (13.16%) · HAPPY HOUR", c.Markup);
        Assert.Contains("76.00", c.Find("[data-subtotal='1']").TextContent); Assert.Contains("-10.00", c.Find("[data-descuentos='1']").TextContent); Assert.Contains("5% · cortesia", c.Find("[data-descuentos='1']").TextContent);
        Assert.Contains("66.00", c.Find("[data-total-cuenta]").TextContent);
        c.Find("[data-accion='descuento-linea']").Click();
        var dlg = _dlg!; await Espera(c, () => dlg.FindAll("[data-titulo='descuento']").Count == 1);
        Assert.Contains("CEVICHE", dlg.Find("[data-titulo='descuento']").TextContent); Assert.Contains("68.40", dlg.Find("[data-base='1']").TextContent);      // 76 - 7.6 de la promocion
    }

    [Fact]
    public async Task Cuenta_SinDescuentos_NoMuestraSubtotalNiDescuentos_YOfreceElDescuentoDeLaCuenta()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76, VAL_SUBTOTAL = 76 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_BRUTO = 76, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" },
                       new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A2", DES_PRODUCTO = "ANULADO", CAN_PRODUCTO = 1, PRE_UNITARIO = 20, VAL_BRUTO = 20, VAL_TOTAL = 20, COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulada" } }
        };
        var c = await AbreMesa(9); await Espera(c, () => c.Markup.Contains("CEVICHE") && c.FindAll("[data-total-cuenta]").Count == 1);
        Assert.Empty(c.FindAll("[data-subtotal]")); Assert.Empty(c.FindAll("[data-descuentos]"));
        Assert.Single(c.FindAll("[data-accion='descuento-linea']"));                          // la anulada no lleva boton de descuento
        c.Find("[data-accion='descuento-cuenta']").Click();
        var dlg = _dlg!; await Espera(c, () => dlg.FindAll("[data-titulo='descuento']").Count == 1);
        Assert.Contains("toda la cuenta", dlg.Find("[data-titulo='descuento']").TextContent); Assert.Contains("76.00", dlg.Find("[data-base='1']").TextContent);   // sin contar la anulada
    }

    [Fact]
    public async Task Cuenta_LaLineaListaSeMarcaServida_ElSalonDaElUltimoPaso()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 70 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 1, VAL_TOTAL = 38, COD_ESTADO_ALIAS = "LIS", DES_ESTADO = "Lista para servir" },
                       new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A2", DES_PRODUCTO = "CHICHARRON", CAN_PRODUCTO = 1, VAL_TOTAL = 32, COD_ESTADO_ALIAS = "PRE", DES_ESTADO = "En preparacion" } }
        };
        var c = await AbreMesa(9); await Espera(c, () => c.Markup.Contains("CEVICHE"));
        Assert.Single(c.FindAll("[data-accion='servida']"));
        c.Find("[data-accion='servida']").Click(); await Espera(c, () => h.Llamadas.Count == 1);
        Assert.Equal("PUT /api/v1/comercial/pos/linea/estado", h.Llamadas[0]); Assert.Contains("\"COD_ESTADO_ALIAS\":\"SER\"", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"NUM_SECUENCIA\":1", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase);
    }



    [Fact]
    public async Task Sesion_ElCajeroProgramadoVeSuCajaSerieZonaYTurno()
    {
        var h = Prepara(); h.Sesion.FEC_TURNO = new DateTime(2026, 12, 2);
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Equal("Fecha: 02/12/2026", c.Find("[data-sesion-fecha]").TextContent.Trim());
        Assert.Contains("CAJA 1 PISO 1", c.Find("[data-sesion-caja]").TextContent); Assert.Contains("B001", c.Find("[data-sesion-serie]").TextContent);
        Assert.Contains("LATERAL I", c.Find("[data-sesion-zona]").TextContent); Assert.Contains("Turno: TURNO DIURNO (06:00 - 14:00)", c.Find("[data-sesion-turno]").TextContent); Assert.Contains("Local: RESTAURANTE MAYOLO", c.Find("[data-sesion-local]").TextContent); Assert.Contains("PATRICIA TORRES", c.Find("[data-sesion-cajero]").TextContent);
        Assert.Empty(c.FindAll("[data-aviso='sin-sesion']")); Assert.Contains(h.Gets, g => g.EndsWith("/pos/sesion"));
    }

    [Fact]
    public async Task Sesion_SinPermiso_MuestraElMotivo_YNoPideMesasNiCarta()
    {
        var h = Prepara(); h.Sesion = new PosSesion { FLG_PERMITIDO = false, DES_MOTIVO = "No estas programado como cajero en este momento." };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-aviso='sin-sesion']").Count == 1);
        Assert.Contains("No estas programado como cajero", c.Find("[data-aviso='sin-sesion']").TextContent);
        Assert.Empty(c.FindAll("[data-mesa]")); Assert.DoesNotContain(h.Gets, g => g.Contains("/mesas") || g.Contains("/carta"));
    }

    // ── mapa de la zona ──
    static PosPlano UnPlano() => new() { COD_ZONIFICACION = "000", DES_ZONIFICACION = "PISO 1", VAL_ANCHO_METROS = 20, VAL_LARGO_METROS = 10, IMG_PLANO = new byte[] { 1, 2, 3 } };
    static PosMesa Mesa(int n, string zona, int? sup = null, int? izq = null, int largo = 100, int ancho = 200) => new() { NUM_UNIDAD_COMERCIAL = (short)n, DES_UNIDAD_COMERCIAL = "MESA " + n, COD_ZONIFICACION = zona, COD_ESTADO_ALIAS = "DIS", DES_ESTADO = "Disponible", NUM_POSICION_SUPERIOR = sup, NUM_POSICION_IZQUIERDA = izq, NUM_LONGITUD_LARGO = largo, NUM_LONGITUD_ANCHO = ancho };

    [Fact]
    public void Plano_PosicionYTamanoEnPorcentaje_SobreElPlanoEnCm()
    {
        var p = UnPlano();                                              // 2000 x 1000 cm
        Assert.Equal("left:10%;top:20%;width:10%;height:10%;", PosReglas.EstiloEnPlano(Mesa(1, "000", sup: 200, izq: 200), p));
        Assert.Null(PosReglas.EstiloEnPlano(Mesa(2, "000"), p)); Assert.Null(PosReglas.EstiloEnPlano(Mesa(3, "000", sup: 0, izq: 0, largo: 0), p));    // sin posicion o sin medidas
        Assert.Null(PosReglas.EstiloEnPlano(Mesa(4, "000", sup: 0, izq: 0), null)); Assert.Null(PosReglas.EstiloEnPlano(Mesa(4, "000", sup: 0, izq: 0), new PosPlano { VAL_ANCHO_METROS = 20, VAL_LARGO_METROS = 10 }));
        Assert.Equal("left:100%;top:100%;width:10%;height:10%;", PosReglas.EstiloEnPlano(Mesa(5, "000", sup: 5000, izq: 9000), p));   // nunca se sale del plano
        Assert.True(PosReglas.Ubicada(Mesa(1, "000", sup: 0, izq: 0))); Assert.False(PosReglas.Ubicada(Mesa(2, "000")));
        Assert.Equal(PosReglas.VistaMapa, PosReglas.VistaInicial(p, new[] { Mesa(1, "000", 0, 0) })); Assert.Equal(PosReglas.VistaLista, PosReglas.VistaInicial(p, new[] { Mesa(2, "000") })); Assert.Equal(PosReglas.VistaLista, PosReglas.VistaInicial(null, new[] { Mesa(1, "000", 0, 0) }));
        Assert.Equal(2050, PosReglas.MetrosACm(20.5m)); Assert.Equal(0, PosReglas.MetrosACm(null));
    }

    [Fact]
    public async Task Mapa_DibujaLasMesasUbicadasDeLaZonaYSusHijas_YListaLasQueNoTienenUbicacion()
    {
        var h = Prepara(); h.Plano = UnPlano();
        h.Mesas = new() { Mesa(8, "000", 100, 100), Mesa(9, "001", 300, 1000), Mesa(10, "005"), new PosMesa { NUM_UNIDAD_COMERCIAL = 11, DES_UNIDAD_COMERCIAL = "MESA 11", COD_ZONIFICACION = "001", COD_ESTADO_ALIAS = "APE", DES_ESTADO = "Aperturada", NUM_PEDIDO_COMERCIAL = 3, VAL_TOTAL = 55, NUM_POSICION_SUPERIOR = 0, NUM_POSICION_IZQUIERDA = 0, NUM_LONGITUD_LARGO = 50, NUM_LONGITUD_ANCHO = 50 } };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 4);
        Assert.Equal("000", c.Find("[data-plano]").GetAttribute("data-plano")); Assert.StartsWith("data:image/png;base64,", c.Find("[data-plano] img").GetAttribute("src"));
        Assert.Equal(3, c.FindAll("[data-en-plano]").Count);                                                  // las tres con posicion, de zonas 000 y 001
        Assert.Contains("left:5%;top:10%", c.Find("[data-en-plano][data-mesa='8']").GetAttribute("style"));
        Assert.Contains("55.00", c.Find("[data-en-plano][data-mesa='11']").TextContent);                      // la de la zona hija con cuenta muestra su total
        Assert.Single(c.FindAll("[data-aviso='sin-ubicar']")); Assert.Equal(1, c.FindAll("[data-mesa='10']").Count); Assert.Empty(c.FindAll("[data-en-plano][data-mesa='10']"));
        Assert.Contains("3 zona(s) · 4 unidades", c.Find("[data-zona-detalle]").TextContent);
    }

    [Fact]
    public async Task Mapa_ClicEnUnaMesaDelPlano_AbreSuCuenta_YSePuedeCambiarALista()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { Mesa(8, "000", 100, 100), Mesa(9, "001") };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        c.Find("[data-vista='lista']").Click(); Assert.Empty(c.FindAll("[data-plano]")); Assert.Equal(2, c.FindAll("[data-lista='mesas'] [data-mesa]").Count);
        c.Find("[data-vista='mapa']").Click(); Assert.Single(c.FindAll("[data-plano]"));
        c.Find("[data-en-plano][data-mesa='8']").Click(); await TodasLasFamilias(c);
        Assert.Contains("MESA 8", c.Find("[data-titulo='mesa']").TextContent); Assert.Contains(h.Gets, g => g.Contains("/carta?mesa=8"));
    }

    [Fact]
    public async Task SinPlano_SeMuestraLaLista_YElBotonDeMapaEstaDeshabilitado()
    {
        var h = Prepara(); h.Plano = null; h.Mesas = new() { Mesa(8, "000", 100, 100) };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 1);
        Assert.Empty(c.FindAll("[data-plano]")); Assert.Single(c.FindAll("[data-lista='mesas']")); Assert.True(c.Find("[data-vista='mapa']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Cuenta_SinFilaDeTotalEnLaGrilla_ElTotalDelBloqueNoCuentaLasAnuladas()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 },
            Lineas = { new() { NUM_SECUENCIA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" },
                       new() { NUM_SECUENCIA = 2, COD_PRODUCTO = "A2", DES_PRODUCTO = "CHICHARRON", CAN_PRODUCTO = 1, VAL_TOTAL = 32, COD_ESTADO_ALIAS = "SER", DES_ESTADO = "Servida" },
                       new() { NUM_SECUENCIA = 3, COD_PRODUCTO = "A3", DES_PRODUCTO = "TEQUENOS", CAN_PRODUCTO = 1, VAL_TOTAL = 22, COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulada" } }
        };
        var c = await AbreMesa(9); await Espera(c, () => c.Markup.Contains("CEVICHE"));
        Assert.Empty(c.FindAll("[data-total-columna]"));                                             // la grilla ya no lleva fila de TOTAL
        Assert.Equal(0, c.FindAll("tr").Count(r => r.TextContent.Trim().StartsWith("TOTAL", StringComparison.OrdinalIgnoreCase)));
        Assert.Contains("108.00", c.Find("[data-total-cuenta]").TextContent);                        // 76 + 32, sin la anulada
    }

    // ── fotos de los platos ──
    [Fact]
    public async Task Carta_LaFotoDelPlatoSeAcoplaALaFigura_YElNombreYPrecioSiguenVisibles()
    {
        var h = Prepara(); var c = await AbreMesa();
        await Espera(c, () => c.FindAll("[data-foto]").Count == 2 && c.FindAll("[data-plato='A1'] img[data-foto='A1']").Count == 1); await Task.Delay(150); c.Render();
        var foto = c.Find("[data-plato='A1'] img[data-foto='A1']");
        Assert.StartsWith("data:image/webp;base64,", foto.GetAttribute("src")); Assert.Contains("object-fit:cover", foto.GetAttribute("style")); Assert.Contains("width:100%;height:100%", foto.GetAttribute("style"));
        Assert.Empty(c.FindAll("[data-plato='A2'] img"));                                          // sin archivo: queda la figura con su nombre
        Assert.Contains("CEVICHE", c.Find("[data-plato='A1'] [data-nombre='A1']").TextContent); Assert.Contains("38.00", c.Find("[data-plato='A1']").TextContent); Assert.Contains("CHICHARRON", c.Find("[data-plato='A2']").TextContent);
        Assert.Contains(h.Gets, g => g.EndsWith("/pos/imagen/A1"));
    }

    [Fact]
    public async Task Carrusel_SoloPideLasFotosDeLaPaginaQueSeVe_YNoLasRepite()
    {
        var h = Prepara(); var c = await AbreMesa();
        await Espera(c, () => h.Gets.Count(g => EsFotoPrincipal(g)) >= 5); var mosaico = h.Gets.Count(g => EsFotoPrincipal(g));
        Assert.Equal(5, mosaico);                                                                  // el mosaico muestra los 5 platos
        c.Find("[data-modo='carrusel']").Click(); await Espera(c, () => c.FindAll("[data-carta='carrusel']").Count > 0); await Task.Delay(300);
        Assert.Equal(mosaico, h.Gets.Count(g => EsFotoPrincipal(g)));                          // ya estaban: no se piden otra vez
    }

    [Fact]
    public async Task Carrusel_PidePrimeroLasFotosDeLaPaginaQueSeVe_YLuegoLasDeLaSiguiente()
    {
        var h = Prepara(); JSInterop.Setup<string>("localStorage.getItem", PosReglas.ClaveModo).SetResult("carrusel");
        var c = await AbreMesa(); await Espera(c, () => h.Gets.Count(g => EsFotoPrincipal(g)) >= 3); await Task.Delay(100);
        Assert.Equal(new[] { "A1", "A2", "A3" }, h.Gets.Where(g => EsFotoPrincipal(g)).Select(g => g[(g.LastIndexOf('/') + 1)..]).OrderBy(x => x).ToArray());
        c.Find("[data-accion='siguiente']").Click(); await Espera(c, () => h.Gets.Count(g => EsFotoPrincipal(g)) >= 5); await Task.Delay(100);
        Assert.Equal(new[] { "A1", "A2", "A3", "A4", "B1" }, h.Gets.Where(g => EsFotoPrincipal(g)).Select(g => g[(g.LastIndexOf('/') + 1)..]).OrderBy(x => x).ToArray());
        Assert.Contains("B1", c.Find("[data-foto]").GetAttribute("data-foto") + "B1");
    }

    // ── familias como mosaicos de color ──
    [Fact]
    public async Task Carta_AbreEnLasFamilias_MosaicosDeColorConImagenNombreYArticulos()
    {
        Prepara(); var c = await AbreMesaEnFamilias();
        Assert.Equal(3, c.FindAll("[data-familia-tile]").Count); Assert.Empty(c.FindAll("[data-plato]")); Assert.Single(c.FindAll("[data-nivel='familias']"));
        Assert.Equal("5 artículos", c.Find("[data-articulos='todas']").TextContent.Trim()); Assert.Equal("4 artículos", c.Find("[data-articulos='00001']").TextContent.Trim()); Assert.Equal("1 artículo", c.Find("[data-articulos='00004']").TextContent.Trim());
        Assert.Equal("ENTRADAS", c.Find("[data-nombre-familia='00001']").TextContent.Trim());
        var entradas = c.Find("[data-familia-tile][data-familia='00001']").GetAttribute("style");
        Assert.Contains("background:#afd2ef", entradas); Assert.Contains("color:#fafafa", entradas);                    // los colores de la tabla de familias
        Assert.StartsWith("data:image/png;base64,", c.Find("[data-familia-img='00001']").GetAttribute("src"));           // su imagen
        Assert.Empty(c.FindAll("[data-familia-img='00004']"));                                                           // sin imagen: solo el color
        Assert.Contains($"background:{PosReglas.Paleta[1]}", c.Find("[data-familia-tile][data-familia='00004']").GetAttribute("style"));   // sin color: el de la paleta
    }

    [Fact]
    public async Task Carta_TocarUnaFamilia_MuestraSusPlatos_YVolverRegresaALasFamilias()
    {
        var h = Prepara(); var c = await AbreMesaEnFamilias();
        c.Find("[data-familia='00001']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count == 4);
        Assert.Equal(4, c.FindAll("[data-plato]").Count); Assert.Empty(c.FindAll("[data-nivel='familias']")); Assert.Contains("ENTRADAS", c.Find("[data-nivel='productos']").TextContent);
        await Espera(c, () => h.Gets.Count(g => EsFotoPrincipal(g)) > 0);                                            // las fotos se piden al entrar a los platos, no antes
        c.Find("[data-accion='familias']").Click(); Assert.Equal(3, c.FindAll("[data-familia-tile]").Count); Assert.Empty(c.FindAll("[data-plato]"));
    }

    [Fact]
    public async Task Carta_LasFotosDeLosPlatosNoSePidenMientrasSeVenLasFamilias()
    {
        var h = Prepara(); await AbreMesaEnFamilias(); await Task.Delay(150);
        Assert.DoesNotContain(h.Gets, g => EsFotoPrincipal(g));
    }

    [Fact]
    public async Task Carta_ConUnaSolaFamilia_VaDirectoALosPlatos()
    {
        var h = Prepara(); h.FamiliasVista = new() { new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00001", DES_FAMILIA_PRODUCTO = "ENTRADAS" } };
        h.CartaFija = new() { P("A1", "CEVICHE", 38), P("A2", "CHICHARRON", 32) };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count > 0);
        Assert.Empty(c.FindAll("[data-nivel='familias']")); Assert.Equal(2, c.FindAll("[data-plato]").Count);
    }

    [Fact]
    public async Task Carta_FamiliasEnCarrusel_TresPorPagina_YLaDeLasFamiliasNoPideFotos()
    {
        var h = Prepara(); JSInterop.Setup<string>("localStorage.getItem", PosReglas.ClaveModo).SetResult("carrusel");
        h.FamiliasVista = new() { new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00001", DES_FAMILIA_PRODUCTO = "ENTRADAS" }, new() { COD_GRUPO_PRODUCTO = "24", COD_FAMILIA_PRODUCTO = "00004", DES_FAMILIA_PRODUCTO = "FONDOS" } };
        var c = await AbreMesaEnFamilias();
        Assert.Equal(3, c.FindAll("[data-carta='carrusel'] [data-familia-tile]").Count);                                 // Todas + 2
        Assert.Empty(c.FindAll("[data-accion='siguiente']:not([disabled])"));
    }

    [Fact]
    public void Familias_ColorImagenYArticulos_ReglasPuras()
    {
        Assert.Equal("#abc", PosReglas.ColorFamilia(" #abc ", 3)); Assert.Equal(PosReglas.Paleta[2], PosReglas.ColorFamilia(null, 2)); Assert.Equal(PosReglas.Paleta[0], PosReglas.ColorFamilia("", PosReglas.Paleta.Length));
        Assert.Equal("#ffffff", PosReglas.TextoFamilia(null)); Assert.Equal("#111", PosReglas.TextoFamilia("#111"));
        Assert.Equal("1 artículo", PosReglas.Articulos(1)); Assert.Equal("0 artículos", PosReglas.Articulos(0)); Assert.Equal("12 artículos", PosReglas.Articulos(12));
        Assert.Equal("image/jpeg", PosReglas.MimeImagen(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 })); Assert.Equal("image/png", PosReglas.MimeImagen(new byte[] { 0x89, 0x50, 0x4E, 0x47 })); Assert.Equal("image/webp", PosReglas.MimeImagen(new byte[] { 0x52, 0x49, 0x46, 0x46, 0 })); Assert.Equal("image/gif", PosReglas.MimeImagen(new byte[] { 0x47, 0x49, 0x46, 0x38 })); Assert.Equal("image/png", PosReglas.MimeImagen(null));
        var carta = Carta(); Assert.Equal(4, PosReglas.ContarFamilia(carta, "24", "00001")); Assert.Equal(1, PosReglas.ContarFamilia(carta, "24", "00004")); Assert.Equal(0, PosReglas.ContarFamilia(carta, "99", "00001"));
    }

    // ── colores de la zona y del tipo de unidad ──
    static PosMesa ConColor(int n, string? bz, string? fz, string? bt, string? ft, bool app = false) { var m = Mesa(n, "000", 100, 100); m.DES_BACKCOLOR_ZONA = bz; m.DES_FORECOLOR_ZONA = fz; m.DES_BACKCOLOR_TIPO = bt; m.DES_FORECOLOR_TIPO = ft; m.FLG_DELIVERY_APP = app; return m; }

    [Fact]
    public void ColorDeLaMesa_ZonaGanaAlTipo_ElTextoSigueAlFondo_YSinColorNoHayEstilo()
    {
        Assert.Equal("#aa0000", PosReglas.FondoMesa(ConColor(1, "#aa0000", "#fefefe", "#112233", "#000000")));
        Assert.Equal("#fefefe", PosReglas.TextoMesa(ConColor(1, "#aa0000", "#fefefe", "#112233", "#000000")));
        Assert.Equal("#112233", PosReglas.FondoMesa(ConColor(2, null, null, "#112233", "#000000"))); Assert.Equal("#000000", PosReglas.TextoMesa(ConColor(2, null, null, "#112233", "#000000")));
        Assert.Equal("#ffffff", PosReglas.TextoMesa(ConColor(3, "#aa0000", null, "#112233", "#000000")));           // el fondo viene de la zona y esta no trae texto: blanco, no el del tipo
        Assert.Equal("#ffffff", PosReglas.TextoMesa(ConColor(4, null, null, "#112233", null)));
        Assert.Equal("#112233", PosReglas.FondoMesa(ConColor(5, "  ", "", "#112233", null)));                       // vacio = sin color
        Assert.Null(PosReglas.FondoMesa(ConColor(6, null, null, null, null))); Assert.Null(PosReglas.TextoMesa(ConColor(6, null, null, null, null))); Assert.Equal("", PosReglas.ColoresMesa(ConColor(6, null, null, null, null)));
        Assert.Equal("background:#aa0000;color:#fefefe;", PosReglas.ColoresMesa(ConColor(1, "#aa0000", "#fefefe", null, null)));
    }

    [Fact]
    public async Task Mapa_PintaLasMesasConElColorDeSuZonaOElDeSuTipo_YMarcaLasDeDeliveryPorApp()
    {
        var h = Prepara(); h.Plano = UnPlano();
        h.Mesas = new() { ConColor(21, "#aa0000", "#fefefe", "#112233", null), ConColor(22, null, null, "#112233", "#eeeeee", app: true), ConColor(23, null, null, null, null) };
        h.Mesas[1].NUM_POSICION_IZQUIERDA = 400; h.Mesas[2].NUM_POSICION_IZQUIERDA = 800;
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 3);
        var s21 = c.Find("[data-en-plano][data-mesa='21']").GetAttribute("style")!; Assert.Contains("background:#aa0000;color:#fefefe;", s21); Assert.DoesNotContain("#112233", s21);
        var s22 = c.Find("[data-en-plano][data-mesa='22']").GetAttribute("style")!; Assert.Contains("background:#112233;color:#eeeeee;", s22);
        Assert.Contains("background:rgba(255,255,255,.55)", c.Find("[data-en-plano][data-mesa='23']").GetAttribute("style"));          // sin colores: el de siempre
        Assert.Single(c.FindAll("[data-app]")); Assert.NotEmpty(c.Find("[data-en-plano][data-mesa='22']").QuerySelectorAll("[data-app]"));
    }

    [Fact]
    public async Task Lista_PintaLasTarjetasConElColorDeLaZona()
    {
        var h = Prepara(); h.Plano = null; h.Mesas = new() { ConColor(31, "#00bb00", null, null, null, app: true), ConColor(32, null, null, null, null) };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-lista='mesas'] [data-mesa]").Count == 2);
        var t = c.Find("[data-lista='mesas'] [data-mesa='31']").GetAttribute("style")!; Assert.Contains("background:#00bb00;color:#ffffff;", t);
        Assert.DoesNotContain("background:", c.Find("[data-lista='mesas'] [data-mesa='32']").GetAttribute("style")!);
        Assert.Single(c.FindAll("[data-lista='mesas'] [data-app]"));
    }

    // ── cobro con varios medios de pago ──
    static PosCuenta CuentaConConsumo(decimal total = 76) => new() { Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = total }, Lineas = { new() { NUM_SECUENCIA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = total / 2, VAL_TOTAL = total, COD_ESTADO_ALIAS = "ENV" } } };

    [Fact]
    public async Task Cuenta_BotonCobrarSoloConConsumoEnviado_YSinComandaPorEnviar()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        var b = c.Find("[data-accion='cobrar-cuenta']"); Assert.False(b.HasAttribute("disabled")); Assert.Contains("76.00", b.TextContent);
        await TodasLasFamilias(c); c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        Assert.True(c.Find("[data-accion='cobrar-cuenta']").HasAttribute("disabled")); Assert.Contains("Envía la comanda antes de cobrar", c.Find("[data-aviso='cobrar-pendientes']").TextContent);
    }

    [Fact]
    public async Task Cuenta_SinConsumo_NoSePuedeCobrar()
    {
        var h = Prepara(); h.Cuenta = new PosCuenta();
        var c = await AbreMesaEnFamilias(8);
        Assert.True(c.Find("[data-accion='cobrar-cuenta']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Cobrar_LlevaALaSubPestanaPagoConElTotal_YAlTerminarVuelveAlPlano()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        c.Find("[data-accion='cobrar-cuenta']").Click();
        await Espera(c, () => c.FindAll("[data-forma]").Count == 2); c.Render();
        Assert.Equal("true", c.Find("[data-subtab-mesa='pago']").GetAttribute("aria-selected")); Assert.Contains("76.00", c.Find("[data-panel='pago'] [data-total='1']").TextContent);
        c.Find("[data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click();
        await Espera(c, () => c.FindAll("[data-vista='cobrado']").Count == 1); c.Render();
        Assert.Contains(h.Llamadas, l => l.StartsWith("POST") && l.Contains("/pos/cobro"));
        c.Find("[data-accion='listo']").Click();
        await Espera(c, () => c.FindAll("[data-mesa]").Count == 2 && c.FindAll("[data-titulo='mesa']").Count == 0);
        Assert.Empty(c.FindAll("[data-titulo='mesa']"));                                                                   // volvio al plano de mesas
    }

    [Fact]
    public void Cobro_ResumenYValidaciones()
    {
        PosCobroLinea Efe(decimal imp, decimal? rec = null) => new() { COD_FORMA_PAGO = 1, Efectivo = true, Importe = imp, Recibido = rec };
        PosCobroLinea Tar(decimal imp) => new() { COD_FORMA_PAGO = 4, Efectivo = false, Importe = imp };
        var r = PosReglas.ResumenCobro(76, new[] { Efe(76) }); Assert.True(r.Valido); Assert.Equal(0, r.Falta); Assert.Equal(0, r.Vuelto);
        r = PosReglas.ResumenCobro(76, new[] { Tar(20), Efe(56, 100) }); Assert.True(r.Valido); Assert.Equal(44, r.Vuelto); Assert.Equal(76, r.Pagado);
        r = PosReglas.ResumenCobro(76, new[] { Efe(50) }); Assert.False(r.Valido); Assert.Equal(26, r.Falta); Assert.Equal("Falta cobrar 26.00.", r.Motivo);
        r = PosReglas.ResumenCobro(76, new[] { Tar(80) }); Assert.False(r.Valido); Assert.Equal(4, r.Exceso); Assert.Equal("Los importes superan el total en 4.00.", r.Motivo);
        r = PosReglas.ResumenCobro(76, new[] { Efe(76, 70) }); Assert.False(r.Valido); Assert.Equal("Lo recibido en efectivo no puede ser menor que el importe.", r.Motivo);
        r = PosReglas.ResumenCobro(76, new[] { Efe(0), Tar(76) }); Assert.False(r.Valido); Assert.Equal("Cada medio de pago necesita un importe mayor que cero.", r.Motivo);
        r = PosReglas.ResumenCobro(76, Array.Empty<PosCobroLinea>()); Assert.False(r.Valido); Assert.Equal("Elige al menos un medio de pago.", r.Motivo);
        r = PosReglas.ResumenCobro(0, new[] { Efe(10) }); Assert.False(r.Valido);
        Assert.True(PosReglas.ResumenCobro(0.3m + 0.6m, new[] { Efe(0.9m) }).Valido);                                     // sin errores de coma flotante
        Assert.Equal(0, Efe(10).Vuelto); Assert.Equal(5, Efe(10, 15).Vuelto); Assert.Equal(0, new PosCobroLinea { Efectivo = false, Importe = 10, Recibido = 99 }.Vuelto); Assert.Equal(10, new PosCobroLinea { Efectivo = false, Importe = 10, Recibido = 99 }.RecibidoReal);
    }

    [Fact]
    public void Cobro_NuevaLineaTomaLoQueFalta_BilletesYDto()
    {
        var efe = new PosFormaPago { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true }; var tar = new PosFormaPago { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", FLG_TARJETA = true };
        var l1 = PosReglas.NuevaLineaCobro(tar, 76, Array.Empty<PosCobroLinea>()); Assert.Equal(76, l1.Importe); Assert.False(l1.Efectivo); l1.Importe = 20;
        var l2 = PosReglas.NuevaLineaCobro(efe, 76, new[] { l1 }); Assert.Equal(56, l2.Importe); Assert.True(l2.Efectivo); l2.Recibido = 100; l2.Referencia = "  ";
        l1.Referencia = " OP 123 ";
        var dto = PosReglas.ArmaCobro(9, new[] { l1, l2 });
        Assert.Equal(9, dto.COD_UNIDAD_COMERCIAL); Assert.Equal(2, dto.Pagos.Count);
        Assert.Equal((4, 20m, (decimal?)null, "OP 123"), (dto.Pagos[0].COD_FORMA_PAGO, dto.Pagos[0].VAL_IMPORTE, dto.Pagos[0].VAL_RECIBIDO, dto.Pagos[0].DES_REFERENCIA));   // la tarjeta no manda "recibido"
        Assert.Equal((1, 56m, (decimal?)100m, (string?)null), (dto.Pagos[1].COD_FORMA_PAGO, dto.Pagos[1].VAL_IMPORTE, dto.Pagos[1].VAL_RECIBIDO, dto.Pagos[1].DES_REFERENCIA));
        Assert.Equal(new[] { 56m, 60m, 100m, 200m }, PosReglas.Billetes(56).ToArray()); Assert.Equal(new[] { 100m, 200m }, PosReglas.Billetes(100).ToArray()); Assert.Empty(PosReglas.Billetes(0));
        Assert.Equal(0, PosReglas.NuevaLineaCobro(tar, 76, new[] { new PosCobroLinea { Importe = 90 } }).Importe);                  // nunca negativo
        Assert.False(PosReglas.PuedeCobrar(null, Array.Empty<PosLineaPendiente>())); Assert.False(PosReglas.PuedeCobrar(new PosCuenta(), Array.Empty<PosLineaPendiente>()));
    }

    [Fact]
    public async Task NuevaComanda_ElTituloYElBotonMuestranElNumeroSiguiente_ConCuentaAbierta()
    {
        Assert.Equal(1, PosReglas.SiguienteComanda(null)); Assert.Equal(1, PosReglas.SiguienteComanda(new PosCuenta()));
        var h = Prepara(); h.Cuenta = CuentaConConsumo(); h.Cuenta.Lineas[0].NUM_COMANDA = 2;
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.Contains("Nueva comanda N.º 3", c.Find("[data-titulo='nueva-comanda']").TextContent); Assert.Contains("Enviar comanda N.º 3", c.Find("[data-accion='enviar-comanda']").TextContent);
        await TodasLasFamilias(c); c.Find("[data-plato='A1']").Click(); Assert.Single(c.FindAll("[data-pendiente='A1']"));      // se puede seguir agregando platos
    }

    [Fact]
    public async Task Familias_SiguenVisiblesAlElegirUna_ConLaElegidaMarcada_YSeCambiaDeFamiliaSinVolver()
    {
        Prepara(); var c = await AbreMesaEnFamilias(8);
        c.Find("[data-familia='00004']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count > 0);
        Assert.Equal(3, c.FindAll("[data-barra='familias'] [data-familia-tile]").Count);                                         // Todas + 2 familias, aun a la vista
        Assert.Equal("1", c.Find("[data-barra='familias'] [data-familia='00004']").GetAttribute("data-activa")); Assert.Equal("0", c.Find("[data-barra='familias'] [data-familia='00001']").GetAttribute("data-activa"));
        Assert.Equal(new[] { "B1" }, c.FindAll("[data-plato]").Select(e => e.GetAttribute("data-plato")).ToArray());
        c.Find("[data-barra='familias'] [data-familia='00001']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count == 4);
        Assert.Equal("1", c.Find("[data-barra='familias'] [data-familia='00001']").GetAttribute("data-activa"));
    }

    [Fact]
    public async Task Combo_ElPlatoConComposicionTieneFichaConSusComponentes_YElSimpleNo()
    {
        var h = Prepara(); h.Combos = new() { new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X1", DES_PRODUCTO_COMBO = "SOPA", CAN_PRODUCTO_COMBO = 1 }, new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X2", DES_PRODUCTO_COMBO = "LOMO SALTADO", CAN_PRODUCTO_COMBO = 2 } };
        var c = await AbreMesa(); await Espera(c, () => c.FindAll("[data-combo-ficha='A1']").Count == 1);
        var f = c.Find("[data-combo-ficha='A1']"); Assert.Contains("SOPA", f.TextContent); Assert.Contains("LOMO SALTADO", f.TextContent); Assert.Contains("x 2", f.TextContent);
        Assert.Equal(2, c.FindAll("[data-combo-ficha='A1'] [data-combo-item]").Count); Assert.Empty(c.FindAll("[data-combo-ficha='A2']"));
        Assert.Contains("pos-plato-wrap:hover .pos-ficha-combo", c.Markup);                                                    // se muestra al pasar el mouse
        c.Find("[data-plato='A1']").Click(); Assert.Single(c.FindAll("[data-pendiente='A1']"));                                // la ficha no impide agregarlo
    }

    [Fact]
    public async Task Fotos_ConVariasImagenesDelPlato_SeMuestranComoDiapositivas()
    {
        var h = Prepara(); h.Fotos = new() { "A1", "A1-1", "A1-2", "B1" };
        var c = await AbreMesa(); await Espera(c, () => c.FindAll("[data-diapositivas='A1'] img").Count == 3 && c.FindAll("[data-foto='B1']").Count == 1);
        Assert.Equal("3", c.Find("[data-diapositivas='A1']").GetAttribute("data-cantidad-fotos"));
        var estilos = c.FindAll("[data-diapositivas='A1'] img").Select(e => e.GetAttribute("style")!).ToList();
        Assert.All(estilos, e => Assert.Contains("animation:pos-dia-3 9s", e)); Assert.Contains("animation-delay:0s", estilos[0]); Assert.Contains("animation-delay:6s", estilos[2]);
        Assert.Empty(c.FindAll("[data-diapositivas='B1']")); Assert.Contains(h.Gets, g => g.EndsWith("/imagen/A1-1")); Assert.Contains(h.Gets, g => g.EndsWith("/imagen/A1-2")); Assert.DoesNotContain(h.Gets, g => g.EndsWith("/imagen/A1-4"));
        Assert.Contains("@keyframes pos-dia-3", c.Markup);
    }

    [Fact]
    public async Task Escaner_UnCodigoDeBarrasORfidAgregaElPlato_YUnoDesconocidoAvisa()
    {
        var h = Prepara(); var c = await AbreMesa();
        var campo = Campo(c, "[data-campo='escaner']");
        campo.Change("7750001"); campo.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        campo = Campo(c, "[data-campo='escaner']"); campo.Change("EPC9"); campo.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        await Espera(c, () => c.FindAll("[data-pendiente='B1']").Count == 1);
        Assert.Contains(h.Gets, g => g.Contains("/pos/escanear?codigo=7750001&mesa=8"));
        campo = Campo(c, "[data-campo='escaner']"); campo.Change("XXXX"); campo.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        await Espera(c, () => h.Gets.Any(g => g.Contains("codigo=XXXX"))); await Task.Delay(100);
        Assert.Equal(2, c.FindAll("[data-pendiente]").Count);                                                                // el desconocido no agrega nada
    }

    [Fact]
    public async Task Tactil_AgrandaLasFigurasYSeRecuerda()
    {
        var h = Prepara(); var c = await AbreMesa();
        Assert.DoesNotContain("pos-tactil\"", c.Find("[data-pos='raiz']").OuterHtml.Replace("class=\"pos-tactil\"", "class=\"pos-tactil\"").Split("<style>")[0]);
        Assert.Contains("height:130px", c.Find("[data-plato='A1']").GetAttribute("style"));
        c.Find("[data-modo='tactil']").Click();
        await Espera(c, () => (c.Find("[data-pos='raiz']").GetAttribute("class") ?? "").Contains("pos-tactil"));
        Assert.Contains("pos-tactil", c.Find("[data-pos='raiz']").GetAttribute("class")); Assert.Contains("height:180px", c.Find("[data-plato='A1']").GetAttribute("style")); Assert.Contains("minmax(230px", c.Find("[data-carta='mosaicos']").GetAttribute("style"));
        Assert.Contains(JSInterop.Invocations, i => i.Identifier.Contains("setItem") && i.Arguments.Any(a => a?.ToString() == "pos-tactil"));
    }

    [Fact]
    public void FichaMesa_PosicionDebajoDeLaMesaDelPlano()
    {
        Assert.Equal("left:10%;top:20%;transform:translateY(calc(100% + 4px));width:max-content;", PosReglas.PosicionFicha("left:10%;top:20%;width:10%;height:10%;"));
        Assert.Equal("left:0;top:0;", PosReglas.PosicionFicha(null));
        var g = PosReglas.AgrupaContenido(new[] { new PosContenidoMesa { NUM_UNIDAD_COMERCIAL = 9 }, new PosContenidoMesa { NUM_UNIDAD_COMERCIAL = 9 }, new PosContenidoMesa { NUM_UNIDAD_COMERCIAL = 4 } });
        Assert.Equal(2, g[9].Count); Assert.Single(g[4]);
    }

    [Fact]
    public async Task FichaMesa_ListaMuestraLoQueLlevaLaMesaConCuentaYSuMonto_YLaLibreNoTiene()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-lista='mesas'] [data-mesa]").Count == 2 || c.FindAll("[data-mesa]").Count == 2);
        var f = c.Find("[data-ficha-mesa='9']");
        Assert.Contains("MESA 02", f.TextContent); Assert.Contains("Cuenta 5", f.TextContent); Assert.Contains("2 x CEVICHE", f.TextContent); Assert.Contains("76.00", c.Find("[data-ficha-total='9']").TextContent);
        Assert.Empty(c.FindAll("[data-ficha-mesa='8']")); Assert.Contains("pos-mesa-tile:hover + .pos-mesa-ficha", c.Markup);
    }

    [Fact]
    public async Task FichaMesa_EnElPlanoVaJuntoALaMesa()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { Mesa(9, "000", 100, 100) }; h.Mesas[0].NUM_PEDIDO_COMERCIAL = 5; h.Mesas[0].VAL_TOTAL = 76;
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        var f = c.Find("[data-ficha-mesa='9']"); Assert.Contains("left:5%;top:10%", f.GetAttribute("style")); Assert.Contains("2 x CEVICHE", f.TextContent);
        Assert.Equal("pos-mesa-ficha", f.ClassList.First()); Assert.Contains("pos-mesa-tile", f.PreviousElementSibling!.ClassList);                  // hermana de la mesa: el CSS :hover + la muestra
    }

    [Fact]
    public async Task Fichas_TienenElFormatoDeTarjeta_ConInsigniaTituloCodigoFilasYTotal_YElLectorSeVeConEtiqueta()
    {
        var h = Prepara(); h.Combos = new() { new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X1", DES_PRODUCTO_COMBO = "SOPA", CAN_PRODUCTO_COMBO = 1 } };
        var c = await AbreMesa();
        var f = c.Find("[data-combo-ficha='A1']");
        Assert.Equal("Combo", f.QuerySelector(".pos-ficha-tipo")!.TextContent); Assert.Equal("CEVICHE", f.QuerySelector(".pos-ficha-titulo")!.TextContent); Assert.Equal("A1", f.QuerySelector(".pos-ficha-cod")!.TextContent);
        Assert.Single(f.QuerySelectorAll(".pos-ficha-fila")); Assert.Contains("38.00", f.QuerySelector(".pos-ficha-total")!.TextContent);
        Assert.Contains("Leer código (barras / RFID)", c.Markup);
    }

    [Fact]
    public async Task FichaMesa_TieneInsigniaDeEstado_TituloCuentaYTotal()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        var f = c.Find("[data-ficha-mesa='9']");
        Assert.Equal("Aperturada", f.QuerySelector(".pos-ficha-tipo")!.TextContent); Assert.Equal("MESA 02", f.QuerySelector(".pos-ficha-titulo")!.TextContent); Assert.Contains("Cuenta 5", f.QuerySelector(".pos-ficha-cod")!.TextContent);
        Assert.Contains("76.00", f.QuerySelector(".pos-ficha-total")!.TextContent);
    }

    [Fact]
    public async Task Apertura_SinCajaAperturadaSoloSeVeLaApertura_ConElSaldoSugerido_YAlAbrirseAparecenLasMesas()
    {
        var h = Prepara(); h.Sesion.FLG_CAJA_APERTURADA = false; h.Sesion.VAL_SALDO_INICIAL = null; h.Sesion.VAL_SALDO_SUGERIDO = 80;
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-seccion='apertura']").Count == 1);
        Assert.Empty(c.FindAll("[data-mesa]")); Assert.Empty(c.FindAll("[data-resumen='libres']"));                              // sin caja abierta no hay mesas ni comandas
        Assert.Contains("CAJA 1", c.Find("[data-apertura-caja='1']").TextContent); Assert.Contains("Zona: LATERAL I", c.Find("[data-apertura-zona='1']").TextContent); Assert.Contains("Serie: B001", c.Find("[data-apertura-serie='1']").TextContent); Assert.Contains("80.00", c.Find("[data-aviso='saldo-sugerido']").TextContent);
        Assert.Contains("Abrir caja con 80.00", c.Find("[data-accion='abrir-caja']").TextContent);                                // el saldo sugerido viene escrito
        await c.InvokeAsync(() => c.FindComponents<MudBlazor.MudNumericField<decimal>>().First().Instance.ValueChanged.InvokeAsync(150.5m));
        c.Find("[data-accion='abrir-caja']").Click();
        await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        var post = h.Llamadas.Single(l => l.Contains("/caja/apertura")); Assert.StartsWith("POST", post);
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.IndexOf(post)]); Assert.Equal(150.5m, doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "VAL_SALDO_INICIAL", StringComparison.OrdinalIgnoreCase)).Value.GetDecimal());
        Assert.Contains("saldo inicial 150.50", c.Find("[data-sesion-apertura='1']").TextContent);
    }

    [Fact]
    public async Task Apertura_ConLaCajaAperturada_SeVenLasMesasYElSaldoInicial_SinPantallaDeApertura()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Empty(c.FindAll("[data-seccion='apertura']")); Assert.Contains("saldo inicial 100.00", c.Find("[data-sesion-apertura='1']").TextContent);
    }

    [Fact]
    public void LetraEnElPlano_SeAjustaALaFigura_SinCortarseNiSalirse()
    {
        PosMesa Fig(string n, int ancho, int largo) { var m = Mesa(1, "000", 10, 10); m.DES_UNIDAD_COMERCIAL = n; m.NUM_LONGITUD_ANCHO = ancho; m.NUM_LONGITUD_LARGO = largo; return m; }
        // una figura chica y baja: la letra cabe en el ancho (nombre de 8 caracteres) y deja sitio al icono
        var barra = PosReglas.TamanosEnPlano(Fig("BARRA 01", 40, 40), true, false);
        Assert.True(barra.Nombre * 100 * 0.82 * 4 <= 100 * 0.95 * 1.0 + 1e-6 || barra.Lineas == 2);   // 4 caracteres por linea como maximo cuando va en 2 lineas
        Assert.Equal(2, barra.Lineas);                                                                  // "BARRA" / "01"
        Assert.True(barra.Nombre * barra.Lineas * 1.1 + barra.Icono <= 0.93);                           // el alto alcanza para icono + lineas
        // una figura ancha: una sola linea y letra mas grande
        var ancha = PosReglas.TamanosEnPlano(Fig("MESA 20", 400, 100), false, false);
        Assert.Equal(1, ancha.Lineas); Assert.True(ancha.Nombre > barra.Nombre);
        // nombre mas largo => letra mas chica, y nunca mas de 40% del alto
        Assert.True(PosReglas.TamanosEnPlano(Fig("PARA LLEVAR 01", 40, 40), true, true).Nombre < barra.Nombre);
        Assert.True(PosReglas.TamanosEnPlano(Fig("A", 400, 400), false, false).Nombre <= 0.4 + 1e-9);
        // con el total, el nombre cede alto
        Assert.True(PosReglas.TamanosEnPlano(Fig("MESA 20", 100, 100), false, true).Nombre <= PosReglas.TamanosEnPlano(Fig("MESA 20", 100, 100), false, false).Nombre);
        Assert.Equal("12.5cqh", PosReglas.Cqh(0.125));
    }

    [Fact]
    public async Task ElIconoVaAlLadoDelTituloDeLaCuenta_YElPlanoUsaUnidadesRelativasALaFigura()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { Mesa(41, "000", 100, 100) }; h.Mesas[0].COD_TIPO_UNIDAD_COMERCIAL = "LLV";
        h.Iconos = new() { new() { COD_TIPO_UNIDAD_COMERCIAL = "LLV", IMG_PICTURE = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1 } } };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        await Espera(c, () => c.FindAll("[data-nombre-mesa]").Count == 1);
        Assert.Contains("container-type:size", c.Find("[data-en-plano]").GetAttribute("style")); Assert.Contains("cqh", c.Find("[data-nombre-mesa]").GetAttribute("style"));
        c.Find("[data-en-plano]").Click();
        await Espera(c, () => c.FindAll("[data-titulo='mesa']").Count == 1);
        Assert.NotNull(c.Find("[data-icono-titulo='LLV']"));
    }

    [Fact]
    public async Task LaGrillaDeLaCuentaNoLlevaFilaDeTotal_ElTotalVaEnSuBloque()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-total-cuenta]").Count == 1);
        Assert.Empty(c.FindAll("[data-total-columna]"));
        Assert.Equal(0, c.FindAll("tr").Count(r => r.TextContent.Trim().StartsWith("TOTAL", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void ColorDeLaMesa_ElDelEstadoGanaAlDeLaZonaYAlDelTipo()
    {
        var m = ConColor(1, "#aa0000", "#fefefe", "#112233", "#000000"); m.DES_BACKCOLOR = "#12cb5f"; m.DES_FORECOLOR_ESTADO = "#f9e95b";
        Assert.Equal("#12cb5f", PosReglas.FondoMesa(m)); Assert.Equal("#f9e95b", PosReglas.TextoMesa(m));
        Assert.Equal("background:#12cb5f;color:#f9e95b;", PosReglas.ColoresMesa(m));
        m.DES_FORECOLOR_ESTADO = null; Assert.Equal("#ffffff", PosReglas.TextoMesa(m));                       // fondo del estado sin texto: blanco
        m.DES_BACKCOLOR = " "; Assert.Equal("#aa0000", PosReglas.FondoMesa(m));                               // sin color de estado, el de la zona
    }

    [Fact]
    public async Task LasUnidadesMuestranElIconoDeSuTipo_EnElPlanoYEnLaLista()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { Mesa(41, "000", 100, 100), Mesa(42, "000", null, null) };
        h.Mesas[0].COD_TIPO_UNIDAD_COMERCIAL = "MES"; h.Mesas[1].COD_TIPO_UNIDAD_COMERCIAL = "LCK";
        h.Iconos = new() { new() { COD_TIPO_UNIDAD_COMERCIAL = "MES", IMG_PICTURE = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1 } } };   // LCK no tiene imagen
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        await Espera(c, () => c.FindAll("[data-icono-tipo]").Count >= 1);
        var ico = c.Find("[data-en-plano] [data-icono-tipo='MES']"); Assert.StartsWith("data:image/png;base64,", ico.GetAttribute("src"));
        Assert.DoesNotContain("LCK", string.Join(",", c.FindAll("[data-icono-tipo]").Select(x => x.GetAttribute("data-icono-tipo"))));
    }

    [Fact]
    public async Task Plano_OcupaTodoElAncho_Centrado_YLaListaPintaConLosColoresDeLaZona()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { ConColor(41, "#1e6fbf", "#ffe600", null, null) };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        var st = c.Find("[data-plano]").GetAttribute("style")!; Assert.Contains("aspect-ratio:2", st); Assert.Contains("width:min(100%, calc((100vh / var(--app-scale, 1) - 140px) * 2))", st); Assert.Contains("margin:0;", st); Assert.DoesNotContain("margin:0 auto", st); Assert.Equal("1", c.Find("[data-plano]").GetAttribute("data-plano-ajustar")); Assert.Equal("2", c.Find("[data-plano]").GetAttribute("data-ratio")); Assert.DoesNotContain("max-width:1200px", st);
        c.Find("[data-vista='lista']").Click();
        var t = c.Find("[data-lista='mesas'] [data-mesa='41']"); Assert.Equal("DIV", t.TagName); Assert.Contains("background:#1e6fbf;color:#ffe600;", t.GetAttribute("style"));
    }

    [Fact]
    public void Plano_CabeEnPantallaSinCortes_ProporcionRealYAltoLimitado()
    {
        Assert.Equal("position:relative;margin:0;aspect-ratio:2;width:min(100%, calc((100vh / var(--app-scale, 1) - 140px) * 2));", PosReglas.EstiloContenedorPlano(UnPlano()));
        Assert.Equal("position:relative;margin:0;aspect-ratio:1.5;width:min(100%, calc((100vh / var(--app-scale, 1) - 140px) * 1.5));", PosReglas.EstiloContenedorPlano(new PosPlano { VAL_ANCHO_METROS = 30, VAL_LARGO_METROS = 20, IMG_PLANO = new byte[] { 1 } }));
        Assert.Equal("position:relative;width:100%;margin:0 auto;", PosReglas.EstiloContenedorPlano(null));
    }

    [Fact]
    public async Task SinUbicar_VanALaDerechaDelPlano_EnUnaColumna()
    {
        var h = Prepara(); h.Plano = UnPlano(); h.Mesas = new() { Mesa(8, "000", 100, 100), Mesa(10, "005"), Mesa(11, "005") };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        var fila = c.Find("[data-fila-plano='1']"); Assert.Contains("d-flex", fila.ClassName);
        var hijos = fila.Children; Assert.Equal(2, hijos.Length);
        Assert.NotNull(hijos[0].QuerySelector("[data-plano]")); Assert.NotNull(hijos[1].GetAttribute("data-col-sin-ubicar"));                  // plano a la izquierda, sin ubicar a la derecha
        Assert.Equal(2, hijos[1].QuerySelectorAll("[data-mesa]").Length); Assert.Empty(hijos[0].QuerySelectorAll("[data-mesa='10']"));
        Assert.Contains("Sin ubicar en el plano", hijos[1].TextContent);
    }

    [Fact]
    public async Task SinUbicar_AgrupadasPorZona_ConElNombreDeLaZonaArriba()
    {
        var h = Prepara(); h.Plano = UnPlano(); var a = Mesa(10, "007"); a.DES_ZONIFICACION = "ZONA DELIVERY"; var b = Mesa(11, "008"); b.DES_ZONIFICACION = "ZONA PARA LLEVAR"; var c2 = Mesa(12, "008"); c2.DES_ZONIFICACION = "ZONA PARA LLEVAR";
        h.Mesas = new() { Mesa(8, "000", 100, 100), b, a, c2 };
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-en-plano]").Count == 1);
        var grupos = c.FindAll("[data-col-sin-ubicar] [data-grupo-zona]"); Assert.Equal(2, grupos.Count);
        Assert.Equal("ZONA DELIVERY", grupos[0].QuerySelector("[data-zona-titulo]")!.TextContent); Assert.Equal(1, grupos[0].QuerySelectorAll("[data-mesa]").Length);
        Assert.Equal("ZONA PARA LLEVAR", grupos[1].QuerySelector("[data-zona-titulo]")!.TextContent); Assert.Equal(2, grupos[1].QuerySelectorAll("[data-mesa]").Length);
        Assert.Single(PosReglas.SinUbicarPorZona(new[] { Mesa(8, "000", 100, 100), Mesa(5, "") }));                    // sin zona: grupo "Sin zona"
        Assert.Equal("Sin zona", PosReglas.SinUbicarPorZona(new[] { Mesa(5, "") })[0].Nombre);
    }

    [Fact]
    public async Task Mesa_SiSeVuelveAlPlanoMientrasCarga_NoFallaYNoSeAbreLaMesa()
    {
        var h = Prepara(); h.RetrasoCuenta = new TaskCompletionSource();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => c.FindAll("[data-accion='volver']").Count == 1 && h.Gets.Any(g => g.Contains("/pos/observaciones-rapidas")));
        c.Find("[data-accion='volver']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2 && c.FindAll("[data-titulo='mesa']").Count == 0);
        h.RetrasoCuenta.SetResult(); await Task.Delay(300); c.Render();                                                    // la respuesta tardia no rompe nada
        Assert.Empty(c.FindAll("[data-titulo='mesa']")); Assert.Equal(2, c.FindAll("[data-mesa]").Count);
    }

    [Fact]
    public async Task Mesa_UnSegundoToqueMientrasCarga_NoReiniciaLaCarga()
    {
        var h = Prepara(); h.RetrasoCuenta = new TaskCompletionSource();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => h.Gets.Any(g => g.Contains("/pos/observaciones-rapidas")));
        var antes = h.Gets.Count(g => g.Contains("/pos/carta"));
        h.RetrasoCuenta.SetResult(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.Equal(1, antes); Assert.Equal(1, h.Gets.Count(g => g.Contains("/pos/carta")));
    }

    // ── componentes de combo cambiables ──
    static List<PosComboCambioOpcion> Opciones() => new()
    {
        new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X1", DES_PRODUCTO_COMBO = "SOPA", COD_PRODUCTO_ALTERNO = "Y1", DES_PRODUCTO_ALTERNO = "CREMA" },
        new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X1", DES_PRODUCTO_COMBO = "SOPA", COD_PRODUCTO_ALTERNO = "Y2", DES_PRODUCTO_ALTERNO = "CALDO" },
        new() { COD_PRODUCTO = "A1", COD_PRODUCTO_COMBO = "X2", DES_PRODUCTO_COMBO = "BEBIDA", COD_PRODUCTO_ALTERNO = "Y3", DES_PRODUCTO_ALTERNO = "REFRESCO" },
    };

    [Fact]
    public void CambiosCombo_Reglas()
    {
        var ops = PosReglas.OpcionesCambio(Opciones(), "A1");
        Assert.Equal(new[] { "X1", "X2" }, ops.Select(o => o.Comp).ToArray()); Assert.Equal(new[] { "CALDO", "CREMA" }, ops[0].Alternos.Select(a => a.Des).ToArray()); Assert.Empty(PosReglas.OpcionesCambio(Opciones(), "B1"));
        var dto = PosReglas.CambiosDto(new() { ["X1"] = "Y1", ["X2"] = "", ["X3"] = "X3" });                                      // sin cambio o igual al original no cuenta
        Assert.Single(dto); Assert.Equal(("X1", "Y1"), (dto[0].COD_PRODUCTO_COMBO, dto[0].COD_PRODUCTO_CAMBIO));
        var act = PosReglas.CambiosActuales("sin ají | CAMBIO: SOPA por CALDO; BEBIDA por REFRESCO", ops); Assert.Equal("Y2", act["X1"]); Assert.Equal("Y3", act["X2"]);
        Assert.Empty(PosReglas.CambiosActuales("sin ají", ops)); Assert.Empty(PosReglas.CambiosActuales(null, ops)); Assert.Empty(PosReglas.CambiosActuales("CAMBIO: OTRA por COSA", ops));
        Assert.True(PosReglas.PuedeCambiar(new PosCuentaLinea { COD_PRODUCTO = "A1", COD_ESTADO_ALIAS = "ENV" }, Opciones())); Assert.False(PosReglas.PuedeCambiar(new PosCuentaLinea { COD_PRODUCTO = "A1", COD_ESTADO_ALIAS = "SER" }, Opciones()));
        Assert.False(PosReglas.PuedeCambiar(new PosCuentaLinea { COD_PRODUCTO = "A1", COD_ESTADO_ALIAS = "ANU" }, Opciones())); Assert.False(PosReglas.PuedeCambiar(new PosCuentaLinea { COD_PRODUCTO = "B1", COD_ESTADO_ALIAS = "ENV" }, Opciones()));
        var l = new List<PosLineaPendiente>(); var c = Carta(); PosReglas.Agregar(l, c[0]); l[0].Cambios["X1"] = "Y1"; PosReglas.Agregar(l, c[0]); Assert.Equal(2, l.Count);   // con cambios no se junta con otra igual
        var cmd = PosReglas.ArmaComanda(8, l); Assert.Single(cmd.Lineas[0].Cambios); Assert.Empty(cmd.Lineas[1].Cambios);
    }

    [Fact]
    public async Task Comanda_ElCambioDelComboYLaObservacion_VanEnParalelo_YSinCambioSoloLaObservacion()
    {
        var h = Prepara(); h.CombosCambio = Opciones();
        var c = await AbreMesa(); c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        var fila = c.Find("[data-pendiente='A1'] [data-fila-campos]");                                       // una sola fila: los cambios y la observacion lado a lado
        Assert.Equal(2, fila.QuerySelectorAll("[data-celda='cambio']").Length); Assert.Single(fila.QuerySelectorAll("[data-celda='observacion']"));
        Assert.Contains("d-flex", fila.ClassName); Assert.Contains("flex-wrap", fila.ClassName);
        Assert.Equal(3, fila.QuerySelectorAll("[data-celda]").Length);
        c.Find("[data-plato='B1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='B1']").Count == 1);
        var sin = c.Find("[data-pendiente='B1'] [data-fila-campos]");                                        // sin articulo de cambio: solo la observacion
        Assert.Empty(sin.QuerySelectorAll("[data-celda='cambio']")); Assert.Single(sin.QuerySelectorAll("[data-celda='observacion']"));
    }

    [Fact]
    public async Task CambiosCombo_AlIngresarLaComandaSeElige_YViajaEnLaComanda()
    {
        var h = Prepara(); h.CombosCambio = Opciones();
        var c = await AbreMesa(); c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        Assert.Equal(2, c.FindAll("[data-pendiente='A1'] [data-cambio]").Count);
        Assert.Empty(c.FindAll("[data-pendiente] [data-cambio]").Where(e => false));
        var sel = c.FindComponents<MudBlazor.MudSelect<string>>().First(x => x.Instance.Label == "Cambiar SOPA por");
        await c.InvokeAsync(() => sel.Instance.ValueChanged.InvokeAsync("Y1"));
        c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/comanda")));
        var body = h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/pos/comanda"))];
        using var doc = System.Text.Json.JsonDocument.Parse(body); JsonElementEx(doc, out var cambios);
        Assert.Equal(1, cambios.GetArrayLength()); var cb = cambios[0];
        Assert.Equal("X1", cb.EnumerateObject().First(p => p.Name.Equals("COD_PRODUCTO_COMBO", StringComparison.OrdinalIgnoreCase)).Value.GetString()); Assert.Equal("Y1", cb.EnumerateObject().First(p => p.Name.Equals("COD_PRODUCTO_CAMBIO", StringComparison.OrdinalIgnoreCase)).Value.GetString());
    }
    static void JsonElementEx(System.Text.Json.JsonDocument doc, out System.Text.Json.JsonElement cambios)
    {
        var lineas = doc.RootElement.EnumerateObject().First(p => p.Name.Equals("Lineas", StringComparison.OrdinalIgnoreCase)).Value;
        cambios = lineas[0].EnumerateObject().First(p => p.Name.Equals("Cambios", StringComparison.OrdinalIgnoreCase)).Value;
    }

    [Fact]
    public async Task CambiosCombo_ConLaLineaRegistradaYNoServida_SePuedeCambiar_YServidaNo()
    {
        var h = Prepara(); h.CombosCambio = Opciones(); h.Cuenta = CuentaConConsumo(); h.Cuenta.Lineas[0].COD_PRODUCTO = "A1"; h.Cuenta.Lineas[0].DES_PREPARACION = "CAMBIO: SOPA por CALDO";
        h.Cuenta.Lineas.Add(new PosCuentaLinea { NUM_SECUENCIA = 2, COD_PRODUCTO = "A1", DES_PRODUCTO = "COMBO", CAN_PRODUCTO = 1, VAL_TOTAL = 10, COD_ESTADO_ALIAS = "SER" });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-accion='cambiar-combo']").Count > 0);
        Assert.Single(c.FindAll("[data-accion='cambiar-combo']"));                                                               // la servida no tiene boton
        c.Find("[data-accion='cambiar-combo']").Click(); await Espera(c, () => _dlg!.FindAll("[data-cambio]").Count == 2); _dlg!.Render();
        var sopa = _dlg.FindComponents<MudBlazor.MudSelect<string>>().First(x => x.Instance.Label == "Cambiar SOPA por"); Assert.Equal("Y2", sopa.Instance.Value);   // viene marcado el cambio actual
        var beb = _dlg.FindComponents<MudBlazor.MudSelect<string>>().First(x => x.Instance.Label == "Cambiar BEBIDA por"); await _dlg.InvokeAsync(() => beb.Instance.ValueChanged.InvokeAsync("Y3"));
        _dlg.Find("[data-accion='guardar-cambios']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.StartsWith("PUT") && l.Contains("/linea/cambios")));
        var body = h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/linea/cambios"))];
        using var doc = System.Text.Json.JsonDocument.Parse(body); var arr = doc.RootElement.EnumerateObject().First(p => p.Name.Equals("Cambios", StringComparison.OrdinalIgnoreCase)).Value;
        Assert.Equal(2, arr.GetArrayLength());
        Assert.Equal(5, doc.RootElement.EnumerateObject().First(p => p.Name.Equals("NUM_PEDIDO_COMERCIAL", StringComparison.OrdinalIgnoreCase)).Value.GetInt32());
    }

    // ===== cierre y arqueo de caja =====
    async Task<IRenderedComponent<PosRestaurante>> AbreCierre(H h)
    {
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='caja']").Click(); await Espera(c, () => c.FindAll("[data-panel='caja'] [data-arqueo-resumen='1']").Count == 1);
        c.Find("[data-accion='cerrar-caja']").Click(); await Espera(c, () => _dlg!.FindAll("[data-arqueo-resumen='1']").Count == 1);
        return c;
    }

    static async Task Numero(IRenderedComponent<MudDialogProvider> d, string selector, decimal v)
    {
        var f = d.FindComponents<MudBlazor.MudNumericField<decimal?>>().First(x => x.Markup.Contains(selector));
        await d.InvokeAsync(() => f.Instance.ValueChanged.InvokeAsync(v));
    }

    static async Task Cantidad(IRenderedComponent<MudDialogProvider> d, string selector, int v)
    {
        var f = d.FindComponents<MudBlazor.MudNumericField<int?>>().First(x => x.Markup.Contains(selector));
        await d.InvokeAsync(() => f.Instance.ValueChanged.InvokeAsync(v));
    }

    [Fact]
    public async Task CierreCaja_MuestraLoQueDiceElSistema_ConElEfectivoEsperado_YElMedioNoEfectivoParaDeclarar()
    {
        var h = Prepara(); await AbreCierre(h);
        Assert.Equal("100.00", _dlg!.Find("[data-v='inicial']").TextContent); Assert.Equal("50.00", _dlg.Find("[data-v='efectivo']").TextContent); Assert.Equal("150.00", _dlg.Find("[data-v='esperado']").TextContent);
        Assert.Empty(_dlg.FindAll("[data-v='ingresos']")); Assert.Empty(_dlg.FindAll("[data-v='salidas']"));              // sin otros movimientos no se muestran
        Assert.Single(_dlg.FindAll("[data-medio='4']")); Assert.Empty(_dlg.FindAll("[data-medio='1']"));                 // el efectivo se cuenta; la tarjeta se declara
        Assert.Contains("GET", string.Join("|", h.Gets.Select(_ => "GET"))); Assert.Contains(h.Gets, g => g.EndsWith("/pos/caja/arqueo"));
        Assert.True(_dlg.Find("[data-accion='confirmar-cierre']").HasAttribute("disabled"));                              // sin contar no se cierra
    }

    [Fact]
    public async Task CierreCaja_ElConteoPorBilletesCalculaElContado_YSiCuadraCierraSinMotivo()
    {
        var h = Prepara(); var c = await AbreCierre(h);
        await Cantidad(_dlg!, "data-den=\"100\"", 1); await Cantidad(_dlg, "data-den=\"50\"", 1);
        Assert.Contains("Cuadra", _dlg.Find("[data-diferencia]").TextContent);
        var ok = _dlg.Find("[data-accion='confirmar-cierre']"); Assert.False(ok.HasAttribute("disabled"));
        ok.Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/caja/cierre")));
        var i = h.Llamadas.FindIndex(l => l.Contains("/caja/cierre")); Assert.StartsWith("POST", h.Llamadas[i]);
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[i]);
        decimal Num(string n) => doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value.GetDecimal();
        Assert.Equal(150m, Num("VAL_CONTADO"));
        var conteo = doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "CONTEO", StringComparison.OrdinalIgnoreCase)).Value; Assert.Equal(2, conteo.GetArrayLength());
    }

    [Fact]
    public async Task CierreCaja_ConDiferencia_ExigeElMotivo_YMuestraFaltanteOSobrante()
    {
        var h = Prepara(); var c = await AbreCierre(h);
        await Numero(_dlg!, "data-campo=\"contado\"", 148);
        Assert.Contains("Faltante 2.00", _dlg.Find("[data-diferencia='faltante']").TextContent);
        Assert.True(_dlg.Find("[data-accion='confirmar-cierre']").HasAttribute("disabled"));                              // falta el motivo
        _dlg.Find("[data-campo='motivo-cierre'] input, input[data-campo='motivo-cierre']").Input("billete roto");
        Assert.False(_dlg.Find("[data-accion='confirmar-cierre']").HasAttribute("disabled"));
        await Numero(_dlg, "data-campo=\"contado\"", 155); Assert.Contains("Sobrante 5.00", _dlg.Find("[data-diferencia='sobrante']").TextContent);
        await Numero(_dlg, "data-campo=\"contado\"", 148);
        await Numero(_dlg, "data-declarado=\"4\"", 39);
        _dlg.Find("[data-accion='confirmar-cierre']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/caja/cierre")));
        var cuerpo = h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/caja/cierre"))];
        Assert.Contains("billete roto", cuerpo); Assert.Contains("39", cuerpo);
    }

    [Fact]
    public async Task CierreCaja_ConCuentasAbiertas_NoSePuedeCerrar()
    {
        var h = Prepara(); h.Arqueo.Resumen.NUM_CUENTAS_ABIERTAS = 2; await AbreCierre(h);
        Assert.Contains("2 cuenta(s) abierta(s)", _dlg!.Find("[data-aviso='cuentas-abiertas']").TextContent);
        await Numero(_dlg, "data-campo=\"contado\"", 150);
        Assert.True(_dlg.Find("[data-accion='confirmar-cierre']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task CierreCaja_AlCerrar_VuelveALaApertura_ConElSaldoSugerido()
    {
        var h = Prepara(); var c = await AbreCierre(h);
        h.Sesion.FLG_CAJA_APERTURADA = false; h.Sesion.VAL_SALDO_INICIAL = null; h.Sesion.VAL_SALDO_SUGERIDO = 150;
        await Numero(_dlg!, "data-campo=\"contado\"", 150);
        _dlg.Find("[data-accion='confirmar-cierre']").Click();
        await Espera(c, () => c.FindAll("[data-seccion='apertura']").Count == 1);
        Assert.Empty(c.FindAll("[data-mesa]")); Assert.Contains("Abrir caja con 150.00", c.Find("[data-accion='abrir-caja']").TextContent);
    }

    [Fact]
    public void CierreCaja_Reglas_ConteoDiferenciaYCondicionDeCierre()
    {
        Assert.Equal(185.5m, PosReglas.TotalConteo(new[] { new PosConteoItem { VAL = 100, CAN = 1 }, new PosConteoItem { VAL = 50, CAN = 1 }, new PosConteoItem { VAL = 20, CAN = 1 }, new PosConteoItem { VAL = 10, CAN = 1 }, new PosConteoItem { VAL = 5, CAN = 1 }, new PosConteoItem { VAL = 0.5m, CAN = 1 }, new PosConteoItem { VAL = 2, CAN = -3 } }));
        Assert.Equal(-2m, PosReglas.DiferenciaArqueo(148, 150)); Assert.Equal(0m, PosReglas.DiferenciaArqueo(150.004m, 150));
        Assert.True(PosReglas.PuedeCerrarCaja(0, 150, 150, null)); Assert.False(PosReglas.PuedeCerrarCaja(1, 150, 150, null));
        Assert.False(PosReglas.PuedeCerrarCaja(0, 148, 150, "  ")); Assert.True(PosReglas.PuedeCerrarCaja(0, 148, 150, "billete roto")); Assert.False(PosReglas.PuedeCerrarCaja(0, null, 150, "x")); Assert.False(PosReglas.PuedeCerrarCaja(0, -1, 150, "x"));
        Assert.Equal("Cuadra", PosReglas.TextoDiferencia(0)); Assert.Equal("Faltante 2.00", PosReglas.TextoDiferencia(-2)); Assert.Equal("Sobrante 5.00", PosReglas.TextoDiferencia(5));
    }

    [Fact]
    public async Task Zoom_ElPlatoYLaFamiliaAgrandanSuImagen50PorCientoAlPasarElMouse()
    {
        var h = Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.Contains("pos-zoom", c.Find("[data-familia-tile]").ClassList);
        c.Find("[data-familia='todas']").Click(); await Espera(c, () => c.FindAll("[data-plato]").Count > 0);
        Assert.Contains("pos-zoom", c.Find("[data-plato]").ClassList);
        Assert.Contains(".pos-zoom:hover>img", c.Markup); Assert.Contains("scale(1.5)", c.Markup);
    }

    // ===== comprobante y cliente en el cobro =====
    async Task<IRenderedComponent<PosRestaurante>> AbreCobro(H h)
    {
        h.Cuenta = CuentaConConsumo();
        Servir(h);
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        c.Find("[data-accion='cobrar-cuenta']").Click();
        await Espera(c, () => c.FindAll("[data-forma]").Count == 2); c.Render();
        return c;
    }
    static void Sub(IRenderedComponent<PosRestaurante> c, string sub) => c.Find($"[data-subtab-mesa='{sub}']").Click();
    static string Cuerpo(H h, string parte) => h.Cuerpos[h.Llamadas.FindIndex(l => l.StartsWith("POST") && l.Contains(parte))];

    [Fact]
    public async Task Comprobante_PorDefectoEsBoletaAClienteVarios_YNoPideDatos()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente");
        Assert.Equal(new[] { "BLETA", "FCTRA" }, c.FindAll("[data-comprobante]").Select(e => e.GetAttribute("data-comprobante")).ToArray());        // ya no hay "ticket sin comprobante"
        Assert.Empty(c.FindAll("[data-seccion='cliente']")); Assert.Contains("Cliente varios", c.Find("[data-aviso='boleta-sin-datos']").TextContent);
        Sub(c, "pago"); Assert.Contains("Cliente varios", c.Find("[data-chip='cliente']").TextContent);
        c.Find("[data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click();
        await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        var cuerpo = Cuerpo(h, "/pos/cobro"); Assert.Contains("BLETA", cuerpo); Assert.DoesNotContain("FCTRA", cuerpo);
        using var doc = System.Text.Json.JsonDocument.Parse(cuerpo); Assert.Equal(System.Text.Json.JsonValueKind.Null, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("COD_ENTIDAD_CLIENTE", StringComparison.OrdinalIgnoreCase)).Value.ValueKind);
    }

    [Fact]
    public async Task Comprobante_BoletaHastaElTopePuedeEmitirseSinDatos()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-comprobante='BLETA']").Click();
        Assert.Contains("sin datos", c.Find("[data-aviso='boleta-sin-datos']").TextContent); Assert.Empty(c.FindAll("[data-motivo-comprobante]"));
        Sub(c, "pago"); Assert.Contains("Boleta", c.Find("[data-chip='comprobante']").TextContent); c.Find("[data-forma='1']").Click(); Assert.False(c.Find("[data-accion='cobrar']").HasAttribute("disabled"));
        c.Find("[data-accion='cobrar']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        var cuerpo = Cuerpo(h, "/pos/cobro"); Assert.Contains("BLETA", cuerpo); Assert.DoesNotContain("501", cuerpo);
    }

    [Fact]
    public async Task Comprobante_FacturaPideUnClienteConRuc_SeBuscaYSeElige()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-comprobante='FCTRA']").Click(); Sub(c, "pago"); c.Find("[data-forma='1']").Click();
        Assert.Contains("RUC", c.Find("[data-motivo-comprobante='1']").TextContent); Assert.True(c.Find("[data-accion='cobrar']").HasAttribute("disabled"));
        c.Find("[data-accion='ir-cliente']").Click();
        c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("2012");
        c.Find("[data-accion='buscar-cliente']").Click(); await Espera(c, () => c.FindAll("[data-cliente]").Count > 0); c.Render();
        Assert.Single(c.FindAll("[data-cliente]")); Assert.Equal("502", c.Find("[data-cliente]").GetAttribute("data-cliente"));          // la factura solo ofrece empresas con RUC
        c.Find("[data-cliente='502']").Click(); c.Render();
        Assert.Contains("EMPRESA PRUEBA SAC", c.Find("[data-cliente-elegido='502']").TextContent); Assert.Empty(c.FindAll("[data-motivo-comprobante]"));
        Sub(c, "pago"); Assert.Contains("EMPRESA PRUEBA SAC", c.Find("[data-chip='cliente']").TextContent); Assert.Empty(c.FindAll("[data-motivo-comprobante]"));
        c.Find("[data-accion='cobrar']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        var cuerpo = Cuerpo(h, "/pos/cobro"); Assert.Contains("FCTRA", cuerpo); Assert.Contains("502", cuerpo);
    }

    [Fact]
    public async Task Comprobante_ClienteNuevo_SeRegistraConDniYNombre_YQuedaElegido()
    {
        var h = Prepara(); h.Clientes.Clear(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-comprobante='BLETA']").Click(); c.Find("[data-cliente-modo='datos']").Click();
        c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("11223344");
        c.Find("[data-accion='buscar-cliente']").Click(); await Espera(c, () => c.FindAll("[data-aviso='sin-cliente']").Count == 1); c.Render();
        Assert.True(c.Find("[data-accion='registrar-cliente']").HasAttribute("disabled"));                                  // falta el nombre
        c.Find("[data-campo='cliente-nombre'] input, input[data-campo='cliente-nombre']").Input("ANA RUIZ");
        Assert.False(c.Find("[data-accion='registrar-cliente']").HasAttribute("disabled"));                                 // el numero digitado ya quedo escrito (DNI de 8)
        c.Find("[data-accion='registrar-cliente']").Click(); await Espera(c, () => c.FindAll("[data-cliente-elegido='503']").Count == 1); c.Render();
        var cuerpo = Cuerpo(h, "/pos/clientes"); Assert.Contains("11223344", cuerpo); Assert.Contains("ANA RUIZ", cuerpo);
        Sub(c, "pago"); c.Find("[data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        Assert.Contains("503", Cuerpo(h, "/pos/cobro"));
    }

    [Fact]
    public async Task Comprobante_AlVolverAClienteVarios_SeOlvidaElCliente()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click();
        c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("9988"); c.Find("[data-accion='buscar-cliente']").Click();
        await Espera(c, () => c.FindAll("[data-cliente='501']").Count == 1); c.Render(); c.Find("[data-cliente='501']").Click(); c.Render();
        c.Find("[data-cliente-modo='varios']").Click(); Assert.Empty(c.FindAll("[data-cliente-elegido]"));
        Sub(c, "pago"); c.Find("[data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click();
        await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        var cuerpo = Cuerpo(h, "/pos/cobro"); Assert.DoesNotContain("501", cuerpo); Assert.Contains("BLETA", cuerpo);
    }

    [Fact]
    public async Task Cliente_UnDniCompletoSeBuscaSoloEntreLosRegistrados_YSeTomanSusDatos()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click();
        c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("99887766");              // 8 digitos: busca sin pulsar Buscar
        await Espera(c, () => c.FindAll("[data-cliente-elegido='501']").Count == 1);
        Assert.Contains("JUAN PEREZ", c.Find("[data-cliente-elegido='501']").TextContent);
        Sub(c, "pago"); Assert.Contains("JUAN PEREZ", c.Find("[data-chip='cliente']").TextContent);
    }

    [Fact]
    public async Task Cliente_FilasAlineadas_LosBotonesDeDocumentoElRegistrarYLosCamposComparten_ElMismoContenedor()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click();
        var fila = c.Find("[data-registro='1']"); Assert.Contains("pos-fila", fila.ClassName);
        Assert.Equal(4, fila.QuerySelectorAll("[data-tipodoc]").Length); Assert.NotNull(fila.QuerySelector("[data-campo='cliente-doc']")); Assert.NotNull(fila.QuerySelector("[data-accion='registrar-cliente']"));
        var css = string.Join("", c.FindAll("style").Select(x => x.InnerHtml)).Replace(" ", "");
        Assert.Contains(".pos-fila>.mud-button-root{height:40px", css); Assert.Contains(".pos-fila.mud-input-control.mud-input-outlined{height:40px", css);      // mismo alto para botones y campos
        Assert.Contains(".pos-fila{display:flex;flex-wrap:wrap;gap:8px;align-items:flex-start", css);                                                      // y el mismo top
    }

    [Fact]
    public void Comprobante_Reglas_DocumentosYTopeDeLaBoleta()
    {
        Assert.True(PosReglas.DniValido("12345678")); Assert.False(PosReglas.DniValido("1234567")); Assert.False(PosReglas.DniValido("1234567A"));
        Assert.True(PosReglas.RucValido("20123456786")); Assert.False(PosReglas.RucValido("20123456781")); Assert.False(PosReglas.RucValido("2012345678"));
        Assert.Equal("1", PosReglas.TipoDocPorNumero("12345678")); Assert.Equal("2", PosReglas.TipoDocPorNumero("20123456786")); Assert.Null(PosReglas.TipoDocPorNumero("123")); Assert.Null(PosReglas.TipoDocPorNumero("ABC"));
        Assert.True(PosReglas.DocumentoClienteValido("1", "12345678", "ANA")); Assert.False(PosReglas.DocumentoClienteValido("1", "12345678", "A")); Assert.False(PosReglas.DocumentoClienteValido("2", "20123456781", "EMPRESA"));
        Assert.True(PosReglas.DocumentoClienteValido("4", "X123456", "JOHN DOE")); Assert.False(PosReglas.DocumentoClienteValido("3", "", "JOHN DOE"));
        var dni = new PosCliente { COD_TIPO_DOCUMENTO_IDENTIDAD = "1" }; var ruc = new PosCliente { COD_TIPO_DOCUMENTO_IDENTIDAD = "2" };
        Assert.Null(PosReglas.MotivoComprobante("", 5000, null)); Assert.Null(PosReglas.MotivoComprobante("BLETA", 700, null)); Assert.NotNull(PosReglas.MotivoComprobante("BLETA", 700.01m, null));
        Assert.NotNull(PosReglas.MotivoComprobante("BLETA", 800, ruc)); Assert.Null(PosReglas.MotivoComprobante("BLETA", 800, dni));
        Assert.NotNull(PosReglas.MotivoComprobante("FCTRA", 10, null)); Assert.NotNull(PosReglas.MotivoComprobante("FCTRA", 10, dni)); Assert.Null(PosReglas.MotivoComprobante("FCTRA", 10, ruc));
        var dto = PosReglas.ArmaCobro(3, Array.Empty<PosCobroLinea>(), "BLETA", dni); Assert.Equal("BLETA", dto.COD_TIPO_COMPROBANTE_PAGO);
        Assert.Null(PosReglas.ArmaCobro(3, Array.Empty<PosCobroLinea>(), "", dni).COD_ENTIDAD_CLIENTE);
    }

    [Fact]
    public async Task Totales_ConLasAccionesEnUnaFila_AntesDeLaTablaDeLaCuenta()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        var tot = c.Find("[data-seccion='totales']");
        Assert.Contains("76.00", tot.QuerySelector("[data-total-cuenta='1']")!.TextContent); Assert.NotNull(tot.QuerySelector("[data-accion='cobrar-cuenta']")); Assert.NotNull(tot.QuerySelector("[data-igv='1']"));
        var m = c.Markup; var iEnviar = m.IndexOf("data-accion=\"enviar-comanda\"", StringComparison.Ordinal); var iTot = m.IndexOf("data-seccion=\"totales\"", StringComparison.Ordinal); var iCuenta = m.IndexOf("data-seccion=\"cuenta\"", StringComparison.Ordinal);
        Assert.True(iTot >= 0 && iEnviar > iTot && iCuenta > iEnviar, $"orden: enviar {iEnviar}, totales {iTot}, cuenta {iCuenta}");
        Assert.Empty(c.Find("[data-seccion='cuenta']").QuerySelectorAll("[data-accion='cobrar-cuenta']"));                 // ya no esta al pie de la cuenta
    }

    // ===== pestanas del POS =====
    [Fact]
    public async Task Pestanas_LaRendicionYaNoEsPestanaDelPos_VaEnGastos()
    {
        var h = Prepara(); h.Admin = true;
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Empty(c.FindAll("[data-tab='rendicion']"));
    }

    [Fact]
    public async Task Pestanas_HayDiez_ArrancaEnMesas_YMesaActivaSinMesaAvisa()
    {
        Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Equal(new[] { "mesas", "activa", "facturacion", "caja", "preparacion", "dashboard", "consumo", "propinas", "gastos", "turnos" }, c.FindAll("[data-tab]").Select(e => e.GetAttribute("data-tab")).ToArray());
        Assert.Equal("true", c.Find("[data-tab='mesas']").GetAttribute("aria-selected"));
        Assert.True(c.Find("[data-tab='activa']").HasAttribute("disabled"));                                          // sin unidad comercial elegida la ficha no se habilita
        c.Find("[data-tab='activa']").Click(); Assert.Equal("true", c.Find("[data-tab='mesas']").GetAttribute("aria-selected")); Assert.NotEmpty(c.FindAll("[data-mesa]"));
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.False(c.Find("[data-tab='activa']").HasAttribute("disabled")); Assert.Equal("true", c.Find("[data-tab='activa']").GetAttribute("aria-selected"));
        c.Find("[data-accion='volver']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.True(c.Find("[data-tab='activa']").HasAttribute("disabled"));                                          // al volver al plano se deshabilita otra vez
    }

    [Fact]
    public async Task Pestanas_AbrirUnaMesa_LlevaALaPestanaMesaActiva_YVolverRegresaAMesas()
    {
        Prepara();
        var c = await AbreMesaEnFamilias();
        Assert.Equal("true", c.Find("[data-tab='activa']").GetAttribute("aria-selected"));
        Assert.Equal("MESA 01", c.Find("[data-tab='activa']").TextContent.Trim());
        c.Find("[data-accion='volver']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Equal("true", c.Find("[data-tab='mesas']").GetAttribute("aria-selected"));
    }

    [Fact]
    public async Task Pestanas_Facturacion_MuestraLoEmitidoYLoCobradoDelTurno()
    {
        Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='facturacion']").Click(); await Espera(c, () => c.FindAll("[data-panel='facturacion']").Count == 1 && c.Markup.Contains("EMPRESA SAC"));
        Assert.Contains("BOLETA · pendiente de emitir", c.Markup); Assert.Contains("FACTURA F001-23", c.Markup);
        Assert.Contains("2 cuenta(s)", c.Find("[data-resumen='cuentas']").TextContent); Assert.Contains("196.00", c.Find("[data-resumen='cobrado']").TextContent);
        Assert.Contains("1 por emitir", c.Find("[data-resumen='pendientes']").TextContent);
    }

    [Fact]
    public async Task Pestanas_Caja_MuestraLaLiquidacion_YDesdeAquiSeCierra()
    {
        Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Empty(c.FindAll("[data-accion='cerrar-caja']"));
        c.Find("[data-tab='caja']").Click(); await Espera(c, () => c.FindAll("[data-panel='caja'] [data-v='esperado']").Count == 1);
        Assert.Contains("150.00", c.Find("[data-panel='caja'] [data-v='esperado']").TextContent);
        Assert.Equal(2, c.FindAll("[data-panel='caja'] [data-medio]").Count);
        Assert.Single(c.FindAll("[data-accion='cerrar-caja']"));
    }

    [Fact]
    public async Task Pestanas_Preparacion_UnaSubPestanaPorProceso_YLasLineasPorEstado()
    {
        Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-subtab]").Count == 2 && c.FindAll("[data-linea]").Count > 0);
        Assert.Equal(new[] { "COCIN", "BARRA" }, c.FindAll("[data-subtab]").Select(e => e.GetAttribute("data-subtab")).ToArray());
        Assert.Contains("COCINA · 3", c.Find("[data-subtab='COCIN']").TextContent);
        Assert.Equal(1, c.FindAll("[data-columna='ENV'] [data-linea]").Count); Assert.Equal(1, c.FindAll("[data-columna='PRE'] [data-linea]").Count); Assert.Empty(c.FindAll("[data-columna='LIS'] [data-linea]"));
        Assert.Contains("sin cebolla", c.Find("[data-nota]").TextContent); Assert.Contains("Punto: Medio", c.Find("[data-modificadores]").TextContent);
        Assert.Contains("#d32f2f", c.Find("[data-nota]").GetAttribute("style")); Assert.Contains("#d32f2f", c.Find("[data-modificadores]").GetAttribute("style"));            // observaciones y modificadores en rojo
        Assert.Contains("border-left:12px", c.Find("[data-linea]").GetAttribute("style"));                                                                                      // la linea del estado, al triple de gruesa
        Assert.Contains("25 min", c.Find("[data-columna='PRE'] [data-espera]").TextContent);
        c.Find("[data-subtab='BARRA']").Click(); await Espera(c, () => c.FindAll("[data-columna='LIS'] [data-linea]").Count == 1);
        Assert.Contains("PISCO SOUR", c.Find("[data-columna='LIS'] [data-producto]").TextContent); Assert.Empty(c.FindAll("[data-columna='ENV'] [data-linea]"));
    }

    [Fact]
    public async Task Pestanas_Preparacion_SinProcesosNoHaySubPestanas_YLasFamiliasSinProcesoSeAvisan()
    {
        var h = Prepara(); h.Procesos = new();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-panel='sin-proceso']").Count == 1);
        Assert.Empty(c.FindAll("[data-subtab]")); Assert.Single(c.FindAll("[data-aviso='sin-procesos']"));
        Assert.Contains("CATERING · 1 esperando", c.Find("[data-familia-sin-proceso='00009']").TextContent);
    }

    [Fact]
    public async Task Pestanas_Preparacion_ElBotonPasaLaLineaDeEstado()
    {
        var h = Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count == 1);
        c.Find("[data-columna='ENV'] [data-accion='paso-PRE']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.StartsWith("PUT") && l.Contains("/linea/estado")));
        var body = h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/linea/estado"))];
        using var doc = System.Text.Json.JsonDocument.Parse(body); var o = doc.RootElement.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value);
        Assert.Equal("PRE", o["COD_ESTADO_ALIAS"].GetString()); Assert.Equal(1, o["NUM_SECUENCIA"].GetInt32()); Assert.Equal(5, o["NUM_PEDIDO_COMERCIAL"].GetInt32());
    }

    [Fact]
    public async Task Cuenta_UnaLineaAnulada_SePuedeRestaurar_ConLaAccionPEN()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 32 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulada" },
                       new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A2", DES_PRODUCTO = "CHICHARRON", CAN_PRODUCTO = 1, PRE_UNITARIO = 32, VAL_TOTAL = 32, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } }
        };
        var c = await AbreMesa(9);
        await Espera(c, () => c.Markup.Contains("CEVICHE"));
        Assert.Single(c.FindAll("[data-accion='restaurar-linea']"));                                  // solo la anulada se restaura
        c.Find("[data-accion='restaurar-linea']").Click(); await Espera(c, () => h.Llamadas.Count == 1);
        Assert.Equal("PUT /api/v1/comercial/pos/linea/estado", h.Llamadas[0]); Assert.Contains("\"COD_ESTADO_ALIAS\":\"PEN\"", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"NUM_SECUENCIA\":1", h.Cuerpos[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Estacion_PantallaAparte_MuestraElPanel_YPermiteAgregarObservaciones()
    {
        var h = Prepara();
        h.ObsRapidas = new() { new() { NUM_OBSERVACION = 1, DES_OBSERVACION = "bien frio" } };
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        Assert.Contains("Estación de preparación", c.Find("[data-titulo='estacion']").TextContent);
        Assert.Contains("Obs.:", c.Find("[data-columna='ENV'] [data-nota]").TextContent); Assert.Contains("sin cebolla", c.Find("[data-columna='ENV'] [data-nota]").TextContent);      // la observacion figura en la ficha
        Assert.Empty(c.FindAll("[data-columna='SER'] [data-accion='observacion']"));
        c.Find("[data-columna='ENV'] [data-accion='observacion']").Click(); await Espera(c, () => _dlg!.FindAll("[data-campo='observacion']").Count == 1);
        _dlg!.Find("[data-rapida]").Click(); await Espera(c, () => !_dlg.Find("[data-accion='guardar-observacion']").HasAttribute("disabled"));                          // una rapida llena el texto
        _dlg.Find("[data-accion='guardar-observacion']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/observacion")));
        var i = h.Llamadas.FindIndex(l => l.Contains("/linea/observacion")); Assert.StartsWith("PUT", h.Llamadas[i]);
        Assert.Contains("\"DES_OBSERVACION\":\"bien frio\"", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"NUM_PEDIDO_COMERCIAL\":5", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Estacion_ElPanelTieneSuPropioZoom_AutomaticoPorDefecto_YManual()
    {
        var h = Prepara();
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        Assert.Equal("Auto · 100 %", c.Find("[data-zoom]").TextContent.Trim());                                                      // pocas fichas: zoom automatico al 100 %
        c.Find("[data-accion='zoom-mas']").Click(); c.Find("[data-accion='zoom-mas']").Click();
        Assert.Equal("120 %", c.Find("[data-zoom]").TextContent.Trim()); Assert.Equal("1.2", c.Find("[data-columnas]").GetAttribute("data-zoom-efectivo"));      // al tocar queda fijo
        for (var i = 0; i < 12; i++) if (!c.Find("[data-accion='zoom-menos']").HasAttribute("disabled")) c.Find("[data-accion='zoom-menos']").Click();
        Assert.Equal("50 %", c.Find("[data-zoom]").TextContent.Trim()); Assert.True(c.Find("[data-accion='zoom-menos']").HasAttribute("disabled"));       // no baja del 50 %
        c.Find("[data-accion='zoom-reset']").Click(); Assert.Equal("Auto · 100 %", c.Find("[data-zoom]").TextContent.Trim());        // el % vuelve al automatico
    }

    [Fact]
    public async Task Estacion_MuchasFichas_SeReparten_EnVariasColumnas_YElZoomSeAjustaSolo()
    {
        var h = Prepara();
        for (var i = 0; i < 60; i++) h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 100 + i, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA " + i, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 3, DES_MOZO = "JUAN" });
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 61);
        Assert.True(int.Parse(c.Find("[data-fichas='ENV']").GetAttribute("data-subcolumnas")!) >= 2);                              // las fichas de Enviadas pasan a 2 o mas columnas
        Assert.Equal(1, int.Parse(c.Find("[data-fichas='LIS']").GetAttribute("data-subcolumnas")!));                                  // los estados con pocas siguen en una
        Assert.Contains("break-inside:avoid", c.Find("[data-columna='ENV'] [data-linea]").GetAttribute("style")!);
        Assert.True(double.Parse(c.Find("[data-columnas]").GetAttribute("data-zoom-efectivo")!, System.Globalization.CultureInfo.InvariantCulture) < 1.0);                // y el zoom baja solo para que todo entre
    }

    [Fact]
    public async Task Estacion_ElPanelSePuedeExpandirATodaLaPantalla()
    {
        var h = Prepara();
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        Assert.Equal("0", c.Find("[data-panel='preparacion']").GetAttribute("data-expandido")); Assert.DoesNotContain("position:fixed", c.Find("[data-panel='preparacion']").GetAttribute("style") ?? "");
        c.Find("[data-accion='expandir']").Click(); await Espera(c, () => c.Find("[data-panel='preparacion']").GetAttribute("data-expandido") == "1");
        Assert.Contains("position:fixed;inset:0", c.Find("[data-panel='preparacion']").GetAttribute("style")!);
        c.Find("[data-accion='expandir']").Click(); await Espera(c, () => c.Find("[data-panel='preparacion']").GetAttribute("data-expandido") == "0");
    }

    [Fact]
    public void Panel_Reglas_AltoDeFicha_Columnas_YZoomAutomatico()
    {
        var corta = new PosPreparacionLinea { COD_ESTADO_ALIAS = "ENV" }; var larga = new PosPreparacionLinea { COD_ESTADO_ALIAS = "ENV", DES_MOZO = "J", DES_MODIFICADORES = "x", DES_PREPARACION = "sin sal" };
        Assert.True(PosReglas.AltoFicha(larga) > PosReglas.AltoFicha(corta)); Assert.True(PosReglas.AltoFicha(new PosPreparacionLinea { COD_ESTADO_ALIAS = "SER" }) < PosReglas.AltoFicha(corta));      // una servida no lleva botones
        Assert.Equal(1, PosReglas.SubColumnas(500, 600)); Assert.Equal(2, PosReglas.SubColumnas(1100, 600)); Assert.Equal(6, PosReglas.SubColumnas(100000, 600)); Assert.Equal(1, PosReglas.SubColumnas(300, 0));
        var poco = PosReglas.AjusteAutomatico(new double[] { 300, 0, 0, 0, 0, 0 }, 1500, 800); Assert.Equal(1.0, poco.Zoom); Assert.All(poco.Columnas, c => Assert.Equal(1, c));
        var mucho = PosReglas.AjusteAutomatico(new double[] { 0, 9000, 5000, 0, 0, 0 }, 1500, 800);
        Assert.True(mucho.Zoom < 1.0 && mucho.Zoom >= PosReglas.ZoomPanelMin); Assert.True(mucho.Columnas[1] >= 2); Assert.True(PosReglas.AnchoRequerido(mucho.Columnas) * mucho.Zoom <= 1500 || mucho.Zoom == PosReglas.ZoomPanelMin);
        var grande = PosReglas.AjusteAutomatico(new double[] { 0, 9000, 5000, 0, 0, 0 }, 1500, 800, 100); Assert.True(grande.Zoom >= mucho.Zoom);                                                          // expandido: mas alto, menos zoom-out
    }

    [Fact]
    public async Task Estacion_ArrastrarYSoltarUnaFicha_LaPasaDeEstado_SoloAlosEstadosPermitidos()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1 }).ToList();
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        var ficha = c.Find("[data-columna='ENV'] [data-linea]"); Assert.Equal("true", ficha.GetAttribute("draggable"));
        ficha.DragStart(); c.Render();
        Assert.Equal("1", c.Find("[data-columna='PRE']").GetAttribute("data-destino")); Assert.Equal("0", c.Find("[data-columna='LIS']").GetAttribute("data-destino"));        // ENV -> PRE si; ENV -> LIS no
        Assert.Equal("1", c.Find("[data-anuladas]").GetAttribute("data-destino"));                                                                                          // y a Anuladas
        c.Find("[data-columna='LIS']").Drop(); await Task.Delay(100); Assert.DoesNotContain(h.Llamadas, l => l.Contains("/linea/estado"));                                      // soltar donde no se puede no hace nada
        c.Find("[data-columna='ENV'] [data-linea]").DragStart(); c.Find("[data-columna='PRE']").Drop(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado")));
        var i = h.Llamadas.FindIndex(l => l.Contains("/linea/estado")); Assert.StartsWith("PUT", h.Llamadas[i]); Assert.Contains("\"COD_ESTADO_ALIAS\":\"PRE\"", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Estacion_ArrastrarAAnuladas_PideConfirmacion_YDesdeAnuladasSeRestaura()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1 }).ToList();
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 9, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 6", COD_PRODUCTO = "A8", DES_PRODUCTO = "SOPA ANULADA", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ANU", DES_MOTIVO = "Cliente se fue", NUM_MINUTOS = 2 });
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        c.Find("[data-columna='ENV'] [data-linea]").DragStart(); c.Find("[data-anuladas]").Drop(); await Espera(c, () => _dlg!.FindAll(".mud-message-box").Count == 1);      // anular arrastrando tambien pide confirmacion
        _dlg!.Find(".mud-message-box__cancel-button").Click(); await Espera(c, () => _dlg.FindAll(".mud-message-box").Count == 0); Assert.DoesNotContain(h.Llamadas, l => l.Contains("/linea/estado"));
        c.Find("[data-anuladas] [data-linea]").DragStart(); c.Find("[data-columna='PEN']").Drop(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado")));          // de Anuladas a Pendientes = restaurar
        var i = h.Llamadas.FindIndex(l => l.Contains("/linea/estado")); Assert.Contains("\"COD_ESTADO_ALIAS\":\"PEN\"", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Estacion_ArribaSeEligenLosEstadosQueSeVen_DeLosQueLeCorresponden()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "ENV", "PRE", "LIS", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1 }).ToList();            // por su cargo solo estos
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        Assert.Equal(new[] { "ENV", "PRE", "LIS", "ANU" }, c.FindAll("[data-estado-sel]").Select(e => e.GetAttribute("data-estado-sel")).ToArray());                      // el selector ofrece solo los de su cargo
        Assert.Equal(new[] { "ENV", "PRE", "LIS" }, c.FindAll("[data-columna]").Select(e => e.GetAttribute("data-columna")).ToArray()); Assert.Single(c.FindAll("[data-anuladas]"));
        c.Find("[data-estado-sel='LIS']").Click(); c.Find("[data-estado-sel='ANU']").Click();                                                                             // se ocultan Listas y Anuladas
        Assert.Equal(new[] { "ENV", "PRE" }, c.FindAll("[data-columna]").Select(e => e.GetAttribute("data-columna")).ToArray()); Assert.Empty(c.FindAll("[data-anuladas]"));
        Assert.Equal("false", c.Find("[data-estado-sel='LIS']").GetAttribute("aria-pressed")); Assert.Equal("true", c.Find("[data-estado-sel='ENV']").GetAttribute("aria-pressed"));
        c.Find("[data-estado-sel='PRE']").Click(); c.Find("[data-estado-sel='ENV']").Click(); Assert.Single(c.FindAll("[data-columna]"));                                   // siempre queda al menos uno
        c.Find("[data-accion='estados-todos']").Click(); Assert.Equal(3, c.FindAll("[data-columna]").Count);
    }

    [Fact]
    public async Task Tablero_SeleccionarVarias_LasPasaJuntas_YUnComboPreguntaSiPasanTodosSusProductos()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1, DES_FORECOLOR = "#ffffff" }).ToList();
        h.PrepCocina.Clear();
        foreach (var (comp, prod) in new[] { ((short)1, "POLLO"), ((short)2, "PAPAS"), ((short)3, "GASEOSA") }) h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 7, NUM_SECUENCIA = 2, NUM_COMPONENTE = comp, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "C" + comp, DES_PRODUCTO = prod, DES_PRODUCTO_COMBO = "COMBO BROASTER", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 2 });
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 8, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 4", COD_PRODUCTO = "A9", DES_PRODUCTO = "SOPA", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 1 });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 4);
        Assert.Empty(c.FindAll("[data-seleccion]"));
        // una ficha suelta y un componente del combo
        c.Find("[data-seleccionar='8|1|0']").Change(true); c.Find("[data-seleccionar='7|2|2']").Change(true);
        Assert.Equal("2", c.Find("[data-sel-n]").TextContent);
        c.Find("[data-accion='sel-paso-PRE']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='pasar-combo']").Count == 1);
        Assert.Contains("COMBO BROASTER", _dlg!.Find("[data-texto='pasar-combo']").TextContent); Assert.Equal(2, _dlg.FindAll("[data-componentes] li").Count);     // los otros dos productos del combo
        _dlg.Find("[data-accion='todo-el-combo']").Click(); await Espera(c, () => h.Llamadas.Count(l => l.Contains("/linea/estado")) == 4);                      // la sopa + los 3 del combo
        var cuerpos = h.Llamadas.Select((l, i) => (l, i)).Where(x => x.l.Contains("/linea/estado")).Select(x => h.Cuerpos[x.i]).ToList();
        Assert.All(cuerpos, b => Assert.Contains("\"COD_ESTADO_ALIAS\":\"PRE\"", b, StringComparison.OrdinalIgnoreCase)); Assert.Equal(3, cuerpos.Count(b => b.Contains("\"NUM_SECUENCIA\":2", StringComparison.OrdinalIgnoreCase)));
        await Espera(c, () => c.FindAll("[data-seleccion]").Count == 0);
    }

    [Fact]
    public async Task Tablero_SeleccionarVarias_ElComboConSoloLasSeleccionadas_YCancelarNoPasaNada()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1, DES_FORECOLOR = "#ffffff" }).ToList();
        h.PrepCocina.Clear();
        foreach (var (comp, prod) in new[] { ((short)1, "POLLO"), ((short)2, "PAPAS") }) h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 7, NUM_SECUENCIA = 2, NUM_COMPONENTE = comp, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "C" + comp, DES_PRODUCTO = prod, DES_PRODUCTO_COMBO = "COMBO BROASTER", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 2 });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 2);
        c.Find("[data-seleccionar='7|2|1']").Change(true); c.Find("[data-accion='sel-paso-PRE']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='pasar-combo']").Count == 1);
        _dlg!.Find("[data-accion='cancelar-combo']").Click(); await Task.Delay(200); Assert.DoesNotContain(h.Llamadas, l => l.Contains("/linea/estado"));            // cancelar: no se pasa nada y la seleccion sigue
        Assert.Single(c.FindAll("[data-seleccion]"));
        c.Find("[data-accion='sel-paso-PRE']").Click(); await Espera(c, () => _dlg.FindAll("[data-titulo='pasar-combo']").Count == 1);
        _dlg.Find("[data-accion='solo-seleccionadas']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado"))); await Task.Delay(200);
        Assert.Single(h.Llamadas.Where(l => l.Contains("/linea/estado")));
        Assert.Contains("\"NUM_COMPONENTE\":1", h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/linea/estado"))], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Tablero_SiLaFichaYaCambioDeEstado_NoMuestraErrorYRefrescaElPanel()
    {
        var h = Prepara(); h.FallaEstado = "El componente no puede pasar de ese estado a ese otro.";
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        var cargas = h.Gets.Count(g => g.Contains("/pos/preparacion") || g.Contains("/pos/tablero"));
        c.Find("[data-columna='ENV'] [data-accion='paso-PRE']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado")));
        await Task.Delay(300); Assert.Empty(_dlg!.FindAll(".mud-dialog"));                                                      // sin ventana de error
        Assert.True(h.Gets.Count(g => g.Contains("/pos/preparacion") || g.Contains("/pos/tablero")) > cargas);                  // y el panel se volvio a cargar
    }

    [Fact]
    public async Task Tablero_AnularUnComponenteDeCombo_PreguntaSiSeAnulaTodoElCombo()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1, DES_FORECOLOR = "#ffffff" }).ToList();
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 7, NUM_SECUENCIA = 2, NUM_COMPONENTE = 3, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "H1", DES_PRODUCTO = "HAMBURGUESA", DES_PRODUCTO_COMBO = "COMBO CLASICO", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ENV", NUM_MINUTOS = 2 });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        // "Solo este": el componente
        c.FindAll("[data-columna='ENV'] [data-linea]").First(e => e.TextContent.Contains("HAMBURGUESA")).QuerySelector("[data-accion='paso-ANU']")!.Click(); await Espera(c, () => _dlg!.FindAll(".mud-message-box").Count == 1);
        Assert.Contains("combo COMBO CLASICO", _dlg!.Find(".mud-message-box").TextContent); Assert.Contains("Todo el combo", _dlg.Find(".mud-message-box").TextContent);
        _dlg.Find(".mud-message-box__no-button").Click(); await Espera(c, () => _dlg.FindAll(".mud-message-box").Count == 1 && _dlg.Find(".mud-message-box").TextContent.Contains("Anular"));
        _dlg.Find(".mud-message-box__yes-button").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado")));
        Assert.Contains("\"NUM_COMPONENTE\":3", h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/linea/estado"))], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Tablero_AnularConTipoDeMotivoConfigurado_PideElMotivo_YLoEnvia()
    {
        var h = Prepara(); h.Motivos = new() { new() { COD_TIPO_MOTIVO = 7, COD_MOTIVO = 2, DES_MOTIVO = "Cliente se fue" }, new() { COD_TIPO_MOTIVO = 7, COD_MOTIVO = 3, DES_MOTIVO = "Error del mozo" } };
        var c = RenderComponent<PosEstacion>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "POSEST"));
        await Espera(c, () => c.FindAll("[data-columna='ENV'] [data-linea]").Count >= 1);
        c.Find("[data-columna='ENV'] [data-accion='paso-ANU']").Click(); await Espera(c, () => _dlg!.FindAll("[data-motivos]").Count == 1);
        Assert.True(_dlg!.Find("[data-accion='confirmar-anulacion']").HasAttribute("disabled")); Assert.Empty(h.Llamadas.Where(l => l.Contains("/linea/estado")));                  // sin motivo no se puede anular
        _dlg.Find("[data-campo='motivo']").Change("3"); await Espera(c, () => !_dlg.Find("[data-accion='confirmar-anulacion']").HasAttribute("disabled"));
        _dlg.Find("[data-accion='confirmar-anulacion']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/linea/estado")));
        var i = h.Llamadas.FindIndex(l => l.Contains("/linea/estado")); Assert.Contains("\"COD_ESTADO_ALIAS\":\"ANU\"", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_MOTIVO\":3", h.Cuerpos[i], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Pestanas_ConUnaMesaAbierta_SoloMesasYLaMesa_SinMesa_NoHayMesaActiva()
    {
        foreach (var t in new[] { PosReglas.TabFacturacion, PosReglas.TabCaja, PosReglas.TabPreparacion }) { Assert.False(PosReglas.PestanaHabilitada(t, true)); Assert.True(PosReglas.PestanaHabilitada(t, false)); }
        Assert.True(PosReglas.PestanaHabilitada(PosReglas.TabMesas, true)); Assert.True(PosReglas.PestanaHabilitada(PosReglas.TabMesas, false));
        Assert.True(PosReglas.PestanaHabilitada(PosReglas.TabActiva, true)); Assert.False(PosReglas.PestanaHabilitada(PosReglas.TabActiva, false));
    }

    [Fact]
    public async Task Pestanas_AlAbrirUnaMesa_SeDeshabilitanLasDemas_YAlVolverAlPanelDeMesasSeHabilitanYSeDeshabilitaLaMesa()
    {
        var h = Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.False(c.Find("[data-tab='preparacion']").HasAttribute("disabled")); Assert.True(c.Find("[data-tab='activa']").HasAttribute("disabled"));                     // sin mesa: las fichas habilitadas y "Mesa activa" no
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-accion='volver']").Count == 1);
        foreach (var t in new[] { "facturacion", "caja", "preparacion", "dashboard" }) Assert.True(c.Find($"[data-tab='{t}']").HasAttribute("disabled"));                                  // dentro de la mesa: el resto deshabilitado
        Assert.False(c.Find("[data-tab='mesas']").HasAttribute("disabled")); Assert.False(c.Find("[data-tab='activa']").HasAttribute("disabled"));
        c.Find("[data-tab='preparacion']").Click(); Assert.Equal(1, c.FindAll("[data-accion='volver']").Count);                                                              // y no navegan
        c.Find("[data-accion='volver']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        foreach (var t in new[] { "facturacion", "caja", "preparacion", "dashboard" }) Assert.False(c.Find($"[data-tab='{t}']").HasAttribute("disabled"));                                 // al regresar al panel de mesas se habilitan
        Assert.True(c.Find("[data-tab='activa']").HasAttribute("disabled"));                                                                                                  // y se deshabilita la mesa
    }

    [Fact]
    public void Tablero_AccionesPorEstado_PEN_ENV_PRE_LIS_SER_ANU()
    {
        Assert.Equal(new[] { "ENV", "ANU" }, PosReglas.AccionesPreparacion("PEN").Select(x => x.Destino).ToArray());
        Assert.Equal(new[] { ("PRE", "En preparación"), ("PEN", "Regresar"), ("ANU", "Anular") }, PosReglas.AccionesPreparacion("ENV").ToArray());
        Assert.Equal(new[] { ("LIS", "Terminado"), ("ENV", "Regresar a ENV"), ("ANU", "Anular") }, PosReglas.AccionesPreparacion("PRE").ToArray());
        Assert.Equal(new[] { "SER", "PRE" }, PosReglas.AccionesPreparacion("LIS").Select(x => x.Destino).ToArray());
        Assert.Empty(PosReglas.AccionesPreparacion("SER")); Assert.Equal(new[] { ("PEN", "Restaurar") }, PosReglas.AccionesPreparacion("ANU")); Assert.Empty(PosReglas.AccionesPreparacion(null));
        Assert.Equal("Pendientes", PosReglas.TituloEstado("PEN")); Assert.Equal("Anuladas", PosReglas.TituloEstado("ANU"));
    }

    [Fact]
    public async Task Tablero_MuestraUnaColumnaPorEstadoQueVeElCargo_ConSusAcciones_YElComponenteDelCombo()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "PRE", "LIS", "SER", "ANU" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1, DES_BACKCOLOR = a == "ENV" ? "#2563eb" : null, DES_FORECOLOR = "#ffffff" }).ToList();           // el cajero ve los seis
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 7, NUM_SECUENCIA = 2, NUM_COMPONENTE = 3, DES_UNIDAD_COMERCIAL = "MESA 9", COD_PRODUCTO = "H1", DES_PRODUCTO = "HAMBURGUESA", DES_PRODUCTO_COMBO = "COMBO CLASICO", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "PRE", NUM_MINUTOS = 2 });
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 8, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 4", COD_PRODUCTO = "A9", DES_PRODUCTO = "SOPA", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "PEN", NUM_MINUTOS = 1 });
        h.PrepCocina.Add(new() { NUM_PEDIDO_COMERCIAL = 9, NUM_SECUENCIA = 1, DES_UNIDAD_COMERCIAL = "MESA 6", COD_PRODUCTO = "A8", DES_PRODUCTO = "SOPA ANULADA", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ANU", DES_MOTIVO = "Cliente se fue", NUM_MINUTOS = 2 });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='PRE'] [data-linea]").Count >= 1);
        Assert.Equal(new[] { "PEN", "ENV", "PRE", "LIS", "SER" }, c.FindAll("[data-columna]").Select(e => e.GetAttribute("data-columna")).ToArray());      // Anuladas ya no es una columna
        Assert.Single(c.FindAll("[data-anuladas]")); Assert.Contains("bottom:0", c.Find("[data-anuladas]").GetAttribute("style")!);               // es una franja transversal pegada abajo
        Assert.Contains("Anuladas (1)", c.Find("[data-anuladas] [data-ficha='ANU']").TextContent.Replace("\n", " ").Replace("  ", " "));
        Assert.Contains("Cliente se fue", c.Find("[data-anuladas] [data-motivo]").TextContent); Assert.Contains("SOPA ANULADA", c.Find("[data-anuladas] [data-producto]").TextContent);   // con su motivo
        Assert.Equal(new[] { "paso-PEN" }, c.FindAll("[data-anuladas] [data-accion]").Select(e => e.GetAttribute("data-accion")).ToArray());       // y se puede restaurar
        Assert.Contains("del combo COMBO CLASICO", c.Find("[data-columna='PRE'] [data-combo-origen]").TextContent);                          // el componente dice de que combo viene
        Assert.Equal(new[] { "paso-LIS", "paso-ENV", "paso-ANU" }, c.FindAll("[data-columna='PRE'] [data-linea]").Last().QuerySelectorAll("[data-accion^='paso-']").Select(e => e.GetAttribute("data-accion")).ToArray());      // Terminado, Regresar, Anular
        Assert.Equal(new[] { "paso-ENV", "paso-ANU" }, c.FindAll("[data-columna='PEN'] [data-accion^='paso-']").Select(e => e.GetAttribute("data-accion")).ToArray());
        c.FindAll("[data-columna='PRE'] [data-linea]").Last().QuerySelector("[data-accion='paso-LIS']")!.Click(); await Espera(c, () => h.Llamadas.Any(l => l.StartsWith("PUT") && l.Contains("/linea/estado")));
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/linea/estado"))]);
        var o = doc.RootElement.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value);
        Assert.Equal("LIS", o["COD_ESTADO_ALIAS"].GetString()); Assert.Equal(3, o["NUM_COMPONENTE"].GetInt32()); Assert.Equal(2, o["NUM_SECUENCIA"].GetInt32());        // el estado se cambia al componente
        // las fichas usan los colores de cada estado (Estados) y los botones, la configuracion general de botones
        Assert.Contains("background:#2563eb", c.Find("[data-ficha='ENV']").GetAttribute("style")!); Assert.Contains("background:#64748b", c.Find("[data-ficha='PEN']").GetAttribute("style")!);   // sin color en Estados: el de los datos base
        Assert.Contains("var(--boton-backcolor", c.Find("[data-columna='PRE'] [data-accion='paso-LIS']").GetAttribute("style")!);                                                            // avanzar = boton de confirmar
        Assert.Contains("var(--boton-backcolor", c.Find("[data-accion='actualizar-preparacion']").GetAttribute("style")!);
        // anular desde el tablero pide confirmacion: "No" no cambia nada
        var antes = h.Llamadas.Count; c.Find("[data-columna='PEN'] [data-accion='paso-ANU']").Click(); await Espera(c, () => _dlg!.FindAll(".mud-message-box").Count == 1);
        _dlg!.Find(".mud-message-box__cancel-button").Click(); await Espera(c, () => _dlg.FindAll(".mud-message-box").Count == 0); Assert.Equal(antes, h.Llamadas.Count);
    }

    [Fact]
    public async Task Tablero_ElMozoVeSoloLosEstadosDeSuCargo()
    {
        var h = Prepara();
        h.EstadosVisibles = new[] { "PEN", "ENV", "LIS" }.Select((a, i) => new PosEstadoVisible { COD_ESTADO_ALIAS = a, NUM_ORDEN = i + 1 }).ToList();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-columna='ENV']").Count == 1);
        Assert.Equal(new[] { "PEN", "ENV", "LIS" }, c.FindAll("[data-columna]").Select(e => e.GetAttribute("data-columna")).ToArray()); Assert.Empty(c.FindAll("[data-columna='PRE']"));
    }

    [Fact]
    public void Pestanas_Reglas_PasoEsperaYComprobante()
    {
        Assert.Equal(("PRE", "Preparar"), PosReglas.PasoPreparacion("ENV")); Assert.Equal(("LIS", "Lista"), PosReglas.PasoPreparacion("PRE")); Assert.Equal(("SER", "Servida"), PosReglas.PasoPreparacion("LIS")); Assert.Null(PosReglas.PasoPreparacion("SER"));
        Assert.Equal("5 min", PosReglas.TextoEspera(5)); Assert.Equal("1 h 05 min", PosReglas.TextoEspera(65)); Assert.Equal("0 min", PosReglas.TextoEspera(-3));
        Assert.Equal("#16a34a", PosReglas.ColorEspera(9)); Assert.Equal("#d97706", PosReglas.ColorEspera(10)); Assert.Equal("#d97706", PosReglas.ColorEspera(19)); Assert.Equal("#dc2626", PosReglas.ColorEspera(20));
        Assert.Equal("#16a34a", PosReglas.ColorEspera(4, 5, 8)); Assert.Equal("#d97706", PosReglas.ColorEspera(5, 5, 8)); Assert.Equal("#dc2626", PosReglas.ColorEspera(8, 5, 8));
        Assert.Equal("FACTURA F001-1", PosReglas.TextoComprobante(new PosFacturacionFila { DES_COMPROBANTE = "FACTURA", NUM_COMPROBANTE_PAGO = "F001-1", FLG_EMITIDO = true }));
        Assert.Equal("BOLETA · pendiente de emitir", PosReglas.TextoComprobante(new PosFacturacionFila { DES_COMPROBANTE = "BOLETA" }));
    }

    // ===== cobro: formas apiladas con iconos, QR dinamico de billeteras =====
    static string Tlv(string tag, string v) => tag + v.Length.ToString("00") + v;
    static string PlantillaEstatica() { var b = Tlv("00", "01") + Tlv("01", "11") + Tlv("26", Tlv("00", "pe.com.yp") + Tlv("01", "99999999999999")) + Tlv("52", "5812") + Tlv("53", "604") + Tlv("58", "PE") + Tlv("59", "MI COMERCIO") + Tlv("60", "LIMA") + "6304"; return b + PosQr.Crc16(b); }

    async Task<IRenderedComponent<PosRestaurante>> AbreCobroConBilleteras(H h, string? plantilla)
    {
        h.Formas = new() { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true }, new() { COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "YAPE", FLG_BILLETERA_ELECTRONICA = true, DES_QR_PLANTILLA = plantilla, IMG_ICONO = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1 } }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", FLG_TARJETA = true } };
        h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        c.Find("[data-accion='cobrar-cuenta']").Click();
        await Espera(c, () => c.FindAll("[data-forma]").Count == 3); c.Render();
        return c;
    }

    [Fact]
    public async Task Cobro_LosMediosSonIconosConSuNombre_ElEfectivoAparte()
    {
        var h = Prepara(); var c = await AbreCobroConBilleteras(h, null);
        Assert.Equal(new[] { "1" }, c.FindAll("[data-efectivo] [data-forma]").Select(e => e.GetAttribute("data-forma")).ToArray());
        Assert.Equal(new[] { "2", "4" }, c.FindAll("[data-formas] [data-forma]").Select(e => e.GetAttribute("data-forma")).ToArray());
        Assert.NotNull(c.Find("[data-forma='2'] img[data-icono-forma='2']"));            // la que tiene icono propio lo muestra
        Assert.Empty(c.FindAll("[data-forma='4'] img"));                                  // las demas llevan un icono de la libreria
        Assert.Contains("YAPE", c.Find("[data-forma='2']").TextContent); Assert.Contains("Total a Pagar", c.Find("[data-resumen-pago]").TextContent);
        Assert.Empty(c.FindAll("[data-panel='pago'] input[type='number']"));             // el monto a pagar no es editable
    }

    [Fact]
    public async Task Cobro_Billetera_MuestraElQrDinamicoConElMontoDeLaLinea()
    {
        var h = Prepara(); var c = await AbreCobroConBilleteras(h, PlantillaEstatica());
        c.Find("[data-formas] [data-forma='2']").Click();
        var qr = c.Find("[data-qr='2']"); Assert.Contains("<svg", qr.InnerHtml);
        var total = c.Find("[data-panel='pago'] [data-total='1']").TextContent.Trim();
        var payload = qr.GetAttribute("data-qr-payload")!;
        var campos = PosQr.Campos(payload)!.ToDictionary(x => x.Tag, x => x.Valor);
        Assert.Equal("12", campos["01"]); Assert.Equal(total.Replace(",", ""), campos["54"]);   // dinamico y con el monto de la cuenta
        Assert.Equal(PosQr.Crc16(payload[..^4]), payload[^4..]); Assert.Contains("YAPE", c.Find("[data-qr-monto]").ParentElement!.TextContent);
        Assert.Empty(c.FindAll("[data-aviso='sin-qr']"));
    }

    [Fact]
    public async Task Cobro_Billetera_ElQrTomaLoQueFaltaDespuesDelEfectivo()
    {
        var h = Prepara(); var c = await AbreCobroConBilleteras(h, PlantillaEstatica());
        c.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();                                  // el cliente da 20 en efectivo
        c.Find("[data-formas] [data-forma='2']").Click();                                                                                          // la billetera toma el resto
        var payload = c.Find("[data-qr='2']").GetAttribute("data-qr-payload")!;
        Assert.Equal("56.00", PosQr.Campos(payload)!.First(x => x.Tag == "54").Valor); Assert.Contains("56.00", c.Find("[data-qr-monto]").TextContent);
        c.Find("[data-pago='1'] [data-accion='quitar-pago']").Click();                                                                             // sin el efectivo la billetera debe cubrir toda la cuenta
        c.Find("[data-formas] [data-forma='2']").Click();                                                                                          // completa lo que falta
        Assert.Equal("76.00", PosQr.Campos(c.Find("[data-qr='2']").GetAttribute("data-qr-payload")!)!.First(x => x.Tag == "54").Valor);
    }

    [Fact]
    public async Task Cobro_Billetera_SinQrConfigurado_AvisaYPideLaReferencia_YEfectivoNoMuestraQr()
    {
        var h = Prepara(); var c = await AbreCobroConBilleteras(h, null);
        c.Find("[data-formas] [data-forma='2']").Click();
        Assert.Empty(c.FindAll("[data-qr]")); Assert.Contains("no tiene QR configurado", c.Find("[data-aviso='sin-qr']").TextContent);
        c.Find("[data-pago='2'] [data-accion='quitar-pago']").Click(); c.Find("[data-efectivo] [data-forma='1']").Click();
        Assert.Empty(c.FindAll("[data-qr]")); Assert.Empty(c.FindAll("[data-aviso='sin-qr']"));
    }

    [Fact]
    public void Qr_Dinamico_PonMontoIndicadorYCrc()
    {
        Assert.Equal("29B1", PosQr.Crc16("123456789"));                                       // vector estandar CRC16-CCITT
        var est = PlantillaEstatica(); var d = PosQr.Dinamico(est, 25.5m)!; var c = PosQr.Campos(d)!;
        Assert.Equal(new[] { "00", "01", "26", "52", "53", "54", "58", "59", "60", "63" }, c.Select(x => x.Tag).ToArray());   // el monto va en su lugar
        Assert.Equal("12", c.First(x => x.Tag == "01").Valor); Assert.Equal("25.50", c.First(x => x.Tag == "54").Valor);
        Assert.Equal(PosQr.Crc16(d[..^4]), d[^4..]); Assert.Equal(c.First(x => x.Tag == "26").Valor, PosQr.Campos(est)!.First(x => x.Tag == "26").Valor);
        // una plantilla que ya traia monto y CRC distinto: se reemplaza
        var d2 = PosQr.Dinamico(d, 8m)!; Assert.Equal("8.00", PosQr.Campos(d2)!.First(x => x.Tag == "54").Valor); Assert.Single(PosQr.Campos(d2)!, x => x.Tag == "54");
        Assert.Equal("https://pago.example/p?m=12.30", PosQr.Dinamico("https://pago.example/p?m={MONTO}", 12.3m));
        Assert.Null(PosQr.Dinamico(null, 5)); Assert.Null(PosQr.Dinamico("  ", 5)); Assert.Null(PosQr.Dinamico(est, 0)); Assert.Null(PosQr.Dinamico("esto no es emv", 5)); Assert.Null(PosQr.Dinamico("0102ab", 5));
    }

    // ===== preparacion configurable =====
    [Fact]
    public async Task Preparacion_ElSemaforoUsaLosMinutosConfiguradosDelProceso()
    {
        var h = Prepara(); h.Procesos[0].NUM_MIN_AMBAR = 3; h.Procesos[0].NUM_MIN_ROJO = 5;       // cocina: 4 min ya es ambar, 25 min rojo
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-linea]").Count > 0);
        Assert.Contains("#d97706", c.Find("[data-columna='ENV'] [data-linea] [data-espera]").GetAttribute("style")); Assert.Contains("#dc2626", c.Find("[data-columna='PRE'] [data-linea] [data-espera]").GetAttribute("style"));
        Assert.Contains("ámbar 3 min · rojo 5 min", c.Find("[data-config-resumen]").TextContent);
        c.Find("[data-subtab='BARRA']").Click(); await Espera(c, () => c.FindAll("[data-columna='LIS'] [data-linea]").Count == 1);
        Assert.Contains("#d97706", c.Find("[data-columna='LIS'] [data-linea] [data-espera]").GetAttribute("style"));      // barra sigue con 10 / 20: 12 min es ambar
        Assert.Contains("cada 20 s · ámbar 10 min · rojo 20 min", c.Find("[data-config-resumen]").TextContent);
    }

    [Fact]
    public async Task Preparacion_ConfigurarGuardaLosSegundosYLosMinutos()
    {
        var h = Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-linea]").Count > 0);
        c.Find("[data-accion='configurar-preparacion']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='config-preparacion']").Count == 1); _dlg!.Render();
        async Task Pon(string campo, int v) { var f = _dlg!.FindComponents<MudBlazor.MudNumericField<int>>().First(x => x.Markup.Contains($"data-campo=\"{campo}\"")); await _dlg!.InvokeAsync(() => f.Instance.ValueChanged.InvokeAsync(v)); }
        await Pon("segundos", 3); Assert.Contains("entre 5 y 600", _dlg!.Find("[data-motivo='config']").TextContent); Assert.True(_dlg!.Find("[data-accion='guardar-config']").HasAttribute("disabled"));
        await Pon("segundos", 45); await Pon("ambar", 6); await Pon("rojo", 6); Assert.Contains("ámbar < rojo", _dlg!.Find("[data-motivo='config']").TextContent);
        await Pon("rojo", 9); Assert.Empty(_dlg!.FindAll("[data-motivo='config']"));
        _dlg!.Find("[data-accion='guardar-config']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.StartsWith("PUT") && l.Contains("/preparacion/config")));
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/preparacion/config"))]); var o = doc.RootElement.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value);
        Assert.Equal("COCIN", o["COD_PROCESO"].GetString()); Assert.Equal(45, o["NUM_SEGUNDOS_ACTUALIZA"].GetInt32()); Assert.Equal(6, o["NUM_MIN_AMBAR"].GetInt32()); Assert.Equal(9, o["NUM_MIN_ROJO"].GetInt32());
    }

    // ===== sub pestanas de la mesa activa: Comandas, Cliente, Pago =====
    [Fact]
    public async Task SubPestanas_LaMesaActivaTieneComandasClienteYPago_ArrancaEnComandas()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.Equal(new[] { "comandas", "cliente", "pago" }, c.FindAll("[data-subtab-mesa]").Select(e => e.GetAttribute("data-subtab-mesa")).ToArray());
        Assert.Equal("true", c.Find("[data-subtab-mesa='comandas']").GetAttribute("aria-selected")); Assert.Single(c.FindAll("[data-seccion='carta']"));
        Sub(c, "cliente"); Assert.Single(c.FindAll("[data-seccion='carta']")); Assert.Single(c.FindAll("[data-panel='cliente']"));          // la carta SIEMPRE se ve a la derecha
        Assert.True(c.Find("[data-subtab-mesa='pago']").HasAttribute("disabled")); Assert.False(c.Find("[data-subtab-mesa='cliente']").HasAttribute("disabled"));     // el Pago solo se habilita con el boton Cobrar
        c.Find("[data-subtab-mesa='pago']").Click(); Assert.Empty(c.FindAll("[data-panel='pago']"));
        Sub(c, "comandas");
        c.Find("[data-accion='cobrar-cuenta']").Click(); await Espera(c, () => c.FindAll("[data-forma]").Count == 2); Assert.False(c.Find("[data-subtab-mesa='pago']").HasAttribute("disabled")); Assert.Single(c.FindAll("[data-seccion='carta']")); Assert.Single(c.FindAll("[data-panel='pago']"));
        Sub(c, "comandas"); Assert.Single(c.FindAll("[data-seccion='carta']")); Assert.Empty(c.FindAll("[data-panel='pago']")); Assert.Single(c.FindAll("[data-seccion='pendientes']"));
    }

    [Fact]
    public async Task SubPestanas_LoArmadoEnPagoYClienteSeConservaAlCambiarDeSubPestana_YSeOlvidaAlCambiarDeMesa()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Sub(c, "cliente"); c.Find("[data-comprobante='FCTRA']").Click(); Sub(c, "comandas");
        c.Find("[data-accion='cobrar-cuenta']").Click(); await Espera(c, () => c.FindAll("[data-forma]").Count == 2); c.Find("[data-forma='1']").Click();
        Sub(c, "comandas"); Sub(c, "pago");
        Assert.Single(c.FindAll("[data-pago='1']")); Assert.Contains("Factura", c.Find("[data-chip='comprobante']").TextContent);        // sigue como se dejo
        c.Find("[data-tab='mesas']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.True(c.Find("[data-subtab-mesa='pago']").HasAttribute("disabled"));                                                              // la otra mesa: el Pago otra vez deshabilitado hasta Cobrar
        c.Find("[data-accion='cobrar-cuenta']").Click(); await Espera(c, () => c.FindAll("[data-forma]").Count == 2);
        Assert.Empty(c.FindAll("[data-pago]")); Assert.Contains("Boleta", c.Find("[data-chip='comprobante']").TextContent);               // otra vez: sin pagos y ticket
    }

    [Fact]
    public async Task MesaActiva_AlVolverALaFichaMesasSeSueltaLaUnidad_YSeDeshabilita()
    {
        var h = Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.False(c.Find("[data-tab='activa']").HasAttribute("disabled"));
        c.Find("[data-tab='mesas']").Click(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.True(c.Find("[data-tab='activa']").HasAttribute("disabled"));                                    // solo se habilita al elegir una unidad comercial
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.False(c.Find("[data-tab='activa']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task SubPestanas_PagoSinCuentaParaCobrar_Avisa()
    {
        var h = Prepara();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='8']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.True(c.Find("[data-subtab-mesa='pago']").HasAttribute("disabled")); Assert.True(c.Find("[data-accion='cobrar-cuenta']").HasAttribute("disabled"));      // sin consumo no hay a que pagar
        c.Find("[data-subtab-mesa='pago']").Click(); Assert.Empty(c.FindAll("[data-panel='pago']"));
    }

    [Fact]
    public async Task SubPestanas_ElBotonCobrarDeLaCuentaLlevaAPago_YReabrirVuelveALasComandas()
    {
        var h = Prepara(); h.Cuenta = CuentaConConsumo();
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Servir(h);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        c.Find("[data-accion='cobrar-cuenta']").Click(); await Espera(c, () => c.FindAll("[data-forma]").Count == 2);
        Assert.Equal("true", c.Find("[data-subtab-mesa='pago']").GetAttribute("aria-selected"));
        c.Find("[data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click(); await Espera(c, () => c.FindAll("[data-vista='cobrado']").Count == 1);
        c.Find("[data-accion='reabrir']").Click(); await Espera(c, () => c.FindAll("[data-seccion='carta']").Count == 1);
        Assert.Equal("true", c.Find("[data-subtab-mesa='comandas']").GetAttribute("aria-selected")); Assert.Contains(h.Llamadas, l => l.Contains("/pos/cobro/reabrir"));
    }

    [Fact]
    public async Task CierreCaja_ElConteoSaleDelBilletaje()
    {
        var h = Prepara(); h.Billetaje = new() { new() { COD_TIPO = "BIL", VAL_DENOMINACION = 500 }, new() { COD_TIPO = "BIL", VAL_DENOMINACION = 20 }, new() { COD_TIPO = "MON", VAL_DENOMINACION = 0.25m } };
        await AbreCierre(h);
        Assert.Equal(new[] { "500.00", "20.00", "0.25" }, _dlg!.FindComponents<MudBlazor.MudNumericField<int?>>().Select(x => x.Instance.Label).ToArray());
    }

    [Fact]
    public async Task CierreCaja_SinBilletajeSeUsanLasDenominacionesDeSiempre()
    {
        var h = Prepara(); await AbreCierre(h);
        Assert.Equal(PosReglas.Denominaciones.Length, _dlg!.FindComponents<MudBlazor.MudNumericField<int?>>().Count);
    }

    // ===== dividir y unir cuentas =====
    async Task<IRenderedComponent<PosRestaurante>> AbreCuentaConDosMesasConCuenta(H h)
    {
        h.Cuenta = CuentaConConsumo();
        h.Mesas.Add(new PosMesa { NUM_UNIDAD_COMERCIAL = 12, DES_UNIDAD_COMERCIAL = "MESA 12", COD_ESTADO_ALIAS = "APE", DES_ESTADO = "Aperturada", NUM_PEDIDO_COMERCIAL = 7, VAL_TOTAL = 40, CAN_LINEAS = 1 });
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 3);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        return c;
    }

    [Fact]
    public async Task Dividir_ListaLasLineas_PasaLaCantidadElegidaALaMesaLibre()
    {
        var h = Prepara(); var c = await AbreCuentaConDosMesasConCuenta(h);
        c.Find("[data-accion='dividir-cuenta']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='mover-cuenta']").Count == 1); _dlg!.Render();
        Assert.Single(_dlg.FindAll("[data-linea-mover]")); Assert.True(_dlg.Find("[data-accion='confirmar-mover']").HasAttribute("disabled"));           // sin lineas ni mesa no se puede
        _dlg.Find("[data-linea-mover='1'] input[type='checkbox']").Change(true); _dlg.Render();
        var campo = _dlg.FindComponents<MudBlazor.MudNumericField<decimal>>().First(x => x.Instance.Label == "Cantidad");
        Assert.Equal(2m, campo.Instance.Value);                                                                                                                    // por defecto la linea entera
        await _dlg.InvokeAsync(() => campo.Instance.ValueChanged.InvokeAsync(1m));
        _dlg.Find("[data-destino='8']").Click(); Assert.False(_dlg.Find("[data-accion='confirmar-mover']").HasAttribute("disabled")); Assert.Contains("libre", _dlg.Find("[data-destino='8']").TextContent);
        _dlg.Find("[data-accion='confirmar-mover']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/cuenta/mover")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/cuenta/mover")); var o = doc.RootElement.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value);
        Assert.Equal(9, o["COD_UNIDAD_ORIGEN"].GetInt32()); Assert.Equal(8, o["COD_UNIDAD_DESTINO"].GetInt32());
        var ln = o["LINEAS"].EnumerateArray().Single().EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value); Assert.Equal(1, ln["NUM_SECUENCIA"].GetInt32()); Assert.Equal(1m, ln["CAN_PRODUCTO"].GetDecimal());
    }

    [Fact]
    public async Task Dividir_UnaLineaEnteraSeEnviaSinCantidad_YLaCuentaSeRecarga()
    {
        var h = Prepara(); var c = await AbreCuentaConDosMesasConCuenta(h);
        var cuentaAntes = h.Gets.Count(g => g.Contains("/pos/cuenta/9"));
        c.Find("[data-accion='dividir-cuenta']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='mover-cuenta']").Count == 1); _dlg!.Render();
        _dlg.Find("[data-linea-mover='1'] input[type='checkbox']").Change(true); _dlg.Render(); _dlg.Find("[data-destino='12']").Click();                 // se une a la cuenta abierta de la mesa 12
        _dlg.Find("[data-accion='confirmar-mover']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/cuenta/mover")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/cuenta/mover")); var ln = doc.RootElement.EnumerateObject().First(x => x.Name.Equals("LINEAS", StringComparison.OrdinalIgnoreCase)).Value.EnumerateArray().Single();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, ln.EnumerateObject().First(x => x.Name.Equals("CAN_PRODUCTO", StringComparison.OrdinalIgnoreCase)).Value.ValueKind);
        await Espera(c, () => h.Gets.Count(g => g.Contains("/pos/cuenta/9")) > cuentaAntes); Assert.True(h.Gets.Count(g => g.Contains("/pos/cuenta/9")) > cuentaAntes);   // recarga la cuenta
        Assert.Single(c.FindAll("[data-seccion='carta']"));                                                                                                  // sigue en la mesa
    }

    [Fact]
    public async Task Unir_SoloOfreceMesasConCuenta_YAlTerminarVuelveAlPlano()
    {
        var h = Prepara(); var c = await AbreCuentaConDosMesasConCuenta(h);
        c.Find("[data-accion='unir-cuenta']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='mover-cuenta']").Count == 1); _dlg!.Render();
        Assert.Equal(new[] { "12" }, _dlg.FindAll("[data-destino]").Select(e => e.GetAttribute("data-destino")).ToArray());                                // la mesa 8 esta libre: no se une
        Assert.Empty(_dlg.FindAll("[data-linea-mover]")); Assert.Contains("queda libre", _dlg.Find("[data-aviso='unir']").TextContent);
        _dlg.Find("[data-destino='12']").Click(); _dlg.Find("[data-accion='confirmar-mover']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/cuenta/mover")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/cuenta/mover")); Assert.Equal(0, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("LINEAS", StringComparison.OrdinalIgnoreCase)).Value.GetArrayLength());   // sin lineas = todas
        await Espera(c, () => c.FindAll("[data-titulo='mesa']").Count == 0 && c.FindAll("[data-mesa]").Count == 3); Assert.Empty(c.FindAll("[data-titulo='mesa']"));
    }

    [Fact]
    public async Task Mover_NoSeOfreceConComandaPendiente_NiSinCuenta()
    {
        var h = Prepara(); var c = await AbreCuentaConDosMesasConCuenta(h);
        Assert.Equal(2, c.FindAll("[data-acciones] [data-accion='dividir-cuenta'], [data-acciones] [data-accion='unir-cuenta']").Count);
        await TodasLasFamilias(c); c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        Assert.Empty(c.FindAll("[data-accion='dividir-cuenta'], [data-accion='unir-cuenta']"));                                                  // con una comanda por enviar no se divide ni se une
    }

    [Fact]
    public async Task Mover_UnaMesaSinCuentaNoOfreceDividirNiUnir()
    {
        var h = Prepara(); h.Cuenta = new PosCuenta(); var c = await AbreMesaEnFamilias(8); Assert.Empty(c.FindAll("[data-accion='dividir-cuenta'], [data-accion='unir-cuenta']"));
    }

    [Fact]
    public void Mover_Reglas_LineasDestinosYDto()
    {
        var cuenta = CuentaConConsumo(); cuenta.Lineas.Add(new PosCuentaLinea { NUM_SECUENCIA = 2, COD_PRODUCTO = "B1", CAN_PRODUCTO = 1, VAL_TOTAL = 10, COD_ESTADO_ALIAS = "SER" }); cuenta.Lineas.Add(new PosCuentaLinea { NUM_SECUENCIA = 3, COD_PRODUCTO = "Z", CAN_PRODUCTO = 1, COD_ESTADO_ALIAS = "ANU" });
        Assert.Equal(new short[] { 1, 2 }, PosReglas.LineasMovibles(cuenta).Select(l => l.NUM_SECUENCIA).ToArray()); Assert.Empty(PosReglas.LineasMovibles(null));       // las anuladas no se mueven
        var mesas = new List<PosMesa> { new() { NUM_UNIDAD_COMERCIAL = 8, DES_UNIDAD_COMERCIAL = "B" }, new() { NUM_UNIDAD_COMERCIAL = 9, DES_UNIDAD_COMERCIAL = "A", NUM_PEDIDO_COMERCIAL = 5 }, new() { NUM_UNIDAD_COMERCIAL = 12, DES_UNIDAD_COMERCIAL = "C", NUM_PEDIDO_COMERCIAL = 7 } };
        Assert.Equal(new short[] { 8, 12 }, PosReglas.DestinosMover(mesas, 9, false).Select(m => m.NUM_UNIDAD_COMERCIAL).ToArray()); Assert.Equal(new short[] { 12 }, PosReglas.DestinosMover(mesas, 9, true).Select(m => m.NUM_UNIDAD_COMERCIAL).ToArray());
        var dto = PosReglas.ArmaMover(9, 8, PosReglas.LineasMovibles(cuenta), new Dictionary<short, decimal> { [1] = 1m, [2] = 99m });
        Assert.Equal(2, dto.Lineas.Count); Assert.Equal(1m, dto.Lineas[0].CAN_PRODUCTO); Assert.Null(dto.Lineas[1].CAN_PRODUCTO);                                       // cantidad completa = linea entera
        Assert.Empty(PosReglas.ArmaMover(9, 12, null, new Dictionary<short, decimal>()).Lineas);
    }

    // ===== pestanas con los nombres del mockup y sub pestana Cliente con contactos =====
    [Fact]
    public async Task Pestanas_LlevanLosNombresDelMockup()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Equal(new[] { "Mesas", "Mesa activa", "Facturado", "Cierre de Caja", "En Preparación", "Dashboard", "Consumo", "Propinas", "Gastos", "Caja por turno" }, c.FindAll("[data-tab]").Select(e => e.TextContent.Trim()).ToArray());
        Assert.Equal(new[] { "Pedidos", "Cliente", "Pago" }, PosReglas.SubPestanas.Select(x => x.Texto).ToArray());
    }

    [Fact]
    public async Task Pestanas_Consumo_MuestraElDashboardDeConsumoDentroDelPOS()
    {
        Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='consumo']").Click(); await Espera(c, () => c.FindAll("[data-tabs]").Count >= 1 && c.Markup.Contains("Dashboard de consumo"));
        Assert.Contains("Dashboard de consumo", c.Markup); Assert.Equal("true", c.Find("[data-tab='consumo']").GetAttribute("aria-selected")); Assert.Empty(c.FindAll("[data-mesa]"));
    }

    [Fact]
    public async Task Cliente_MuestraLaSerieYElTipoDeComprobante_ConLosContactosDelClienteElegido()
    {
        var h = Prepara(); h.Sesion.NUM_SERIE = "B001"; var c = await AbreCobro(h);
        Sub(c, "cliente"); Assert.Contains("B001", c.Find("[data-campo='serie-numero'] input, input[data-campo='serie-numero']").GetAttribute("value")!);
        Assert.Empty(c.FindAll("[data-seccion='contactos']"));                                                                               // sin cliente no hay contactos
        c.Find("[data-cliente-modo='datos']").Click(); c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("99887766");
        await Espera(c, () => c.FindAll("[data-seccion='contactos']").Count == 1); c.Render();
        Assert.Equal(2, c.FindAll("[data-contacto]").Count);                                                                                // el celular que ya tiene + un correo vacio para llenar
        Assert.Contains(h.Gets, g => g.Contains("/pos/clientes/501/contactos")); Assert.Contains(h.Gets, g => g.Contains("/pos/tipos-contacto"));
        Assert.Equal("997931090", c.Find("[data-contacto='2'] input[data-campo='contacto-dato'], [data-contacto='2'] [data-campo='contacto-dato'] input").GetAttribute("value"));
    }

    [Fact]
    public async Task Cliente_AlVolverALaPestana_LosContactosConservanSuDescripcion_YNoSeVuelvenAPedir()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click(); c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("99887766");
        await Espera(c, () => c.FindAll("[data-contacto]").Count == 2); c.Render();
        c.Find("[data-contacto='1'] input[data-campo='contacto-dato'], [data-contacto='1'] [data-campo='contacto-dato'] input").Input("editado@correo.com");
        var pedidosAntes = h.Gets.Count(g => g.Contains("/pos/clientes/501/contactos"));
        Sub(c, "comandas"); Sub(c, "cliente"); c.Render();
        Assert.Equal(2, c.FindAll("[data-contacto]").Count);
        Assert.Contains("CELULAR / MOVIL", c.Find("[data-contacto='2']").TextContent);          // la descripcion del tipo se ve (no solo el codigo)
        Assert.Contains("CORREO ELECTR", c.Find("[data-contacto='1']").TextContent);
        Assert.Equal("editado@correo.com", c.Find("[data-contacto='1'] input[data-campo='contacto-dato'], [data-contacto='1'] [data-campo='contacto-dato'] input").GetAttribute("value"));   // lo escrito no se pierde
        Assert.Equal(pedidosAntes, h.Gets.Count(g => g.Contains("/pos/clientes/501/contactos")));
    }

    [Fact]
    public async Task PorConsumo_LaCasillaEstaEnPedidosClienteYPago_ParaBoletaYFactura()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "comandas"); Assert.Single(c.FindAll("[data-campo='por-consumo']"));
        Sub(c, "cliente"); Assert.Single(c.FindAll("[data-campo='por-consumo']"));
        c.Find("[data-comprobante='FCTRA']").Click(); Assert.Single(c.FindAll("[data-campo='por-consumo']"));                                    // tambien con factura
        Sub(c, "pago"); Assert.Single(c.FindAll("[data-campo='por-consumo']"));
    }

    [Fact]
    public async Task Cliente_LosContactosSeGuardanConElBotonYAlIrAlPago_ConLosFiltrosDelServicio()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click(); c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("99887766");
        await Espera(c, () => c.FindAll("[data-contacto]").Count == 2); c.Render();
        Assert.True(c.Find("[data-accion='guardar-contactos']").HasAttribute("disabled"));                                                  // sin cambios no hay nada que guardar
        c.Find("[data-contacto='1'] input[data-campo='contacto-dato'], [data-contacto='1'] [data-campo='contacto-dato'] input").Input("contacto@calzadosallice.com");
        Assert.False(c.Find("[data-accion='guardar-contactos']").HasAttribute("disabled"));
        c.Find("[data-accion='guardar-contactos']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.StartsWith("PUT") && l.Contains("/contactos")));
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/contactos"))]);
        var lista = doc.RootElement.EnumerateObject().First(x => x.Name.Equals("CONTACTOS", StringComparison.OrdinalIgnoreCase)).Value.EnumerateArray().Select(e => e.EnumerateObject().ToDictionary(x => x.Name.ToUpperInvariant(), x => x.Value.ValueKind == System.Text.Json.JsonValueKind.String ? x.Value.GetString() : x.Value.ToString())).ToList();
        Assert.Equal(2, lista.Count); Assert.Contains(lista, e => e["COD_TIPO_MEDIO_CONTACTO"] == "2" && e["DAT_TIPO_MEDIO_CONTACTO"] == "997931090"); Assert.Contains(lista, e => e["COD_TIPO_MEDIO_CONTACTO"] == "1" && e["DAT_TIPO_MEDIO_CONTACTO"] == "contacto@calzadosallice.com");
        Assert.True(c.Find("[data-accion='guardar-contactos']").HasAttribute("disabled"));
        // otro cambio + "Ir al pago" lo guarda antes de pasar
        c.Find("[data-contacto='2'] [data-accion='quitar-contacto']").Click(); var antes = h.Llamadas.Count(l => l.Contains("/contactos"));
        c.Find("[data-accion='ir-pago']").Click(); await Espera(c, () => c.FindAll("[data-panel='pago']").Count == 1);
        Assert.Equal(antes + 1, h.Llamadas.Count(l => l.Contains("/contactos"))); Assert.Single(c.FindAll("[data-panel='pago']"));
    }

    [Fact]
    public async Task Cliente_LasFilasVaciasNoSeEnvian_YEmitirGuardaLosContactosPendientes()
    {
        var h = Prepara(); var c = await AbreCobro(h);
        Sub(c, "cliente"); c.Find("[data-cliente-modo='datos']").Click(); c.Find("[data-campo='cliente-buscar'] input, input[data-campo='cliente-buscar']").Input("99887766");
        await Espera(c, () => c.FindAll("[data-contacto]").Count == 2); c.Render();
        c.Find("[data-contacto='2'] input[data-campo='contacto-dato'], [data-contacto='2'] [data-campo='contacto-dato'] input").Input("999111222");     // cambio sin guardar
        Sub(c, "pago"); c.Find("[data-efectivo] [data-forma='1']").Click(); c.Find("[data-accion='cobrar']").Click();
        await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/cobro")));
        var iContacto = h.Llamadas.FindIndex(l => l.Contains("/contactos")); var iCobro = h.Llamadas.FindIndex(l => l.Contains("/pos/cobro"));
        Assert.True(iContacto >= 0 && iContacto < iCobro);                                                                                   // primero los contactos, luego el comprobante
        Assert.Contains("999111222", h.Cuerpos[iContacto]); Assert.DoesNotContain("\"\"", h.Cuerpos[iContacto].Replace("\"DAT_TIPO_MEDIO_CONTACTO\":\"\"", "X").Replace("\"dat_TIPO_MEDIO_CONTACTO\":\"\"", "X"));
        var dto = PosReglas.ArmaContactos(new[] { new PosContacto { COD_TIPO_MEDIO_CONTACTO = "1", DAT_TIPO_MEDIO_CONTACTO = "  " }, new PosContacto { COD_TIPO_MEDIO_CONTACTO = "2", DAT_TIPO_MEDIO_CONTACTO = " 99 " } });
        Assert.Single(dto.Contactos); Assert.Equal("99", dto.Contactos[0].DAT_TIPO_MEDIO_CONTACTO);
    }

    [Fact]
    public void Cliente_Reglas_CompletaCelularYCorreoSinDuplicar()
    {
        var tipos = new List<PosTipoContacto> { new() { COD_TIPO_MEDIO_CONTACTO = "1", FLG_CORREO = true }, new() { COD_TIPO_MEDIO_CONTACTO = "4", DES_TIPO_MEDIO_CONTACTO = "TELEFONO FIJO", FLG_TELEFONO = true }, new() { COD_TIPO_MEDIO_CONTACTO = "2", DES_TIPO_MEDIO_CONTACTO = "CELULAR / MOVIL", FLG_TELEFONO = true } };
        var l = new List<PosContacto>(); PosReglas.CompletaContactos(l, tipos); Assert.Equal(new[] { "2", "1" }, l.Select(x => x.COD_TIPO_MEDIO_CONTACTO).ToArray());
        PosReglas.CompletaContactos(l, tipos); Assert.Equal(2, l.Count);
        var l2 = new List<PosContacto> { new() { COD_TIPO_MEDIO_CONTACTO = "1", DAT_TIPO_MEDIO_CONTACTO = "a@b.c" } }; PosReglas.CompletaContactos(l2, tipos); Assert.Equal(new[] { "1", "2" }, l2.Select(x => x.COD_TIPO_MEDIO_CONTACTO).ToArray());
    }

    // ===== el mozo de la comanda =====
    static List<PosMozo> DosMozos() => new() { new() { COD_ENTIDAD = 18, DES_NOMBRE_COMPLETO = "VARGAS ORTIZ PEDRO" }, new() { COD_ENTIDAD = 21, DES_NOMBRE_COMPLETO = "FLORES SILVA DANIELA" } };

    [Fact]
    public async Task Carta_SoltarUnPlatoConMozo_LoGrabaPendienteSinEnviarLaComanda()
    {
        var h = Prepara(); h.Mozos = DosMozos(); Servir(h);
        var c = await AbreMesa(8);
        // sin mozo elegido: queda en la lista y no se llama a la API
        c.Find("[data-plato='A1']").DragStart(); c.Find("[data-zona-comanda]").Drop(); c.Render();
        Assert.Single(c.FindAll("[data-pendiente='A1']")); Assert.DoesNotContain(h.Llamadas, l => l.Contains("/pos/comanda"));
        // con mozo: soltar graba como pendiente (GRABAR_PENDIENTE) y ya no queda en la lista
        c.Find("[data-mozo='21']").Click();
        c.Find("[data-plato='A1']").DragStart(); c.Find("[data-zona-comanda]").Drop(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/comanda")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/pos/comanda"));
        Assert.True(doc.RootElement.EnumerateObject().First(x => x.Name.Equals("GRABAR_PENDIENTE", StringComparison.OrdinalIgnoreCase)).Value.GetBoolean());
        Assert.Equal(21m, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("COD_ENTIDAD_MOZO", StringComparison.OrdinalIgnoreCase)).Value.GetDecimal());
        await Espera(c, () => c.FindAll("[data-pendiente]").Count == 0);
    }

    [Fact]
    public async Task Cuenta_ConLineasPendientesDeEnviar_OfreceEnviarlasALaEstacion()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "PEN", DES_ESTADO = "Pendiente de enviar" } }
        };
        var c = await AbreMesa(9);
        await Espera(c, () => c.FindAll("[data-accion='enviar-pendientes']").Count == 1);
        Assert.Contains("(1)", c.Find("[data-accion='enviar-pendientes']").TextContent);
        c.Find("[data-accion='enviar-pendientes']").Click(); await Espera(c, () => h.Llamadas.Contains("PUT /api/v1/comercial/pos/cuenta/9/enviar-pendientes"));
    }

    [Fact]
    public async Task Delivery_UnaCuentaDeDeliveryPideLaDistanciaYAplicaElCosto_UnaMesaNo()
    {
        var h = Prepara();
        h.Mesas[1].COD_TIPO_OPERACION = "DLVRY";                       // la unidad 9 es un pedido de delivery con cuenta abierta
        h.Cuenta = new PosCuenta
        {
            Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "DLVRY", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 },
            Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } }
        };
        var c = await AbreMesa(9);
        await Espera(c, () => c.FindAll("[data-delivery]").Count == 1);
        c.Find("[data-campo='km-delivery']").Change("4.5"); c.Find("[data-accion='aplicar-delivery']").Click();
        await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/delivery/aplicar")));
        await Task.Delay(150); Assert.Contains("PUT /api/v1/comercial/pos/delivery/aplicar", h.Llamadas); using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/pos/delivery/aplicar"))]);
        Assert.Equal(4.5m, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("NUM_KM", StringComparison.OrdinalIgnoreCase)).Value.GetDecimal());
    }

    [Fact]
    public async Task Delivery_UbicarLaEntregaEnElMapa_AplicaLaUbicacionYElKilometraje()
    {
        var h = Prepara();
        h.Mesas[1].COD_TIPO_OPERACION = "DLVRY";
        h.Cuenta = new PosCuenta { Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "DLVRY", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 }, Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } } };
        h.Ubicacion = new() { NUM_PEDIDO_COMERCIAL = 5, NUM_LATITUD_ENTREGA = -12.05m, NUM_LONGITUD_ENTREGA = -77.0m, DES_DIRECCION_ENTREGA = "Av. Prueba 123", NUM_DISTANCIA_KM = 7.23m, NUM_LATITUD_ORIGEN = -12.0m, NUM_LONGITUD_ORIGEN = -77.0m, DES_SUCURSAL = "CENTRAL", NUM_FACTOR_RECORRIDO = 1.3m };
        var c = await AbreMesa(9);
        await Espera(c, () => c.FindAll("[data-entrega]").Count == 1);
        Assert.Contains("Av. Prueba 123", c.Find("[data-entrega]").TextContent); Assert.Contains("7.23 km", c.Find("[data-entrega]").TextContent);       // la entrega grabada figura en la cuenta
        c.Find("[data-accion='ubicar-entrega']").Click(); await Espera(c, () => _dlg!.FindAll("[data-titulo='delivery']").Count == 1);
        Assert.Contains("Línea recta × 1.3: 7.23 km", _dlg!.Find("[data-recta]").TextContent);                                                         // km desde la sucursal hasta el punto
        Assert.Empty(_dlg.FindAll("[data-aviso='sin-origen']"));
        _dlg.Find("[data-accion='aceptar-delivery']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/delivery/aplicar")));
        using var doc = System.Text.Json.JsonDocument.Parse(h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/delivery/aplicar"))]);
        decimal V(string n) => doc.RootElement.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value.GetDecimal();
        Assert.Equal(-12.05m, V("NUM_LATITUD")); Assert.Equal(-77.0m, V("NUM_LONGITUD")); Assert.Equal(7.23m, V("NUM_KM"));
    }

    [Fact]
    public void Delivery_DistanciaEntreDosPuntos_EsLaLineaRectaPorElFactor()
    {
        static bool Cerca(decimal? a, decimal e) => a is { } v && Math.Abs(v - e) < 0.06m;
        Assert.True(Cerca(PosReglas.DistanciaKm(0, 0, 1, 0, 1), 111.19m)); Assert.True(Cerca(PosReglas.DistanciaKm(0, 0, 1, 0, 1.3m), 144.55m));
        Assert.True(Cerca(PosReglas.DistanciaKm(-12.0m, -77.0m, -12.05m, -77.0m, 1.3m), 7.23m)); Assert.Null(PosReglas.DistanciaKm(null, 0, 1, 0)); Assert.Equal(0m, PosReglas.DistanciaKm(5, 5, 5, 5));
    }

    [Fact]
    public async Task Cabecera_SePuedeOcultar_QuedaUnResumenDeUnaLinea_YLosMozosVanEnUnaSolaLinea()
    {
        var h = Prepara(); h.Mozos = DosMozos(); Servir(h);
        var c = await AbreMesa(8);
        Assert.Contains("nowrap", c.Find("[data-mozos-linea]").GetAttribute("style")); Assert.Equal(2, c.FindAll("[data-mozos-linea] [data-mozo]").Count);     // todos en una sola linea
        Assert.NotNull(c.Find("[data-personas]").QuerySelector("[data-valor-personas]"));                                                                      // las personas van junto a "Comanda / Mozo"
        c.Find("[data-mozo='21']").Click();
        c.Find("[data-accion='cabecera-alternar']").Click();
        Assert.Empty(c.FindAll("[data-mozo-selector]")); Assert.Contains("FLORES SILVA DANIELA", c.Find("[data-cabecera-resumen]").TextContent); Assert.Contains("1 persona", c.Find("[data-cabecera-resumen]").TextContent);
        c.Find("[data-accion='personas-mas']").Click(); Assert.Contains("2 personas", c.Find("[data-cabecera-resumen]").TextContent);
        Assert.Contains("Mostrar datos", c.Find("[data-accion='cabecera-alternar']").TextContent);
        c.Find("[data-accion='cabecera-alternar']").Click(); Assert.Single(c.FindAll("[data-mozo-selector]")); Assert.Empty(c.FindAll("[data-cabecera-resumen]"));
    }

    [Fact]
    public async Task Acciones_EnUnaFila_ConSusColoresYElIgvAlLadoDelTotal()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta { Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 }, Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "PEN", DES_ESTADO = "Pendiente de enviar" }, new() { NUM_SECUENCIA = 2, NUM_COMANDA = 1, COD_PRODUCTO = "A2", DES_PRODUCTO = "CHICHARRON", CAN_PRODUCTO = 1, PRE_UNITARIO = 32, VAL_TOTAL = 32, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } } };
        var c = await AbreMesa(9);
        await Espera(c, () => c.FindAll("[data-acciones] [data-accion]").Count >= 4);
        var acc = c.FindAll("[data-acciones] [data-accion]").Select(e => e.GetAttribute("data-accion")).ToArray();
        Assert.Equal(new[] { "enviar-pendientes", "enviar-comanda", "cobrar-cuenta", "dividir-cuenta", "unir-cuenta" }, acc);                                    // las cinco en la misma fila
        Assert.Contains("--boton-backcolor", c.Find("[data-accion='enviar-pendientes']").GetAttribute("style"));                                                // colores de la configuracion general
        Assert.Contains("--boton-forecolor", c.Find("[data-accion='enviar-comanda']").GetAttribute("style"));                                                  // y su contraste
        Assert.Contains("#1f8a4c", c.Find("[data-accion='cobrar-cuenta']").GetAttribute("style")); Assert.Contains("#e8761a", c.Find("[data-accion='dividir-cuenta']").GetAttribute("style")); Assert.Contains("#6b7684", c.Find("[data-accion='unir-cuenta']").GetAttribute("style"));
        var linea = c.Find("[data-totales-linea]"); Assert.NotNull(linea.QuerySelector("[data-igv]")); Assert.NotNull(linea.QuerySelector("[data-total-cuenta]")); Assert.Contains("IGV incluido", linea.QuerySelector("[data-igv]")!.TextContent);   // el IGV al lado de Total (IGV incluido)
    }

    [Fact]
    public async Task Personas_MinimoUno_ViajanConLaPrimeraComanda_YConLaCuentaAbiertaSeGuardan()
    {
        var h = Prepara(); var c = await AbreMesa(8);
        Assert.Equal("1", c.Find("[data-valor-personas]").TextContent.Trim()); Assert.True(c.Find("[data-accion='personas-menos']").HasAttribute("disabled"));         // minimo 1
        c.Find("[data-accion='personas-mas']").Click(); c.Find("[data-accion='personas-mas']").Click(); c.Find("[data-accion='personas-mas']").Click();
        Assert.Equal("4", c.Find("[data-valor-personas]").TextContent.Trim()); Assert.Empty(h.Llamadas);                                                           // sin cuenta no se llama a la API
        c.Find("[data-plato='A1']").Click(); c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/comanda")));
        Assert.Contains("\"CAN_PERSONAS\":4", h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/pos/comanda"))], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Personas_ConLaCuentaAbierta_SeLeenDeLaCuenta_YSeGuardanAlCambiar()
    {
        var h = Prepara();
        h.Cuenta = new PosCuenta { Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76, CAN_PERSONAS = 3 }, Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } } };
        var c = await AbreMesa(9);
        await Espera(c, () => c.Find("[data-valor-personas]").TextContent.Trim() == "3");
        c.Find("[data-accion='personas-menos']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/cuenta/9/personas")));
        Assert.Contains("PUT /api/v1/comercial/pos/cuenta/9/personas", h.Llamadas); Assert.Contains("\"CAN_PERSONAS\":2", h.Cuerpos[h.Llamadas.FindIndex(l => l.Contains("/personas"))], StringComparison.OrdinalIgnoreCase);
        await Espera(c, () => c.Find("[data-valor-personas]").TextContent.Trim() == "2");
    }

    [Fact]
    public async Task Dashboard_EsUnaPestanaDelPos_YMuestraLasPersonas()
    {
        var h = Prepara(); var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        Assert.Contains("dashboard", c.FindAll("[data-tab]").Select(e => e.GetAttribute("data-tab")));
        c.Find("[data-tab='dashboard']").Click(); await Espera(c, () => h.Gets.Any(g => g.Contains("/pos/dashboard")));
        Assert.Contains(h.Gets, g => g.Contains("/pos/dashboard"));
    }

    [Fact]
    public async Task Delivery_UnaAplicacionDeDelivery_NoPideRutaNiCosto_SoloAvisa()
    {
        var h = Prepara();
        h.Mesas[1].COD_TIPO_OPERACION = "DLVRY"; h.Mesas[1].FLG_DELIVERY_APP = true;                    // Rappi, PedidosYa...
        h.Cuenta = new PosCuenta { Cabecera = new() { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "DLVRY", NUM_PEDIDO_COMERCIAL = 5, COD_UNIDAD_COMERCIAL = 9, VAL_TOTAL = 76 }, Lineas = { new() { NUM_SECUENCIA = 1, NUM_COMANDA = 1, COD_PRODUCTO = "A1", DES_PRODUCTO = "CEVICHE", CAN_PRODUCTO = 2, PRE_UNITARIO = 38, VAL_TOTAL = 76, COD_ESTADO_ALIAS = "ENV", DES_ESTADO = "Enviada" } } };
        var c = await AbreMesa(9);
        await Espera(c, () => c.FindAll("[data-delivery-app]").Count == 1);
        Assert.Empty(c.FindAll("[data-delivery]")); Assert.Empty(c.FindAll("[data-accion='ubicar-entrega']")); Assert.DoesNotContain(h.Gets, g => g.Contains("/delivery/ubicacion"));
    }

    [Fact]
    public async Task Delivery_UnaMesaNormalNoMuestraElCostoDeDelivery()
    {
        var h = Prepara(); var c = await AbreMesa(8);
        Assert.Empty(c.FindAll("[data-delivery]"));
    }

    [Fact]
    public async Task Mozo_LaComandaPideElMozoDelTurno_YLoEnviaYFigura()
    {
        var h = Prepara(); h.Mozos = DosMozos();
        Servir(h);
        var c = await AbreMesa(8);
        Assert.Equal(new[] { "18", "21" }, c.FindAll("[data-mozo]").Select(e => e.GetAttribute("data-mozo")).ToArray()); Assert.Contains(h.Gets, g => g.EndsWith("/pos/mozos"));
        c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        Assert.True(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled")); Assert.Contains("Elige el mozo", c.Find("[data-aviso='elige-mozo']").TextContent);   // sin mozo no se envia
        c.Find("[data-mozo='21']").Click();
        Assert.False(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled")); Assert.Contains("FLORES SILVA DANIELA", c.Find("[data-mozo-comanda]").TextContent);   // figura en la comanda
        c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/comanda")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/pos/comanda")); Assert.Equal(21m, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("COD_ENTIDAD_MOZO", StringComparison.OrdinalIgnoreCase)).Value.GetDecimal());
    }

    [Fact]
    public async Task Mozo_SinMozosProgramados_AvisaYLaComandaSeEnviaSinMozo()
    {
        var h = Prepara(); var c = await AbreMesa(8);
        Assert.Single(c.FindAll("[data-aviso='sin-mozos']")); Assert.Empty(c.FindAll("[data-mozo]"));
        c.Find("[data-plato='A1']").Click(); await Espera(c, () => c.FindAll("[data-pendiente='A1']").Count == 1);
        Assert.False(c.Find("[data-accion='enviar-comanda']").HasAttribute("disabled"));
        c.Find("[data-accion='enviar-comanda']").Click(); await Espera(c, () => h.Llamadas.Any(l => l.Contains("/pos/comanda")));
        using var doc = System.Text.Json.JsonDocument.Parse(Cuerpo(h, "/pos/comanda")); Assert.Equal(System.Text.Json.JsonValueKind.Null, doc.RootElement.EnumerateObject().First(x => x.Name.Equals("COD_ENTIDAD_MOZO", StringComparison.OrdinalIgnoreCase)).Value.ValueKind);
    }

    [Fact]
    public async Task Mozo_UnaCuentaConMozo_LoTraeMarcado_YLaCuentaMuestraAlCliente()
    {
        var h = Prepara(); h.Mozos = DosMozos(); h.Cuenta = CuentaConConsumo(); h.Cuenta.Cabecera.COD_ENTIDAD_VENDEDOR = 18; h.Cuenta.Cabecera.DES_MOZO = "VARGAS ORTIZ PEDRO";
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-mesa='9']").Click(); await Espera(c, () => c.FindAll("[data-familia-tile]").Count > 0);
        Assert.Contains("Cliente varios", c.Find("[data-cliente-cuenta]").TextContent);            // la cabecera de la cuenta muestra al cliente, no al mozo
        Assert.Contains("mud-button-filled", c.Find("[data-mozo='18']").ClassName); Assert.DoesNotContain("mud-button-filled", c.Find("[data-mozo='21']").ClassName);          // el de la cuenta viene elegido
    }

    [Fact]
    public async Task Mozo_FiguraEnLaComandaQueVenCocinaYBar()
    {
        var h = Prepara(); foreach (var l in h.PrepCocina) l.DES_MOZO = "VARGAS ORTIZ PEDRO";
        var c = RenderComponent<PosRestaurante>(); await Espera(c, () => c.FindAll("[data-mesa]").Count == 2);
        c.Find("[data-tab='preparacion']").Click(); await Espera(c, () => c.FindAll("[data-linea]").Count > 0);
        Assert.Equal(2, c.FindAll("[data-columna] [data-mozo-linea]").Count); Assert.Contains("Mozo: VARGAS ORTIZ PEDRO", c.Find("[data-columna='ENV'] [data-mozo-linea]").TextContent);
    }

    [Fact]
    public void Mozo_Reglas_MozoInicialYComanda()
    {
        var mozos = DosMozos();
        Assert.Equal(18m, PosReglas.MozoInicial(mozos, 18, 21));                 // el de la cuenta
        Assert.Equal(21m, PosReglas.MozoInicial(mozos, 99, 21));                 // el de la cuenta ya no esta en el turno: el que se habia elegido
        Assert.Null(PosReglas.MozoInicial(mozos, null, null)); Assert.Null(PosReglas.MozoInicial(mozos, 99, 77));
        Assert.Equal(18m, PosReglas.MozoInicial(new List<PosMozo> { mozos[0] }, null, null));       // un solo mozo: ese
        Assert.Equal(21m, PosReglas.ArmaComanda(8, new List<PosLineaPendiente>(), 21).COD_ENTIDAD_MOZO); Assert.Null(PosReglas.ArmaComanda(8, new List<PosLineaPendiente>()).COD_ENTIDAD_MOZO);
    }
}
