using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Finanzas;
using KONSolutions.Shared.Models.Seguridad;
using Microsoft.AspNetCore.Components;
using KONSolutions.Web.Pages.Finanzas;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Fondos por rendir: lista de rendiciones, detalle con comprobantes, tipos de gasto y comprobante, quitar, liquidar y anular.</summary>
public class RendicionCuentasGestionTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public List<string> Urls = new(); public decimal Pendiente = 0; public string Estado = "ABI"; public bool ConComprobantes = true, ConDeclarado, Aprobados;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); return Json(new { Success = true, Data = 9 }); }
            if (System.Text.RegularExpressions.Regex.IsMatch(u, @"/rendicion-cuentas-gestion/imagenes/\d+$")) return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) { Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png") } } };
            object data = u.EndsWith("/5/imagenes") ? new List<RendCtaImagen> { new() { NUM_IMAGEN = 7, NUM_RENDICION_CUENTAS = 5, NUM_SECUENCIA = 1, DES_NOMBRE = "factura.png" } }
                : u.Contains("/combos") ? new RendCtaCombos { Personas = { new() { Id = "89", Texto = "PATRICIA TORRES" } }, CentrosCosto = { new() { Id = "CC1", Texto = "CC1 - ADMINISTRACION" } }, Motivos = { new() { Id = "0", Texto = "COMPRAS DE INSUMOS" }, new() { Id = "2", Texto = "GASOLINA Y PEAJE PARA ENTREGAS" } }, Proyectos = { new() { Id = "7", Texto = "7 - OBRA" } }, Conceptos = { new() { Id = "COM", Texto = "COMPRAS", Grupo = "C" }, new() { Id = "SRV", Texto = "SERVICIOS", Grupo = "S" }, new() { Id = "HON", Texto = "HONORARIOS", Grupo = "H" } } }
                : u.Contains("/sin-comprobante/config") ? new RendSinCompConfig { VAL_TOPE_GASTO = 50, VAL_TOPE_PERSONA = 200, COD_PERIODO = "S", Conceptos = { new() { COD_CONCEPTO = "MOV", DES_CONCEPTO = "MOVILIDAD LOCAL" }, new() { COD_CONCEPTO = "TAX", DES_CONCEPTO = "TAXI", VAL_TOPE_GASTO = 20 } } }
                : u.Contains("/operaciones-disponibles") ? (u.Contains("tipoSaldo=D") ? new List<RendCtaOperacion> { new() { NUM_OPERACION = 31, FEC_OPERACION = new DateTime(2026, 12, 8), COD_CLASE_OPERACION = "CAJAS", DES_TIPO_OPERACION = "DEVOLUCION DE SALDO", COD_ENTIDAD = 89, DES_PERSONA = "PATRICIA TORRES", VAL_OPERACION = 352, DES_CAJA = "CAJA 1" }, new() { NUM_OPERACION = 32, FEC_OPERACION = new DateTime(2026, 12, 8), COD_CLASE_OPERACION = "CAJAS", DES_TIPO_OPERACION = "DEVOLUCION DE SALDO", COD_ENTIDAD = 89, DES_PERSONA = "PATRICIA TORRES", VAL_OPERACION = 100 } } : new List<RendCtaOperacion> { new() { NUM_OPERACION = 21, FEC_OPERACION = new DateTime(2026, 12, 7), COD_CLASE_OPERACION = "CAJAS", DES_TIPO_OPERACION = "ENTREGA A RENDIR", COD_ENTIDAD = 89, DES_PERSONA = "PATRICIA TORRES", VAL_OPERACION = 500, DES_CAJA = "CAJA 1" } })
                : u.Contains("/proveedores") ? new List<KONSolutions.Shared.Models.Comercial.PosCliente> { new() { COD_ENTIDAD = 500, DES_NOMBRE_COMPLETO = "MERCADO SAC", COD_TIPO_DOCUMENTO_IDENTIDAD = "2", DES_TIPO_DOCUMENTO = "RUC", NUM_DOCUMENTO_IDENTIDAD = "20999999990" } }
                : u.Contains("/compras-disponibles") ? new List<RendCtaCompra> { new() { NUM_REGISTRO = 12, DES_TIPO_OPERACION = "COMPRA LOCAL DE BIENES", DES_ENTIDAD = "MERCADO SAC", NUM_DOCUMENTO_IDENTIDAD = "20999999990", NUM_COMPROBANTE_PAGO = "F001-00000321", VAL_TOTAL = 118 } }
                : Lista();
            return Json(new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o) };
        RendCtaListado Lista() { var l = Lista0(); if (ConDeclarado) l.Comprobantes.Add(new() { NUM_RENDICION_CUENTAS = 5, NUM_SECUENCIA = 3, COD_TIPO_COMPROBANTE = "D", NUM_COMPROBANTE = "SC-5-3", DES_PROVEEDOR = "SIN COMPROBANTE", COD_CONCEPTO_FINANCIERO = "SCM", DES_CONCEPTO_FINANCIERO = "SIN COMPROBANTE", DES_OBSERVACION = "MOVILIDAD LOCAL: oficina al cliente", COD_ESTADO_ALIAS = Aprobados ? "APR" : "PEN", VAL_RENDIDO = 12.5m }); return l; }
        RendCtaListado Lista0() => new()
        {
            Rendiciones = { new() { NUM_RENDICION_CUENTAS = 5, COD_ENTIDAD_RENDIDORA = 89, DES_PERSONA = "PATRICIA TORRES", FEC_RENDICION_CUENTAS = new DateTime(2026, 12, 7), COD_MONEDA = "PEN", DES_MOTIVO = "Compras de la semana", COD_CENTRO_COSTO = "CC1", DES_CENTRO_COSTO = "ADMINISTRACION", NUM_PROYECTO = 7, VAL_RENDICION = 500, FONDOS = 1, VAL_RENDIDO = 500 - Pendiente, VAL_PENDIENTE = Pendiente, COD_ESTADO_ALIAS = Estado, VAL_SALDO = 20, COD_TIPO_SALDO = "D", COMPROBANTES = ConComprobantes ? 2 : 0 } },
            Fondos = { new() { NUM_RENDICION_CUENTAS = 5, NUM_SECUENCIA = 1, NUM_OPERACION = 21, FEC_OPERACION = new DateTime(2026, 12, 7), DES_TIPO_OPERACION = "ENTREGA DE FONDO", COD_CAJA = "CAJA 1", VAL_OPERACION = 500 } },
            Comprobantes = ConComprobantes ? new() { new() { NUM_RENDICION_CUENTAS = 5, NUM_SECUENCIA = 1, NUM_REGISTRO = 12, COD_TIPO_COMPROBANTE = "F", NUM_COMPROBANTE = "F001-00000321", FEC_EMISION = new DateTime(2026, 12, 5), NUM_RUC = "20999999990", DES_PROVEEDOR = "MERCADO SAC", COD_CONCEPTO_FINANCIERO = "COM", DES_CONCEPTO_FINANCIERO = "COMPRAS", DES_OBSERVACION = "Insumos", COD_ESTADO_ALIAS = Aprobados ? "APR" : "PEN", VAL_RENDIDO = 118, FLG_CREADA = true },
                new() { NUM_RENDICION_CUENTAS = 5, NUM_SECUENCIA = 2, COD_TIPO_COMPROBANTE = "B", NUM_COMPROBANTE = "B001-88", DES_PROVEEDOR = "Bodega", COD_CONCEPTO_FINANCIERO = "COM", DES_CONCEPTO_FINANCIERO = "COMPRAS", COD_ESTADO_ALIAS = Aprobados ? "APR" : "PEN", VAL_RENDIDO = 30 } } : new()
        };
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    /// <summary>Reemplaza a AccionesBotones: los botones del menú de Fondos por rendir (Nuevo en la cabecera; Consultar, Modificar, Anular y Liquidar en la fila), respetando el Filtro de la pantalla.</summary>
    class AccionesFalso : ComponentBase
    {
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        [Parameter] public AccionesBotones.ZonaBotones Zona { get; set; }
        [Parameter] public EventCallback<BotonTreeviewItem> OnAccion { get; set; }
        [Parameter] public Func<BotonTreeviewItem, bool>? Filtro { get; set; }
        [Parameter] public object? Fila { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            var botones = Zona == AccionesBotones.ZonaBotones.Header
                ? new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "00", DES_BOTON_OPCION = "Nuevo", FLG_ACCION_POST = true } }
                : new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "02", DES_BOTON_OPCION = "Anular", DES_METODO = "Anular", FLG_ACCION_DELETE = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "01", DES_BOTON_OPCION = "Modificar", FLG_ACCION_PUT = true, FLG_ACCION_GET = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "04", DES_BOTON_OPCION = "Liquidar", DES_METODO = "Liquidar", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "03", DES_BOTON_OPCION = "Consultar", FLG_ACCION_GET = true } };
            var i = 0;
            foreach (var bt in botones)
            {
                if (Filtro is not null && !Filtro(bt)) continue;
                var boton = bt;
                b.OpenElement(i++, "button"); b.AddAttribute(i++, "data-boton", boton.DES_BOTON_OPCION); if (Zona == AccionesBotones.ZonaBotones.Header) b.AddAttribute(i++, "data-accion", "nuevo");
                b.AddAttribute(i++, "onclick", EventCallback.Factory.Create(this, () => OnAccion.InvokeAsync(boton))); b.AddContent(i++, boton.DES_BOTON_OPCION); b.CloseElement();
            }
        }
    }

    async Task<IRenderedComponent<RendicionCuentasGestion>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        Services.AddScoped<GrillaLayoutService>(); Services.AddScoped<EtiquetasService>(); Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()); ComponentFactories.Add<AccionesBotones, AccionesFalso>(); ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<RendicionCuentasGestion>(p => p.Add(x => x.CodAplicacion, "FIN").Add(x => x.CodOpcionAplicacion, "FON"));
        await Espera(() => c.FindAll("[data-panel='lista'] tbody tr").Count >= 1); c.Render(); return c;
    }

    [Fact]
    public async Task Lista_MuestraLaRendicionYAlTocarlaSusComprobantesYMontos()
    {
        _h.Pendiente = 352; var c = await Dibuja();
        Assert.Contains("PATRICIA TORRES", c.Find("tbody tr").TextContent); Assert.Contains("ADMINISTRACION", c.Find("tbody tr").TextContent); Assert.Contains("Abierta", c.Find("[data-estado='ABI']").TextContent);
        c.Find("tbody tr").Click();
        Assert.Contains("500", c.Find("[data-kpi='fondo']").TextContent); Assert.Contains("148", c.Find("[data-kpi='rendido']").TextContent); Assert.Contains("352", c.Find("[data-kpi='pendiente']").TextContent);
        Assert.Equal(2, c.FindAll("[data-tabla='comprobantes'] tr[data-comprobante]").Count); Assert.Contains("Registro 12", c.Find("tr[data-comprobante='1'] [data-compras='1']").TextContent); Assert.Contains("no entra", c.Find("tr[data-comprobante='2'] [data-compras='0']").TextContent);
        Assert.Contains("operación de ingreso ya registrada", c.Find("[data-saldo]").TextContent);
    }

    [Fact]
    public async Task TipoDeGasto_HonorariosSeSustentanConReciboYSinIgv()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Equal(new[] { "F", "B" }, Combo(c, "Comprobante").Items.Select(x => x.Id).ToArray()); Assert.Single(c.FindComponents<AriaCombo<ComboboxItem>>().Where(x => x.Instance.Label == "Afectación al IGV"));
        await c.InvokeAsync(() => Combo(c, "Concepto financiero").ValueChanged.InvokeAsync("HON"));
        Assert.Equal(new[] { "R" }, Combo(c, "Comprobante").Items.Select(x => x.Id).ToArray()); Assert.DoesNotContain(c.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Afectación al IGV");
        await c.InvokeAsync(() => Combo(c, "Concepto financiero").ValueChanged.InvokeAsync("COM")); Assert.Equal("F", Combo(c, "Comprobante").Value);
    }

    [Fact]
    public async Task CambiarDatos_SoloSinComprobantes_ElProyectoSeEligeAlAbrirYSeCambiaDespues()
    {
        // con comprobantes registrados no hay forma de cambiar los datos
        var con = await Dibuja(); con.Find("tbody tr").Click();
        Assert.Empty(con.FindAll("[data-accion='editar-datos']"));
    }

    [Fact]
    public async Task CambiarDatos_SinComprobantes_AbreElPanelYGuardaCentroProyectoMotivoYObservaciones()
    {
        _h.ConComprobantes = false; var c = await Dibuja(); c.Find("tbody tr").Click();
        c.Find("[data-accion='editar-datos']").Click();
        Assert.Single(c.FindAll("[data-panel='editar']"));
        var proy = c.FindComponents<AriaCombo<ComboboxItem>>().Where(x => x.Instance.Label == "Proyecto").Last().Instance; Assert.NotEmpty(proy.Items);
        var mot = c.FindComponents<AriaCombo<ComboboxItem>>().Where(x => x.Instance.Label == "Motivo").Last().Instance;
        await c.InvokeAsync(() => proy.ValueChanged.InvokeAsync("7")); await c.InvokeAsync(() => mot.ValueChanged.InvokeAsync("2"));
        Campo(c, "e-observaciones").Change("Cambio de proyecto");
        c.Find("[data-accion='guardar-datos']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("PUT", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/5", _h.Escrituras[0].Url);
        Assert.Contains("\"num_proyecto\":7", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"cod_motivo\":2", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("Cambio de proyecto", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task Abrir_ElProyectoSeEligeEnElFormularioYViajaEnElPost()
    {
        var c = await Dibuja(); c.Find("[data-accion='nuevo']").Click(); await Espera(() => c.FindAll("[data-panel='nuevo']").Count == 1 && c.FindAll("tr[data-entrega]").Count >= 1); c.Render();
        c.Find("[data-campo='fondo-21']").Change(true); await c.InvokeAsync(() => Combo(c, "Motivo").ValueChanged.InvokeAsync("0")); await c.InvokeAsync(() => Combo(c, "Proyecto").ValueChanged.InvokeAsync("7"));
        c.Find("[data-accion='entregar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Contains("\"num_proyecto\":7", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crud_ListaYFichaEnPestanasSeparadas_ConVolverALaLista()
    {
        var c = await Dibuja();
        Assert.Empty(c.FindAll("[data-panel='detalle']"));                       // la lista sola: la ficha no esta abierta
        c.Find("tbody tr").Click();
        Assert.Single(c.FindAll("[data-panel='detalle']")); Assert.Contains("Rendición 5", c.Markup);
        c.Find("[data-accion='cerrar-ficha']").Click();
        Assert.Empty(c.FindAll("[data-panel='detalle']"));
    }

    [Fact]
    public async Task Crud_BotonesDeFila_ModificarAbreLosDatosSoloSinComprobantes_AnularYLiquidarSegunElEstado()
    {
        _h.ConComprobantes = false; var c = await Dibuja();
        // sin comprobantes: Anular, Modificar, Liquidar y Consultar
        Assert.Equal(new[] { "Anular", "Modificar", "Liquidar", "Consultar" }, c.FindAll("[data-panel='lista'] [data-boton]").Select(b => b.GetAttribute("data-boton")!).ToArray());
        c.Find("[data-panel='lista'] [data-boton='Modificar']").Click(); await Espera(() => c.FindAll("[data-panel='detalle']").Count == 1);
        Assert.Single(c.FindAll("[data-panel='editar']"));                      // Modificar deja abierto el cambio de datos
        c.Find("[data-accion='cerrar-ficha']").Click();
        c.Find("[data-panel='lista'] [data-boton='Anular']").Click(); await Espera(() => c.FindAll("[data-panel='anular']").Count == 1);   // Anular abre el motivo de la anulacion
    }

    [Fact]
    public async Task Crud_ConComprobantes_NoSeCambianLosDatosNiSeAnula()
    {
        var c = await Dibuja();                                                  // ConComprobantes = true
        Assert.Equal(new[] { "Modificar", "Liquidar", "Consultar" }, c.FindAll("[data-panel='lista'] [data-boton]").Select(b => b.GetAttribute("data-boton")!).ToArray());
        c.Find("[data-panel='lista'] [data-boton='Modificar']").Click(); await Espera(() => c.FindAll("[data-panel='detalle']").Count == 1);
        Assert.Empty(c.FindAll("[data-panel='editar']"));                        // abre la ficha, pero sin el cambio de datos
    }

    [Fact]
    public async Task Crud_LiquidadaSoloSeConsulta()
    {
        _h.Estado = "LIQ"; var c = await Dibuja();
        Assert.Equal(new[] { "Consultar" }, c.FindAll("[data-panel='lista'] [data-boton]").Select(b => b.GetAttribute("data-boton")!).ToArray());
    }

    [Fact]
    public async Task Crud_LaBusquedaFiltraLaLista()
    {
        var c = await Dibuja(); Assert.Single(c.FindAll("[data-panel='lista'] tbody tr"));
        var barra = c.FindComponent<BarraBusqueda>(); await c.InvokeAsync(() => barra.Instance.ValueChanged.InvokeAsync("ZZZ"));
        Assert.Empty(c.FindAll("[data-panel='lista'] tbody tr td:not([colspan])").Where(td => td.TextContent.Contains("PATRICIA")));
    }

    [Fact]
    public async Task Quitar_EnviaElDeleteDelComprobante()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click();
        c.Find("tr[data-comprobante='2'] [data-accion='quitar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("DELETE", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/5/comprobantes/2", _h.Escrituras[0].Url);
    }

    [Fact]
    public async Task Liquidar_SinSaldoNoPideCajaYEnviaLaLiquidacion()
    {
        _h.Pendiente = 0; var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Contains("rendido por completo", c.Find("[data-saldo]").TextContent);
        c.Find("[data-accion='liquidar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/5/liquidar", _h.Escrituras[0].Url);
    }

    static AngleSharp.Dom.IElement Campo(IRenderedComponent<RendicionCuentasGestion> c, string campo) { var e = c.Find($"[data-campo='{campo}']"); return e.TagName.Equals("INPUT", StringComparison.OrdinalIgnoreCase) || e.TagName.Equals("TEXTAREA", StringComparison.OrdinalIgnoreCase) ? e : e.QuerySelector("input, textarea")!; }
    static AriaCombo<ComboboxItem> Combo(IRenderedComponent<RendicionCuentasGestion> c, string etiqueta) => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == etiqueta).Instance;

    [Fact]
    public async Task Abrir_ElPanelListaLasEntregasYLaRendicionSeAbreSobreLaOperacionElegida()
    {
        var c = await Dibuja(); c.Find("[data-accion='nuevo']").Click(); await Espera(() => c.FindAll("[data-panel='nuevo']").Count == 1 && c.FindAll("tr[data-entrega]").Count >= 1); c.Render();
        Assert.Contains(_h.Urls, u => u.EndsWith("/rendicion-cuentas-gestion/operaciones-disponibles")); Assert.Empty(c.FindAll("[data-campo='monto']"));
        var fila = c.Find("tr[data-entrega='21']"); Assert.Contains("PATRICIA TORRES", fila.TextContent); Assert.Contains("500", fila.TextContent);
        c.Find("[data-accion='entregar']").Click(); Assert.Contains("Elige al menos una operación", c.Find("[data-error='rf']").TextContent); Assert.Empty(_h.Escrituras);
        c.Find("[data-campo='fondo-21']").Change(true); Assert.Contains("1 fondo(s)", c.Find("[data-total-fondos]").TextContent); c.Find("[data-accion='entregar']").Click();
        Assert.Contains("Elige el motivo", c.Find("[data-error='rf']").TextContent); Assert.Empty(_h.Escrituras);   // el motivo sale del catalogo y es obligatorio
        var motivos = Combo(c, "Motivo"); Assert.Equal(new[] { "COMPRAS DE INSUMOS", "GASOLINA Y PEAJE PARA ENTREGAS" }, motivos.Items.Select(x => x.Texto).ToArray());
        await c.InvokeAsync(() => motivos.ValueChanged.InvokeAsync("2")); Campo(c, "observaciones").Change("Entrega a Huaral");
        c.Find("[data-accion='entregar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion", _h.Escrituras[0].Url); Assert.Contains("\"fondos\":[21]", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"cod_motivo\":2", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("Entrega a Huaral", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task Liquidar_ConSaldoPideLaOperacionDeDevolucionDeLaPersonaPorEseMonto()
    {
        _h.Pendiente = 352; var c = await Dibuja(); c.Find("tbody tr").Click(); await Espera(() => _h.Urls.Any(u => u.Contains("tipoSaldo=D"))); c.Render();
        Assert.Contains(_h.Urls, u => u.Contains("persona=89") && u.Contains("tipoSaldo=D"));
        var combo = Combo(c, "Operación de devolución (ingreso)"); Assert.Single(combo.Items); Assert.Contains("N° 31", combo.Items.First().Texto);   // la de 100 no cuadra con el saldo y no sale
        await c.InvokeAsync(() => combo.ValueChanged.InvokeAsync("31")); c.Find("[data-accion='liquidar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/rendicion-cuentas-gestion/5/liquidar", _h.Escrituras[0].Url); Assert.Contains("_operacion_saldo\":31", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SinComprobante_DeclaraElGastoConSuConceptoYDeclaracion()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); c.Find("[data-accion='sincomp-abrir']").Click(); await Espera(() => c.FindAll("[data-panel='sincomp']").Count == 1); c.Render();
        var combo = Combo(c, "Concepto"); Assert.Contains("tope", combo.Items.Last().Texto);   // el concepto con tope propio lo muestra
        await c.InvokeAsync(() => combo.ValueChanged.InvokeAsync("MOV"));
        Campo(c, "sincomp-importe").Change("12.50"); Campo(c, "sincomp-declaracion").Change("Movilidad de la oficina al cliente");
        c.Find("[data-accion='sincomp-guardar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/rendicion-cuentas-gestion/5/sin-comprobante", _h.Escrituras[0].Url); Assert.Contains("MOV", _h.Escrituras[0].Cuerpo); Assert.Contains("Movilidad de la oficina al cliente", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task Topes_SeVenYSeGuardanConSusConceptos()
    {
        var c = await Dibuja(); c.Find("[data-accion='topes']").Click(); await Espera(() => c.FindAll("[data-panel='topes']").Count == 1); c.Render();
        Assert.Equal("50.00", Campo(c, "tope-gasto").GetAttribute("value")); Assert.Equal("true", c.Find("[data-periodo='S']").GetAttribute("aria-pressed")); Assert.Equal(2, c.FindAll("tr[data-concepto]").Count);
        c.Find("[data-periodo='M']").Click(); c.Find("[data-accion='topes-guardar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("PUT", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/sin-comprobante/config", _h.Escrituras[0].Url); Assert.Contains("\"M\"", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task SinComprobante_LaLineaDeclaradaSeEtiquetaYNoEntraACompras()
    {
        _h.ConDeclarado = true; var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Contains("Gasto sin comprobante", c.Find("tr[data-comprobante='3']").TextContent); Assert.Contains("Declaración", c.Find("tr[data-comprobante='3'] [data-compras='0']").TextContent);
    }

    [Fact]
    public async Task Imagenes_CadaComprobanteMuestraLasSuyasYElQueNoTieneAvisa_YSeAbreEnGrande()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); await Espera(() => c.FindAll("[data-imagen='7']").Count == 1); c.Render();
        Assert.Contains("factura.png", c.Find("[data-sustento='1']").TextContent); Assert.Empty(c.FindAll("[data-sustento='1'] [data-sin-imagen]"));
        Assert.Single(c.FindAll("[data-sustento='2'] [data-sin-imagen]")); Assert.Contains("Adjuntar", c.Find("[data-sustento='2'] [data-accion='adjuntar']").TextContent); Assert.Contains("+ otra", c.Find("[data-sustento='1'] [data-accion='adjuntar']").TextContent);
        Assert.Contains(_h.Urls, u => u.EndsWith("/rendicion-cuentas-gestion/5/imagenes"));
        c.Find("[data-imagen='7']").Click(); await Espera(() => c.FindAll("[data-visor]").Count == 1);
        Assert.StartsWith("data:image/png;base64,", c.Find("[data-visor] img").GetAttribute("src")); c.Find("[data-visor]").Click(); Assert.Empty(c.FindAll("[data-visor]"));
    }

    [Fact]
    public async Task Anular_SoloSinComprobantes()
    {
        _h.ConComprobantes = false; var c = await Dibuja(); c.Find("tbody tr").Click();
        c.Find("[data-accion='anular-abrir']").Click(); c.Find("[data-accion='anular']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/rendicion-cuentas-gestion/5/anular", _h.Escrituras[0].Url);
    }

    [Fact]
    public async Task Asociar_ListaLasComprasDisponiblesYLasAsocia()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click(); c.Find("[data-accion='asociar-abrir']").Click(); await Espera(() => c.FindAll("tr[data-compra]").Count == 1); c.Render();
        Assert.Contains("MERCADO SAC", c.Find("tr[data-compra='12']").TextContent);
        c.Find("tr[data-compra='12'] [data-accion='asociar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/rendicion-cuentas-gestion/5/asociar", _h.Escrituras[0].Url); Assert.Contains("12", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task Liquidada_NoPermiteAgregarYMuestraElSaldo()
    {
        _h.Estado = "LIQ"; var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Empty(c.FindAll("[data-panel='agregar']")); Assert.Contains("devolvió", c.Find("[data-liquidada]").TextContent); Assert.Empty(c.FindAll("[data-accion='quitar']"));
    }

    [Fact]
    public async Task Aprobar_CadaComprobanteSeApruebaUnoAUnoYLaLiquidacionEsperaALosPendientes()
    {
        _h.Pendiente = 352; var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Equal(2, c.FindAll("[data-estado-comprobante] [data-estado='PEN']").Count);
        Assert.Contains("2 comprobante(s) pendiente(s)", c.Find("[data-aviso='pendientes']").TextContent);
        Assert.True(c.Find("[data-accion='liquidar']").HasAttribute("disabled"));
        c.Find("tr[data-comprobante='1'] [data-accion='aprobar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/5/comprobantes/1/aprobar", _h.Escrituras[0].Url);
    }

    [Fact]
    public async Task Aprobar_UnComprobanteAprobadoSeDesapruebaYYaNoSePuedeQuitar()
    {
        _h.Aprobados = true; var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Empty(c.FindAll("[data-aviso='pendientes']")); Assert.False(c.Find("[data-accion='liquidar']").HasAttribute("disabled"));
        Assert.Empty(c.FindAll("tr[data-comprobante='1'] [data-accion='quitar']"));
        c.Find("tr[data-comprobante='1'] [data-accion='desaprobar']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/rendicion-cuentas-gestion/5/comprobantes/1/desaprobar", _h.Escrituras[0].Url);
    }

    [Fact]
    public async Task Proveedor_SeBuscaEntreLosRegistradosYSeEligeComoElClienteDelPos()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.Empty(c.FindAll("[data-proveedor-elegido]")); Assert.True(c.Find("[data-accion='buscar-proveedor']").HasAttribute("disabled"));
        Campo(c, "proveedor-buscar").Input("MERCADO"); Assert.False(c.Find("[data-accion='buscar-proveedor']").HasAttribute("disabled"));
        c.Find("[data-accion='buscar-proveedor']").Click(); await Espera(() => c.FindAll("[data-proveedor='500']").Count == 1);
        Assert.Contains(_h.Urls, u => u.Contains("/rendicion-cuentas-gestion/proveedores?buscar=MERCADO"));
        c.Find("[data-proveedor='500']").Click();
        Assert.Contains("MERCADO SAC", c.Find("[data-proveedor-elegido='20999999990']").TextContent);
        c.Find("[data-accion='quitar-proveedor']").Click(); Assert.Empty(c.FindAll("[data-proveedor-elegido]"));
    }

    [Fact]
    public async Task Proveedor_NuevoSeRegistraConRucYRazonSocialYQuedaElegido()
    {
        var c = await Dibuja(); c.Find("tbody tr").Click();
        Assert.True(c.Find("[data-accion='registrar-proveedor']").HasAttribute("disabled"));
        Campo(c, "proveedor-ruc").Input("20999999991"); Assert.NotEmpty(c.FindAll("[data-aviso='ruc-invalido']"));
        Campo(c, "proveedor-ruc").Input("20100070970"); Campo(c, "proveedor-nombre").Input("SUPERMERCADOS PERUANOS SA");
        Assert.False(c.Find("[data-accion='registrar-proveedor']").HasAttribute("disabled"));
        c.Find("[data-accion='registrar-proveedor']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("POST", _h.Escrituras[0].Metodo); Assert.EndsWith("/rendicion-cuentas-gestion/proveedores", _h.Escrituras[0].Url);
        Assert.Contains("\"num_documento_identidad\":\"20100070970\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"cod_tipo_documento_identidad\":\"2\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }
}
