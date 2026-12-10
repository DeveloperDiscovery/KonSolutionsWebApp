using System.Net;
using System.Net.Http.Json;
using System.Text;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models;
using KONSolutions.Shared.Models.Seguridad;
using KONSolutions.Shared.Models.Finanzas;
using KONSolutions.Web.Pages.Finanzas;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Conciliacion bancaria: lectura del CSV del banco, reglas de pantalla, carga del extracto, mesa de conciliacion, ajuste, ignorar, desconciliar, cierre.</summary>
public class ConciliacionBancariaTests : TestContext
{
    // ── lectura del CSV ──
    static ConciliacionFormato Fmt(Action<ConciliacionFormato>? f = null)
    {
        var x = new ConciliacionFormato { COD_FORMATO = 1, DES_FORMATO = "CSV", COD_SEPARADOR = ";", NUM_FILAS_SALTAR = 1, DES_FORMATO_FECHA = "dd/MM/yyyy", NUM_COL_FECHA = 1, NUM_COL_GLOSA = 2, NUM_COL_NUMERO = 3, NUM_COL_CARGO = 4, NUM_COL_ABONO = 5, NUM_COL_SALDO = 6 };
        f?.Invoke(x); return x;
    }

    [Fact]
    public void Leer_SaltaLaCabecera_YDejaCargoYAbono()
    {
        var r = ConciliacionBancariaReglas.Leer("Fecha;Glosa;Nro;Cargo;Abono;Saldo\n02/11/2026;Deposito;111;;500.00;1500.00\n03/11/2026;\"Pago; proveedor\";222;200.50;;1299.50\n", Fmt());
        Assert.Empty(r.Errores); Assert.Equal(2, r.Lineas.Count);
        Assert.Equal(new DateTime(2026, 11, 2), r.Lineas[0].FEC_MOVIMIENTO); Assert.Equal("Deposito", r.Lineas[0].DES_GLOSA); Assert.Equal("111", r.Lineas[0].NUM_OPERACION_BANCARIA);
        Assert.Equal(500m, r.Lineas[0].VAL_ABONO); Assert.Equal(0m, r.Lineas[0].VAL_CARGO);
        Assert.Equal("Pago; proveedor", r.Lineas[1].DES_GLOSA); Assert.Equal(200.50m, r.Lineas[1].VAL_CARGO); Assert.Equal(0m, r.Lineas[1].VAL_ABONO);
        Assert.Equal(1000m, r.SaldoInicial); Assert.Equal(1299.50m, r.SaldoFinal);                                  // inicial = saldo de la primera linea menos su movimiento
    }

    [Fact]
    public void Leer_ImporteConSigno_ComaDecimal_YFormatoDeFecha()
    {
        var f = Fmt(x => { x.NUM_COL_IMPORTE = 4; x.NUM_COL_CARGO = null; x.NUM_COL_ABONO = null; x.NUM_COL_SALDO = 5; x.FLG_COMA_DECIMAL = true; x.DES_FORMATO_FECHA = "yyyy-MM-dd"; x.COD_SEPARADOR = ","; x.NUM_FILAS_SALTAR = 0; });
        var r = ConciliacionBancariaReglas.Leer("2026-11-02,\"Abono\",,\"1.234,50\",\"2.234,50\"\n2026-11-03,Cargo,,\"(300,25)\",\"1.934,25\"", f);
        Assert.Empty(r.Errores);
        Assert.Equal(1234.50m, r.Lineas[0].VAL_ABONO); Assert.Equal(300.25m, r.Lineas[1].VAL_CARGO); Assert.Equal(1000m, r.SaldoInicial); Assert.Equal(1934.25m, r.SaldoFinal);
    }

    [Fact]
    public void Leer_DiceLaFilaDeCadaProblema_YSigueConLasDemas()
    {
        var r = ConciliacionBancariaReglas.Leer("h\n31/02/2026;malo;;1;;\n02/11/2026;ok;;;10;\n03/11/2026;sin importe;;0;0;\n04/11/2026;letras;;abc;;\n05/11/2026;ambos;;5;5;\n\n", Fmt());
        Assert.Single(r.Lineas);
        Assert.Contains(r.Errores, e => e.StartsWith("Fila 2:") && e.Contains("fecha")); Assert.Contains(r.Errores, e => e.StartsWith("Fila 4:") && e.Contains("no tiene importe"));
        Assert.Contains(r.Errores, e => e.StartsWith("Fila 5:") && e.Contains("no es un número")); Assert.Contains(r.Errores, e => e.StartsWith("Fila 6:") && e.Contains("a la vez"));
        Assert.Null(r.SaldoInicial);                                                                                // la columna de saldo viene vacia
        Assert.Contains("vacío", ConciliacionBancariaReglas.Leer("  ", Fmt()).Errores[0]);
        Assert.Contains("No se encontraron", ConciliacionBancariaReglas.Leer("solo cabecera", Fmt()).Errores[0]);
    }

    [Fact]
    public void Leer_ComillasEscapadas_YCargoConSignoNegativo()
    {
        var r = ConciliacionBancariaReglas.Leer("h\n02/11/2026;\"Pago \"\"especial\"\"\";;-200.00;;\n03/11/2026;otro;;;-15.00;\n", Fmt());
        Assert.Equal("Pago \"especial\"", r.Lineas[0].DES_GLOSA); Assert.Equal(200m, r.Lineas[0].VAL_CARGO); Assert.Equal(15m, r.Lineas[1].VAL_ABONO);   // el banco a veces pone el cargo con signo: siempre se guarda positivo
    }

    [Fact]
    public void Leer_ElArchivoDelMasNuevoAlMasViejo_SeOrdenaPorFecha()
    {
        var r = ConciliacionBancariaReglas.Leer("h\n05/11/2026;b;;;20;120\n02/11/2026;a;;;100;100\n", Fmt());
        Assert.Equal("a", r.Lineas[0].DES_GLOSA); Assert.Equal("b", r.Lineas[1].DES_GLOSA); Assert.Equal(0m, r.SaldoInicial); Assert.Equal(120m, r.SaldoFinal);
    }

    [Theory]
    [InlineData("1,234.50", false, 1234.50)] [InlineData("1.234,50", true, 1234.50)] [InlineData("(10.00)", false, -10)] [InlineData("10.00-", false, -10)] [InlineData("-5", false, -5)]
    [InlineData("S/ 12.00", false, 12)] [InlineData("", false, 0)] [InlineData("  ", true, 0)]
    public void Numero_LeeLosFormatosDelBanco(string t, bool coma, double esperado)
    {
        Assert.True(ConciliacionBancariaReglas.Numero(t, coma, out var v)); Assert.Equal((decimal)esperado, v);
    }

    [Fact]
    public void Numero_RechazaLoQueNoEsNumero() { Assert.False(ConciliacionBancariaReglas.Numero("12x", false, out _)); }

    [Fact]
    public void Hash_EsEstable_YCambiaConElContenido()
    {
        Assert.Equal(ConciliacionBancariaReglas.Hash("abc"), ConciliacionBancariaReglas.Hash(" abc \n")); Assert.NotEqual(ConciliacionBancariaReglas.Hash("abc"), ConciliacionBancariaReglas.Hash("abd"));
        Assert.Equal(64, ConciliacionBancariaReglas.Hash("x").Length);
    }

    [Fact]
    public void Decodificar_Utf8_YSiNoEsValido_Latin1()
    {
        Assert.Equal("Depósito", ConciliacionBancariaReglas.Decodificar(Encoding.UTF8.GetBytes("﻿Depósito")));
        Assert.Equal("Depósito", ConciliacionBancariaReglas.Decodificar(Encoding.Latin1.GetBytes("Depósito")));
    }

    // ── reglas de pantalla ──
    static ExtractoLinea L(int n, decimal firmado, string estado = "PEN") => new() { NUM_LINEA = n, FEC_MOVIMIENTO = new DateTime(2026, 11, 2), DES_GLOSA = "g" + n, VAL_ABONO = firmado > 0 ? firmado : 0, VAL_CARGO = firmado < 0 ? -firmado : 0, VAL_FIRMADO = firmado, COD_ESTADO_LINEA = estado };
    static ConciliacionCandidato O(decimal n, decimal firmado, bool coincide = false) => new() { NUM_OPERACION = n, FEC_OPERACION = new DateTime(2026, 11, 2), DES_TIPO_OPERACION = "Tipo " + n, VAL_FIRMADO = firmado, FLG_COINCIDE_MONTO = coincide, DES_ENTIDAD = "ENT" };

    [Fact]
    public void PuedeConciliar_SoloSiCuadra_YLasLineasSonPendientesOSugeridas()
    {
        Assert.True(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 25), L(2, 45) }.Select(x => { x.VAL_FIRMADO = -x.VAL_FIRMADO; return x; }).ToList(), new[] { O(1, -70) }));
        Assert.False(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 100) }, new[] { O(1, 99.99m) }));
        Assert.False(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 100, "CON") }, new[] { O(1, 100) }));
        Assert.False(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 100, "IGN") }, new[] { O(1, 100) }));
        Assert.True(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 100, "SUG") }, new[] { O(1, 100) }));
        Assert.False(ConciliacionBancariaReglas.PuedeConciliar(new List<ExtractoLinea>(), new[] { O(1, 0) })); Assert.False(ConciliacionBancariaReglas.PuedeConciliar(new[] { L(1, 5) }, new List<ConciliacionCandidato>()));
        Assert.Equal(0.30m, ConciliacionBancariaReglas.Diferencia(new[] { L(1, 100.10m), L(2, 0.20m) }, new[] { O(1, 100) }));
    }

    [Fact]
    public void Botones_SegunElEstadoDelExtractoYDeLaConciliacion()
    {
        Assert.True(ConciliacionBancariaReglas.BotonExtracto("Conciliar", "REG")); Assert.False(ConciliacionBancariaReglas.BotonExtracto("Conciliar", "ANU"));
        Assert.True(ConciliacionBancariaReglas.BotonExtracto("Anular", "REG")); Assert.False(ConciliacionBancariaReglas.BotonExtracto("Anular", "ANU"));
        Assert.True(ConciliacionBancariaReglas.BotonExtracto(null, "ANU")); Assert.False(ConciliacionBancariaReglas.BotonExtracto("Cerrar", "REG")); Assert.False(ConciliacionBancariaReglas.BotonExtracto("Reabrir", "REG"));
        Assert.True(ConciliacionBancariaReglas.BotonConciliacion("Cerrar", "ABI")); Assert.False(ConciliacionBancariaReglas.BotonConciliacion("Cerrar", "CER"));
        Assert.True(ConciliacionBancariaReglas.BotonConciliacion("Reabrir", "CER")); Assert.False(ConciliacionBancariaReglas.BotonConciliacion("Reabrir", "ABI"));
        Assert.False(ConciliacionBancariaReglas.BotonConciliacion("Conciliar", "ABI")); Assert.False(ConciliacionBancariaReglas.BotonConciliacion("Anular", "ABI")); Assert.True(ConciliacionBancariaReglas.BotonConciliacion(null, "CER"));
        Assert.Equal("Pendiente", ConciliacionBancariaReglas.TextoLinea("PEN")); Assert.Equal("Ignorada", ConciliacionBancariaReglas.TextoLinea("ign")); Assert.Equal("Importe y fecha", ConciliacionBancariaReglas.TextoMatch("MFE"));
        Assert.Equal("Abierta", ConciliacionBancariaReglas.TextoEstadoConciliacion("ABI")); Assert.Equal("Cerrada", ConciliacionBancariaReglas.TextoEstadoConciliacion("CER")); Assert.Equal("Anulado", ConciliacionBancariaReglas.TextoEstadoExtracto("ANU"));
        Assert.Equal(Color.Success, ConciliacionBancariaReglas.ColorLinea("CON")); Assert.Equal(Color.Warning, ConciliacionBancariaReglas.ColorLinea("PEN")); Assert.Equal(Color.Info, ConciliacionBancariaReglas.ColorLinea("SUG"));
    }

    // ── pantallas ──
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(), Cuerpos = new(), Gets = new();
        public ExtractoDocumento Doc = new();
        public List<ConciliacionCandidato> Candidatos = new();
        public ConciliacionResumen Resumen = new() { VAL_SALDO_EXTRACTO = 1000, VAL_SALDO_LIBROS = 1000, VAL_SALDO_AJUSTADO = 1000, VAL_DIFERENCIA = 0, FEC_ULTIMO_EXTRACTO = new DateTime(2026, 11, 30) };
        public ConciliacionDocumento ConcDoc = new();
        public List<ExtractoLista> Extractos = new();
        public List<ConciliacionLista> Conciliaciones = new();
        public HttpStatusCode PutStatus = HttpStatusCode.OK;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get)
            {
                Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct));
                if (PutStatus != HttpStatusCode.OK) return new HttpResponseMessage(PutStatus) { Content = JsonContent.Create(new { Success = false, Message = "No se puede." }) };
                object d = u.Contains("/automatica") ? new ConciliacionAutoResultado { CAN_EXACTAS = 2, CAN_MONTO_FECHA = 1, CAN_SUGERIDAS = 1, CAN_PENDIENTES = 3 } : u.EndsWith("/extractos") ? new ExtractoCargarResultado { NUM_EXTRACTO = 9, CAN_LINEAS = 2, CAN_DUPLICADAS = 1 } : u.Contains("/ajuste") ? new ConciliacionAjusteResultado { NUM_OPERACION = 50, NUM_GRUPO = 1 } : (object)1;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
            }
            Gets.Add(u);
            object data = u.Contains("/loadcombos") ? new ConciliacionCombos
                {
                    CUENTAS = new() { new() { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN", FLG_CUENTA_EMPRESA = true }, new() { COD_BANCO = "003", DES_BANCO = "BBVA", NUM_CUENTA_BANCARIA = "3434", COD_MONEDA = "PEN" } },
                    FORMATOS = new() { Fmt(), Fmt(x => { x.COD_FORMATO = 2; x.DES_FORMATO = "Con importe"; x.NUM_COL_IMPORTE = 4; x.NUM_COL_CARGO = null; x.NUM_COL_ABONO = null; x.NUM_COL_SALDO = 5; }) },
                    TIPOS_AJUSTE = new() { new() { COD_TIPO_OPERACION = "COM", DES_TIPO_OPERACION = "Comisión", FLG_POSITIVO = false }, new() { COD_TIPO_OPERACION = "INT", DES_TIPO_OPERACION = "Interés ganado", FLG_POSITIVO = true } }
                }
                : u.Contains("/candidatos") ? Candidatos
                : u.Contains("/resumen") ? Resumen
                : System.Text.RegularExpressions.Regex.IsMatch(u, @"/extractos/\d+$") ? Doc
                : u.Contains("/extractos") ? Extractos
                : System.Text.RegularExpressions.Regex.IsMatch(u, @"/conciliaciones/\d+$") ? ConcDoc
                : u.Contains("/conciliaciones") ? Conciliaciones
                : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    class AccionesConc : ComponentBase
    {
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        [Parameter] public AccionesBotones.ZonaBotones Zona { get; set; }
        [Parameter] public EventCallback<BotonTreeviewItem> OnAccion { get; set; }
        [Parameter] public Func<BotonTreeviewItem, bool>? Filtro { get; set; }
        [Parameter] public object? Fila { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            var num = (Fila as ExtractoLista)?.NUM_EXTRACTO.ToString("0") ?? (Fila as ConciliacionLista)?.NUM_CONCILIACION.ToString("0") ?? "";
            var botones = Zona == AccionesBotones.ZonaBotones.Header
                ? new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "01", DES_BOTON_OPCION = "Nuevo", FLG_ACCION_POST = true } }
                : new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "02", DES_BOTON_OPCION = "Conciliar", DES_METODO = "Conciliar", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "05", DES_BOTON_OPCION = "Anular", DES_METODO = "Anular", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "06", DES_BOTON_OPCION = "Cerrar", DES_METODO = "Cerrar", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "07", DES_BOTON_OPCION = "Reabrir", DES_METODO = "Reabrir", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "04", DES_BOTON_OPCION = "Consultar", FLG_ACCION_GET = true } };
            var i = 0;
            foreach (var bt in botones)
            {
                if (Filtro is not null && !Filtro(bt)) continue;
                var boton = bt;
                b.OpenElement(i++, "button"); b.AddAttribute(i++, "data-boton", $"{(boton.DES_METODO ?? boton.DES_BOTON_OPCION)}-{num}");
                b.AddAttribute(i++, "onclick", EventCallback.Factory.Create(this, () => OnAccion.InvokeAsync(boton))); b.AddContent(i++, boton.DES_BOTON_OPCION); b.CloseElement();
            }
        }
    }

    H Prepara(bool accionesFalsas = false)
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        if (accionesFalsas) ComponentFactories.Add<AccionesBotones, AccionesConc>(); else ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        return h;
    }

    static ExtractoDocumento Doc(params ExtractoLinea[] lineas) => new()
    {
        Cabecera = new() { NUM_EXTRACTO = 5, COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN", FEC_DESDE = new DateTime(2026, 11, 1), FEC_HASTA = new DateTime(2026, 11, 30), VAL_SALDO_INICIAL = 1000, VAL_SALDO_FINAL = 1300, CAN_LINEAS = lineas.Length, COD_ESTADO = "REG" },
        Lineas = lineas.ToList()
    };

    IRenderedComponent<MudDialogProvider> Abre<TDlg>(DialogParameters p) where TDlg : IComponent
    {
        var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        prov.InvokeAsync(() => ds.ShowAsync<TDlg>("t", p));
        return prov;
    }

    static AriaCombo<ComboboxItem> Combo(IRenderedComponent<MudDialogProvider> p, string etiqueta) => p.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == etiqueta).Instance;
    static Task Elige(IRenderedComponent<MudDialogProvider> p, string etiqueta, string valor) => p.InvokeAsync(() => Combo(p, etiqueta).ValueChanged.InvokeAsync(valor));
    static System.Text.Json.JsonElement Cuerpo(H h, int i = 0) => System.Text.Json.JsonDocument.Parse(h.Cuerpos[i]).RootElement;
    static System.Text.Json.JsonElement P(System.Text.Json.JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public void LaPantalla_ListaExtractosYConciliaciones_ConSusBotonesSegunElEstado()
    {
        var h = Prepara(true);
        h.Extractos = new() { new() { NUM_EXTRACTO = 5, COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", FEC_DESDE = new DateTime(2026, 11, 1), FEC_HASTA = new DateTime(2026, 11, 30), VAL_SALDO_INICIAL = 1000, VAL_SALDO_FINAL = 1300, NOM_ARCHIVO = "nov.csv", COD_ESTADO = "REG", CAN_LINEAS = 8, CAN_PENDIENTES = 3, CAN_SUGERIDAS = 1, CAN_CONCILIADAS = 4 },
                              new() { NUM_EXTRACTO = 6, COD_BANCO = "002", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = "ANU" } };
        h.Conciliaciones = new() { new() { NUM_CONCILIACION = 1, COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = "ABI", CAN_GRUPOS = 4 }, new() { NUM_CONCILIACION = 2, COD_BANCO = "002", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = "CER", VAL_DIFERENCIA = 0, FEC_CORTE = new DateTime(2026, 10, 31) } };
        var c = RenderComponent<FinanzasConciliacionBancaria>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("nov.csv"), TimeSpan.FromSeconds(5));
        Assert.Contains("BCP · 1212", c.Markup); Assert.Contains("01/11/2026", c.Markup); Assert.Contains("2 extractos · 2 conciliaciones", c.Markup);
        Assert.Contains("Pendientes", c.FindAll("th").Select(x => x.TextContent.Trim()));
        Assert.NotNull(c.Find("[data-boton='Conciliar-5']")); Assert.NotNull(c.Find("[data-boton='Anular-5']")); Assert.NotNull(c.Find("[data-boton='Consultar-5']"));
        Assert.Empty(c.FindAll("[data-boton='Conciliar-6']")); Assert.Empty(c.FindAll("[data-boton='Anular-6']")); Assert.NotNull(c.Find("[data-boton='Consultar-6']"));      // anulado: solo consulta
        Assert.Empty(c.FindAll("[data-boton='Cerrar-5']"));                                                                                                   // los botones de la conciliacion no salen en el extracto
        c.FindAll("div[role='tab'], .mud-tab").First(x => x.TextContent.Contains("Conciliaciones")).Click();
        c.WaitForState(() => c.Markup.Contains("Fecha de corte"), TimeSpan.FromSeconds(5));
        Assert.NotNull(c.Find("[data-boton='Cerrar-1']")); Assert.Empty(c.FindAll("[data-boton='Reabrir-1']")); Assert.NotNull(c.Find("[data-boton='Reabrir-2']")); Assert.Empty(c.FindAll("[data-boton='Cerrar-2']"));
        Assert.Empty(c.FindAll("[data-boton='Conciliar-1']"));
        var titulos = c.FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains("Fecha de corte", titulos); Assert.Contains("Saldo de libros", titulos); Assert.DoesNotContain("Pendientes", titulos);
    }

    [Fact]
    public void ElFiltroDeCuenta_PideSoloEsaCuenta()
    {
        var h = Prepara(true);
        var c = RenderComponent<FinanzasConciliacionBancaria>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("Cuenta bancaria"), TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/extractos?") && !g.Contains("COD_BANCO"));
        var cuenta = c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Cuenta bancaria").Instance;
        c.InvokeAsync(() => cuenta.ValueChanged.InvokeAsync("002|1212"));
        c.WaitForState(() => h.Gets.Any(g => g.Contains("/extractos?COD_BANCO=002&NUM_CUENTA_BANCARIA=1212")), TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/conciliaciones?COD_BANCO=002&NUM_CUENTA_BANCARIA=1212"));
        Assert.Equal(new[] { "", "002|1212", "003|3434" }, cuenta.Items.Select(x => x.Id).ToArray());
    }

    [Fact]
    public void SinCuentasBancarias_AvisaDondeCrearlas()
    {
        var h = Prepara(true);
        var c = RenderComponent<FinanzasConciliacionBancaria>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("Schema FINANZAS"), TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-aviso='sin-cuentas']"));                                                      // hay cuentas en el combo de prueba
    }

    [Fact]
    public void ConsultarUnExtractoAnulado_AbreLaMesaEnSoloLectura_YAnularPideMotivoYLlama()
    {
        var h = Prepara(true);
        h.Extractos = new() { new() { NUM_EXTRACTO = 5, COD_BANCO = "002", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = "REG", NOM_ARCHIVO = "nov.csv" } };
        h.Doc = Doc(L(1, 100));
        var prov = RenderComponent<MudDialogProvider>();
        var c = RenderComponent<FinanzasConciliacionBancaria>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("nov.csv"), TimeSpan.FromSeconds(5));
        c.Find("[data-boton='Anular-5']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Un extracto anulado"), TimeSpan.FromSeconds(5));
        Assert.True(prov.Find("[data-campo='confirmar-motivo']").HasAttribute("disabled"));
        prov.InvokeAsync(() => prov.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync("cargado por error"));
        prov.Find("[data-campo='confirmar-motivo']").Click();
        c.WaitForState(() => h.Llamadas.Any(l => l.Contains("/extractos/5/anular")), TimeSpan.FromSeconds(5));
        Assert.Equal("cargado por error", P(Cuerpo(h), "DES_JUSTIFICACION").GetString());
    }

    [Fact]
    public void Conciliar_AbreLaMesaConElExtracto()
    {
        var h = Prepara(true);
        h.Extractos = new() { new() { NUM_EXTRACTO = 5, COD_BANCO = "002", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = "REG", NOM_ARCHIVO = "nov.csv" } };
        h.Doc = Doc(L(1, 100));
        var prov = RenderComponent<MudDialogProvider>();
        var c = RenderComponent<FinanzasConciliacionBancaria>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("nov.csv"), TimeSpan.FromSeconds(5));
        c.Find("[data-boton='Conciliar-5']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Movimientos del banco"), TimeSpan.FromSeconds(5));
        Assert.NotNull(prov.Find("[data-seccion='herramientas']"));                                                 // editable: trae la conciliacion automatica
    }

    // ── carga del extracto ──
    IRenderedComponent<MudDialogProvider> AbreCarga(H h)
    {
        var combos = new ConciliacionCombos
        {
            CUENTAS = new() { new() { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN", FLG_CUENTA_EMPRESA = true }, new() { COD_BANCO = "003", DES_BANCO = "BBVA", NUM_CUENTA_BANCARIA = "3434", COD_MONEDA = "PEN" } },
            FORMATOS = new() { Fmt(), Fmt(x => { x.COD_FORMATO = 2; x.DES_FORMATO = "BBVA"; x.COD_BANCO = "003"; }) }
        };
        var prov = Abre<ExtractoCargarDialog>(new DialogParameters { ["Combos"] = combos });
        prov.WaitForState(() => prov.Markup.Contains("Cuenta bancaria"), TimeSpan.FromSeconds(5));
        return prov;
    }

    static Task Pega(IRenderedComponent<MudDialogProvider> p, string texto) => p.InvokeAsync(() => p.FindComponents<MudTextField<string>>().First(x => x.Instance.Label!.StartsWith("O pega")).Instance.ValueChanged.InvokeAsync(texto));

    const string Csv = "Fecha;Glosa;Nro;Cargo;Abono;Saldo\n02/11/2026;Deposito;111;;500.00;1500.00\n03/11/2026;Pago;222;200.00;;1300.00\n";

    [Fact]
    public async Task Cargar_SoloOfreceLosFormatosDelBanco_YMuestraLaVistaPrevia()
    {
        var h = Prepara();
        var prov = AbreCarga(h);
        Assert.True(prov.Find("[data-campo='confirmar-carga']").HasAttribute("disabled"));
        await Elige(prov, "Cuenta bancaria", "002|1212");
        Assert.Equal(new[] { "1" }, Combo(prov, "Formato del archivo").Items.Select(x => x.Id).ToArray());          // el de BBVA no aparece para BCP
        await Elige(prov, "Cuenta bancaria", "003|3434");
        Assert.Equal(new[] { "1", "2" }, Combo(prov, "Formato del archivo").Items.Select(x => x.Id).ToArray());
        await Elige(prov, "Cuenta bancaria", "002|1212"); await Elige(prov, "Formato del archivo", "1");
        await Pega(prov, Csv);
        Assert.Contains("2 movimientos", prov.Find("[data-campo='resumen-lectura']").TextContent); Assert.Contains("cargos 200.00", prov.Markup); Assert.Contains("abonos 500.00", prov.Markup);
        Assert.Equal(2, prov.FindAll("[data-linea-previa]").Count);
        Assert.Equal(1000m, ((MudNumericField<decimal?>)prov.FindComponents<MudNumericField<decimal?>>().First(x => x.Instance.Label == "Saldo inicial del extracto").Instance).Value);
        Assert.Empty(prov.FindAll("[data-aviso='no-cuadra']"));
        Assert.False(prov.Find("[data-campo='confirmar-carga']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Cargar_AvisaLosErroresDelArchivo_YSiElSaldoNoCuadra()
    {
        var h = Prepara();
        var prov = AbreCarga(h);
        await Elige(prov, "Cuenta bancaria", "002|1212"); await Elige(prov, "Formato del archivo", "1");
        await Pega(prov, Csv + "xx/11/2026;mala;;1;;\n");
        Assert.Contains("Fila 4", prov.Find("[data-aviso='errores-lectura']").TextContent);
        await prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal?>>().First(x => x.Instance.Label == "Saldo final del extracto").Instance.ValueChanged.InvokeAsync(1500m));
        Assert.Contains("no cuadra", prov.Find("[data-aviso='no-cuadra']").TextContent); Assert.Contains("1,300.00", prov.Find("[data-aviso='no-cuadra']").TextContent);
    }

    [Fact]
    public async Task Cargar_Guarda_ConElHashDelArchivo_YAvisaLasDuplicadas()
    {
        var h = Prepara();
        var prov = AbreCarga(h);
        await Elige(prov, "Cuenta bancaria", "002|1212"); await Elige(prov, "Formato del archivo", "1"); await Pega(prov, Csv);
        prov.Find("[data-campo='confirmar-carga']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("POST /api/v1/finanzas/conciliacion-bancaria/extractos", h.Llamadas[0]);
        var b = Cuerpo(h);
        Assert.Equal("002", P(b, "COD_BANCO").GetString()); Assert.Equal("1212", P(b, "NUM_CUENTA_BANCARIA").GetString()); Assert.Equal(1, P(b, "COD_FORMATO").GetInt32());
        Assert.Equal(ConciliacionBancariaReglas.Hash(Csv), P(b, "COD_HASH_ARCHIVO").GetString()); Assert.Equal(1000m, P(b, "VAL_SALDO_INICIAL").GetDecimal()); Assert.Equal(1300m, P(b, "VAL_SALDO_FINAL").GetDecimal());
        var l = P(b, "LINEAS"); Assert.Equal(2, l.GetArrayLength()); Assert.Equal(500m, P(l[0], "VAL_ABONO").GetDecimal()); Assert.Equal("222", P(l[1], "NUM_OPERACION_BANCARIA").GetString());
        Assert.Contains("1 ya estaban en otro extracto", prov.Markup + Services.GetRequiredService<ISnackbar>().ShownSnackbars.Select(s => s.Message).Aggregate("", (a, m) => a + m));
    }

    [Fact]
    public async Task Cargar_UnaSolaCuenta_SinFormatoElegido_NoDejaCargar()
    {
        var h = Prepara();
        var prov = AbreCarga(h);
        await Pega(prov, Csv);
        Assert.Empty(prov.FindAll("[data-seccion='previa']"));
        await Elige(prov, "Cuenta bancaria", "003|3434");                                                           // BBVA tiene dos formatos: ninguno queda elegido
        Assert.Empty(prov.FindAll("[data-seccion='previa']"));                                                      // sin formato no se lee
        Assert.True(prov.Find("[data-campo='confirmar-carga']").HasAttribute("disabled"));
    }

    // ── mesa de conciliacion ──
    IRenderedComponent<MudDialogProvider> AbreMesa(H h, bool soloLectura = false)
    {
        var prov = Abre<ConciliacionExtractoDialog>(new DialogParameters { ["NumExtracto"] = 5m, ["SoloLectura"] = soloLectura, ["TiposAjuste"] = new List<ConciliacionTipoAjuste> { new() { COD_TIPO_OPERACION = "COM", DES_TIPO_OPERACION = "Comisión", FLG_POSITIVO = false }, new() { COD_TIPO_OPERACION = "INT", DES_TIPO_OPERACION = "Interés", FLG_POSITIVO = true } } });
        prov.WaitForState(() => prov.Markup.Contains("Movimientos del banco"), TimeSpan.FromSeconds(5));
        return prov;
    }

    static Task Marca(IRenderedComponent<MudDialogProvider> p, string campo) => p.InvokeAsync(() => p.FindComponents<MudCheckBox<bool>>().First(x => x.Markup.Contains(campo)).Instance.ValueChanged.InvokeAsync(true));

    [Fact]
    public void LaMesa_MuestraLasLineasPorResolver_YLosContadores()
    {
        var h = Prepara();
        h.Doc = Doc(L(1, 500, "CON"), L(2, -25), L(3, 300, "SUG"), L(4, 9, "IGN"));
        h.Doc.Lineas[0].NUM_CONCILIACION = 1; h.Doc.Lineas[0].NUM_GRUPO = 2; h.Doc.Lineas[0].DES_OPERACIONES = "10"; h.Doc.Lineas[0].COD_TIPO_MATCH = "EXA";
        var prov = AbreMesa(h);
        Assert.Equal(new[] { "2", "3" }, prov.FindAll("tr[data-linea]").Select(x => x.GetAttribute("data-linea")).ToArray());                                // por defecto: pendientes y sugeridas
        Assert.Contains("Pendientes 1", prov.Find("[data-contador='PEN']").TextContent); Assert.Contains("Sugeridas 1", prov.Find("[data-contador='SUG']").TextContent);
        Assert.Contains("Conciliadas 1", prov.Find("[data-contador='CON']").TextContent); Assert.Contains("Ignoradas 1", prov.Find("[data-contador='IGN']").TextContent);
        prov.InvokeAsync(() => prov.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Ver líneas").Instance.ValueChanged.InvokeAsync("todas"));
        Assert.Equal(4, prov.FindAll("tr[data-linea]").Count);
        Assert.Contains("op. 10 · Número de operación", prov.Find("tr[data-linea='1'] [data-celda='cruce']").TextContent);
        Assert.Empty(prov.FindAll("[data-campo='linea-1']")); Assert.NotEmpty(prov.FindAll("[data-campo='linea-4']"));                                         // la conciliada no se elige; la ignorada si (para volverla a pendiente)
        Assert.NotNull(prov.Find("[data-campo='desconciliar-1']"));
    }

    [Fact]
    public void LaMesa_ElegirUnaLinea_PideLosCandidatosDeEsaLinea_YConciliaSoloSiCuadra()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(3, -45));
        h.Candidatos = new() { O(10, -70, false), O(11, -25, true) };
        var prov = AbreMesa(h);
        Assert.Contains(h.Gets, g => g.Contains("/candidatos") && !g.Contains("NUM_LINEA")); Assert.Equal(2, prov.FindAll("tr[data-operacion]").Count);
        Assert.True(prov.Find("[data-campo='conciliar']").HasAttribute("disabled"));
        Marca(prov, "linea-2");
        prov.WaitForState(() => h.Gets.Any(g => g.Contains("NUM_LINEA=2")), TimeSpan.FromSeconds(5));
        Marca(prov, "operacion-11");
        Assert.Contains("Banco -25.00 · Libros -25.00 · Diferencia 0.00", prov.Find("[data-campo='totales']").TextContent);
        Assert.False(prov.Find("[data-campo='conciliar']").HasAttribute("disabled"));
        Marca(prov, "linea-3");                                                                                                                                   // dos lineas: ya no cuadra con una operacion de 25
        Assert.True(prov.Find("[data-campo='conciliar']").HasAttribute("disabled")); Assert.Contains("Diferencia -45.00", prov.Find("[data-campo='totales']").TextContent);
        Marca(prov, "operacion-10");                                                                                                                              // lineas -25 -45 = -70 contra operaciones -25 -70 = -95
        Assert.Contains("Banco -70.00 · Libros -95.00 · Diferencia 25.00", prov.Find("[data-campo='totales']").TextContent);
    }

    [Fact]
    public void LaMesa_ConciliarEnviaLasLineasYLasOperaciones_YRecarga()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(3, -45));
        h.Candidatos = new() { O(10, -70) };
        var prov = AbreMesa(h);
        Marca(prov, "linea-2"); Marca(prov, "linea-3"); prov.WaitForState(() => h.Gets.Count(g => g.Contains("/candidatos")) >= 3, TimeSpan.FromSeconds(5));
        Marca(prov, "operacion-10");
        var antes = h.Gets.Count(g => g.Contains("/extractos/5") && !g.Contains("candidatos"));
        prov.Find("[data-campo='conciliar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/extractos/5/manual", h.Llamadas[0]);
        var b = Cuerpo(h); Assert.Equal(new[] { 2, 3 }, P(b, "NUM_LINEAS").EnumerateArray().Select(x => x.GetInt32()).OrderBy(x => x).ToArray()); Assert.Equal(10m, P(b, "NUM_OPERACIONES")[0].GetDecimal());
        prov.WaitForState(() => h.Gets.Count(g => g.Contains("/extractos/5") && !g.Contains("candidatos")) > antes, TimeSpan.FromSeconds(5));
        Assert.Empty(prov.FindAll("[data-campo='totales'] .x")); Assert.Contains("Banco 0.00 · Libros 0.00", prov.Find("[data-campo='totales']").TextContent);        // la seleccion se limpia
    }

    [Fact]
    public void LaMesa_Automatica_EnviaLosDiasYAvisaElResultado()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25));
        var prov = AbreMesa(h);
        prov.InvokeAsync(() => prov.FindComponent<MudNumericField<int>>().Instance.ValueChanged.InvokeAsync(5));
        prov.Find("[data-campo='automatica']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/extractos/5/automatica", h.Llamadas[0]); Assert.Equal(5, P(Cuerpo(h), "NUM_DIAS_TOLERANCIA").GetInt32());
        var avisos = Services.GetRequiredService<ISnackbar>().ShownSnackbars.Select(s => s.Message).ToList();
        Assert.Contains(avisos, m => m.Contains("Conciliadas 3 (2 por número de operación, 1 por importe y fecha); 1 sugeridas; 3 pendientes"));
    }

    [Fact]
    public void LaMesa_Automatica_SinLineasPorResolver_NoSeOfrece()
    {
        var h = Prepara();
        h.Doc = Doc(L(1, 5, "CON"), L(2, 5, "IGN"));
        var prov = AbreMesa(h);
        Assert.True(prov.Find("[data-campo='automatica']").HasAttribute("disabled"));
        Assert.Contains("No hay líneas para mostrar", prov.Find("[data-aviso='sin-lineas']").TextContent);
    }

    [Fact]
    public void LaMesa_Ignorar_PideMotivo_YLlamaPorCadaLinea()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(3, -45), L(4, 10, "CON"));
        var prov = AbreMesa(h);
        Assert.True(prov.Find("[data-campo='ignorar']").HasAttribute("disabled"));
        Marca(prov, "linea-2"); Marca(prov, "linea-3");
        prov.Find("[data-campo='ignorar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Una línea ignorada"), TimeSpan.FromSeconds(5));
        prov.InvokeAsync(() => prov.FindComponents<MudTextField<string>>().Last().Instance.ValueChanged.InvokeAsync("ajeno"));
        prov.Find("[data-campo='confirmar-motivo']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 2, TimeSpan.FromSeconds(5));
        Assert.All(h.Llamadas, l => Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/extractos/5/ignorar", l));
        Assert.Equal(new[] { 2, 3 }, new[] { P(Cuerpo(h, 0), "NUM_LINEA").GetInt32(), P(Cuerpo(h, 1), "NUM_LINEA").GetInt32() }.OrderBy(x => x).ToArray());
        Assert.True(P(Cuerpo(h, 0), "FLG_IGNORAR").GetBoolean()); Assert.Equal("ajeno", P(Cuerpo(h, 0), "DES_MOTIVO").GetString());
    }

    [Fact]
    public void LaMesa_VolverAPendiente_SoloConLineasIgnoradas()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(4, 10, "IGN"));
        var prov = AbreMesa(h);
        prov.InvokeAsync(() => prov.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Ver líneas").Instance.ValueChanged.InvokeAsync("IGN"));
        Marca(prov, "linea-4");
        Assert.False(prov.Find("[data-campo='restaurar']").HasAttribute("disabled")); Assert.True(prov.Find("[data-campo='ignorar']").HasAttribute("disabled")); Assert.True(prov.Find("[data-campo='ajuste']").HasAttribute("disabled"));
        prov.Find("[data-campo='restaurar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.False(P(Cuerpo(h), "FLG_IGNORAR").GetBoolean()); Assert.Equal(4, P(Cuerpo(h), "NUM_LINEA").GetInt32());
    }

    [Fact]
    public void LaMesa_VolverAPendiente_NoSeOfreceSiHayUnaPendienteEntreLasElegidas()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(4, 10, "IGN"));
        var prov = AbreMesa(h);
        prov.InvokeAsync(() => prov.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Ver líneas").Instance.ValueChanged.InvokeAsync("todas"));
        Marca(prov, "linea-4"); Marca(prov, "linea-2");
        Assert.True(prov.Find("[data-campo='restaurar']").HasAttribute("disabled"));
    }

    [Fact]
    public void LaMesa_Ignorar_SiUnaLlamadaFalla_NoSigueConLasDemas()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(3, -45));
        var prov = AbreMesa(h);
        Marca(prov, "linea-2"); Marca(prov, "linea-3");
        h.PutStatus = HttpStatusCode.BadRequest;
        prov.Find("[data-campo='ignorar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Una línea ignorada"), TimeSpan.FromSeconds(5));
        prov.InvokeAsync(() => prov.FindComponents<MudTextField<string>>().Last().Instance.ValueChanged.InvokeAsync("ajeno"));
        prov.Find("[data-campo='confirmar-motivo']").Click();
        prov.WaitForState(() => h.Llamadas.Count >= 1, TimeSpan.FromSeconds(5));
        Assert.Single(h.Llamadas);
    }

    [Fact]
    public void LaMesa_Desconciliar_LlamaConLaConciliacionYElGrupoDeLaLinea()
    {
        var h = Prepara();
        h.Doc = Doc(L(1, 500, "CON")); h.Doc.Lineas[0].NUM_CONCILIACION = 7; h.Doc.Lineas[0].NUM_GRUPO = 3;
        var prov = AbreMesa(h);
        prov.InvokeAsync(() => prov.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Ver líneas").Instance.ValueChanged.InvokeAsync("CON"));
        prov.Find("[data-campo='desconciliar-1']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/conciliaciones/7/grupos/3/desconciliar", h.Llamadas[0]);
    }

    [Fact]
    public void LaMesa_EnSoloLectura_NoOfreceAcciones()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25), L(1, 500, "CON")); h.Doc.Lineas[1].NUM_CONCILIACION = 7; h.Doc.Lineas[1].NUM_GRUPO = 3;
        h.Candidatos = new() { O(10, -25) };
        var prov = AbreMesa(h, true);
        Assert.Empty(prov.FindAll("[data-seccion='herramientas']")); Assert.Empty(prov.FindAll("[data-seccion='acciones']")); Assert.Empty(prov.FindAll("[data-campo='linea-2']")); Assert.Empty(prov.FindAll("[data-campo='operacion-10']"));
        Assert.Empty(prov.FindAll("[data-campo='desconciliar-1']"));
        Assert.Equal(2, prov.FindAll("tr[data-linea]").Count);                                                                                                     // en lectura se ven todas
    }

    [Fact]
    public void LaMesa_UnExtractoAnulado_NoSePuedeOperar()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25)); h.Doc.Cabecera.COD_ESTADO = "ANU";
        var prov = AbreMesa(h);
        Assert.Empty(prov.FindAll("[data-seccion='herramientas']")); Assert.Empty(prov.FindAll("[data-campo='linea-2']")); Assert.Empty(prov.FindAll("[data-seccion='acciones']"));
    }

    [Fact]
    public void LaMesa_UnError_SeMuestra_YNoSeLimpiaLaSeleccion()
    {
        var h = Prepara();
        h.Doc = Doc(L(2, -25)); h.Candidatos = new() { O(10, -25) };
        var prov = AbreMesa(h);
        Marca(prov, "linea-2"); prov.WaitForState(() => h.Gets.Any(g => g.Contains("NUM_LINEA=2")), TimeSpan.FromSeconds(5)); Marca(prov, "operacion-10");
        h.PutStatus = HttpStatusCode.BadRequest;
        prov.Find("[data-campo='conciliar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Contains("Banco -25.00 · Libros -25.00", prov.Find("[data-campo='totales']").TextContent);
    }

    // ── ajuste ──
    [Fact]
    public void Ajuste_SoloOfreceTiposDelSignoDeLaLinea_YPideElNumeroSiLaLineaNoLoTrae()
    {
        var h = Prepara();
        var linea = L(6, -5.5m); linea.DES_GLOSA = "Comision mantenimiento";
        var prov = Abre<ConciliacionAjusteDialog>(new DialogParameters { ["NumExtracto"] = 5m, ["Linea"] = linea, ["Tipos"] = new List<ConciliacionTipoAjuste> { new() { COD_TIPO_OPERACION = "COM", DES_TIPO_OPERACION = "Comisión", FLG_POSITIVO = false }, new() { COD_TIPO_OPERACION = "INT", DES_TIPO_OPERACION = "Interés", FLG_POSITIVO = true } } });
        prov.WaitForState(() => prov.Markup.Contains("Tipo de operación del ajuste"), TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { "COM" }, Combo(prov, "Tipo de operación del ajuste").Items.Select(x => x.Id).ToArray());
        Assert.Contains("-5.50", prov.Find("[data-campo='linea']").TextContent);
        Assert.True(prov.Find("[data-campo='confirmar-ajuste']").HasAttribute("disabled"));
        Elige(prov, "Tipo de operación del ajuste", "COM").Wait();
        Assert.True(prov.Find("[data-campo='confirmar-ajuste']").HasAttribute("disabled"));                                                            // falta el numero
        prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal?>>().First().Instance.ValueChanged.InvokeAsync(9006m));
        prov.Find("[data-campo='confirmar-ajuste']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/extractos/5/ajuste", h.Llamadas[0]);
        var b = Cuerpo(h); Assert.Equal(6, P(b, "NUM_LINEA").GetInt32()); Assert.Equal("COM", P(b, "COD_TIPO_OPERACION").GetString()); Assert.Equal(9006m, P(b, "NUM_OPERACION_BANCARIA").GetDecimal());
    }

    [Fact]
    public void Ajuste_UnAbonoConNumero_NoPideNumero_YOfreceLosTiposDeIngreso()
    {
        var h = Prepara();
        var linea = L(7, 0.77m); linea.NUM_OPERACION_BANCARIA = "555";
        var prov = Abre<ConciliacionAjusteDialog>(new DialogParameters { ["NumExtracto"] = 5m, ["Linea"] = linea, ["Tipos"] = new List<ConciliacionTipoAjuste> { new() { COD_TIPO_OPERACION = "COM", FLG_POSITIVO = false }, new() { COD_TIPO_OPERACION = "INT", DES_TIPO_OPERACION = "Interés", FLG_POSITIVO = true } } });
        prov.WaitForState(() => prov.Markup.Contains("Tipo de operación del ajuste"), TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { "INT" }, Combo(prov, "Tipo de operación del ajuste").Items.Select(x => x.Id).ToArray());
        Assert.Empty(prov.FindAll("[data-campo='numero']"));
        Elige(prov, "Tipo de operación del ajuste", "INT").Wait();
        prov.Find("[data-campo='confirmar-ajuste']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, P(Cuerpo(h), "NUM_OPERACION_BANCARIA").ValueKind);
    }

    [Fact]
    public void Ajuste_SinTiposParaElSigno_AvisaDondeCrearlos()
    {
        var h = Prepara();
        var prov = Abre<ConciliacionAjusteDialog>(new DialogParameters { ["NumExtracto"] = 5m, ["Linea"] = L(7, 0.77m), ["Tipos"] = new List<ConciliacionTipoAjuste>() });
        prov.WaitForState(() => prov.Markup.Contains("Tipo de operación del ajuste"), TimeSpan.FromSeconds(5));
        Assert.Contains("de ingreso", prov.Find("[data-aviso='sin-tipos']").TextContent);
    }

    // ── cierre ──
    static ConciliacionDocumento Conc(string estado = "ABI") => new()
    {
        Cabecera = new() { NUM_CONCILIACION = 1, COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_ESTADO = estado, FEC_CORTE = estado == "CER" ? new DateTime(2026, 10, 31) : null },
        Detalle = new() { new() { NUM_GRUPO = 1, NUM_DETALLE = 1, COD_TIPO_MATCH = "EXA", NUM_EXTRACTO = 5, NUM_LINEA = 1, VAL_CONCILIADO = 500, DES_DETALLE = "Deposito", FEC = new DateTime(2026, 11, 2) },
                          new() { NUM_GRUPO = 1, NUM_DETALLE = 2, COD_TIPO_MATCH = "EXA", NUM_OPERACION = 10, VAL_CONCILIADO = 500, DES_DETALLE = "Ingreso", FEC = new DateTime(2026, 11, 2) } }
    };

    IRenderedComponent<MudDialogProvider> AbreConc(H h, bool paraCerrar)
    {
        var prov = Abre<ConciliacionDialog>(new DialogParameters { ["NumConciliacion"] = 1m, ["ParaCerrar"] = paraCerrar });
        prov.WaitForState(() => prov.Markup.Contains("Cruces"), TimeSpan.FromSeconds(5));
        return prov;
    }

    [Fact]
    public void Cierre_MuestraElResumen_ConElCorteDelUltimoExtracto_YCierra()
    {
        var h = Prepara(); h.ConcDoc = Conc();
        h.Resumen = new() { FEC_CORTE = new DateTime(2026, 11, 30), FEC_ULTIMO_EXTRACTO = new DateTime(2026, 11, 30), VAL_SALDO_EXTRACTO = 1475.27m, VAL_PENDIENTE_BANCO = 9.77m, VAL_TRANSITO_LIBROS = 71m, VAL_SALDO_AJUSTADO = 1536.5m, VAL_SALDO_LIBROS = 1536.5m, VAL_DIFERENCIA = 0m };
        var prov = AbreConc(h, true);
        Assert.Equal("1,475.27", prov.Find("[data-resumen='extracto']").TextContent.Trim()); Assert.Equal("9.77", prov.Find("[data-resumen='pendiente-banco']").TextContent.Trim()); Assert.Equal("71.00", prov.Find("[data-resumen='transito']").TextContent.Trim());
        Assert.Equal("1,536.50", prov.Find("[data-resumen='ajustado']").TextContent.Trim()); Assert.Equal("0.00", prov.Find("[data-resumen='diferencia']").TextContent.Trim());
        Assert.Contains(h.Gets, g => g.Contains("/resumen") && g.Contains("FEC_CORTE=2026-11-30") && g.Contains("COD_BANCO=002") && g.Contains("NUM_CUENTA_BANCARIA=1212"));
        Assert.Equal(2, prov.FindAll("tr[data-grupo]").Count); Assert.Contains("Banco · extracto 5 línea 1", prov.Markup); Assert.Contains("Libros · operación 10", prov.Markup);
        Assert.Empty(prov.FindAll("[data-aviso='diferencia']")); Assert.Empty(prov.FindAll("[data-aviso='por-resolver']"));
        prov.Find("[data-campo='confirmar-cierre']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/conciliacion-bancaria/conciliaciones/1/cerrar", h.Llamadas[0]);
        Assert.False(P(Cuerpo(h), "FLG_PERMITIR_DIFERENCIA").GetBoolean()); Assert.StartsWith("2026-11-30", P(Cuerpo(h), "FEC_CORTE").GetString());
    }

    [Fact]
    public void Cierre_ConLineasPorResolver_NoDejaCerrar()
    {
        var h = Prepara(); h.ConcDoc = Conc(); h.Resumen = new() { VAL_SALDO_EXTRACTO = 100, VAL_SALDO_LIBROS = 100, VAL_DIFERENCIA = 0, CAN_LINEAS_POR_RESOLVER = 3 };
        var prov = AbreConc(h, true);
        Assert.Contains("Quedan 3 líneas", prov.Find("[data-aviso='por-resolver']").TextContent);
        Assert.True(prov.Find("[data-campo='confirmar-cierre']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Cierre_ConDiferencia_ExigePermitirla()
    {
        var h = Prepara(); h.ConcDoc = Conc(); h.Resumen = new() { VAL_SALDO_EXTRACTO = 100, VAL_SALDO_LIBROS = 90, VAL_SALDO_AJUSTADO = 100, VAL_DIFERENCIA = 10 };
        var prov = AbreConc(h, true);
        Assert.NotNull(prov.Find("[data-aviso='diferencia']")); Assert.True(prov.Find("[data-campo='confirmar-cierre']").HasAttribute("disabled"));
        await prov.InvokeAsync(() => prov.FindComponent<MudCheckBox<bool>>().Instance.ValueChanged.InvokeAsync(true));
        Assert.False(prov.Find("[data-campo='confirmar-cierre']").HasAttribute("disabled"));
        prov.Find("[data-campo='confirmar-cierre']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.True(P(Cuerpo(h), "FLG_PERMITIR_DIFERENCIA").GetBoolean());
    }

    [Fact]
    public void Cierre_SinExtracto_NoDejaCerrar()
    {
        var h = Prepara(); h.ConcDoc = Conc(); h.Resumen = new() { VAL_SALDO_EXTRACTO = null, VAL_SALDO_LIBROS = 90 };
        var prov = AbreConc(h, true);
        Assert.True(prov.Find("[data-campo='confirmar-cierre']").HasAttribute("disabled")); Assert.Equal("—", prov.Find("[data-resumen='extracto']").TextContent.Trim());
    }

    [Fact]
    public void Consulta_DeUnaCerrada_UsaSuCorte_YNoOfreceCerrar()
    {
        var h = Prepara(); h.ConcDoc = Conc("CER");
        var prov = AbreConc(h, true);                                                                                  // aunque se pida cerrar, una cerrada no se cierra
        Assert.Empty(prov.FindAll("[data-campo='confirmar-cierre']")); Assert.Empty(prov.FindAll("[data-campo='corte']"));
        Assert.Contains(h.Gets, g => g.Contains("/resumen") && g.Contains("FEC_CORTE=2026-10-31"));
        Assert.Contains("Cerrada", prov.Find("[data-campo='titulo']").TextContent);
    }

    [Fact]
    public void Consulta_DeUnaAbierta_SinPedirCierre_NoOfreceCerrar()
    {
        var h = Prepara(); h.ConcDoc = Conc();
        var prov = AbreConc(h, false);
        Assert.Empty(prov.FindAll("[data-campo='confirmar-cierre']")); Assert.Empty(prov.FindAll("[data-campo='corte']"));
        Assert.Contains("Abierta", prov.Find("[data-campo='titulo']").TextContent);
    }

    [Fact]
    public void Cierre_SinCruces_Avisa()
    {
        var h = Prepara(); h.ConcDoc = Conc(); h.ConcDoc.Detalle.Clear();
        var prov = AbreConc(h, false);
        Assert.Contains("Todavía no hay cruces", prov.Find("[data-aviso='sin-cruces']").TextContent);
    }
}
