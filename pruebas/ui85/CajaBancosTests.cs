using System.Net;
using System.Net.Http.Json;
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

/// <summary>Registro de Movimientos de Caja (CAJAS) y de Transacciones Bancarias (BANCO): reglas de pantalla, lista, ficha (ingreso, pago a entidad, transferencia), anular y caja (apertura, cierre, liquidacion).</summary>
public class CajaBancosTests : TestContext
{
    // ── reglas puras ──
    static CajaBancoTipoOperacion Tipo(string cod, bool positivo = false, bool pago = false, bool transf = false, string? cs = null, string? ts = null, short? fp = null, bool entre = false) =>
        new() { COD_TIPO_OPERACION = cod, DES_TIPO_OPERACION = cod, FLG_POSITIVO = positivo, FLG_PAGO_ENTIDAD = pago, FLG_TRANSFERENCIA = transf, FLG_ENTRE_EMPRESA = entre, COD_CLASE_OPERACION_SINCRONIZADA = cs, COD_TIPO_OPERACION_SINCRONIZADA = ts, COD_FORMA_PAGO = fp };

    [Fact]
    public void Pide_SegunLaClaseYLasMarcasDelTipo()
    {
        Assert.Equal(new CajaBancosPide(true, false, false, false, false, true, false, false), CajaBancosReglas.Pide("CAJAS", Tipo("I", true)));
        Assert.Equal(new CajaBancosPide(false, true, true, false, false, true, false, false), CajaBancosReglas.Pide("BANCO", Tipo("I", true)));
        Assert.Equal(new CajaBancosPide(true, false, false, true, true, false, false, false), CajaBancosReglas.Pide("CAJAS", Tipo("P", pago: true)));
        Assert.Equal(new CajaBancosPide(false, true, true, true, true, false, false, false), CajaBancosReglas.Pide("BANCO", Tipo("P", pago: true)));
        Assert.True(CajaBancosReglas.Pide("CAJAS", Tipo("T", transf: true, cs: "BANCO", ts: "1")).DestinoCuenta);
        Assert.False(CajaBancosReglas.Pide("CAJAS", Tipo("T", transf: true, cs: "BANCO", ts: "1")).DestinoCaja);
        Assert.True(CajaBancosReglas.Pide("BANCO", Tipo("T", transf: true, cs: "CAJAS", ts: "1")).DestinoCaja);
        Assert.False(CajaBancosReglas.Pide("CAJAS", null).Importe);
    }

    [Fact]
    public void Anular_SoloLoRegistrado_YModificarSoloEnRegistrado()
    {
        Assert.Null(CajaBancosReglas.MotivoAnular("REG"));
        Assert.Contains("contrapartida", CajaBancosReglas.MotivoAnular("AUT"));
        Assert.Contains("anulada", CajaBancosReglas.MotivoAnular("ANU"));
        Assert.Contains("contabilizada", CajaBancosReglas.MotivoAnular("CNT"));
        Assert.True(CajaBancosReglas.BotonAplica("Anular", true, "REG")); Assert.False(CajaBancosReglas.BotonAplica("Anular", true, "ANU")); Assert.False(CajaBancosReglas.BotonAplica("Anular", true, "AUT", false, true)); Assert.True(CajaBancosReglas.BotonAplica("Anular", true, "AUT", false, false)); Assert.False(CajaBancosReglas.BotonAplica("Anular", true, "CLO"));   // la contrapartida no; una automatica de otro modulo si; una cerrada no
        Assert.True(CajaBancosReglas.BotonAplica(null, true, "REG")); Assert.False(CajaBancosReglas.BotonAplica(null, true, "AUT")); Assert.True(CajaBancosReglas.BotonAplica(null, true, "AUT", true, false)); Assert.False(CajaBancosReglas.BotonAplica(null, true, "AUT", true, true)); Assert.False(CajaBancosReglas.BotonAplica(null, true, "CLO", true, false));   // automatica de pago a entidad: se adicionan comprobantes hasta que cierre la caja Assert.True(CajaBancosReglas.BotonAplica(null, false, "ANU"));
        Assert.True(CajaBancosReglas.EsDeFlujo(" Anular ")); Assert.True(CajaBancosReglas.EsDeFlujo("Liquidar")); Assert.False(CajaBancosReglas.EsDeFlujo("Nuevo"));
    }

    [Fact]
    public void Falta_DiceLoPrimeroQueFalta()
    {
        var ok = new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_CAJA = "C1", VAL_OPERACION = 10 };
        Assert.Equal("Elige el tipo de operación.", CajaBancosReglas.Falta("CAJAS", null, ok, new List<CajaBancosLinea>()));
        var ingreso = Tipo("I", true);
        Assert.Null(CajaBancosReglas.Falta("CAJAS", ingreso, ok, new List<CajaBancosLinea>()));
        Assert.Equal("Indica la fecha.", CajaBancosReglas.Falta("CAJAS", ingreso, new CajaBancoGuardarDto { COD_MONEDA = "PEN", COD_CAJA = "C1", VAL_OPERACION = 10 }, new List<CajaBancosLinea>()));
        Assert.Equal("Elige la moneda.", CajaBancosReglas.Falta("CAJAS", ingreso, new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_CAJA = "C1", VAL_OPERACION = 10 }, new List<CajaBancosLinea>()));
        Assert.Equal("Elige la caja.", CajaBancosReglas.Falta("CAJAS", ingreso, new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", VAL_OPERACION = 10 }, new List<CajaBancosLinea>()));
        Assert.Equal("El importe debe ser mayor a cero.", CajaBancosReglas.Falta("CAJAS", ingreso, new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_CAJA = "C1", VAL_OPERACION = 0 }, new List<CajaBancosLinea>()));
        // banco: cuenta y voucher
        var banco = new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", VAL_OPERACION = 10 };
        Assert.Equal("Elige la cuenta bancaria.", CajaBancosReglas.Falta("BANCO", ingreso, banco, new List<CajaBancosLinea>()));
        banco.COD_BANCO = "002"; banco.NUM_CUENTA_BANCARIA = "X";
        Assert.Equal("Indica el número de operación bancaria.", CajaBancosReglas.Falta("BANCO", ingreso, banco, new List<CajaBancosLinea>()));
        banco.NUM_OPERACION_BANCARIA = 5;
        Assert.Null(CajaBancosReglas.Falta("BANCO", ingreso, banco, new List<CajaBancosLinea>()));
        // pago a entidad
        var pago = Tipo("P", pago: true); var m = new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_CAJA = "C1" };
        Assert.Equal("Elige la entidad a la que se paga.", CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea>()));
        m.COD_ENTIDAD = 7;
        Assert.Equal("Elige al menos un comprobante a pagar.", CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea> { new() { NumRegistro = 1, PorPagar = 50, Importe = 50 } }));
        Assert.Equal("El importe de cada comprobante debe ser mayor a cero.", CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea> { new() { NumRegistro = 1, PorPagar = 50, Elegida = true, Importe = 0, CodFormaPago = 1 } }));
        Assert.Equal("Un importe supera lo que falta pagar.", CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea> { new() { NumRegistro = 1, PorPagar = 50, Elegida = true, Importe = 50.01m, CodFormaPago = 1 } }));
        Assert.Equal("Elige la forma de pago de cada comprobante.", CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea> { new() { NumRegistro = 1, PorPagar = 50, Elegida = true, Importe = 50 } }));
        Assert.Null(CajaBancosReglas.Falta("CAJAS", pago, m, new List<CajaBancosLinea> { new() { NumRegistro = 1, PorPagar = 50, Elegida = true, Importe = 50, CodFormaPago = 1 } }));
        // transferencia
        var tr = Tipo("T", transf: true, cs: "BANCO", ts: "1");
        Assert.Equal("Elige la cuenta destino.", CajaBancosReglas.Falta("CAJAS", tr, ok, new List<CajaBancosLinea>()));
        Assert.Equal("Elige la caja destino.", CajaBancosReglas.Falta("BANCO", Tipo("T", transf: true, cs: "CAJAS", ts: "1"), new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_BANCO = "1", NUM_CUENTA_BANCARIA = "1", NUM_OPERACION_BANCARIA = 1, VAL_OPERACION = 1 }, new List<CajaBancosLinea>()));
    }

    [Fact]
    public void Armar_EnviaSoloLoQueElTipoPide()
    {
        var m = new CajaBancoGuardarDto { NUM_OPERACION = 5, FEC_OPERACION = DateTime.Today.AddHours(5), COD_MONEDA = "PEN", COD_CAJA = "C1", COD_BANCO = "002", NUM_CUENTA_BANCARIA = "X", NUM_OPERACION_BANCARIA = 9, COD_ENTIDAD = 7, VAL_OPERACION = 99,
            COD_CAJA_DESTINO = "C2", COD_BANCO_DESTINO = "003", NUM_CUENTA_BANCARIA_DESTINO = "Y", DES_OBSERVACION = "obs" };
        var l = new List<CajaBancosLinea> { new() { NumRegistro = 1, Elegida = true, Importe = 30, CodFormaPago = 2 }, new() { NumRegistro = 2, Elegida = false, Importe = 5, CodFormaPago = 2 } };
        var ingreso = CajaBancosReglas.Armar("CAJAS", Tipo("I", true), m, l);
        Assert.Equal("C1", ingreso.COD_CAJA); Assert.Null(ingreso.COD_BANCO); Assert.Null(ingreso.NUM_OPERACION_BANCARIA); Assert.Null(ingreso.COD_ENTIDAD); Assert.Equal(99, ingreso.VAL_OPERACION); Assert.Null(ingreso.DETALLE); Assert.Null(ingreso.COD_CAJA_DESTINO);
        Assert.Equal(DateTime.Today, ingreso.FEC_OPERACION); Assert.Equal(5, ingreso.NUM_OPERACION); Assert.Equal("obs", ingreso.DES_OBSERVACION);
        var pago = CajaBancosReglas.Armar("BANCO", Tipo("P", pago: true), m, l);
        Assert.Null(pago.COD_CAJA); Assert.Equal("002", pago.COD_BANCO); Assert.Equal(9, pago.NUM_OPERACION_BANCARIA); Assert.Equal(7, pago.COD_ENTIDAD); Assert.Null(pago.VAL_OPERACION);
        var d = Assert.Single(pago.DETALLE!); Assert.Equal(1, d.NUM_REGISTRO_COMPROBANTES); Assert.Equal(30, d.VAL_OPERACION); Assert.Equal((short)2, d.COD_FORMA_PAGO);
        var transf = CajaBancosReglas.Armar("CAJAS", Tipo("T", transf: true, cs: "BANCO", ts: "1"), m, l);
        Assert.Null(transf.COD_CAJA_DESTINO); Assert.Equal("003", transf.COD_BANCO_DESTINO); Assert.Equal("Y", transf.NUM_CUENTA_BANCARIA_DESTINO);
        var transf2 = CajaBancosReglas.Armar("BANCO", Tipo("T", transf: true, cs: "CAJAS", ts: "1"), m, l);
        Assert.Equal("C2", transf2.COD_CAJA_DESTINO); Assert.Null(transf2.COD_BANCO_DESTINO);
        Assert.Equal(30m, CajaBancosReglas.Total(l));
    }

    [Fact]
    public void Pide_UnTipoDeRendicionDeCuentasPideLaPersonaYNoLosComprobantesAunqueSeaPagoAEntidad()
    {
        var t = new CajaBancoTipoOperacion { COD_TIPO_OPERACION = "R", FLG_PAGO_ENTIDAD = true, FLG_RENDICION_CUENTAS = true };
        var p = CajaBancosReglas.Pide("CAJAS", t);
        Assert.True(p.Entidad); Assert.False(p.Comprobantes); Assert.True(p.Importe); Assert.True(p.Caja);
        Assert.Equal("Elige la persona que rinde.", CajaBancosReglas.Falta("CAJAS", t, new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_CAJA = "C1", VAL_OPERACION = 10 }, new List<CajaBancosLinea>()));
        var pago = CajaBancosReglas.Pide("CAJAS", new CajaBancoTipoOperacion { COD_TIPO_OPERACION = "P", FLG_PAGO_ENTIDAD = true });
        Assert.True(pago.Entidad); Assert.True(pago.Comprobantes); Assert.False(pago.Importe);
    }

    // ── pantallas ──
    class H : HttpMessageHandler
    {
        public bool SinProgramacion;
        public List<string> Llamadas = new(); public List<string> Cuerpos = new(); public List<string> Gets = new();
        static readonly object Tipos = new[]
        {
            new { COD_TIPO_OPERACION = "ZI", DES_TIPO_OPERACION = "Ingreso Z", FLG_POSITIVO = true, FLG_PAGO_ENTIDAD = false, FLG_TRANSFERENCIA = false, COD_CLASE_OPERACION_SINCRONIZADA = (string?)null, COD_TIPO_OPERACION_SINCRONIZADA = (string?)null, COD_FORMA_PAGO = (int?)null },
            new { COD_TIPO_OPERACION = "ZP", DES_TIPO_OPERACION = "Pago Z", FLG_POSITIVO = false, FLG_PAGO_ENTIDAD = true, FLG_TRANSFERENCIA = false, COD_CLASE_OPERACION_SINCRONIZADA = (string?)null, COD_TIPO_OPERACION_SINCRONIZADA = (string?)null, COD_FORMA_PAGO = (int?)1 },
            new { COD_TIPO_OPERACION = "ZK", DES_TIPO_OPERACION = "Cobro Z", FLG_POSITIVO = true, FLG_PAGO_ENTIDAD = true, FLG_TRANSFERENCIA = false, COD_CLASE_OPERACION_SINCRONIZADA = (string?)null, COD_TIPO_OPERACION_SINCRONIZADA = (string?)null, COD_FORMA_PAGO = (int?)1 },
            new { COD_TIPO_OPERACION = "ZT", DES_TIPO_OPERACION = "Transferencia Z", FLG_POSITIVO = false, FLG_PAGO_ENTIDAD = false, FLG_TRANSFERENCIA = true, COD_CLASE_OPERACION_SINCRONIZADA = (string?)"BANCO", COD_TIPO_OPERACION_SINCRONIZADA = (string?)"ZJ", COD_FORMA_PAGO = (int?)null },
        };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (SinProgramacion && u.Contains("/caja-bancos/CAJAS")) return new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = JsonContent.Create(new { Success = false, Message = "No estas programado como cajero en este turno." }) };
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); }
            else Gets.Add(u);
            object data = r.Method != HttpMethod.Get ? new { NUM_OPERACION = 77m, NUM_OPERACION_RELACIONADA = (decimal?)null }
                : u.Contains("/loadcombos") ? new
                {
                    TIPOS_OPERACION = Tipos,
                    MONEDAS = new[] { new { COD_MONEDA = "PEN", DES_MONEDA = "SOLES" }, new { COD_MONEDA = "USD", DES_MONEDA = "DOLARES" } },
                    FORMAS_PAGO = new[] { new { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO" }, new { COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "CHEQUE" } },
                    CAJAS = new[] { new { COD_CAJA = "C1", DES_CAJA = "CAJA UNO", FEC_APERTURA = (DateTime?)new DateTime(2026, 11, 20), COD_TURNO = (string?)"T1", FLG_APERTURADA = true }, new { COD_CAJA = "C2", DES_CAJA = "CAJA DOS", FEC_APERTURA = (DateTime?)null, COD_TURNO = (string?)null, FLG_APERTURADA = false } },
                    CUENTAS = new[] { new { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN", VAL_SALDO_FINAL = (decimal?)10m }, new { COD_BANCO = "003", DES_BANCO = "BBVA", NUM_CUENTA_BANCARIA = "3434", COD_MONEDA = "PEN", VAL_SALDO_FINAL = (decimal?)0m } },
                    ESTADOS = new[] { new { COD_ESTADO_ALIAS = "REG", DES_ESTADO = "Registrado", DES_BACKCOLOR = "#faf6ac", DES_FORECOLOR = "#144063" }, new { COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulado", DES_BACKCOLOR = "#cc0b0b", DES_FORECOLOR = "#f9e95b" } },
                    TURNOS = new[] { new { COD_TURNO = "T1", DES_TURNO = "Diurno" } }
                }
                : u.Contains("/por-pagar") && u.Contains("COD_ENTIDAD=8") ? new[]
                {
                    new { NUM_REGISTRO = 11m, NUM_LETRA = 0m, COD_TIPO_COMPROBANTE_PAGO = "FT", NUM_COMPROBANTE_PAGO = "F001-1", COD_MONEDA = "PEN", VAL_TOTAL = 100m, VAL_AJUSTES = 0m, VAL_PAGADO = 0m, VAL_POR_PAGAR = 76.4m },
                    new { NUM_REGISTRO = 0m, NUM_LETRA = 5m, COD_TIPO_COMPROBANTE_PAGO = "LET", NUM_COMPROBANTE_PAGO = "L-5", COD_MONEDA = "PEN", VAL_TOTAL = 600m, VAL_AJUSTES = 0m, VAL_PAGADO = 200m, VAL_POR_PAGAR = 400m },
                }
                : u.Contains("/por-pagar") ? new[]
                {
                    new { NUM_REGISTRO = 11m, COD_TIPO_COMPROBANTE_PAGO = "FT", NUM_COMPROBANTE_PAGO = "F001-1", COD_MONEDA = "PEN", VAL_TOTAL = 100m, VAL_AJUSTES = -23.6m, VAL_PAGADO = 0m, VAL_POR_PAGAR = 76.4m },
                    new { NUM_REGISTRO = 12m, COD_TIPO_COMPROBANTE_PAGO = "FT", NUM_COMPROBANTE_PAGO = "F001-2", COD_MONEDA = "PEN", VAL_TOTAL = 50m, VAL_AJUSTES = 0m, VAL_PAGADO = 0m, VAL_POR_PAGAR = 50m },
                }
                : u.Contains("/entidades") ? new[] { new { Id = "7", Texto = "PROVEEDOR UNO - 20123456789", Extra = "20123456789" } }
                : u.Contains("/cajas/C2/saldos") || u.Contains("/saldos") ? new[] { new { COD_CAJA = "C1", FEC_CIERRE = (DateTime?)new DateTime(2026, 11, 27), COD_TURNO = "T1", DES_TURNO = "Diurno", VAL_SALDO_FINAL = (decimal?)120m, COD_ESTADO_ALIAS = "CLO" }, new { COD_CAJA = "C1", FEC_CIERRE = (DateTime?)new DateTime(2026, 11, 26), COD_TURNO = "T2", DES_TURNO = "Noche", VAL_SALDO_FINAL = (decimal?)7m, COD_ESTADO_ALIAS = "CLO" }, new { COD_CAJA = "C1", FEC_CIERRE = (DateTime?)new DateTime(2026, 11, 28), COD_TURNO = "T2", DES_TURNO = "Noche", VAL_SALDO_FINAL = (decimal?)5m, COD_ESTADO_ALIAS = "APE" } }
                : System.Text.RegularExpressions.Regex.IsMatch(u, @"/caja-bancos/(CAJAS|BANCO)/\d+$") ? new
                {
                    Cabecera = new { NUM_OPERACION = 2m, COD_CLASE_OPERACION = "CAJAS", COD_TIPO_OPERACION = "ZP", DES_TIPO_OPERACION = "Pago Z", FEC_OPERACION = (DateTime?)new DateTime(2026, 11, 28), COD_CAJA = "C1", DES_SUCURSAL = "RESTAURANTE MAYOLO I", COD_MONEDA = "PEN", COD_ENTIDAD = (decimal?)7m, DES_ENTIDAD = "PROVEEDOR UNO",
                        VAL_OPERACION = (decimal?)30m, COD_ESTADO_ALIAS = "REG", DES_ESTADO = "Registrado", DES_BACKCOLOR = "#faf6ac", DES_FORECOLOR = "#144063" },
                    Detalle = new[] { new { NUM_OPERACION = 2m, NUM_SECUENCIA = 1, NUM_REGISTRO_COMPROBANTES = (decimal?)11m, COD_TIPO_COMPROBANTE_PAGO = "FT", NUM_COMPROBANTE_PAGO = "F001-1", VAL_TOTAL = (decimal?)100m, COD_FORMA_PAGO = (int?)2, VAL_OPERACION = (decimal?)30m } },
                    Origen = new[] { new { TIPO_ORIGEN = "PROPINAS", NUM_ORIGEN = 5m, DES_ORIGEN = "Liquidacion de propinas N° 5 del 01/12/2026 al 07/12/2026", DES_NOMBRE = "FLORES SILVA", DES_CARGO = "MOZO", VAL_IMPORTE = 45m }, new { TIPO_ORIGEN = "PROPINAS", NUM_ORIGEN = 5m, DES_ORIGEN = "Liquidacion de propinas N° 5 del 01/12/2026 al 07/12/2026", DES_NOMBRE = "RAMOS LOPEZ", DES_CARGO = "COCINERO", VAL_IMPORTE = 25m } }
                }
                : u.EndsWith("/comercial/pos/sesion") ? new { FLG_PERMITIDO = true, DES_CAJA = "CAJA UNO", COD_CAJA = "C1", DES_TURNO = "Diurno", FEC_TURNO = (DateTime?)new DateTime(2026, 11, 28), DES_NOMBRE_COMPLETO = "CAJERO UNO", FLG_CAJA_APERTURADA = false, VAL_SALDO_SUGERIDO = 150m }
                : u.Contains("/caja-bancos/") && !u.Contains("loadcombos") ? new[]
                {
                    new { NUM_OPERACION = 1m, COD_CLASE_OPERACION = "CAJAS", DES_TIPO_OPERACION = "Ingreso Z", FEC_OPERACION = (DateTime?)new DateTime(2026, 11, 28), COD_CAJA = "C1", DES_CAJA = "CAJA UNO", COD_BANCO = (string?)null, NUM_CUENTA_BANCARIA = (string?)null, NUM_OPERACION_BANCARIA = (decimal?)null, COD_MONEDA = "PEN",
                        DES_ENTIDAD = (string?)null, VAL_OPERACION = (decimal?)100m, FLG_POSITIVO = true, NUM_OPERACION_RELACIONADA = (decimal?)null, COD_ESTADO_ALIAS = "REG", DES_ESTADO = "Registrado", DES_BACKCOLOR = "#faf6ac", DES_FORECOLOR = "#144063" },
                    new { NUM_OPERACION = 2m, COD_CLASE_OPERACION = "CAJAS", DES_TIPO_OPERACION = "Pago Z", FEC_OPERACION = (DateTime?)new DateTime(2026, 11, 28), COD_CAJA = "C1", DES_CAJA = "CAJA UNO", COD_BANCO = (string?)null, NUM_CUENTA_BANCARIA = (string?)null, NUM_OPERACION_BANCARIA = (decimal?)null, COD_MONEDA = "PEN",
                        DES_ENTIDAD = (string?)"PROVEEDOR UNO", VAL_OPERACION = (decimal?)30m, FLG_POSITIVO = false, NUM_OPERACION_RELACIONADA = (decimal?)null, COD_ESTADO_ALIAS = "ANU", DES_ESTADO = "Anulado", DES_BACKCOLOR = "#cc0b0b", DES_FORECOLOR = "#f9e95b" },
                }
                : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    /// <summary>Reemplaza a AccionesBotones: dibuja los botones del menu (Anular, Modificar, Consultar en la fila; Aperturar y Nuevo en la cabecera) respetando el Filtro de la pantalla.</summary>
    class AccionesFalso : ComponentBase
    {
        public static bool SinMetodo;
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        [Parameter] public AccionesBotones.ZonaBotones Zona { get; set; }
        [Parameter] public EventCallback<BotonTreeviewItem> OnAccion { get; set; }
        [Parameter] public Func<BotonTreeviewItem, bool>? Filtro { get; set; }
        [Parameter] public object? Fila { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            var num = (Fila as CajaBancoOperacion)?.NUM_OPERACION.ToString("0") ?? "";
            var botones = Zona == AccionesBotones.ZonaBotones.Header
                ? new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "06", DES_BOTON_OPCION = SinMetodo ? "APERTURAR" : "Aperturar", DES_METODO = SinMetodo ? null : "Aperturar", FLG_ACCION_PUT = true } }
                : new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "05", DES_BOTON_OPCION = "Anular", DES_METODO = "Anular", FLG_ACCION_PUT = true },
                          new BotonTreeviewItem { COD_BOTON_OPCION = "02", DES_BOTON_OPCION = "Modificar", FLG_ACCION_PUT = true, FLG_ACCION_GET = true },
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

    class PieFalso : ComponentBase
    {
        [Parameter] public CrudModo Modo { get; set; }
        [Parameter] public bool Saving { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        { b.OpenElement(0, "button"); b.AddAttribute(1, "type", "submit"); b.AddAttribute(2, "data-accion", "confirmar"); b.AddContent(3, "Aceptar"); b.CloseElement(); }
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
        if (accionesFalsas) ComponentFactories.Add<AccionesBotones, AccionesFalso>(); else ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>(); ComponentFactories.AddStub<CrudDialogTitle>();
        ComponentFactories.Add<CrudDialogActions, PieFalso>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        return h;
    }

    static CajaBancoCombos Combos()
    {
        var h = new H();
        var r = h.GetType();
        return new CajaBancoCombos
        {
            TIPOS_OPERACION = new() { Tipo("ZI", true), Tipo("ZK", true, pago: true, fp: 1), Tipo("ZP", pago: true, fp: 1), Tipo("ZT", transf: true, cs: "BANCO", ts: "ZJ"), Tipo("ZC", transf: true, cs: "CAJAS", ts: "ZI"), Tipo("ZB", transf: true, cs: "BANCO", ts: "ZJ", entre: true), Tipo("ZN", transf: true, cs: "BANCO", ts: "ZJ") },
            MONEDAS = new() { new() { COD_MONEDA = "PEN", DES_MONEDA = "SOLES" }, new() { COD_MONEDA = "USD", DES_MONEDA = "DOLARES" } },
            FORMAS_PAGO = new() { new() { COD_FORMA_PAGO = 1, DES_FORMA_PAGO = "EFECTIVO" }, new() { COD_FORMA_PAGO = 2, DES_FORMA_PAGO = "CHEQUE" } },
            CAJAS = new() { new() { COD_CAJA = "C1", DES_CAJA = "CAJA UNO", FEC_APERTURA = new DateTime(2026, 11, 20), COD_TURNO = "T1", FLG_APERTURADA = true }, new() { COD_CAJA = "C2", DES_CAJA = "CAJA DOS" } },
            CUENTAS = new() { new() { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN", FLG_CUENTA_EMPRESA = true }, new() { COD_BANCO = "003", DES_BANCO = "BBVA", NUM_CUENTA_BANCARIA = "3434", COD_MONEDA = "PEN", FLG_CUENTA_EMPRESA = true }, new() { COD_BANCO = "004", DES_BANCO = "BIF", NUM_CUENTA_BANCARIA = "9999", COD_MONEDA = "USD", FLG_CUENTA_EMPRESA = true },
                new() { COD_BANCO = "005", DES_BANCO = "SCOTIA", NUM_CUENTA_BANCARIA = "7777", COD_MONEDA = "PEN" } },     // la 7777 no es de la empresa
            ESTADOS = new() { new() { COD_ESTADO_ALIAS = "REG", DES_ESTADO = "Registrado" } },
            TURNOS = new() { new() { COD_TURNO = "T1", DES_TURNO = "Diurno" } }
        };
    }

    IRenderedComponent<MudDialogProvider> Abre<TDlg>(DialogParameters p) where TDlg : IComponent
    {
        var prov = RenderComponent<MudDialogProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        prov.InvokeAsync(() => ds.ShowAsync<TDlg>("t", p));
        return prov;
    }

    IRenderedComponent<MudDialogProvider> AbreOperacion(string clase, CrudModo modo, CajaBancoOperacion? item = null)
    {
        var p = new DialogParameters { ["Clase"] = clase, ["Modo"] = modo, ["Combos"] = Combos() };
        if (item is not null) p["Item"] = item;
        var prov = Abre<CajaBancosOperacionDialog>(p);
        prov.WaitForState(() => prov.Markup.Contains("Tipo de operación"), TimeSpan.FromSeconds(5));
        return prov;
    }

    static AriaCombo<ComboboxItem> Combo(IRenderedComponent<MudDialogProvider> p, string etiqueta) => p.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == etiqueta).Instance;
    static bool Tiene(IRenderedComponent<MudDialogProvider> p, string etiqueta) => p.FindComponents<AriaCombo<ComboboxItem>>().Any(x => x.Instance.Label == etiqueta);
    static Task Elige(IRenderedComponent<MudDialogProvider> p, string etiqueta, string valor) => p.InvokeAsync(() => Combo(p, etiqueta).ValueChanged.InvokeAsync(valor));
    static MudNumericField<decimal?> Num(IRenderedComponent<MudDialogProvider> p, string etiqueta) => p.FindComponents<MudNumericField<decimal?>>().First(x => x.Instance.Label == etiqueta).Instance;
    static System.Text.Json.JsonElement Cuerpo(H h, int i = 0) => System.Text.Json.JsonDocument.Parse(h.Cuerpos[i]).RootElement;
    static System.Text.Json.JsonElement P(System.Text.Json.JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public void LaPantallaDeCaja_MuestraLasOperacionesConSigno_LasCajasYElEstado()
    {
        var h = Prepara();
        var c = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS").Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        Assert.Contains("+100.00", c.Markup); Assert.Contains("-30.00", c.Markup);
        Assert.Contains("PROVEEDOR UNO", c.Markup);
        Assert.Equal(2, c.FindAll("[data-caja]").Count);
        Assert.Contains("aperturada 20/11/2026", c.Find("[data-caja='C1']").TextContent); Assert.Contains("sin aperturar", c.Find("[data-caja='C2']").TextContent);
        var titulos = c.FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains(titulos, x => x.StartsWith("Caja")); Assert.DoesNotContain(titulos, x => x.StartsWith("Cuenta bancaria"));
        Assert.Equal(2, c.FindAll("[data-celda='estado']").Count);
        Assert.Contains(h.Gets, g => g.Contains("/caja-bancos/CAJAS?"));
        Assert.Contains(h.Gets, g => g.Contains("/caja-bancos/CAJAS/loadcombos"));
    }

    [Fact]
    public void LaPantallaDeBancos_PideLaClaseBANCO_YNoMuestraLasCajas()
    {
        var h = Prepara();
        var c = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "BANCO"));
        c.WaitForState(() => c.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-caja]"));
        Assert.Contains(c.FindAll("th").Select(x => x.TextContent.Trim()), x => x.StartsWith("Cuenta bancaria"));
        Assert.Contains(h.Gets, g => g.Contains("/caja-bancos/BANCO?")); Assert.DoesNotContain(h.Gets, g => g.Contains("/caja-bancos/CAJAS"));
    }

    [Fact]
    public void LasDosOpciones_SonPaginasDistintas_CadaUnaConSuClase()
    {
        var h = Prepara();
        var caja = RenderComponent<FinanzasMovimientosCaja>();
        caja.WaitForState(() => caja.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/caja-bancos/CAJAS?"));
        var rutaCaja = (Microsoft.AspNetCore.Components.RouteAttribute)Attribute.GetCustomAttribute(typeof(FinanzasMovimientosCaja), typeof(Microsoft.AspNetCore.Components.RouteAttribute))!;
        var rutaBanco = (Microsoft.AspNetCore.Components.RouteAttribute)Attribute.GetCustomAttribute(typeof(FinanzasTransaccionesBancarias), typeof(Microsoft.AspNetCore.Components.RouteAttribute))!;
        Assert.Equal("/finanzas/movimientos-caja", rutaCaja.Template); Assert.Equal("/finanzas/transacciones-bancarias", rutaBanco.Template);
        var h2 = new H();
        var banco = RenderComponent<FinanzasTransaccionesBancarias>();
        banco.WaitForState(() => banco.FindAll("th").Any(x => x.TextContent.Contains("Cuenta bancaria")), TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/caja-bancos/BANCO?"));
    }

    [Theory]
    [InlineData("Finanzas/FinanzasMovimientosCaja.razor", typeof(FinanzasMovimientosCaja))]
    [InlineData("Finanzas/FinanzasTransaccionesBancarias.razor", typeof(FinanzasTransaccionesBancarias))]
    [InlineData("/finanzas/movimientos-caja", typeof(FinanzasMovimientosCaja))]
    [InlineData("/finanzas/transacciones-bancarias", typeof(FinanzasTransaccionesBancarias))]
    public void ElFormularioDelMenu_ResuelveASuPantalla(string ruta, Type pantalla)
    {
        // es lo que el menu guarda en DES_FORMULARIO (script 218): si no resuelve, el menu dice "no corresponde a ninguna pantalla registrada"
        Assert.Equal(pantalla, WorkspaceRegistry.PorRuta(ruta)?.ComponentType);
    }

    [Fact]
    public async Task Ingreso_PideCajaEImporte_YGuardaSinDetalle()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        Assert.False(Tiene(prov, "Entidad a la que se paga (nombre o documento)"));
        await Elige(prov, "Tipo de operación", "ZI");
        Assert.True(Tiene(prov, "Caja")); Assert.False(Tiene(prov, "Cuenta bancaria")); Assert.Contains("Importe", prov.Markup); Assert.DoesNotContain("Comprobantes por pagar", prov.Markup);
        await Elige(prov, "Caja", "C1");
        await prov.InvokeAsync(() => Num(prov, "Importe").ValueChanged.InvokeAsync(100m));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("POST /api/v1/finanzas/caja-bancos/CAJAS", h.Llamadas[0]);
        var b = Cuerpo(h);
        Assert.Equal("ZI", P(b, "COD_TIPO_OPERACION").GetString()); Assert.Equal("C1", P(b, "COD_CAJA").GetString()); Assert.Equal(100m, P(b, "VAL_OPERACION").GetDecimal()); Assert.Equal("PEN", P(b, "COD_MONEDA").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, P(b, "DETALLE").ValueKind);
        Assert.Equal(new DateTime(2026, 11, 20), DateTime.Parse(P(b, "FEC_OPERACION").GetString()!).Date);      // la fecha de la apertura de la caja (no la de hoy)
    }

    [Fact]
    public async Task SinLoNecesario_NoSeGuarda()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        prov.Find("[data-accion='confirmar']").Click();                        // sin tipo
        await Elige(prov, "Tipo de operación", "ZI");
        prov.Find("[data-accion='confirmar']").Click();                        // sin caja ni importe
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public async Task Banco_PideCuentaYVoucher_YLaMonedaSigueALaCuenta()
    {
        var h = Prepara();
        var prov = AbreOperacion("BANCO", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZI");
        Assert.True(Tiene(prov, "Cuenta bancaria")); Assert.False(Tiene(prov, "Caja")); Assert.NotNull(prov.Find("[data-campo='voucher']"));
        await Elige(prov, "Cuenta bancaria", "002|1212");
        Assert.Equal("PEN", Combo(prov, "Moneda").Value);
        await prov.InvokeAsync(() => Num(prov, "Importe").ValueChanged.InvokeAsync(25m));
        prov.Find("[data-accion='confirmar']").Click();                        // sin voucher: no guarda
        Assert.Empty(h.Llamadas);
        await prov.InvokeAsync(() => Num(prov, "N° de operación bancaria").ValueChanged.InvokeAsync(555m));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("POST /api/v1/finanzas/caja-bancos/BANCO", h.Llamadas[0]);
        var b = Cuerpo(h);
        Assert.Equal("002", P(b, "COD_BANCO").GetString()); Assert.Equal("1212", P(b, "NUM_CUENTA_BANCARIA").GetString()); Assert.Equal(555m, P(b, "NUM_OPERACION_BANCARIA").GetDecimal()); Assert.Equal(System.Text.Json.JsonValueKind.Null, P(b, "COD_CAJA").ValueKind);
    }

    [Fact]
    public void Armar_UnaLineaDeLetraVaConSuNumeroYSinComprobante()
    {
        var m = new CajaBancoGuardarDto { FEC_OPERACION = DateTime.Today, COD_MONEDA = "PEN", COD_BANCO = "002", NUM_CUENTA_BANCARIA = "X", NUM_OPERACION_BANCARIA = 9, COD_ENTIDAD = 7 };
        var l = new List<CajaBancosLinea> { new() { NumRegistro = 1, Elegida = true, Importe = 30, CodFormaPago = 2 }, new() { NumLetra = 5, Elegida = true, Importe = 150, CodFormaPago = 1 }, new() { NumLetra = 6, Elegida = false, Importe = 9, CodFormaPago = 1 } };
        var d = CajaBancosReglas.Armar("BANCO", Tipo("P", pago: true), m, l).DETALLE!;
        Assert.Equal(2, d.Count);
        Assert.Equal(1m, d[0].NUM_REGISTRO_COMPROBANTES); Assert.Null(d[0].NUM_LETRA);
        Assert.Null(d[1].NUM_REGISTRO_COMPROBANTES); Assert.Equal(5m, d[1].NUM_LETRA); Assert.Equal(150m, d[1].VAL_OPERACION);
        Assert.Equal("L5", l[1].Clave); Assert.Equal("C1", l[0].Clave); Assert.True(l[1].EsLetra); Assert.False(l[0].EsLetra);
        Assert.NotEqual(new CajaBancosLinea { NumLetra = 5 }.Clave, new CajaBancosLinea { NumRegistro = 5 }.Clave);                  // letra 5 y comprobante 5 no se confunden
    }

    [Fact]
    public async Task PagoAEntidad_TraeLasLetrasPorPagarJuntoAlasFacturas_YEnviaLaLetraComoLetra()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZP");
        await Elige(prov, "Caja", "C1");
        await Elige(prov, "Entidad a la que se paga (nombre o documento)", "8");
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Contains("Documentos por pagar (facturas y letras)", prov.Markup); Assert.Contains("COBRO=false", h.Gets.Last(g => g.Contains("/por-pagar")));
        Assert.Equal("letra", prov.Find("[data-linea='5']").GetAttribute("data-tipo-linea")); Assert.Equal("comprobante", prov.Find("[data-linea='11']").GetAttribute("data-tipo-linea"));
        Assert.Contains("Letra L-5", prov.Find("[data-linea='5']").TextContent); Assert.Contains("400.00", prov.Find("[data-linea='5']").TextContent);
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().ElementAt(1).Instance.ValueChanged.InvokeAsync(true));
        Assert.Contains("Total: 400.00", prov.Find("[data-campo='total']").TextContent);                                       // propone el saldo de la letra
        await prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal>>().ElementAt(1).Instance.ValueChanged.InvokeAsync(150m));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var det = P(Cuerpo(h), "DETALLE"); Assert.Equal(1, det.GetArrayLength());
        Assert.Equal(5m, P(det[0], "NUM_LETRA").GetDecimal()); Assert.Equal(System.Text.Json.JsonValueKind.Null, P(det[0], "NUM_REGISTRO_COMPROBANTES").ValueKind); Assert.Equal(150m, P(det[0], "VAL_OPERACION").GetDecimal());
    }

    [Fact]
    public async Task CobroAEntidad_PideLasLetrasPorCobrar()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZK");
        await Elige(prov, "Caja", "C1");
        await Elige(prov, "Entidad a la que se paga (nombre o documento)", "8");
        prov.WaitForState(() => h.Gets.Any(g => g.Contains("/por-pagar")), TimeSpan.FromSeconds(5));
        Assert.Contains("COBRO=true", h.Gets.Last(g => g.Contains("/por-pagar")));
        Assert.Contains("Documentos por cobrar (facturas y letras)", prov.Markup); Assert.Contains("Importe a cobrar", prov.Markup);
    }

    [Fact]
    public async Task PagoAEntidad_ListaLosComprobantesPorPagar_YEnviaSoloLosElegidos()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZP");
        Assert.True(Tiene(prov, "Entidad a la que se paga (nombre o documento)")); Assert.DoesNotContain("data-campo=\"importe\"", prov.Markup);
        Assert.Contains("Elige la entidad para ver sus comprobantes", prov.Markup);
        await Elige(prov, "Caja", "C1");
        await Elige(prov, "Entidad a la que se paga (nombre o documento)", "7");
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/por-pagar?COD_ENTIDAD=7&COD_MONEDA=PEN&NUM_OPERACION=0"));
        Assert.Contains("76.40", prov.Markup); Assert.Contains("Total: 0.00", prov.Find("[data-campo='total']").TextContent);
        // sin elegir ninguno no se guarda
        prov.Find("[data-accion='confirmar']").Click(); Assert.Empty(h.Llamadas);
        // se elige el primero (por defecto por el total por pagar y la forma de pago del tipo) y se cambia el importe
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().First().Instance.ValueChanged.InvokeAsync(true));
        Assert.Contains("Total: 76.40", prov.Find("[data-campo='total']").TextContent);
        await prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal>>().First().Instance.ValueChanged.InvokeAsync(60m));
        Assert.Contains("Total: 60.00", prov.Find("[data-campo='total']").TextContent);
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h);
        Assert.Equal(7m, P(b, "COD_ENTIDAD").GetDecimal()); Assert.Equal(System.Text.Json.JsonValueKind.Null, P(b, "VAL_OPERACION").ValueKind);
        var det = P(b, "DETALLE"); Assert.Equal(1, det.GetArrayLength());
        Assert.Equal(11m, P(det[0], "NUM_REGISTRO_COMPROBANTES").GetDecimal()); Assert.Equal(60m, P(det[0], "VAL_OPERACION").GetDecimal()); Assert.Equal(1, P(det[0], "COD_FORMA_PAGO").GetInt32());
    }

    [Fact]
    public async Task UnImporteQueSuperaLoQueFalta_NoSeGuarda()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZP"); await Elige(prov, "Caja", "C1"); await Elige(prov, "Entidad a la que se paga (nombre o documento)", "7");
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 2, TimeSpan.FromSeconds(5));
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().First().Instance.ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal>>().First().Instance.ValueChanged.InvokeAsync(80m));
        prov.Find("[data-accion='confirmar']").Click();
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public async Task Transferencia_PideElDestinoDelOtroModulo_YAvisaDeLaContrapartida()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZT");
        Assert.True(Tiene(prov, "Cuenta destino")); Assert.False(Tiene(prov, "Caja destino")); Assert.Contains("contrapartida", prov.Find("[data-aviso='contrapartida']").TextContent);
        await Elige(prov, "Caja", "C1"); await prov.InvokeAsync(() => Num(prov, "Importe").ValueChanged.InvokeAsync(10m));
        prov.Find("[data-accion='confirmar']").Click(); Assert.Empty(h.Llamadas);                  // falta el destino
        await Elige(prov, "Cuenta destino", "003|3434");
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h);
        Assert.Equal("003", P(b, "COD_BANCO_DESTINO").GetString()); Assert.Equal("3434", P(b, "NUM_CUENTA_BANCARIA_DESTINO").GetString()); Assert.Equal(System.Text.Json.JsonValueKind.Null, P(b, "COD_CAJA_DESTINO").ValueKind);
    }

    [Fact]
    public async Task Modificar_CargaLaFicha_YLaGuardaConPutALaRutaDeSuNumero()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Update, new CajaBancoOperacion { NUM_OPERACION = 2, COD_ESTADO_ALIAS = "REG" });
        prov.WaitForState(() => Combo(prov, "Tipo de operación").Value == "ZP", TimeSpan.FromSeconds(5));
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.EndsWith("/caja-bancos/CAJAS/2")); Assert.Contains(h.Gets, g => g.Contains("NUM_OPERACION=2"));
        Assert.Contains("Total: 30.00", prov.Find("[data-campo='total']").TextContent);          // lo que ya pagaba la operacion queda elegido
        Assert.Equal("Registrado", prov.Find("[data-campo='estado']").TextContent.Trim());
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/CAJAS/2", h.Llamadas[0]);
        var det = P(Cuerpo(h), "DETALLE"); Assert.Equal(11m, P(det[0], "NUM_REGISTRO_COMPROBANTES").GetDecimal()); Assert.Equal(30m, P(det[0], "VAL_OPERACION").GetDecimal()); Assert.Equal(2, P(det[0], "COD_FORMA_PAGO").GetInt32());
    }

    [Fact]
    public void Consultar_MuestraElDetalleSinPedirLosPorPagar_YNoGuarda()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Read, new CajaBancoOperacion { NUM_OPERACION = 2, COD_ESTADO_ALIAS = "ANU" });
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 1, TimeSpan.FromSeconds(5));
        Assert.DoesNotContain(h.Gets, g => g.Contains("por-pagar"));
        Assert.True(Combo(prov, "Tipo de operación").Disabled);
        Assert.Contains("F001-1", prov.Markup); Assert.Contains("Comprobantes cancelados", prov.Markup);   // los comprobantes cancelados tambien van en el detalle inferior
        prov.Find("[data-accion='confirmar']").Click();
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void Consultar_MuestraElRepartoDeLaLiquidacionQueGeneroElMovimiento()
    {
        var h = Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Read, new CajaBancoOperacion { NUM_OPERACION = 2 });
        prov.WaitForState(() => prov.FindAll("[data-origen]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Contains("Liquidacion de propinas N° 5", prov.Find("[data-campo='origen-titulo']").TextContent);
        Assert.Contains("FLORES SILVA", prov.Find("[data-campo='tabla-origen']").TextContent);
        Assert.Contains("Total: 70.00", prov.Find("[data-campo='total-origen']").TextContent);
        Assert.Contains("RESTAURANTE MAYOLO I", prov.Find("[data-campo='sucursal']").TextContent);
        Assert.Contains("Registro N° 2", prov.Find("[data-campo='registro']").TextContent);
        Assert.Empty(prov.FindAll("[data-tab='detalle']")); Assert.True(prov.Markup.IndexOf("Observación") < prov.Markup.IndexOf("Liquidacion de propinas"));   // el detalle va en la parte inferior de la ficha, debajo de los datos
    }

    [Fact]
    public void Anular_PideLaJustificacion_YLlamaALaRutaDeLaClase()
    {
        var h = Prepara();
        var prov = Abre<CajaBancosAnularDialog>(new DialogParameters { ["Clase"] = "BANCO", ["NumOperacion"] = 9m });
        prov.WaitForState(() => prov.Markup.Contains("Justificación"), TimeSpan.FromSeconds(5));
        Assert.True(prov.Find("[data-campo='confirmar-anular']").HasAttribute("disabled"));
        prov.FindComponent<MudTextField<string>>().Find("textarea").Input("error de digitacion");
        prov.WaitForState(() => !prov.Find("[data-campo='confirmar-anular']").HasAttribute("disabled"), TimeSpan.FromSeconds(5));
        prov.Find("[data-campo='confirmar-anular']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/BANCO/9/anular", h.Llamadas[0]);
        Assert.Equal("error de digitacion", P(Cuerpo(h), "DES_JUSTIFICACION").GetString());
    }

    [Fact]
    public async Task Aperturar_SoloOfreceLasCajasSinAperturar_YEnviaFechaTurnoCajeroYSaldo()
    {
        var h = Prepara();
        var prov = Abre<CajaBancosCajaDialog>(new DialogParameters { ["Metodo"] = "Aperturar", ["Combos"] = Combos() });
        prov.WaitForState(() => prov.Markup.Contains("Fecha de apertura"), TimeSpan.FromSeconds(5));
        Assert.True(prov.Find("[data-campo='confirmar-caja']").HasAttribute("disabled"));
        Assert.Equal(new[] { "CAJA DOS" }, Combo(prov, "Caja").Items.Select(x => x.Texto).ToArray());
        await Elige(prov, "Caja", "C2"); await Elige(prov, "Turno", "T1");
        await prov.InvokeAsync(() => Combo(prov, "Cajero (nombre o documento)").SearchFunc!("PROV", CancellationToken.None));
        await Elige(prov, "Cajero (nombre o documento)", "7");
        await prov.InvokeAsync(() => Num(prov, "Saldo inicial (vacío: el saldo final de la última caja cerrada)").ValueChanged.InvokeAsync(50m));
        prov.WaitForState(() => !prov.Find("[data-campo='confirmar-caja']").HasAttribute("disabled"), TimeSpan.FromSeconds(5));
        prov.Find("[data-campo='confirmar-caja']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/cajas/C2/apertura", h.Llamadas[0]);
        var b = Cuerpo(h); Assert.Equal("T1", P(b, "COD_TURNO").GetString()); Assert.Equal(7m, P(b, "COD_ENTIDAD_CAJERO").GetDecimal()); Assert.Equal(50m, P(b, "VAL_SALDO_INICIAL").GetDecimal());
        Assert.Equal(DateTime.Today, DateTime.Parse(P(b, "FEC_CIERRE").GetString()!).Date);
    }

    [Fact]
    public async Task Cerrar_SoloOfreceLasCajasAperturadas()
    {
        var h = Prepara();
        var prov = Abre<CajaBancosCajaDialog>(new DialogParameters { ["Metodo"] = "Cerrar", ["Combos"] = Combos() });
        prov.WaitForState(() => prov.Markup.Contains("Caja aperturada"), TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { "CAJA UNO" }, Combo(prov, "Caja aperturada").Items.Select(x => x.Texto).ToArray());
        await Elige(prov, "Caja aperturada", "C1");
        prov.Find("[data-campo='confirmar-caja']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/cajas/C1/cierre", h.Llamadas[0]);
    }

    [Fact]
    public async Task Liquidar_OfreceLosCierresDeLaCajaElegida_Y_Envia_FechaYTurno()
    {
        var h = Prepara();
        var prov = Abre<CajaBancosCajaDialog>(new DialogParameters { ["Metodo"] = "Liquidar", ["Combos"] = Combos() });
        prov.WaitForState(() => prov.Markup.Contains("Cierre a liquidar"), TimeSpan.FromSeconds(5));
        await Elige(prov, "Caja", "C1");
        prov.WaitForState(() => Combo(prov, "Cierre a liquidar (fecha · turno)").Items.Count() == 2, TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.EndsWith("/cajas/C1/saldos"));
        Assert.Contains("27/11/2026", Combo(prov, "Cierre a liquidar (fecha · turno)").Items.First().Texto);
        Assert.True(prov.Find("[data-campo='confirmar-caja']").HasAttribute("disabled"));             // falta elegir el cierre
        await Elige(prov, "Cierre a liquidar (fecha · turno)", "2026-11-27|T1");
        prov.WaitForState(() => !prov.Find("[data-campo='confirmar-caja']").HasAttribute("disabled"), TimeSpan.FromSeconds(5));
        prov.Find("[data-campo='confirmar-caja']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/cajas/C1/liquidacion", h.Llamadas[0]);
        var b = Cuerpo(h); Assert.Equal("T1", P(b, "COD_TURNO").GetString()); Assert.Equal(new DateTime(2026, 11, 27), DateTime.Parse(P(b, "FEC_CIERRE").GetString()!).Date);
    }

    [Fact]
    public void EnLaFila_AnularYModificarSoloSeOfrecenEnRegistrado_YAnularAbreSuDialogo()
    {
        var h = Prepara(accionesFalsas: true);
        var c = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS"));
        var prov = RenderComponent<MudDialogProvider>();
        c.WaitForState(() => c.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        Assert.NotEmpty(c.FindAll("[data-boton='Anular-1']")); Assert.NotEmpty(c.FindAll("[data-boton='Modificar-1']")); Assert.NotEmpty(c.FindAll("[data-boton='Consultar-1']"));
        Assert.Empty(c.FindAll("[data-boton='Anular-2']")); Assert.Empty(c.FindAll("[data-boton='Modificar-2']")); Assert.NotEmpty(c.FindAll("[data-boton='Consultar-2']"));       // la 2 esta anulada
        c.Find("[data-boton='Anular-1']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Justificación"), TimeSpan.FromSeconds(5));
        prov.FindComponent<MudTextField<string>>().Find("textarea").Input("motivo");
        prov.WaitForState(() => !prov.Find("[data-campo='confirmar-anular']").HasAttribute("disabled"), TimeSpan.FromSeconds(5));
        prov.Find("[data-campo='confirmar-anular']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/caja-bancos/CAJAS/1/anular", h.Llamadas[0]);
    }

    [Fact]
    public void LosBotonesDeCajaDeLaCabecera_SoloFuncionanEnLaPantallaDeCaja()
    {
        Prepara(accionesFalsas: true);
        var banco = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "BANCO"));
        var provB = RenderComponent<MudDialogProvider>();
        banco.WaitForState(() => banco.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        banco.Find("[data-boton='Aperturar-']").Click();
        Assert.DoesNotContain("Fecha de apertura", provB.Markup);
    }

    [Fact]
    public void LaFichaSeAbreEnSuPropiaPestana_YLasTransaccionesQuedanEnLaPrimera()
    {
        Prepara(accionesFalsas: true);
        var caja = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS"));
        caja.WaitForState(() => caja.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        Assert.Contains("Transacciones de caja", caja.Markup); Assert.Empty(caja.FindAll("[data-panel='operacion-pestana']"));
        caja.Find("[data-boton='Consultar-1']").Click();
        caja.WaitForState(() => caja.FindAll("[data-panel='operacion-pestana']").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Contains("Consultar · N°", caja.Find("[data-titulo='operacion-pestana']").TextContent);
    }

    [Fact]
    public void LasCajasSoloSeUsanPorProgramacion_SinProgramacionSaleElMotivoYNoHayOperaciones()
    {
        var h = Prepara(accionesFalsas: true); h.SinProgramacion = true;
        var caja = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS"));
        caja.WaitForState(() => caja.FindAll("[data-aviso='sin-acceso']").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Contains("No estas programado", caja.Find("[data-aviso='sin-acceso']").TextContent); Assert.DoesNotContain("Ingreso Z", caja.Markup);
    }

    [Fact]
    public void LosBotonesDeFlujoSeReconocenPorSuNombreSiElMenuNoTraeDesMetodo()
    {
        Prepara(accionesFalsas: true); AccionesFalso.SinMetodo = true;
        try
        {
            var caja = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS"));
            var prov = RenderComponent<MudDialogProvider>();
            caja.WaitForState(() => caja.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
            caja.Find("[data-boton='APERTURAR-']").Click();
            prov.WaitForState(() => prov.Markup.Contains("Apertura de caja"), TimeSpan.FromSeconds(5));
        }
        finally { AccionesFalso.SinMetodo = false; }
    }

    [Fact]
    public void LaCabeceraDeCaja_AbreElDialogoDeApertura()
    {
        Prepara(accionesFalsas: true);
        var caja = RenderComponent<CajaBancosPagina>(p => p.Add(x => x.Clase, "CAJAS"));
        var prov = RenderComponent<MudDialogProvider>();
        caja.WaitForState(() => caja.Markup.Contains("Ingreso Z"), TimeSpan.FromSeconds(5));
        caja.Find("[data-boton='Aperturar-']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Apertura de caja") && prov.Markup.Contains("CAJA UNO"), TimeSpan.FromSeconds(5));   // la apertura es la del POS: caja, turno y fecha de la programacion
        Assert.Contains("150", prov.Markup); Assert.Contains("CAJERO UNO", prov.Markup);
    }

    [Fact]
    public async Task EnBanco_LaMonedaSigueALaCuenta_YEnCajaSeElige()
    {
        Prepara();
        var banco = AbreOperacion("BANCO", CrudModo.Create);
        await Elige(banco, "Tipo de operación", "ZI");
        Assert.True(Combo(banco, "Moneda").Disabled);
        var caja = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(caja, "Tipo de operación", "ZI");
        Assert.False(Combo(caja, "Moneda").Disabled);
    }

    [Fact]
    public async Task AlMarcarUnComprobante_SuImporteVuelveAlTotalPorPagarSiEstabaEnCero()
    {
        Prepara();
        var prov = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(prov, "Tipo de operación", "ZP"); await Elige(prov, "Entidad a la que se paga (nombre o documento)", "7");
        prov.WaitForState(() => prov.FindAll("[data-linea]").Count == 2, TimeSpan.FromSeconds(5));
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().First().Instance.ValueChanged.InvokeAsync(true));
        await prov.InvokeAsync(() => prov.FindComponents<MudNumericField<decimal>>().First().Instance.ValueChanged.InvokeAsync(0m));
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().First().Instance.ValueChanged.InvokeAsync(false));
        await prov.InvokeAsync(() => prov.FindComponents<MudCheckBox<bool>>().First().Instance.ValueChanged.InvokeAsync(true));
        Assert.Contains("Total: 76.40", prov.Find("[data-campo='total']").TextContent);
    }

    [Fact]
    public async Task ElDestino_NoOfreceElOrigenNiOtraMoneda()
    {
        Prepara();
        var caja = AbreOperacion("CAJAS", CrudModo.Create);
        await Elige(caja, "Tipo de operación", "ZC"); await Elige(caja, "Caja", "C1");
        Assert.Equal(new[] { "CAJA DOS · sin aperturar" }, Combo(caja, "Caja destino").Items.Select(x => x.Texto).ToArray());          // no se ofrece la misma caja
        var banco = AbreOperacion("BANCO", CrudModo.Create);
        await Elige(banco, "Tipo de operación", "ZB"); await Elige(banco, "Cuenta bancaria", "002|1212");
        Assert.Equal(new[] { "003|3434" }, Combo(banco, "Cuenta destino").Items.Select(x => x.Id).ToArray());                          // ni la misma cuenta, ni la de otra moneda, ni una que no es de la empresa (7777)
        Assert.Contains("005|7777", Combo(banco, "Cuenta bancaria").Items.Select(x => x.Id));                                                   // el ORIGEN si ofrece todas las cuentas
        var libre = AbreOperacion("BANCO", CrudModo.Create);
        await Elige(libre, "Tipo de operación", "ZN"); await Elige(libre, "Cuenta bancaria", "002|1212");
        Assert.Equal(new[] { "003|3434", "005|7777" }, Combo(libre, "Cuenta destino").Items.Select(x => x.Id).ToArray());                   // sin "entre cuentas de la empresa" el destino puede ser cualquier cuenta
    }
}
