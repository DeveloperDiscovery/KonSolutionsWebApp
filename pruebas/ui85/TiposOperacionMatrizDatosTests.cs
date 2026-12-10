using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using TipoOperacionModel = KONSolutions.Shared.Models.Estandar.TipoOperacion;

/// <summary>Matriz «Datos del tipo» de Tipos de Operacion: reglas (que arrastra cada cambio, que se bloquea) y la pantalla (celda -> PUT, transponer, rechazo).</summary>
public class TiposOperacionMatrizDatosTests : TestContext
{
    static TipoOperacionModel T(string cod = "00001", Action<TipoOperacionModel>? f = null)
    {
        var t = new TipoOperacionModel { COD_CLASE_OPERACION = "CAJAS", COD_TIPO_OPERACION = cod, DES_TIPO_OPERACION = "Tipo " + cod, COD_TIPO_OPERACION_SUNAT = "01", COD_TIPO_ENTIDAD = "1", COD_TIPO_PRODUCTO_DEFECTO = "1" };
        f?.Invoke(t); return t;
    }

    // ── reglas ──
    [Fact]
    public void EstadoDelTipo_EsUnaColumnaDeLaMatriz_YAlElegirloSeGrabaConSuTipoDeEstado()
    {
        var campo = TiposOperacionDatosReglas.Campo("COD_ESTADO");
        Assert.Equal("Estado", campo.Titulo); Assert.Equal("estadosTipo", campo.Origen); Assert.False(campo.EsMarca);
        var t = T();
        var n = TiposOperacionDatosReglas.Aplicar(t, "COD_ESTADO", "1", 34);
        Assert.Equal(1, n.COD_ESTADO); Assert.Equal(34, n.COD_TIPO_ESTADO);                      // activo + el tipo de estado de la tabla
        Assert.Null(t.COD_ESTADO);                                                                // el original no se toca
        var v = TiposOperacionDatosReglas.Aplicar(n, "COD_ESTADO", "", 34);
        Assert.Null(v.COD_ESTADO); Assert.Null(v.COD_TIPO_ESTADO);                                // sin estado, sin tipo
        Assert.Null(TiposOperacionDatosReglas.Rechazo(t, "COD_ESTADO", "0"));                    // inactivo (0) es un valor valido
        var dto = System.Text.Json.JsonSerializer.Serialize(TiposOperacionDatosReglas.Dto(n)); Assert.Contains("\"COD_TIPO_ESTADO\":34", dto); Assert.Contains("\"COD_ESTADO\":1", dto);
    }

    [Fact]
    public void Aplicar_CajaYBancoSonExcluyentes_YSinNingunoSeLimpianLosDependientes()
    {
        var t = T(f: x => { x.FLG_BANCO = true; x.FLG_PAGO_ENTIDAD = true; x.COD_FORMA_PAGO = 3; });
        var c = TiposOperacionDatosReglas.Aplicar(t, "FLG_CAJA", true);
        Assert.True(c.FLG_CAJA); Assert.False(c.FLG_BANCO); Assert.True(c.FLG_PAGO_ENTIDAD); Assert.Equal(3, c.COD_FORMA_PAGO);       // cambia de banco a caja y sigue siendo de caja: lo demas se queda
        var sin = TiposOperacionDatosReglas.Aplicar(t, "FLG_BANCO", false);
        Assert.False(sin.FLG_PAGO_ENTIDAD); Assert.False(sin.FLG_TRANSFERENCIA); Assert.Null(sin.COD_FORMA_PAGO);                      // ya no mueve caja ni banco
        Assert.True(t.FLG_BANCO);                                                                                                      // el original no se toca
        var alReves = TiposOperacionDatosReglas.Aplicar(T(f: x => x.FLG_CAJA = true), "FLG_BANCO", true);
        Assert.True(alReves.FLG_BANCO); Assert.False(alReves.FLG_CAJA);
    }

    [Fact]
    public void Aplicar_PagoYTransferenciaSonExcluyentes_DevolucionYCargoTambien()
    {
        var t = T(f: x => { x.FLG_CAJA = true; x.FLG_TRANSFERENCIA = true; x.FLG_DEVOLUCION = true; });
        var c = TiposOperacionDatosReglas.Aplicar(t, "FLG_PAGO_ENTIDAD", true);
        Assert.True(c.FLG_PAGO_ENTIDAD); Assert.False(c.FLG_TRANSFERENCIA);
        var d = TiposOperacionDatosReglas.Aplicar(T(f: x => { x.FLG_CAJA = true; x.FLG_PAGO_ENTIDAD = true; }), "FLG_TRANSFERENCIA", true);
        Assert.False(d.FLG_PAGO_ENTIDAD);
        var cargo = TiposOperacionDatosReglas.Aplicar(t, "FLG_CARGO", true);
        Assert.True(cargo.FLG_CARGO); Assert.False(cargo.FLG_DEVOLUCION);
        var dev = TiposOperacionDatosReglas.Aplicar(T(f: x => x.FLG_CARGO = true), "FLG_DEVOLUCION", true);
        Assert.True(dev.FLG_DEVOLUCION); Assert.False(dev.FLG_CARGO);
        Assert.Equal(7, TiposOperacionDatosReglas.Aplicar(T(), "COD_TIPO_ESTADO_PAGO", 7).COD_TIPO_ESTADO_PAGO);
    }

    [Fact]
    public void Bloqueo_DiceCuandoUnaCeldaNoSePuedeCambiar()
    {
        Assert.Contains("Caja o de Banco", TiposOperacionDatosReglas.Bloqueo(T(), "FLG_PAGO_ENTIDAD"));
        Assert.Contains("Caja o de Banco", TiposOperacionDatosReglas.Bloqueo(T(), "COD_FORMA_PAGO"));
        Assert.Contains("Caja o de Banco", TiposOperacionDatosReglas.Bloqueo(T(), "FLG_TRANSFERENCIA"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_CAJA = true), "FLG_PAGO_ENTIDAD"));
        Assert.Contains("sincronizados", TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_CAJA = true), "FLG_TRANSFERENCIA"));
        Assert.Contains("sincronizados", TiposOperacionDatosReglas.Bloqueo(T(f: x => { x.FLG_CAJA = true; x.COD_CLASE_OPERACION_SINCRONIZADA = "BANCO"; }), "FLG_TRANSFERENCIA"));          // solo la clase
        Assert.Contains("sincronizados", TiposOperacionDatosReglas.Bloqueo(T(f: x => { x.FLG_CAJA = true; x.COD_TIPO_OPERACION_SINCRONIZADA = "00001"; }), "FLG_TRANSFERENCIA"));       // solo el tipo
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => { x.FLG_BANCO = true; x.COD_CLASE_OPERACION_SINCRONIZADA = "CAJAS"; x.COD_TIPO_OPERACION_SINCRONIZADA = "00001"; }), "FLG_TRANSFERENCIA"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_TRANSFERENCIA = true), "FLG_TRANSFERENCIA"));                    // ya marcada: se puede quitar
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(), "FLG_PROVISION"));                                              // la provision ya no exige los estados de pago y de conciliacion
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.COD_TIPO_ESTADO_PAGO = 1), "FLG_PROVISION"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => { x.COD_TIPO_ESTADO_PAGO = 1; x.COD_TIPO_ESTADO_CONCILIACION = 2; }), "FLG_PROVISION"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_PROVISION = true), "FLG_PROVISION"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(), "FLG_BIEN"));
    }

    [Fact]
    public void Rechazo_ConProvisionLosEstadosDePagoYConciliacionSePuedenVaciar()
    {
        var t = T(f: x => { x.FLG_PROVISION = true; x.COD_TIPO_ESTADO_PAGO = 1; x.COD_TIPO_ESTADO_CONCILIACION = 2; });
        Assert.Null(TiposOperacionDatosReglas.Rechazo(t, "COD_TIPO_ESTADO_PAGO", null));
        Assert.Null(TiposOperacionDatosReglas.Rechazo(t, "COD_TIPO_ESTADO_CONCILIACION", null));
        Assert.Null(TiposOperacionDatosReglas.Rechazo(t, "COD_TIPO_ESTADO_PAGO", 5));
        Assert.Null(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_ESTADO_PAGO", null));
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "FLG_PAGO_ENTIDAD", true));
        Assert.Null(TiposOperacionDatosReglas.Rechazo(T(f: x => x.FLG_TRANSFERENCIA = true), "FLG_TRANSFERENCIA", false));
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(f: x => x.FLG_CAJA = true), "FLG_TRANSFERENCIA", true));
    }

    [Fact]
    public void Dto_LlevaTodoLoQueElSP_Pide_Y_Copiar_PasaLosCamposDeLaMatriz()
    {
        var t = T(f: x => { x.FLG_CAJA = true; x.COD_FORMA_PAGO = 4; x.COD_TIPO_MOTIVO = 9; x.COD_TIPO_ESTADO = 1; x.COD_ESTADO = 1; });
        var json = System.Text.Json.JsonSerializer.Serialize(TiposOperacionDatosReglas.Dto(t));
        foreach (var n in new[] { "COD_CLASE_OPERACION", "COD_TIPO_OPERACION", "DES_TIPO_OPERACION", "COD_TIPO_OPERACION_SUNAT", "COD_TIPO_ENTIDAD", "COD_TIPO_PRODUCTO_DEFECTO", "COD_TIPO_MOTIVO", "FLG_CAJA", "FLG_PAGO_ENTIDAD", "COD_FORMA_PAGO", "COD_TIPO_ESTADO_PAGO", "COD_ESTADO" })
            Assert.Contains($"\"{n}\"", json);
        var destino = T(); TiposOperacionDatosReglas.Copiar(t, destino);
        Assert.True(destino.FLG_CAJA); Assert.Equal(4, destino.COD_FORMA_PAGO); Assert.Null(destino.COD_TIPO_ESTADO);                    // solo los campos de la matriz (el estado del registro no es uno de ellos)
    }

    // ── pantalla ──
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(); public List<string> Cuerpos = new(); public List<string> Gets = new(); public HttpStatusCode Responde = HttpStatusCode.OK; public int Demora;
        /// <summary>Los registros "frescos" que devuelve SHOWBYID (la lista de la grilla no trae todos los campos que el SP exige).</summary>
        public Dictionary<string, TipoOperacionModel> Frescos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (Demora > 0 && r.Method != HttpMethod.Get) await Task.Delay(Demora, ct);
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); if (Responde != HttpStatusCode.OK) return new HttpResponseMessage(Responde) { Content = JsonContent.Create(new { Success = false, Message = "La base dijo que no." }) }; }
            else Gets.Add(u);
            object data = r.Method != HttpMethod.Get ? true
                : u.Contains("tipos-operacion/loadcombos") ? new { TiposEntidad = new[] { new { Id = "1", Texto = "CLIENTE" }, new { Id = "2", Texto = "PROVEEDOR" } }, TiposPedidoComercial = new[] { new { Id = "5", Texto = "PEDIDO NORMAL" } },
                    TiposPrecio = new[] { new { Id = "6", Texto = "PRECIO LISTA" } }, CondicionesPago = new[] { new { Id = "7", Texto = "CONTADO" } }, ClasesOperacion = new[] { new { Id = "CAJAS", Texto = "CAJAS" }, new { Id = "BANCO", Texto = "BANCO" } } }
                : u.Contains("tipos-operacion/") && u.Split('/').Length >= 6 ? (object)(Frescos.TryGetValue(u.Split('/')[^1].Split('?')[0], out var f) ? f : new object())
                : u.Contains("tipos-operacion?codClaseOperacion=BANCO") ? new[] { new { COD_CLASE_OPERACION = "BANCO", COD_TIPO_OPERACION = "B01", DES_TIPO_OPERACION = "Ingreso banco" }, new { COD_CLASE_OPERACION = "BANCO", COD_TIPO_OPERACION = "B02", DES_TIPO_OPERACION = "Salida banco" } }
                : u.Contains("formas-pago") ? new[] { new { Id = "1", Texto = "EFECTIVO" }, new { Id = "2", Texto = "CHEQUE" } }
                : u.Contains("tipos-estados") ? new[] { new { Id = "456", Texto = "PAGO DE COMPROBANTES" }, new { Id = "325", Texto = "CONCILIACION" } }
                : u.Contains("tipos-producto") ? new[] { new { Id = "10", Texto = "MERCADERIA" } }
                : u.Contains("tipos-motivos") ? new[] { new { Id = "20", Texto = "MOTIVO DE VENTA" } }
                : u.Contains("motivos/por-tipo/20") ? new[] { new { COD_MOTIVO = (int?)31, DES_MOTIVO = "DEVOLUCION" } }
                : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    IRenderedComponent<MudSnackbarProvider>? _snack;
    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        return h;
    }

    static TipoOperacionModel Fresco(TipoOperacionModel t) => System.Text.Json.JsonSerializer.Deserialize<TipoOperacionModel>(System.Text.Json.JsonSerializer.Serialize(t))!;
    IRenderedComponent<TiposOperacionMatrizDatos> Pinta(H h, List<TipoOperacionModel> tipos) { foreach (var t in tipos) h.Frescos[t.COD_TIPO_OPERACION] = Fresco(t); return Pinta(tipos); }
    IRenderedComponent<TiposOperacionMatrizDatos> Pinta(List<TipoOperacionModel> tipos) => RenderComponent<TiposOperacionMatrizDatos>(p => p.Add(x => x.CodClase, "CAJAS").Add(x => x.Tipos, tipos));
    static System.Text.Json.JsonElement P(System.Text.Json.JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public void LaMatriz_TienePorFilaCadaTipo_YPorColumnaCadaDato_YSeTranspone()
    {
        Prepara();
        var c = Pinta(new() { T("00001", x => x.FLG_CAJA = true), T("00002") });
        Assert.Equal(new[] { "00001", "00002" }, c.FindAll("tbody tr").Select(r => r.GetAttribute("data-fila")).ToArray());
        Assert.Equal(TiposOperacionDatosReglas.Campos.Count, c.FindAll("thead th").Count);                   // los datos (sin la descripcion, que va en la cabecera de la fila) + la columna del tipo
        Assert.Equal("no", c.Find("[data-matriz]").GetAttribute("data-transpuesta"));
        Assert.True(c.Find("[data-celda='00001|FLG_CAJA'] input").HasAttribute("checked")); Assert.False(c.Find("[data-celda='00002|FLG_CAJA'] input").HasAttribute("checked"));
        c.Find("[data-transponer]").Click();
        Assert.Equal("si", c.Find("[data-matriz]").GetAttribute("data-transpuesta"));
        Assert.Equal(TiposOperacionDatosReglas.Campos.Where(x => x.Id != "DES_TIPO_OPERACION").Select(x => x.Id).ToArray(), c.FindAll("tbody tr").Select(r => r.GetAttribute("data-fila")).ToArray());
        Assert.Equal(3, c.FindAll("thead th").Count);                                                                                  // dato + los dos tipos
        Assert.True(c.Find("[data-celda='00001|FLG_CAJA'] input").HasAttribute("checked"));                                          // la misma celda, en su sitio
    }

    [Fact]
    public void ElFiltro_QuedaSoloConLosDatosQueCoinciden()
    {
        Prepara();
        var c = Pinta(new() { T() });
        c.Find("input[type='text']").Input("caja");
        Assert.Equal(new[] { "00001|FLG_CAJA" }, c.FindAll("td[data-celda]").Select(x => x.GetAttribute("data-celda")).ToArray());
    }

    [Fact]
    public void MarcarUnaCasilla_GuardaConPutConLoQueArrastra_YActualizaElTipo()
    {
        var h = Prepara();
        var tipo = T(f: x => x.FLG_BANCO = true);
        var c = Pinta(h, new() { tipo });
        c.Find("[data-celda='00001|FLG_CAJA'] input").Change(true);
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/estandar/tipos-operacion", h.Llamadas[0]);
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.True(P(b, "FLG_CAJA").GetBoolean()); Assert.False(P(b, "FLG_BANCO").GetBoolean()); Assert.Equal("00001", P(b, "COD_TIPO_OPERACION").GetString()); Assert.Equal("CAJAS", P(b, "COD_CLASE_OPERACION").GetString());
        c.WaitForState(() => tipo.FLG_CAJA == true, TimeSpan.FromSeconds(5));
        Assert.False(tipo.FLG_BANCO);
    }

    [Fact]
    public void ElegirUnEstado_GuardaElCodigoEnLaColumnaDelDato()
    {
        var h = Prepara();
        var tipo = T(f: x => x.FLG_CAJA = true);
        var c = Pinta(h, new() { tipo });
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_FORMA_PAGO'] option").Count == 3, TimeSpan.FromSeconds(5));
        c.Find("[data-celda='00001|COD_FORMA_PAGO'] select").Change("2");
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal(2, P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement, "COD_FORMA_PAGO").GetInt32());
        c.WaitForState(() => tipo.COD_FORMA_PAGO == 2, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void UnaCeldaBloqueada_NoSeCambia_YMuestraPorQue()
    {
        var h = Prepara();
        var c = Pinta(new() { T() });
        var celda = c.Find("[data-celda='00001|FLG_PAGO_ENTIDAD']");
        Assert.True(celda.QuerySelector("input")!.HasAttribute("disabled")); Assert.Contains("Caja o de Banco", celda.GetAttribute("title"));
        Assert.True(c.Find("[data-celda='00001|COD_FORMA_PAGO'] select").HasAttribute("disabled"));
        Assert.False(c.Find("[data-celda='00001|FLG_BIEN'] input").HasAttribute("disabled"));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void SiLaBaseLoRechaza_ElTipoNoCambia()
    {
        var h = Prepara(); h.Responde = HttpStatusCode.BadRequest;
        var tipo = T();
        var c = Pinta(h, new() { tipo });
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Thread.Sleep(200);
        Assert.NotEqual(true, tipo.FLG_BIEN);
    }

    [Fact]
    public void SoloLectura_NoDejaCambiarNada()
    {
        var h = Prepara();
        var c = RenderComponent<TiposOperacionMatrizDatos>(p => p.Add(x => x.CodClase, "CAJAS").Add(x => x.Tipos, new List<TipoOperacionModel> { T() }).Add(x => x.ReadOnly, true));
        Assert.All(c.FindAll("[data-celda] input"), i => Assert.True(i.HasAttribute("disabled")));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void LasListas_ElFormaDePagoTraFormas_YLosEstadosTraenTiposDeEstado()
    {
        Prepara();
        var c = Pinta(new() { T("00001", x => x.FLG_CAJA = true) });
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_FORMA_PAGO'] option").Count == 3, TimeSpan.FromSeconds(5));
        Assert.Contains("EFECTIVO", c.Find("[data-celda='00001|COD_FORMA_PAGO']").TextContent); Assert.DoesNotContain("PAGO DE COMPROBANTES", c.Find("[data-celda='00001|COD_FORMA_PAGO']").TextContent);
        Assert.Contains("PAGO DE COMPROBANTES", c.Find("[data-celda='00001|COD_TIPO_ESTADO_PAGO']").TextContent); Assert.DoesNotContain("EFECTIVO", c.Find("[data-celda='00001|COD_TIPO_ESTADO_PAGO']").TextContent);
    }

    [Fact]
    public void ConProvision_NoSeDejaVaciarElEstadoDePago_YNoSeGuarda()
    {
        var h = Prepara();
        var tipo = T(f: x => { x.FLG_PROVISION = true; x.COD_TIPO_ESTADO_PAGO = 456; x.COD_TIPO_ESTADO_CONCILIACION = 325; });
        var c = Pinta(new() { tipo });
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_TIPO_ESTADO_PAGO'] option").Count == 3, TimeSpan.FromSeconds(5));
        c.Find("[data-celda='00001|COD_TIPO_ESTADO_PAGO'] select").Change("");
        Thread.Sleep(200);
        Assert.Empty(h.Llamadas); Assert.Equal(456, tipo.COD_TIPO_ESTADO_PAGO);
    }

    [Fact]
    public void TodosLosCombosDelDialogoEstanEnLaMatriz()
    {
        Prepara();
        var c = Pinta(new() { T("00001", x => { x.FLG_CAJA = true; x.COD_CLASE_OPERACION_SINCRONIZADA = "BANCO"; x.COD_TIPO_MOTIVO = 20; }) });
        var combos = new[] { "COD_TIPO_ENTIDAD", "COD_TIPO_PRODUCTO_DEFECTO", "COD_TIPO_PEDIDO_COMERCIAL", "COD_TIPO_PRECIO", "COD_CONDICION_PAGO", "COD_FORMA_PAGO", "COD_CLASE_OPERACION_SINCRONIZADA", "COD_TIPO_OPERACION_SINCRONIZADA",
            "COD_TIPO_MOTIVO", "COD_MOTIVO_DEFAULT", "COD_TIPO_ESTADO_RELACIONADO", "COD_TIPO_ESTADO_DETALLE_RELACIONADO", "COD_TIPO_ESTADO_PAGO", "COD_TIPO_ESTADO_CONCILIACION" };
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_TIPO_MOTIVO'] option").Count == 2 && c.FindAll("[data-celda='00001|COD_MOTIVO_DEFAULT'] option").Count == 2, TimeSpan.FromSeconds(5));
        foreach (var id in combos) Assert.NotNull(c.Find($"[data-celda='00001|{id}'] select"));
        Assert.NotNull(c.Find("th.mtd-fila [data-celda='00001|DES_TIPO_OPERACION'] input[type='text']")); Assert.NotNull(c.Find("[data-celda='00001|COD_TIPO_OPERACION_SUNAT'] input[type='text']"));
        Assert.Contains("CLIENTE", c.Find("[data-celda='00001|COD_TIPO_ENTIDAD']").TextContent); Assert.Contains("MERCADERIA", c.Find("[data-celda='00001|COD_TIPO_PRODUCTO_DEFECTO']").TextContent);
        Assert.Contains("PEDIDO NORMAL", c.Find("[data-celda='00001|COD_TIPO_PEDIDO_COMERCIAL']").TextContent); Assert.Contains("PRECIO LISTA", c.Find("[data-celda='00001|COD_TIPO_PRECIO']").TextContent);
        Assert.Contains("CONTADO", c.Find("[data-celda='00001|COD_CONDICION_PAGO']").TextContent); Assert.Contains("BANCO", c.Find("[data-celda='00001|COD_CLASE_OPERACION_SINCRONIZADA']").TextContent);
        Assert.Contains("B01 · Ingreso banco", c.Find("[data-celda='00001|COD_TIPO_OPERACION_SINCRONIZADA']").TextContent);        // los tipos de la clase sincronizada
        Assert.Contains("MOTIVO DE VENTA", c.Find("[data-celda='00001|COD_TIPO_MOTIVO']").TextContent); Assert.Contains("DEVOLUCION", c.Find("[data-celda='00001|COD_MOTIVO_DEFAULT']").TextContent);   // los motivos del tipo de motivo
    }

    [Fact]
    public void LosCombosQueDependenDeOtro_SeBloqueanHastaElegirlo()
    {
        Prepara();
        var c = Pinta(new() { T() });
        Assert.True(c.Find("[data-celda='00001|COD_TIPO_OPERACION_SINCRONIZADA'] select").HasAttribute("disabled")); Assert.Contains("clase sincronizada", c.Find("[data-celda='00001|COD_TIPO_OPERACION_SINCRONIZADA']").GetAttribute("title"));
        Assert.True(c.Find("[data-celda='00001|COD_MOTIVO_DEFAULT'] select").HasAttribute("disabled")); Assert.Contains("tipo de motivo", c.Find("[data-celda='00001|COD_MOTIVO_DEFAULT']").GetAttribute("title"));
        Assert.False(c.Find("[data-celda='00001|COD_TIPO_ENTIDAD'] select").HasAttribute("disabled"));
    }

    [Fact]
    public void AntesDeGuardar_SeLeeElRegistroFresco_PorqueLaListaNoTraeTodosLosCampos()
    {
        var h = Prepara();
        var enLista = T();                                                               // la lista llega sin tipo de entidad ni de producto (lo que fallo en la pantalla real)
        var fresco = T("00001", x => { x.COD_TIPO_ENTIDAD = "2"; x.COD_TIPO_PRODUCTO_DEFECTO = "10"; x.COD_TIPO_OPERACION_SUNAT = "01"; x.COD_TIPO_PEDIDO_COMERCIAL = 5; });
        enLista.COD_TIPO_ENTIDAD = ""; enLista.COD_TIPO_PRODUCTO_DEFECTO = "";
        h.Frescos["00001"] = fresco;
        var c = Pinta(new() { enLista });
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.EndsWith("/tipos-operacion/CAJAS/00001"));
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.Equal("2", P(b, "COD_TIPO_ENTIDAD").GetString()); Assert.Equal("10", P(b, "COD_TIPO_PRODUCTO_DEFECTO").GetString()); Assert.Equal(5, P(b, "COD_TIPO_PEDIDO_COMERCIAL").GetInt32()); Assert.True(P(b, "FLG_BIEN").GetBoolean());
    }

    [Fact]
    public void ElegirDeUnaLista_GuardaElCodigo_YLaClaseSincronizadaLimpiaSuTipo()
    {
        var h = Prepara();
        var tipo = T(f: x => { x.COD_CLASE_OPERACION_SINCRONIZADA = "CAJAS"; x.COD_TIPO_OPERACION_SINCRONIZADA = "00009"; });
        var c = Pinta(h, new() { tipo });
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_CLASE_OPERACION_SINCRONIZADA'] option").Count == 3, TimeSpan.FromSeconds(5));
        c.Find("[data-celda='00001|COD_CLASE_OPERACION_SINCRONIZADA'] select").Change("BANCO");
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.Equal("BANCO", P(b, "COD_CLASE_OPERACION_SINCRONIZADA").GetString()); Assert.Equal("", P(b, "COD_TIPO_OPERACION_SINCRONIZADA").GetString());
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_TIPO_OPERACION_SINCRONIZADA'] option").Count == 3, TimeSpan.FromSeconds(5));     // se cargan los tipos de BANCO
    }

    [Fact]
    public void UnTexto_SeGuardaAlSalirDeLaCelda_YLosObligatoriosNoSeVacian()
    {
        var h = Prepara();
        var tipo = T(f: x => x.COD_TIPO_OPERACION_SUNAT = "01");
        var c = Pinta(h, new() { tipo });
        c.Find("[data-celda='00001|COD_TIPO_OPERACION_SUNAT'] input").Change("  99 ");
        c.WaitForState(() => c.FindAll("[data-guardar='00001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("99", P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement, "COD_TIPO_OPERACION_SUNAT").GetString());
        c.WaitForState(() => tipo.COD_TIPO_OPERACION_SUNAT == "99", TimeSpan.FromSeconds(5));
        c.Find("[data-celda='00001|DES_TIPO_OPERACION'] input").Change("");              // vacio: no se guarda
        c.Find("[data-celda='00001|COD_TIPO_ENTIDAD'] select").Change("");
        Thread.Sleep(200);
        Assert.Single(h.Llamadas);
    }

    [Fact]
    public void LasReglasNuevas_ObligatoriosYTransferenciaConSincronizados()
    {
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_ENTIDAD", null)); Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "DES_TIPO_OPERACION", " ")); Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_PRODUCTO_DEFECTO", null));
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_OPERACION_SUNAT", null)); Assert.Null(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_ENTIDAD", "2")); Assert.Null(TiposOperacionDatosReglas.Rechazo(T(), "COD_TIPO_PRECIO", null));
        var tr = T(f: x => { x.FLG_CAJA = true; x.FLG_TRANSFERENCIA = true; x.COD_CLASE_OPERACION_SINCRONIZADA = "BANCO"; x.COD_TIPO_OPERACION_SINCRONIZADA = "B01"; });
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(tr, "COD_CLASE_OPERACION_SINCRONIZADA", null)); Assert.NotNull(TiposOperacionDatosReglas.Rechazo(tr, "COD_TIPO_OPERACION_SINCRONIZADA", null)); Assert.Null(TiposOperacionDatosReglas.Rechazo(tr, "COD_TIPO_OPERACION_SINCRONIZADA", "B02"));
        var m = TiposOperacionDatosReglas.Aplicar(T(f: x => { x.COD_TIPO_MOTIVO = 20; x.COD_MOTIVO_DEFAULT = 31; }), "COD_TIPO_MOTIVO", "21");
        Assert.Equal(21, m.COD_TIPO_MOTIVO); Assert.Null(m.COD_MOTIVO_DEFAULT);
        var k = TiposOperacionDatosReglas.Aplicar(T(f: x => x.COD_TIPO_OPERACION_SINCRONIZADA = "B01"), "COD_CLASE_OPERACION_SINCRONIZADA", "CAJAS");
        Assert.Equal("CAJAS", k.COD_CLASE_OPERACION_SINCRONIZADA); Assert.Equal("", k.COD_TIPO_OPERACION_SINCRONIZADA);
        Assert.Equal("5", TiposOperacionDatosReglas.Valor(TiposOperacionDatosReglas.Aplicar(T(), "COD_TIPO_PRECIO", "5"), "COD_TIPO_PRECIO"));
    }

    [Fact]
    public void UnValorQueNoEstaEnLaLista_SeMuestraIgual()
    {
        Prepara();
        var c = Pinta(new() { T("00001", x => x.COD_TIPO_ENTIDAD = "99") });
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_TIPO_ENTIDAD'] option").Count >= 3, TimeSpan.FromSeconds(5));
        Assert.Contains(c.FindAll("[data-celda='00001|COD_TIPO_ENTIDAD'] option"), o => o.GetAttribute("value") == "99" && o.HasAttribute("selected"));
    }

    // ── cambios pendientes y disco de guardar ──
    [Fact]
    public void UnCambio_QuedaMarcado_NoSeGuardaSolo_YApareceElDiscoJuntoALaDescripcion()
    {
        var h = Prepara();
        var c = Pinta(h, new() { T("00001"), T("00002") });
        Assert.Empty(c.FindAll("[data-guardar]"));
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        Assert.Empty(h.Llamadas);                                                                                                   // no graba al cambiar
        Assert.Equal("si", c.Find("[data-celda='00001|FLG_BIEN']").GetAttribute("data-cambiada")); Assert.Contains("mtd-cambio", c.Find("[data-celda='00001|FLG_BIEN']").ClassName);
        Assert.Empty(c.FindAll("[data-celda='00002|FLG_BIEN'][data-cambiada]"));
        Assert.Single(c.FindAll("[data-guardar]"));
        Assert.NotNull(c.Find("tr[data-fila='00001'] th.mtd-fila [data-guardar='00001']"));                                         // junto a la descripcion de su fila
        Assert.NotNull(c.Find("tr[data-fila='00001'] th.mtd-fila [data-descartar='00001']"));
    }

    [Fact]
    public void VariosCambios_SeGuardanJuntosConUnSoloPut_YLuegoSeLimpian()
    {
        var h = Prepara();
        var tipo = T("00001", x => x.FLG_BANCO = true);
        var c = Pinta(h, new() { tipo });
        c.Find("[data-celda='00001|FLG_CAJA'] input").Change(true);                                // arrastra: banco se apaga
        Assert.Equal("si", c.Find("[data-celda='00001|FLG_BANCO']").GetAttribute("data-cambiada"));
        Assert.False(c.Find("[data-celda='00001|FLG_BANCO'] input").HasAttribute("checked"));
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.Find("[data-celda='00001|COD_TIPO_OPERACION_SUNAT'] input").Change("77");
        Assert.Empty(h.Llamadas);
        c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.True(P(b, "FLG_CAJA").GetBoolean()); Assert.False(P(b, "FLG_BANCO").GetBoolean()); Assert.True(P(b, "FLG_BIEN").GetBoolean()); Assert.Equal("77", P(b, "COD_TIPO_OPERACION_SUNAT").GetString());
        c.WaitForState(() => c.FindAll("[data-guardar]").Count == 0, TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-cambiada]"));
        Assert.True(tipo.FLG_CAJA == true && tipo.FLG_BIEN == true && tipo.COD_TIPO_OPERACION_SUNAT == "77" && tipo.FLG_BANCO == false);
        Assert.Single(h.Llamadas);
    }

    [Fact]
    public void Descartar_DejaTodoComoEstaba_SinGuardar_Y_VolverAlValorOriginalQuitaElPendiente()
    {
        var h = Prepara();
        var tipo = T("00001");
        var c = Pinta(h, new() { tipo });
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.Find("[data-descartar='00001']").Click();
        Assert.Empty(c.FindAll("[data-guardar]")); Assert.False(c.Find("[data-celda='00001|FLG_BIEN'] input").HasAttribute("checked")); Assert.NotEqual(true, tipo.FLG_BIEN);
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(false);                                                              // lo deja como estaba: ya no hay nada que guardar
        Assert.Empty(c.FindAll("[data-guardar]"));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void SiFaltaUnDatoObligatorio_DiceCualEs_NoEnviaNada_YSeGuardaCuandoSeCompleta()
    {
        var h = Prepara();
        var enLista = T("00001"); var fresco = T("00001", x => { x.COD_TIPO_ENTIDAD = "2"; x.COD_TIPO_PRODUCTO_DEFECTO = ""; });      // este tipo no tiene tipo de producto (como en tu base)
        enLista.COD_TIPO_ENTIDAD = "2"; enLista.COD_TIPO_PRODUCTO_DEFECTO = "";
        var c = Pinta(new() { enLista }); h.Frescos["00001"] = fresco;
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Gets.Any(g => g.EndsWith("/tipos-operacion/CAJAS/00001")), TimeSpan.FromSeconds(5));
        Thread.Sleep(200);
        Assert.Empty(h.Llamadas); Assert.Single(c.FindAll("[data-guardar]"));                                                       // sigue pendiente
        _snack!.WaitForState(() => _snack.Markup.Contains("Falta completar: Tipo de producto por defecto"), TimeSpan.FromSeconds(5));          // dice cual dato falta
        c.WaitForState(() => c.FindAll("[data-celda='00001|COD_TIPO_PRODUCTO_DEFECTO'] option").Count == 2, TimeSpan.FromSeconds(5));
        c.Find("[data-celda='00001|COD_TIPO_PRODUCTO_DEFECTO'] select").Change("10");
        c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.Equal("10", P(b, "COD_TIPO_PRODUCTO_DEFECTO").GetString()); Assert.True(P(b, "FLG_BIEN").GetBoolean());
    }

    [Fact]
    public void Transpuesta_ElDiscoVaEnLaCabeceraDeLaColumnaDelTipo()
    {
        var h = Prepara();
        var c = Pinta(h, new() { T("00001"), T("00002") });
        c.Find("[data-transponer]").Click();
        c.Find("[data-celda='00002|FLG_BIEN'] input").Change(true);
        Assert.NotNull(c.Find("thead th [data-guardar='00002']")); Assert.Empty(c.FindAll("[data-guardar='00001']"));
    }

    [Fact]
    public void LaDescripcion_SeEditaEnLaCabeceraDeLaFila_JuntoAlDisco_YNoEsUnaColumna()
    {
        var h = Prepara();
        var tipo = T("00001");
        var c = Pinta(h, new() { tipo, T("00002") });
        Assert.Empty(c.FindAll("td[data-celda$='DES_TIPO_OPERACION']"));                                       // no esta duplicada como columna
        var caja = c.Find("tr[data-fila='00001'] th.mtd-fila [data-celda='00001|DES_TIPO_OPERACION'] input");
        Assert.Equal("Tipo 00001", caja.GetAttribute("value"));
        caja.Change("  Pago con cheque de gerencia ");
        Assert.Empty(h.Llamadas); Assert.Contains("mtd-cambio", c.Find("[data-celda='00001|DES_TIPO_OPERACION']").ClassName);     // queda pendiente y marcada
        Assert.Equal("Pago con cheque de gerencia", c.Find("[data-celda='00001|DES_TIPO_OPERACION'] input").GetAttribute("value"));        // y se sigue viendo lo escrito
        Assert.NotNull(c.Find("tr[data-fila='00001'] th.mtd-fila [data-guardar='00001']"));
        c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("Pago con cheque de gerencia", P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement, "DES_TIPO_OPERACION").GetString());
        c.WaitForState(() => tipo.DES_TIPO_OPERACION == "Pago con cheque de gerencia", TimeSpan.FromSeconds(5));
        Assert.Equal("Tipo 00002", c.Find("[data-celda='00002|DES_TIPO_OPERACION'] input").GetAttribute("value"));
    }

    [Fact]
    public void LaDescripcion_NoSeVacia_YAlTransponerSeEditaEnLaCabeceraDeLaColumna()
    {
        var h = Prepara();
        var c = Pinta(h, new() { T("00001") });
        c.Find("[data-celda='00001|DES_TIPO_OPERACION'] input").Change("   ");
        Assert.Empty(c.FindAll("[data-guardar]"));                                                              // vacia: se rechaza
        c.Find("[data-transponer]").Click();
        c.Find("thead th [data-celda='00001|DES_TIPO_OPERACION'] input").Change("Otra");
        Assert.NotNull(c.Find("thead th [data-guardar='00001']"));
        Assert.Empty(c.FindAll("tbody tr[data-fila='DES_TIPO_OPERACION']"));
    }

    [Fact]
    public void GuardarDosVecesSeguidas_EnviaUnSoloPut()
    {
        var h = Prepara(); h.Demora = 300;
        var c = Pinta(h, new() { T("00001") });
        c.Find("[data-celda='00001|FLG_BIEN'] input").Change(true);
        c.Find("[data-guardar='00001']").Click();
        c.Find("[data-guardar='00001']").Click();
        c.WaitForState(() => h.Llamadas.Count >= 1, TimeSpan.FromSeconds(5));
        Thread.Sleep(500);
        Assert.Single(h.Llamadas);
    }

    // ── FLG_ENTRE_EMPRESA y FLG_DEPOSITO_CUENTA ──
    [Fact]
    public void EntreEmpresa_SoloConTransferencia_ySeApagaSolaSinEsta()
    {
        Assert.Contains("Transferencia", TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_CAJA = true), "FLG_ENTRE_EMPRESA"));
        Assert.NotNull(TiposOperacionDatosReglas.Rechazo(T(), "FLG_ENTRE_EMPRESA", true));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_TRANSFERENCIA = true), "FLG_ENTRE_EMPRESA"));
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(f: x => x.FLG_ENTRE_EMPRESA = true), "FLG_ENTRE_EMPRESA"));                  // ya marcada: se puede quitar
        var t = T(f: x => { x.FLG_CAJA = true; x.FLG_TRANSFERENCIA = true; x.FLG_ENTRE_EMPRESA = true; });
        Assert.False(TiposOperacionDatosReglas.Aplicar(t, "FLG_TRANSFERENCIA", false).FLG_ENTRE_EMPRESA);                            // sin transferencia se apaga
        Assert.False(TiposOperacionDatosReglas.Aplicar(t, "FLG_CAJA", false).FLG_ENTRE_EMPRESA);                                     // sin caja ni banco se apaga la transferencia y con ella esta
        Assert.True(TiposOperacionDatosReglas.Aplicar(t, "FLG_PAGO_ENTIDAD", false).FLG_ENTRE_EMPRESA);
        Assert.True(TiposOperacionDatosReglas.Aplicar(T(f: x => { x.FLG_BANCO = true; x.FLG_TRANSFERENCIA = true; }), "FLG_ENTRE_EMPRESA", true).FLG_ENTRE_EMPRESA);
    }

    [Fact]
    public void DepositoEnCuenta_EsUnaMarcaLibre_ViajaEnElDto_YEstaEnLaMatriz()
    {
        Assert.Null(TiposOperacionDatosReglas.Bloqueo(T(), "FLG_DEPOSITO_CUENTA"));
        Assert.True(TiposOperacionDatosReglas.Aplicar(T(), "FLG_DEPOSITO_CUENTA", true).FLG_DEPOSITO_CUENTA);
        var dto = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(TiposOperacionDatosReglas.Dto(T(f: x => { x.FLG_DEPOSITO_CUENTA = true; x.FLG_TRANSFERENCIA = true; x.FLG_ENTRE_EMPRESA = true; })))).RootElement;
        Assert.True(dto.GetProperty("FLG_DEPOSITO_CUENTA").GetBoolean()); Assert.True(dto.GetProperty("FLG_ENTRE_EMPRESA").GetBoolean());
        var destino = T(); TiposOperacionDatosReglas.Copiar(T(f: x => { x.FLG_DEPOSITO_CUENTA = true; x.FLG_TRANSFERENCIA = true; x.FLG_ENTRE_EMPRESA = true; }), destino);
        Assert.True(destino.FLG_DEPOSITO_CUENTA == true && destino.FLG_ENTRE_EMPRESA == true && destino.FLG_TRANSFERENCIA == true);
        Prepara();
        var c = Pinta(new() { T("00001", x => { x.FLG_CAJA = true; x.FLG_TRANSFERENCIA = true; x.FLG_ENTRE_EMPRESA = true; x.FLG_DEPOSITO_CUENTA = true; }) });
        Assert.True(c.Find("[data-celda='00001|FLG_ENTRE_EMPRESA'] input").HasAttribute("checked")); Assert.True(c.Find("[data-celda='00001|FLG_DEPOSITO_CUENTA'] input").HasAttribute("checked"));
        Assert.Contains("Entre cuentas de la empresa", c.FindAll("thead th").Select(x => x.TextContent)); Assert.Contains("Depósito en cuenta", c.FindAll("thead th").Select(x => x.TextContent));
    }

    [Fact]
    public void LaMatriz_TienePieConLaCantidadDeFilas()
    {
        Prepara();
        var c = Pinta(new() { T("00001"), T("00002") });
        Assert.Equal("2 filas", c.Find("[data-pie='matriz']").TextContent.Trim());
        Assert.Equal("Sin registros", Pinta(new()).Find("[data-pie='matriz']").TextContent.Trim());
    }
}
