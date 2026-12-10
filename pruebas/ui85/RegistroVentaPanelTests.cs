using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>Dibuja el documento del Registro de Ventas (mismo esquema que el de Compras): comprobante nuevo, borrador con líneas y pedidos asociados, y emitido (solo lectura).</summary>
public class RegistroVentaPanelTests : TestContext
{
    class H : HttpMessageHandler
    {
        public string Estado = "BOR";
        public int Pedidos = 1;
        public List<string> Urls = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            object data = u.EndsWith("/registro-ventas/5")
                ? new
                {
                    Cabecera = new { NUM_REGISTRO = 5m, COD_TIPO_OPERACION = "VI", COD_ENTIDAD = 77m, DES_ENTIDAD = "CLIENTE SAC", NUM_DOCUMENTO_IDENTIDAD = "20123456789", DES_ESTADO_PAGO = "Sin pagar", DES_BACKCOLOR_PAGO = "#ffcc00", DES_FORECOLOR_PAGO = "#000000", COD_ESTADO_ALIAS_PAGO = "SPG", DES_ESTADO_CONCILIACION = "Registrado", DES_BACKCOLOR_CONCILIACION = "#aaaaaa", DES_FORECOLOR_CONCILIACION = "#000000", COD_ESTADO_ALIAS_CONCILIACION = "REG", COD_TIPO_COMPROBANTE_PAGO = "FAC", NUM_COMPROBANTE_PAGO = Estado == "BOR" ? null : "F001-00000001", COD_MONEDA = "PEN", VAL_TOTAL = 118m, COD_ESTADO_ALIAS = Estado, DES_ESTADO = Estado == "BOR" ? "Borrador" : "Emitido" },
                    Conceptos = new[] { new { COD_TIPO_VALOR_CALCULO = "IGV", DES_TIPO_VALOR_CALCULO = "IGV", TAS_IMPUESTO = 18m, VAL_CALCULO = 18m } },
                    Lineas = new[] { new { NUM_REGISTRO = 5m, NUM_SECUENCIA = 1, COD_PRODUCTO = "P1", DES_PRODUCTO = "Producto uno", CAN_PRODUCTO = 2m, PRE_UNITARIO = 50m, VAL_TOTAL = 100m, NUM_PEDIDO_COMERCIAL = 900m, NUM_SECUENCIA_PEDIDO_COMERCIAL = 1 } }
                }
                : u.EndsWith("/registro-ventas/5/pedidos")
                    ? Enumerable.Range(1, Pedidos).Select(i => new { COD_CLASE_OPERACION = "PEDBN", COD_TIPO_OPERACION = "PV", DES_TIPO_OPERACION = "Pedido venta", NUM_PEDIDO_COMERCIAL = 900m + i, NUM_LINEAS_VINCULADAS = 1 }).ToArray()
                    : new object[0];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }

    ComercialRegistroVentaCombos Combos(Action<ComercialRvTipoOperacion>? tipo = null)
    {
        var c = CombosBase();
        if (tipo is not null) tipo(c.TIPOS_OPERACION[0]);
        return c;
    }

    ComercialRegistroVentaCombos CombosBase() => new()
    {
        TIPOS_OPERACION = { new ComercialRvTipoOperacion { COD_TIPO_OPERACION = "VI", DES_TIPO_OPERACION = "Venta interna" } },
        TIPOS_COMPROBANTE = { new ComercialRvTipoComprobante { COD_TIPO_COMPROBANTE_PAGO = "FAC", DES_TIPO_COMPROBANTE_PAGO = "Factura" } },
        MONEDAS = { new ComercialRvCombo { Id = "PEN", Texto = "Soles" } },
        ESTADOS = { new ComercialRvEstado { COD_ESTADO_ALIAS = "BOR", DES_ESTADO = "Registrado", DES_BACKCOLOR = "#facc15", DES_FORECOLOR = "#000000" } }
    };

    IRenderedComponent<ComercialRegistroVentaPanel> Dibuja(bool guardado, string estado = "BOR", int pedidos = 1, Action<ComercialRvTipoOperacion>? tipo = null)
    {
        var h = new H { Estado = estado, Pedidos = pedidos };
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>();
        Services.AddScoped<ConfigService>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.AccionesBotones>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.EncabezadoOrdenable>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.TituloPagina>();
        RenderComponent<MudBlazor.MudPopoverProvider>(); RenderComponent<MudBlazor.MudSnackbarProvider>(); RenderComponent<MudBlazor.MudDialogProvider>();
        var c = RenderComponent<ComercialRegistroVentaPanel>(p =>
        {
            // los mismos parametros que le pasa la lista (ComercialRegistroVentas): si falta uno, la pantalla entera no dibuja
            p.Add(x => x.Combos, Combos(tipo)).Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B").Add(x => x.CodTipoOperacionSugerido, "VI")
             .Add(x => x.Modo, KONSolutions.Shared.Models.CrudModo.Update)
             .Add(x => x.Flujo, new RegistroVentaFlujo(Services.GetRequiredService<HttpClient>(), Services.GetRequiredService<MudBlazor.ISnackbar>(), Services.GetRequiredService<ErrorLogService>(), Services.GetRequiredService<MudBlazor.IDialogService>(), Services.GetRequiredService<Microsoft.JSInterop.IJSRuntime>(), "t"))
             .Add(x => x.OnCerrar, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<bool>(this, _ => { }))
             .Add(x => x.OnAbrir, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<decimal>(this, _ => { }));
            if (guardado) p.Add(x => x.Item, new ComercialRegistroVenta { NUM_REGISTRO = 5m, COD_ESTADO_ALIAS = estado });
        });
        c.WaitForState(() => c.Markup.Contains("Condición de pago"), TimeSpan.FromSeconds(5));
        return c;
    }

    [Fact]
    public void Nuevo_DibujaLaCabeceraYPideCrearElBorradorAntesDeLasLineas()
    {
        var c = Dibuja(false);
        Assert.Contains("Serie - número", c.Markup);
        Assert.Contains("se asigna al emitir", c.Markup);
        Assert.Contains("Crea el borrador", c.Markup);
        Assert.Contains("data-vacio=\"lineas\"", c.Markup);                 // la grilla de lineas y los conceptos se ven desde el principio, como en Compras
        Assert.Contains("data-panel=\"calculo\"", c.Markup);
        Assert.DoesNotContain("Agregar línea", c.Markup);
        Assert.Contains("Crear borrador", c.Markup);
    }

    [Fact]
    public void Borrador_MuestraLineasPedidosYLosConceptosCalculados()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Líneas (1)"), TimeSpan.FromSeconds(5));
        Assert.Contains("Pedidos (1)", c.Markup);
        Assert.Contains("Agregar línea", c.Markup);
        Assert.Contains("Traer de los pedidos", c.Markup);
        Assert.Contains("Asociar pedidos", c.Markup);
        Assert.Contains("Guardar cambios", c.Markup);
        Assert.Contains("data-concepto=\"IGV\"", c.Markup);
        Assert.Contains("118.00", c.Find("[data-campo='total']").TextContent);
    }

    [Fact]
    public void SinPedidos_TraerLineasQuedaDeshabilitado()
    {
        var c = Dibuja(true, pedidos: 0);
        c.WaitForState(() => c.Markup.Contains("Líneas (1)"), TimeSpan.FromSeconds(5));
        Assert.True(c.Find("[data-accion='traer-lineas']").HasAttribute("disabled"));
    }

    [Fact]
    public void ConPedidos_TraerLineasQuedaHabilitado()
    {
        var c = Dibuja(true, pedidos: 2);
        c.WaitForState(() => c.Markup.Contains("Pedidos (2)"), TimeSpan.FromSeconds(5));
        Assert.False(c.Find("[data-accion='traer-lineas']").HasAttribute("disabled"));
    }

    [Fact]
    public void Emitido_EsDeSoloLecturaYMuestraSuNumero()
    {
        var c = Dibuja(true, "EMI");
        c.WaitForState(() => c.Markup.Contains("F001-00000001"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Agregar línea", c.Markup);
        Assert.DoesNotContain("Guardar cambios", c.Markup);
        Assert.DoesNotContain("Asociar pedidos", c.Markup);
        Assert.DoesNotContain("data-accion=\"linea-editar\"", c.Markup);
    }

    [Fact]
    public void ElTipoDeOperacionYElClienteSeBloqueanConPedidosAsociados()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        var combos = c.FindComponents<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>();
        Assert.True(combos.First(x => x.Instance.Label == "Tipo de operación").Instance.Disabled);
        Assert.True(combos.First(x => (x.Instance.Label ?? "").StartsWith("Cliente")).Instance.Disabled);
        Assert.False(combos.First(x => x.Instance.Label == "Moneda").Instance.Disabled);
    }

    [Fact]
    public void Factura_MuestraLaPestanaAnticipos_YElAnticipoNo()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        Assert.Contains("Anticipos", c.Markup);
        Assert.Contains("Anticipo del cliente", c.Markup);          // el panel de anticipos se dibuja (SoloLectura = false)

        var a = new RegistroVentaPanelTests();
        var ca = a.Dibuja(true, tipo: x => x.FLG_ANTICIPO = true);
        ca.WaitForState(() => ca.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Anticipos", ca.Markup);              // un anticipo se aplica a la factura real, no admite anticipos
    }

    static string Fila(IRenderedComponent<ComercialRegistroVentaPanel> c, string etiqueta, bool empieza = false)
        => c.FindComponents<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().First(x => empieza ? (x.Instance.Label ?? "").StartsWith(etiqueta) : x.Instance.Label == etiqueta).Instance.Disabled ? "deshabilitado" : "habilitado";

    [Fact]
    public void LaCabecera_TieneLaFichaDeCompras_YSoloHabilitaLoQueElTipoPermite()
    {
        var c = Dibuja(false);
        foreach (var texto in new[] { "Fecha de recepción", "Centro de costo solicitante", "Centro de costo destino", "Proyecto", "Lote de control", "Incoterm", "Tipo de descuento", "Tasa de descuento", "Tipo de cambio" })
            Assert.Contains(texto, c.Markup);
        Assert.Equal("deshabilitado", Fila(c, "Centro de costo solicitante"));
        Assert.Equal("deshabilitado", Fila(c, "Proyecto"));
        Assert.Equal("deshabilitado", Fila(c, "Incoterm"));
        Assert.Equal("deshabilitado", Fila(c, "Motivo", true));

        var otro = new RegistroVentaPanelTests().Dibuja(false, tipo: x => { x.FLG_CENTRO_COSTO = true; x.FLG_PROYECTO = true; x.FLG_COMERCIO_EXTERIOR = true; x.FLG_LOTE_CONTROL = true; });
        Assert.Equal("habilitado", Fila(otro, "Centro de costo solicitante"));
        Assert.Equal("habilitado", Fila(otro, "Proyecto"));
        Assert.Equal("habilitado", Fila(otro, "Incoterm"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void NotaDeCreditoODebito_LlevaFacturaAfectada_EnVezDePedidosYAnticipos(bool devolucion, bool cargo)
    {
        var c = Dibuja(true, tipo: x => { x.FLG_DEVOLUCION = devolucion; x.FLG_CARGO = cargo; });
        c.WaitForState(() => c.Markup.Contains("Factura afectada"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Pedidos (", c.Markup);
        Assert.DoesNotContain("Anticipos", c.Markup);
        Assert.DoesNotContain("Traer de los pedidos", c.Markup);
        Assert.Equal("habilitado", Fila(c, "Motivo", true));                     // el motivo se habilita con devolucion o cargo
        Assert.Contains(devolucion ? "Motivo de la devolución" : "Motivo del cargo", c.Markup);
    }

    [Fact]
    public void FacturaNormal_NoLlevaFacturaAfectada()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Factura afectada", c.Markup);
        Assert.Contains("Anticipos", c.Markup);
    }

    [Fact]
    public void ElAnticipo_NoLlevaPedidosAnticiposNiFacturaAfectada_SoloLineas()
    {
        var c = Dibuja(true, tipo: x => x.FLG_ANTICIPO = true);
        c.WaitForState(() => c.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Anticipos", c.Markup);
        Assert.DoesNotContain("Factura afectada", c.Markup);
        Assert.Contains("Anticipo: se aplica luego a la factura real", c.Markup);
    }

    [Fact]
    public void ElComprobanteNuevo_MuestraElEstadoPorDefectoDelTipoDeEstado()
    {
        var c = Dibuja(false);
        var chip = c.Find("[data-estado='BOR']");
        Assert.Contains("Registrado", chip.TextContent);
        Assert.DoesNotContain("Borrador", c.Markup);
        Assert.Contains("#facc15", chip.GetAttribute("style"));
    }

    [Fact]
    public void ElClienteGuardadoSeVeEnElCombo()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Pedidos (1)"), TimeSpan.FromSeconds(5));
        var cli = c.FindComponents<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().First(x => (x.Instance.Label ?? "").StartsWith("Cliente"));
        Assert.Equal("CLIENTE SAC - 20123456789", cli.Instance.TextoInicial);
        Assert.Equal("77", cli.Instance.Value);
        Assert.Contains("20123456789", c.Markup);
    }

    [Fact]
    public void LaPestanaGuiasDeRemisionEstaJuntoALineas()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Líneas (1)"), TimeSpan.FromSeconds(5));
        var textos = c.FindAll(".mud-tab").Select(x => x.TextContent.Trim()).ToList();
        var iLineas = textos.FindIndex(x => x.StartsWith("Líneas"));
        Assert.True(iLineas >= 0);
        Assert.StartsWith("Guías de remisión", textos[iLineas + 1]);
    }

    [Fact]
    public void LosAnticiposNoTienenPestanaDeGuias()
    {
        var c = Dibuja(true, tipo: t => t.FLG_ANTICIPO = true);
        c.WaitForState(() => c.Markup.Contains("Líneas (1)"), TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("Guías de remisión", c.Markup);
    }

    [Fact]
    public void LaCabeceraMuestraElEstadoDePagoYElDeConciliacion()
    {
        var c = Dibuja(true);
        c.WaitForState(() => c.Markup.Contains("Líneas (1)"), TimeSpan.FromSeconds(5));
        var pago = c.Find("[data-estado-pago='SPG']");
        Assert.Equal("Pago: Sin pagar", pago.TextContent.Trim());
        Assert.Contains("background-color:#ffcc00", pago.GetAttribute("style"));
        Assert.Equal("Conciliación: Registrado", c.Find("[data-estado-conciliacion='REG']").TextContent.Trim());
    }

    [Fact]
    public void UnComprobanteNuevoNoMuestraEstadoDePagoNiDeConciliacion()
    {
        var c = Dibuja(false);
        Assert.DoesNotContain("data-estado-pago", c.Markup);
        Assert.DoesNotContain("data-estado-conciliacion", c.Markup);
    }
}
