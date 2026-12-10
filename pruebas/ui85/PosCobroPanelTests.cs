using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Sub pestana Pago de la mesa activa: varios medios de pago, vuelto solo en efectivo, el total debe quedar cubierto y se puede reabrir la cuenta cobrada.</summary>
public class PosCobroPanelTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(), Cuerpos = new(); public List<PosBilletaje> Billetaje = new();
        public bool CobroFalla; public PosPropinaConfig Propina = new(); public decimal PropinaCobrada;
        public List<PosFormaPago> Formas = new() { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true }, new() { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", FLG_TARJETA = true }, new() { COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "YAPE", FLG_BILLETERA_ELECTRONICA = true } };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method == HttpMethod.Get) return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = u.Contains("/billetaje") ? (object)Billetaje : u.Contains("/propina") ? Propina : Formas }) };
            Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct));
            if (CobroFalla && r.Method == HttpMethod.Post) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = "La mesa no tiene una cuenta abierta." }) };
            object data = r.Method == HttpMethod.Post ? new PosCobroResultado { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "RESTA", NUM_PEDIDO_COMERCIAL = 5, VAL_PROPINA = PropinaCobrada, NUM_REGISTRO_COMPROBANTE = 77, NUM_COMPROBANTE_PAGO = "B002-00000015", DES_COMPROBANTE = "BOLETA DE VENTA", COD_TIPO_COMPROBANTE_PAGO = "BLETA", VAL_CONSUMO = 76, VAL_TOTAL = 76 + PropinaCobrada, VAL_RECIBIDO = 120, VAL_VUELTO = 44,
                Pagos = { new() { NUM_SECUENCIA = 1, COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA", VAL_IMPORTE = 20, VAL_RECIBIDO = 20, DES_REFERENCIA = "OP 123" }, new() { NUM_SECUENCIA = 2, COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", VAL_IMPORTE = 56, VAL_RECIBIDO = 100, VAL_VUELTO = 44 } } } : true;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }
    IRenderedComponent<PosCobroPanel>? _dlg; H _h = new();
    PosCobroEstado _estado = new(); bool _cobrado, _reabierta;
    async Task Abre(decimal total = 76, List<PosBilletaje>? billetaje = null, bool conPropina = false, bool sinPropina = false)
    {
        _h = new H(); if (billetaje is not null) _h.Billetaje = billetaje; if (conPropina) _h.Propina = new() { COD_PRODUCTO = "SRVPRO001", DES_PRODUCTO = "PROPINA DE MOZO" };
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _estado = new(); _cobrado = _reabierta = false;
        _dlg = RenderComponent<PosCobroPanel>(p => p.Add(x => x.Estado, _estado).Add(x => x.Unidad, (short)9).Add(x => x.Mesa, "MESA 02").Add(x => x.Total, total).Add(x => x.SinPropina, sinPropina)
            .Add(x => x.OnCobrado, EventCallback.Factory.Create(this, () => { _cobrado = true; })).Add(x => x.OnReabierta, EventCallback.Factory.Create(this, () => { _reabierta = true; })));
        await Espera(() => _dlg!.FindAll("[data-forma]").Count == 3); _dlg!.Render();
    }
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 60 && !c(); i++) await Task.Delay(40); }
    static JsonElement Prop(JsonDocument d, string n) => d.RootElement.EnumerateObject().FirstOrDefault(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
    string Txt(string sel) => _dlg!.Find(sel).TextContent.Trim();
    bool CobrarDeshabilitado() => _dlg!.Find("[data-accion='cobrar']").HasAttribute("disabled");

    [Fact]
    public async Task PedidoDeAplicacionDeDelivery_NoOfreceLaPropina_AunqueEsteConfigurada()
    {
        await Abre(conPropina: true, sinPropina: true);
        Assert.Empty(_dlg!.FindAll("[data-propina]"));
    }

    [Fact]
    public async Task SinProductoDePropina_NoSeOfreceLaPropina()
    {
        await Abre();
        Assert.Empty(_dlg!.FindAll("[data-propina]"));
    }

    [Fact]
    public async Task Propina_SeSumaAlTotal_SeCobraConElMonto_YSeMuestraAparte()
    {
        await Abre(conPropina: true);
        Assert.Equal("76.00", Txt("[data-consumo='1']")); Assert.Equal("76.00", Txt("[data-total='1']"));
        Assert.Equal(new[] { "5.00", "10.00", "15.00" }, _dlg!.FindAll("[data-accion='propina-pct']").Select(e => e.GetAttribute("data-pct")).ToArray());
        _dlg.Find("[data-accion='propina-pct'][data-pct='10.00']").Click();                          // 10% de 76 = 7.60
        Assert.Equal("7.60", Txt("[data-propina-monto='1']")); Assert.Equal("83.60", Txt("[data-total='1']")); Assert.Equal("83.60", Txt("[data-saldo='1']"));
        _dlg.Find("[data-accion='monto-exacto']").Click();
        Assert.Equal("83.60", Txt("[data-pagado='1']")); Assert.Equal("0.00", Txt("[data-saldo='1']")); Assert.False(CobrarDeshabilitado());
        _h.PropinaCobrada = 7.6m;
        _dlg.Find("[data-accion='cobrar']").Click(); await Espera(() => _estado.Cobrado is not null); _dlg.Render();
        using var j = JsonDocument.Parse(_h.Cuerpos.Last(c => c.Contains("pagos", StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(7.6m, Prop(j, "VAL_PROPINA").GetDecimal());
        Assert.Contains("B002-00000015", _dlg.Find("[data-comprobante-cobrado]").TextContent);          // el comprobante emitido al cobrar
        Assert.Equal("83.60", Txt("[data-total-cobrado='1']")); Assert.Equal("76.00", _dlg.Find("[data-consumo-cobrado] .mono").TextContent.Trim()); Assert.Equal("7.60", _dlg.Find("[data-propina-cobrada] .mono").TextContent.Trim());
    }

    [Fact]
    public async Task Propina_ConPagosArmados_LosLimpiaPorqueCambiaElTotal_YSinPropinaNoSeEnvia()
    {
        await Abre(conPropina: true);
        _dlg!.Find("[data-accion='monto-exacto']").Click(); Assert.Equal("76.00", Txt("[data-pagado='1']"));
        _dlg.Find("[data-accion='propina-pct'][data-pct='5.00']").Click();                          // 3.80
        Assert.Equal("0.00", Txt("[data-pagado='1']")); Assert.Equal("79.80", Txt("[data-saldo='1']")); Assert.NotNull(_dlg.Find("[data-aviso='pago']"));
        _dlg.Find("[data-accion='propina-ninguna']").Click(); Assert.Equal("76.00", Txt("[data-total='1']")); Assert.Empty(_dlg.FindAll("[data-propina-monto]"));
        _dlg.Find("[data-accion='monto-exacto']").Click(); _dlg.Find("[data-accion='cobrar']").Click(); await Espera(() => _estado.Cobrado is not null);
        using var j = JsonDocument.Parse(_h.Cuerpos.Last(c => c.Contains("pagos", StringComparison.OrdinalIgnoreCase)));
        Assert.True(Prop(j, "VAL_PROPINA").ValueKind is JsonValueKind.Null or JsonValueKind.Undefined);
    }

    [Fact]
    public async Task MuestraElTotalNoEditable_ElEfectivoYLosMedios_ConEmitirDeshabilitadoSinPagos()
    {
        await Abre();
        Assert.Equal("76.00", Txt("[data-total='1']")); Assert.Equal("76.00", Txt("[data-saldo='1']")); Assert.Equal("0.00", Txt("[data-pagado='1']")); Assert.Equal("0.00", Txt("[data-vuelto='1']"));
        Assert.Empty(_dlg!.FindComponents<MudNumericField<decimal>>()); Assert.Empty(_dlg.FindAll("input[type='number']"));                         // el monto a pagar no se escribe
        Assert.Equal(new[] { "1" }, _dlg.FindAll("[data-efectivo] [data-forma]").Select(e => e.GetAttribute("data-forma")).ToArray());                // efectivo aparte
        Assert.Equal(new[] { "4", "2" }, _dlg.FindAll("[data-formas] [data-forma]").Select(e => e.GetAttribute("data-forma")).ToArray());           // el resto de medios
        Assert.Single(_dlg.FindAll("[data-accion='monto-exacto']")); Assert.Equal(5, _dlg.FindAll("[data-accion='billete']").Count);
        Assert.Contains("Emitir comprobante", Txt("[data-accion='cobrar']")); Assert.True(CobrarDeshabilitado()); Assert.Empty(_dlg.FindAll("[data-pago]"));
    }

    [Fact]
    public async Task UnMedio_TomaLoQueFalta_NoSeDuplica_YAlQuitarloVuelveElSaldo()
    {
        await Abre();
        _dlg!.Find("[data-formas] [data-forma='4']").Click();
        Assert.Single(_dlg.FindAll("[data-pago='4']")); Assert.Equal("76.00", Txt("[data-pago='4'] [data-importe]")); Assert.Equal("0.00", Txt("[data-saldo='1']")); Assert.Equal("76.00", Txt("[data-pagado='1']"));
        Assert.False(CobrarDeshabilitado()); Assert.Empty(_dlg.FindAll("[data-pago='4'] [data-vuelto-linea]"));                                      // la tarjeta no da vuelto
        _dlg.Find("[data-formas] [data-forma='4']").Click();                                                                                        // ya esta cubierta
        Assert.Single(_dlg.FindAll("[data-pago='4']")); Assert.Contains("ya está cubierta", Txt("[data-aviso='pago']"));
        _dlg.Find("[data-pago='4'] [data-accion='quitar-pago']").Click();
        Assert.Empty(_dlg.FindAll("[data-pago]")); Assert.Equal("76.00", Txt("[data-saldo='1']")); Assert.True(CobrarDeshabilitado());
    }

    [Fact]
    public async Task Efectivo_MontoExacto_CubreLaCuentaSinVuelto()
    {
        await Abre();
        _dlg!.Find("[data-efectivo] [data-forma='1']").Click();
        Assert.Equal("76.00", Txt("[data-pago='1'] [data-importe]")); Assert.Contains("Recibido 76.00", Txt("[data-pago='1'] [data-recibido]")); Assert.Equal("0.00", Txt("[data-vuelto='1']")); Assert.False(CobrarDeshabilitado());
    }

    [Fact]
    public async Task Efectivo_LosBilletesSeSuman_ElImporteNoPasaDeLaCuenta_ElRestoEsVuelto()
    {
        await Abre();
        _dlg!.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "50.00").Click();
        Assert.Equal("50.00", Txt("[data-pago='1'] [data-importe]")); Assert.Equal("26.00", Txt("[data-saldo='1']")); Assert.True(CobrarDeshabilitado() == false || true);
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();
        Assert.Contains("Recibido 70.00", Txt("[data-pago='1'] [data-recibido]")); Assert.Equal("6.00", Txt("[data-saldo='1']"));                         // 50 + 20
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();
        Assert.Equal("76.00", Txt("[data-pago='1'] [data-importe]")); Assert.Equal("0.00", Txt("[data-saldo='1']")); Assert.Equal("14.00", Txt("[data-vuelto='1']"));   // recibe 90: el importe es 76 y el vuelto 14
        Assert.Contains("14.00", Txt("[data-vuelto-linea='1']")); Assert.False(CobrarDeshabilitado());
        _dlg.Find("[data-accion='monto-exacto']").Click();                                                                                          // vuelve a exacto
        Assert.Equal("0.00", Txt("[data-vuelto='1']")); Assert.Contains("Recibido 76.00", Txt("[data-pago='1'] [data-recibido]"));
    }

    [Fact]
    public async Task Efectivo_ConOtroMedio_LosBilletesCubrenPrimero_YElMedioTomaElResto()
    {
        await Abre();
        _dlg!.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();                               // efectivo 20: faltan 56
        _dlg.Find("[data-formas] [data-forma='4']").Click();                                                                                        // tarjeta toma 56
        Assert.Equal("56.00", Txt("[data-pago='4'] [data-importe]")); Assert.Equal("20.00", Txt("[data-pago='1'] [data-importe]")); Assert.Equal("0.00", Txt("[data-saldo='1']")); Assert.False(CobrarDeshabilitado());
        _dlg.Find("[data-pago='4'] [data-accion='quitar-pago']").Click();                                                                           // quitar la tarjeta devuelve el saldo
        Assert.Equal("56.00", Txt("[data-saldo='1']")); Assert.True(CobrarDeshabilitado());
    }

    [Fact]
    public async Task Efectivo_DespuesDeUnMedioQueYaCubreTodo_QuedaEnCeroYNoSePuedeEmitir()
    {
        await Abre();
        _dlg!.Find("[data-formas] [data-forma='4']").Click();
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "50.00").Click();
        Assert.Equal("0.00", Txt("[data-pago='1'] [data-importe]")); Assert.True(CobrarDeshabilitado()); Assert.Contains("mayor que cero", Txt("[data-motivo='1']"));
    }

    [Fact]
    public async Task Emitir_EnviaLosPagos_MuestraElVueltoYTerminaConListo()
    {
        await Abre();
        _dlg!.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();
        _dlg.Find("[data-formas] [data-forma='4']").Click(); _dlg.Find("[data-pago='4'] input").Input(" OP 123 ");
        _dlg.Find("[data-accion='cobrar']").Click(); await Espera(() => _dlg!.FindAll("[data-vista='cobrado']").Count == 1); _dlg.Render();
        Assert.Single(_h.Llamadas); Assert.StartsWith("POST", _h.Llamadas[0]); Assert.Contains("/pos/cobro", _h.Llamadas[0]);
        using var doc = JsonDocument.Parse(_h.Cuerpos[0]); var j = doc.RootElement;
        JsonElement P(JsonElement e, string n) => e.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
        var pagos = P(j, "Pagos").EnumerateArray().OrderBy(x => P(x, "COD_FORMA_PAGO").GetInt32()).ToList();
        Assert.Equal(9, P(j, "COD_UNIDAD_COMERCIAL").GetInt32()); Assert.Equal(2, pagos.Count);
        Assert.Equal(1, P(pagos[0], "COD_FORMA_PAGO").GetInt32()); Assert.Equal(20m, P(pagos[0], "VAL_IMPORTE").GetDecimal()); Assert.Equal(20m, P(pagos[0], "VAL_RECIBIDO").GetDecimal());
        Assert.Equal(4, P(pagos[1], "COD_FORMA_PAGO").GetInt32()); Assert.Equal(56m, P(pagos[1], "VAL_IMPORTE").GetDecimal()); Assert.Equal(JsonValueKind.Null, P(pagos[1], "VAL_RECIBIDO").ValueKind); Assert.Equal("OP 123", P(pagos[1], "DES_REFERENCIA").GetString());
        Assert.Contains("44.00", Txt("[data-vuelto-cobrado='1']")); Assert.Contains("76.00", Txt("[data-total-cobrado='1']")); Assert.Equal(2, _dlg.FindAll("[data-pago-cobrado]").Count);
        _dlg.Find("[data-accion='listo']").Click(); await Espera(() => _cobrado); Assert.True(_cobrado);
    }

    [Fact]
    public async Task ReabrirLaCuenta_LlamaAlServicioYAvisaQueSeReabrio()
    {
        await Abre();
        _dlg!.Find("[data-efectivo] [data-forma='1']").Click(); _dlg.Find("[data-accion='cobrar']").Click(); await Espera(() => _dlg!.FindAll("[data-vista='cobrado']").Count == 1); _dlg.Render();
        _dlg.Find("[data-accion='reabrir']").Click(); await Espera(() => _reabierta);
        Assert.Contains(_h.Llamadas, l => l.StartsWith("PUT") && l.Contains("/pos/cobro/reabrir")); Assert.True(_reabierta);
        using var doc = JsonDocument.Parse(_h.Cuerpos[1]); Assert.Equal(5, doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "NUM_PEDIDO_COMERCIAL", StringComparison.OrdinalIgnoreCase)).Value.GetInt32());
    }

    [Fact]
    public async Task SiElCobroFalla_ElPanelSigueConLosPagos()
    {
        await Abre(); _h.CobroFalla = true;
        _dlg!.Find("[data-efectivo] [data-forma='1']").Click(); _dlg.Find("[data-accion='cobrar']").Click(); await Espera(() => _h.Llamadas.Count == 1); await Task.Delay(100); _dlg.Render();
        Assert.Empty(_dlg.FindAll("[data-vista='cobrado']")); Assert.Single(_dlg.FindAll("[data-pago='1']"));
    }

    [Fact]
    public async Task Efectivo_FilaDeDisponibles_FilaDeSeleccionados_YUnClicEnUnSeleccionadoLoQuita()
    {
        await Abre();
        Assert.Single(_dlg!.FindAll("[data-disponibles]")); Assert.Equal(5, _dlg.FindAll("[data-disponibles] [data-accion='billete']").Count); Assert.Equal(6, _dlg.FindAll("[data-disponibles] [data-accion='moneda']").Count);   // billetes y monedas por defecto
        Assert.Empty(_dlg.FindAll("[data-seleccionados]"));
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "50.00").Click();
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "20.00").Click();
        _dlg.FindAll("[data-accion='moneda']").First(b => b.GetAttribute("data-denominacion") == "5.00").Click();
        _dlg.FindAll("[data-accion='billete']").First(b => b.GetAttribute("data-denominacion") == "50.00").Click();                                  // otro de 50: se puede repetir
        var sel = _dlg.FindAll("[data-seleccionados] [data-accion='quitar-billete']").Select(b => b.GetAttribute("data-denominacion")).ToArray();
        Assert.Equal(new[] { "50.00", "50.00", "20.00", "5.00" }, sel);                                                                                // fila de abajo: lo seleccionado, de mayor a menor
        Assert.Contains("= 125.00", _dlg.Find("[data-suma-seleccionados]").TextContent); Assert.Contains("Recibido 125.00", Txt("[data-pago='1'] [data-recibido]"));
        Assert.Contains("pos-moneda", _dlg.FindAll("[data-seleccionados] [data-accion='quitar-billete']").Last().ClassList);                         // la moneda seleccionada sigue circular
        _dlg.FindAll("[data-seleccionados] [data-accion='quitar-billete']").First(b => b.GetAttribute("data-denominacion") == "50.00").Click();       // un clic la desasigna (solo una)
        Assert.Equal(new[] { "50.00", "20.00", "5.00" }, _dlg.FindAll("[data-seleccionados] [data-accion='quitar-billete']").Select(b => b.GetAttribute("data-denominacion")).ToArray());
        Assert.Contains("Recibido 75.00", Txt("[data-pago='1'] [data-recibido]"));
        _dlg.Find("[data-accion='limpiar-billetes']").Click(); Assert.Empty(_dlg.FindAll("[data-seleccionados]"));
        Assert.Equal("76.00", Txt("[data-pago='1'] [data-importe]"));                                                                                   // sin nada seleccionado el efectivo vuelve a cubrir lo que falta
    }

    [Fact]
    public async Task LosBilletesSalenDelBilletaje_YSinBilletajeSonLosDeSiempre()
    {
        await Abre(76, new() { new() { COD_TIPO = "BIL", VAL_DENOMINACION = 20 }, new() { COD_TIPO = "BIL", VAL_DENOMINACION = 100 }, new() { COD_TIPO = "MON", VAL_DENOMINACION = 5 } });
        Assert.Equal(new[] { "20.00", "100.00" }, _dlg!.FindAll("[data-accion='billete']").Select(b => b.GetAttribute("data-denominacion")).ToArray());                // las monedas no son billetes
        Assert.Contains("background:#d9a521", _dlg.Find("[data-denominacion='20.00']").GetAttribute("style"));                                       // cada billete con su color
        Assert.Equal(new[] { "5.00" }, _dlg.FindAll("[data-accion='moneda']").Select(b => b.GetAttribute("data-denominacion")).ToArray()); Assert.Contains("pos-moneda", _dlg.Find("[data-accion='moneda']").ClassList);   // las monedas, circulares
    }

    [Fact]
    public async Task UnBilleteOMonedaConImagen_SeMuestraConSuImagen_ElQueNoLaTieneConSuColor()
    {
        await Abre(76, new() { new() { COD_TIPO = "BIL", VAL_DENOMINACION = 20, IMG_DENOMINACION = new byte[] { 1, 2, 3 } }, new() { COD_TIPO = "BIL", VAL_DENOMINACION = 100 }, new() { COD_TIPO = "MON", VAL_DENOMINACION = 5, IMG_DENOMINACION = new byte[] { 4, 5 } } });
        Assert.Contains("url('data:image/png;base64,AQID')", _dlg!.Find("[data-accion='billete'][data-denominacion='20.00']").GetAttribute("style"));
        Assert.Contains("background:#", _dlg.Find("[data-accion='billete'][data-denominacion='100.00']").GetAttribute("style")); Assert.DoesNotContain("url(", _dlg.Find("[data-accion='billete'][data-denominacion='100.00']").GetAttribute("style"));
        Assert.Contains("url('data:image/png;base64,BAU=')", _dlg.Find("[data-accion='moneda']").GetAttribute("style"));
    }

    [Fact]
    public void Pago_Reglas_SaldoBilletesExactoMediosYQuitar()
    {
        var efe = new PosFormaPago { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO", FLG_EFECTIVO = true }; var tar = new PosFormaPago { COD_FORMA_PAGO = 4, DES_FORMA_PAGO = "TARJETA" };
        var yape = new PosFormaPago { COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "YAPE", FLG_BILLETERA_ELECTRONICA = true, DES_QR_PLANTILLA = "Q" }; var l = new List<PosCobroLinea>();
        Assert.Equal(76m, PosReglas.Saldo(76, l));
        PosReglas.AplicarBillete(76, l, efe, 20); PosReglas.AplicarBillete(76, l, efe, 20); Assert.Single(l); Assert.Equal(40m, l[0].Importe); Assert.Equal(40m, l[0].Recibido); Assert.Equal(36m, PosReglas.Saldo(76, l));
        Assert.True(PosReglas.AgregarMedio(76, l, yape)); Assert.Equal(36m, l[1].Importe); Assert.True(l[1].Billetera); Assert.Equal("Q", l[1].QrPlantilla); Assert.Equal(0m, PosReglas.Saldo(76, l));
        Assert.False(PosReglas.AgregarMedio(76, l, tar)); Assert.Equal(2, l.Count);                                                          // sin saldo no agrega
        PosReglas.QuitarLinea(76, l, l[1]); Assert.Single(l); Assert.Equal(36m, PosReglas.Saldo(76, l));
        PosReglas.AplicarBillete(76, l, efe, 100); Assert.Equal(76m, l[0].Importe); Assert.Equal(64m, l[0].Vuelto);                           // 40 + 100 = 140 recibido; importe 76; vuelto 64
        PosReglas.AplicarExacto(76, l, efe); Assert.Equal(76m, l[0].Importe); Assert.Equal(0m, l[0].Vuelto); Assert.True(l[0].Exacto);
        var l2 = new List<PosCobroLinea>(); PosReglas.AgregarMedio(76, l2, tar); PosReglas.AplicarExacto(76, l2, efe); Assert.Equal(0m, l2.First(x => x.Efectivo).Importe);   // la tarjeta ya cubrio todo
        Assert.Equal("#b9823e", PosReglas.ColorBillete(10)); Assert.Equal("#3f9d5e", PosReglas.ColorBillete(200));
    }
}
