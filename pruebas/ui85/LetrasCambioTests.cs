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

/// <summary>Letras de cambio por cobrar y por pagar: reglas de pantalla, lista, ficha (girar, modificar, consultar) y movimientos.</summary>
public class LetrasCambioTests : TestContext
{
    // ── reglas puras ──
    static LetraCombos Combos() => new()
    {
        TIPOS = new() { new() { COD_TIPO_OPERACION = "LCCLI", DES_TIPO_OPERACION = "Letras de clientes", COD_TIPO_OPERACION_BANCO = "LTCBR" } },
        TIPOS_LETRA = new() { new() { COD_TIPO_LETRA = "PLZ", DES_TIPO_LETRA = "A plazo fijo" }, new() { COD_TIPO_LETRA = "VIS", DES_TIPO_LETRA = "A la vista", FLG_A_LA_VISTA = true } },
        MONEDAS = new() { new() { COD_MONEDA = "PEN", DES_MONEDA = "SOLES" }, new() { COD_MONEDA = "USD", DES_MONEDA = "DOLARES" } },
        CUENTAS = new() { new() { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "1212", COD_MONEDA = "PEN" }, new() { COD_BANCO = "002", DES_BANCO = "BCP", NUM_CUENTA_BANCARIA = "9999", COD_MONEDA = "USD" } },
        TIPOS_BANCO = new()
        {
            new() { COD_TIPO_OPERACION = "LTCBR", DES_TIPO_OPERACION = "Cobro de letra", FLG_INGRESO = true }, new() { COD_TIPO_OPERACION = "LTDSC", DES_TIPO_OPERACION = "Abono por descuento", FLG_INGRESO = true },
            new() { COD_TIPO_OPERACION = "LTDEV", DES_TIPO_OPERACION = "Devolución de letra", FLG_INGRESO = false }, new() { COD_TIPO_OPERACION = "LTPGO", DES_TIPO_OPERACION = "Pago de letra", FLG_INGRESO = false }
        },
        ESTADOS = new[] { ("GIR", "Girada"), ("ACE", "Aceptada (en cartera)"), ("COB", "En cobranza"), ("DSC", "En descuento"), ("GAR", "En garantia"), ("END", "Endosada"), ("DEV", "Devuelta (impaga)"), ("PRT", "Protestada"), ("REN", "Renovada"), ("PAG", "Pagada"), ("ANU", "Anulada") }
            .Select(e => new LetraEstadoItem { COD_ESTADO = Num(e.Item1), COD_ESTADO_ALIAS = e.Item1, DES_ESTADO = e.Item2 }).ToList(),
        TRANSICIONES = new[] { ("ACE", "GIR"), ("COB", "ACE"), ("DSC", "ACE"), ("END", "ACE"), ("PAG", "ACE"), ("PAG", "COB"), ("PAG", "DSC"), ("PAG", "END"), ("PAG", "DEV"), ("PAG", "PRT"), ("DEV", "DSC"),
                         ("PRT", "ACE"), ("PRT", "COB"), ("PRT", "DEV"), ("REN", "ACE"), ("REN", "PRT"), ("ANU", "GIR"), ("ANU", "ACE") }
            .Select(t => new LetraTransicion { COD_ACCION = t.Item1, COD_ESTADO_ORIGEN = t.Item2, COD_ESTADO_DESTINO = t.Item1 }).ToList()
    };

    [Fact]
    public void AccionDeMetodo_CadaBotonDeFlujoTieneSuAccion()
    {
        var esperado = new Dictionary<string, string> { ["Aceptar"] = "ACE", ["Cobranza"] = "COB", ["Descontar"] = "DSC", ["Garantia"] = "GAR", ["LiberarGarantia"] = "LIB", ["Endosar"] = "END", ["Pagar"] = "PAG", ["Devolver"] = "DEV", ["Protestar"] = "PRT", ["Renovar"] = "REN", ["Anular"] = "ANU" };
        foreach (var (m, a) in esperado) { Assert.Equal(a, LetrasCambioReglas.AccionDeMetodo(m)); Assert.True(LetrasCambioReglas.EsDeFlujo(m)); }
        Assert.Equal("ACE", LetrasCambioReglas.AccionDeMetodo(" Aceptar "));
        Assert.Null(LetrasCambioReglas.AccionDeMetodo("Movimiento")); Assert.Null(LetrasCambioReglas.AccionDeMetodo(null)); Assert.Null(LetrasCambioReglas.AccionDeMetodo("aceptar")); Assert.False(LetrasCambioReglas.EsDeFlujo(""));
    }

    [Fact]
    public void Motivo_DeshabilitaElBotonQueElEstadoNoAdmite_ConLasTransicionesDeLaBase()
    {
        var c = Combos();
        Assert.Null(LetrasCambioReglas.Motivo("Aceptar", "GIR", c)); Assert.Null(LetrasCambioReglas.Motivo("Anular", "GIR", c)); Assert.Null(LetrasCambioReglas.Motivo("Cobranza", "ACE", c));
        Assert.Null(LetrasCambioReglas.Motivo("Pagar", "dev", c)); Assert.Null(LetrasCambioReglas.Motivo("Renovar", "PRT", c)); Assert.Null(LetrasCambioReglas.Motivo("Devolver", "DSC", c));
        Assert.Null(LetrasCambioReglas.Motivo("Aceptar", null, c));                                                       // sin estado: letra nueva (GIR)
        Assert.Contains("no se puede registrar", LetrasCambioReglas.Motivo("Cobranza", "GIR", c)!); Assert.Contains("Girada", LetrasCambioReglas.Motivo("Cobranza", "GIR", c)!); Assert.Contains("cobranza", LetrasCambioReglas.Motivo("Cobranza", "GIR", c)!);
        Assert.Contains("ya no tiene movimientos", LetrasCambioReglas.Motivo("Pagar", "PAG", c)!); Assert.Contains("anulada", LetrasCambioReglas.Motivo("Aceptar", "ANU", c)!); Assert.Contains("renovada", LetrasCambioReglas.Motivo("Anular", "REN", c)!);
        Assert.Contains("En descuento", LetrasCambioReglas.Motivo("Protestar", "DSC", c)!);
        Assert.Null(LetrasCambioReglas.Motivo("Modificar", "PAG", c)); Assert.Null(LetrasCambioReglas.Motivo(null, "PAG", c));                // lo que no es de flujo no se deshabilita
        Assert.Equal(new[] { "ACE", "ANU" }, new[] { "Aceptar", "Cobranza", "Anular", "Pagar" }.Where(m => LetrasCambioReglas.Motivo(m, "GIR", c) is null).Select(m => LetrasCambioReglas.AccionDeMetodo(m)!).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void TiposBanco_DescuentoEntra_DevolucionSale_YElResto_SegunLaClase()
    {
        var c = Combos();
        Assert.Equal(new[] { "LTCBR", "LTDSC" }, LetrasCambioReglas.TiposBanco("DSC", "LPCOB", c).Select(t => t.COD_TIPO_OPERACION).ToArray());
        Assert.Equal(new[] { "LTDEV", "LTPGO" }, LetrasCambioReglas.TiposBanco("DEV", "LPCOB", c).Select(t => t.COD_TIPO_OPERACION).ToArray());
        Assert.Equal(new[] { "LTCBR", "LTDSC" }, LetrasCambioReglas.TiposBanco("PAG", "LPCOB", c).Select(t => t.COD_TIPO_OPERACION).ToArray());     // cobrar entra
        Assert.Equal(new[] { "LTDEV", "LTPGO" }, LetrasCambioReglas.TiposBanco("PAG", "LPPAG", c).Select(t => t.COD_TIPO_OPERACION).ToArray());     // pagar sale
    }

    [Fact]
    public void Anexar_NoPermiteCeroNiMasQueLoDisponibleNiQueElNominal()
    {
        Assert.Null(LetrasCambioReglas.FaltaAnexar(300, 300, 700, 1000));                                                  // justo el nominal
        Assert.Equal("El importe a canjear debe ser mayor a cero.", LetrasCambioReglas.FaltaAnexar(0, 300, 0, 1000)); Assert.NotNull(LetrasCambioReglas.FaltaAnexar(-1, 300, 0, 1000));
        Assert.Equal("El importe supera lo que le queda disponible a la factura.", LetrasCambioReglas.FaltaAnexar(301, 300, 0, 1000)); Assert.Null(LetrasCambioReglas.FaltaAnexar(300, 300, 0, 1000));
        Assert.Equal("Lo canjeado supera el valor nominal de la letra.", LetrasCambioReglas.FaltaAnexar(301, 400, 700, 1000));
    }

    [Fact]
    public void AceptaFacturas_SoloGiradaYAceptada()
    {
        Assert.True(LetrasCambioReglas.AceptaFacturas("GIR")); Assert.True(LetrasCambioReglas.AceptaFacturas("ace"));
        foreach (var e in new[] { "COB", "DSC", "GAR", "END", "DEV", "PRT", "REN", "PAG", "ANU", "", null }) Assert.False(LetrasCambioReglas.AceptaFacturas(e));
    }

    [Fact]
    public void Pide_SegunLaAccionYElEstado()
    {
        Assert.Equal(new LetraPide(false, false, false, false, false, false, false, false, false), LetrasCambioReglas.Pide("ACE", "GIR"));
        Assert.Equal(new LetraPide(true, false, false, false, false, false, false, false, false), LetrasCambioReglas.Pide("COB", "ACE"));
        Assert.Equal(new LetraPide(true, true, false, true, true, true, false, false, false), LetrasCambioReglas.Pide("DSC", "ACE"));
        Assert.Equal(new LetraPide(true, true, true, false, false, false, false, false, false), LetrasCambioReglas.Pide("PAG", "COB"));
        Assert.Equal(new LetraPide(false, false, false, false, false, false, false, false, false), LetrasCambioReglas.Pide("PAG", "DSC"));      // la paga el aceptante a su banco: no entra plata
        Assert.Equal(new LetraPide(false, false, false, false, false, false, false, false, false), LetrasCambioReglas.Pide("PAG", "END"));
        Assert.True(LetrasCambioReglas.Pide("PAG", "PRT").Voucher); Assert.True(LetrasCambioReglas.Pide("PAG", "DEV").Importe);
        Assert.Equal(new LetraPide(true, true, false, false, true, false, false, false, false), LetrasCambioReglas.Pide("DEV", "DSC"));
        Assert.Equal(new LetraPide(false, false, false, false, true, false, false, false, false), LetrasCambioReglas.Pide("PRT", "ACE"));
        Assert.True(LetrasCambioReglas.Pide("END", "ACE").Endosatario); Assert.True(LetrasCambioReglas.Pide("ANU", "GIR").Justificacion);
        var r = LetrasCambioReglas.Pide("REN", "PRT"); Assert.True(r.Renovacion && r.Intereses && r.Comision && !r.Cuenta);
        Assert.True(LetrasCambioReglas.MueveBanco("DSC", "ACE")); Assert.False(LetrasCambioReglas.MueveBanco("PAG", "DSC")); Assert.False(LetrasCambioReglas.MueveBanco("COB", "ACE"));
    }

    static LetraMovimientoDto Mov(Action<LetraMovimientoDto>? f = null) { var d = new LetraMovimientoDto { COD_ACCION = "X", FEC_MOVIMIENTO = new DateTime(2026, 12, 1) }; f?.Invoke(d); return d; }

    [Fact]
    public void FaltaMovimiento_DiceLoPrimeroQueFalta()
    {
        var v = new DateTime(2026, 11, 1);
        Assert.Equal("Indica la fecha del movimiento.", LetrasCambioReglas.Falta("ACE", "GIR", 100, v, Mov(d => d.FEC_MOVIMIENTO = null)));
        Assert.Null(LetrasCambioReglas.Falta("ACE", "GIR", 100, v, Mov()));
        Assert.Equal("Elige la cuenta bancaria.", LetrasCambioReglas.Falta("COB", "ACE", 100, v, Mov()));
        Assert.Null(LetrasCambioReglas.Falta("COB", "ACE", 100, v, Mov(d => { d.COD_BANCO = "002"; d.NUM_CUENTA_BANCARIA = "1212"; })));
        var cta = Mov(d => { d.COD_BANCO = "002"; d.NUM_CUENTA_BANCARIA = "1212"; });
        Assert.Contains("voucher", LetrasCambioReglas.Falta("PAG", "COB", 100, v, cta));                                    // pagar: el tipo de banco es opcional (usa el de la letra)
        cta.NUM_OPERACION_BANCARIA = 5;
        Assert.Contains("importe", LetrasCambioReglas.Falta("PAG", "COB", 100, v, cta));
        cta.VAL_IMPORTE = 101; Assert.Contains("supera el saldo", LetrasCambioReglas.Falta("PAG", "COB", 100, v, cta));
        cta.VAL_IMPORTE = 100; Assert.Null(LetrasCambioReglas.Falta("PAG", "COB", 100, v, cta));
        Assert.Null(LetrasCambioReglas.Falta("PAG", "DSC", 100, v, Mov()));                                                       // pagar una descontada no pide nada mas
        var dsc = Mov(d => { d.COD_BANCO = "002"; d.NUM_CUENTA_BANCARIA = "1212"; d.NUM_OPERACION_BANCARIA = 7; d.VAL_INTERESES = 60; d.VAL_COMISION = 40; });
        Assert.Equal("Elige el tipo de operación de Caja y Bancos.", LetrasCambioReglas.Falta("DSC", "ACE", 100, v, dsc));       // descontar y devolver exigen el tipo de banco
        dsc.COD_TIPO_OPERACION_BANCO = "LTDSC";
        Assert.Contains("neto", LetrasCambioReglas.Falta("DSC", "ACE", 100, v, dsc));
        dsc.VAL_COMISION = 39; Assert.Null(LetrasCambioReglas.Falta("DSC", "ACE", 100, v, dsc));
        var dev = Mov(d => { d.COD_BANCO = "002"; d.NUM_CUENTA_BANCARIA = "1212"; d.NUM_OPERACION_BANCARIA = 8; });
        Assert.Equal("Elige el tipo de operación de Caja y Bancos.", LetrasCambioReglas.Falta("DEV", "DSC", 100, v, dev)); dev.COD_TIPO_OPERACION_BANCO = "LTDEV"; Assert.Null(LetrasCambioReglas.Falta("DEV", "DSC", 100, v, dev));
        Assert.Equal(94m, LetrasCambioReglas.Neto(100, 5, 1, null));
        Assert.Contains("vencida", LetrasCambioReglas.Falta("PRT", "ACE", 100, new DateTime(2026, 12, 1), Mov()));               // el mismo dia del vencimiento no
        Assert.Null(LetrasCambioReglas.Falta("PRT", "ACE", 100, new DateTime(2026, 11, 30), Mov()));
        Assert.Contains("endosa", LetrasCambioReglas.Falta("END", "ACE", 100, v, Mov()));
        Assert.Null(LetrasCambioReglas.Falta("END", "ACE", 100, v, Mov(d => d.COD_ENTIDAD_ENDOSATARIO = 9)));
        Assert.Contains("letra nueva", LetrasCambioReglas.Falta("REN", "ACE", 100, v, Mov()));
        Assert.Contains("posterior", LetrasCambioReglas.Falta("REN", "ACE", 100, v, Mov(d => { d.NUM_LETRA_CAMBIO_NUEVA = "R"; d.FEC_VENCIMIENTO_NUEVO = new DateTime(2026, 12, 1); })));
        Assert.Null(LetrasCambioReglas.Falta("REN", "ACE", 100, v, Mov(d => { d.NUM_LETRA_CAMBIO_NUEVA = "R"; d.FEC_VENCIMIENTO_NUEVO = new DateTime(2026, 12, 2); })));
        Assert.Contains("justificación", LetrasCambioReglas.Falta("ANU", "GIR", 100, v, Mov()));
        Assert.Null(LetrasCambioReglas.Falta("ANU", "GIR", 100, v, Mov(d => d.DES_OBSERVACION = "error")));
    }

    static LetraGuardarDto Giro(Action<LetraGuardarDto>? f = null)
    {
        var d = new LetraGuardarDto { COD_TIPO_OPERACION = "LCCLI", COD_TIPO_LETRA = "PLZ", NUM_LETRA_CAMBIO = "L-1", COD_ENTIDAD = 7, FEC_EMISION = new DateTime(2026, 11, 1), FEC_VENCIMIENTO = new DateTime(2026, 12, 1), COD_MONEDA = "PEN", VAL_NOMINAL = 1000 };
        f?.Invoke(d); return d;
    }

    [Fact]
    public void FaltaGiro_DiceLoPrimeroQueFalta()
    {
        Assert.Null(LetrasCambioReglas.Falta(Giro(), false));
        Assert.Equal("Elige el tipo de operación de la letra.", LetrasCambioReglas.Falta(Giro(d => d.COD_TIPO_OPERACION = ""), false));
        Assert.Equal("Elige el tipo de letra.", LetrasCambioReglas.Falta(Giro(d => d.COD_TIPO_LETRA = " "), false));
        Assert.Equal("Indica el número de la letra.", LetrasCambioReglas.Falta(Giro(d => d.NUM_LETRA_CAMBIO = " "), false));
        Assert.Equal("Elige el cliente o proveedor.", LetrasCambioReglas.Falta(Giro(d => d.COD_ENTIDAD = null), false));
        Assert.Equal("Elige el cliente o proveedor.", LetrasCambioReglas.Falta(Giro(d => d.COD_ENTIDAD = 0), false));
        Assert.Equal("Indica la fecha de emisión.", LetrasCambioReglas.Falta(Giro(d => d.FEC_EMISION = null), false));
        Assert.Equal("Indica la fecha de vencimiento.", LetrasCambioReglas.Falta(Giro(d => d.FEC_VENCIMIENTO = null), false));
        Assert.Equal("El vencimiento no puede ser anterior a la emisión.", LetrasCambioReglas.Falta(Giro(d => d.FEC_VENCIMIENTO = new DateTime(2026, 10, 1)), false));
        Assert.Null(LetrasCambioReglas.Falta(Giro(d => d.FEC_VENCIMIENTO = d.FEC_EMISION), false));                                  // el mismo dia vale
        Assert.Null(LetrasCambioReglas.Falta(Giro(d => d.FEC_VENCIMIENTO = null), true));                                              // a la vista el vencimiento lo pone la base
        Assert.Null(LetrasCambioReglas.Falta(Giro(d => d.FEC_VENCIMIENTO = new DateTime(2026, 10, 1)), true));
        Assert.Equal("Elige la moneda.", LetrasCambioReglas.Falta(Giro(d => d.COD_MONEDA = ""), false));
        Assert.Equal("El valor nominal debe ser mayor a cero.", LetrasCambioReglas.Falta(Giro(d => d.VAL_NOMINAL = 0), false));
    }

    [Fact]
    public void Botones_ModificarSoloEnGirada()
    {
        Assert.True(LetrasCambioReglas.BotonAplica(true, "GIR")); Assert.True(LetrasCambioReglas.BotonAplica(true, null)); Assert.False(LetrasCambioReglas.BotonAplica(true, "ACE"));
        Assert.True(LetrasCambioReglas.BotonAplica(false, "PAG"));
        Assert.True(LetrasCambioReglas.EsFinal("pag")); Assert.False(LetrasCambioReglas.EsFinal("DEV"));
        Assert.Equal("Aceptada (en cartera)", LetrasCambioReglas.TextoEstado("ACE")); Assert.Equal("Devuelta (impaga)", LetrasCambioReglas.TextoEstado("dev")); Assert.Equal("Envío a cobranza", LetrasCambioReglas.TextoAccion("COB"));
        Assert.Equal(Color.Success, LetrasCambioReglas.ColorEstado("PAG")); Assert.Equal(Color.Error, LetrasCambioReglas.ColorEstado("PRT")); Assert.Equal("Letras por Pagar", LetrasCambioReglas.Titulo("LPPAG")); Assert.Equal("Letras por Cobrar", LetrasCambioReglas.Titulo("LPCOB"));
    }

    // ── pantallas ──
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(), Cuerpos = new(), Gets = new();
        public List<LetraLista> Lista = new();
        public LetraFicha Ficha = new();
        public LetraFicha? FichaTras;                                   // lo que devuelve anexar o quitar
        public List<LetraComprobante> Disponibles = new();
        public HttpStatusCode PutStatus = HttpStatusCode.OK;
        public bool SinTipos;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get)
            {
                Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct));
                if (PutStatus != HttpStatusCode.OK) return new HttpResponseMessage(PutStatus) { Content = JsonContent.Create(new { Success = false, Message = "No se puede." }) };
                object data = r.Method == HttpMethod.Post ? new LetraGuardarResultado { NUM_LETRA = 1 }
                    : u.EndsWith("/movimiento") ? new LetraMovimientoResultado { NUM_MOVIMIENTO = 1, COD_ESTADO = 2, COD_ESTADO_ALIAS = "ACE" }
                    : u.Contains("/documentos") ? (FichaTras ?? Ficha) : new LetraGuardarResultado { NUM_LETRA = 1 };
                return new HttpResponseMessage(r.Method == HttpMethod.Post ? HttpStatusCode.Created : HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
            }
            Gets.Add(u);
            if (u.Contains("/loadcombos") && SinTipos) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = "La clase de operacion no tiene tipos de operacion de letra: crealos en Clases y Tipos de Operaciones." }) };
            object d = u.Contains("/loadcombos") ? Combos()
                : u.Contains("/documentos-disponibles") ? Disponibles
                : u.Contains("/buscar-entidades") ? new[] { new CajaBancoBusqueda { Id = "7", Texto = "CLIENTE UNO - 20123456789" } }
                : System.Text.RegularExpressions.Regex.IsMatch(u, @"/letras-cambio/[A-Za-z0-9]+/\d+$") ? Ficha
                : Lista;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
    }

    /// <summary>Los botones del menu: Nuevo (encabezado), Modificar y Consultar (fila) y los de flujo del documento (zona Dialog), deshabilitados con su motivo.</summary>
    class AccionesLetras : ComponentBase
    {
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        [Parameter] public AccionesBotones.ZonaBotones Zona { get; set; }
        [Parameter] public EventCallback<BotonTreeviewItem> OnAccion { get; set; }
        [Parameter] public Func<BotonTreeviewItem, bool>? Filtro { get; set; }
        [Parameter] public Func<BotonTreeviewItem, string?>? MotivoDeshabilitar { get; set; }
        [Parameter] public object? Fila { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            var num = (Fila as LetraLista)?.NUM_LETRA.ToString("0") ?? (Fila as LetraCabecera)?.NUM_LETRA.ToString("0") ?? "";
            BotonTreeviewItem F(string cod, string des, string metodo) => new() { COD_BOTON_OPCION = cod, DES_BOTON_OPCION = des, DES_METODO = metodo, FLG_ACCION_PUT = true, FLG_DIALOG = true };
            var botones = Zona switch
            {
                AccionesBotones.ZonaBotones.Header => new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "01", DES_BOTON_OPCION = "Nuevo", FLG_ACCION_POST = true } },
                AccionesBotones.ZonaBotones.Dialog => new[] { F("10", "Aceptar", "Aceptar"), F("11", "Cobranza", "Cobranza"), F("12", "Descontar", "Descontar"), F("14", "Endosar", "Endosar"), F("16", "Cobrar", "Pagar"), F("17", "Devolver", "Devolver"), F("19", "Renovar", "Renovar"), F("20", "Anular", "Anular") },
                _ => new[] { new BotonTreeviewItem { COD_BOTON_OPCION = "02", DES_BOTON_OPCION = "Modificar", FLG_ACCION_PUT = true, FLG_ACCION_GET = true },
                             new BotonTreeviewItem { COD_BOTON_OPCION = "04", DES_BOTON_OPCION = "Consultar", FLG_ACCION_GET = true } }
            };
            var i = 0;
            foreach (var bt in botones)
            {
                if (Filtro is not null && !Filtro(bt)) continue;
                var boton = bt; var motivo = MotivoDeshabilitar?.Invoke(boton);
                b.OpenElement(i++, "button"); b.AddAttribute(i++, "type", "button"); b.AddAttribute(i++, "data-boton", $"{(boton.DES_METODO ?? boton.DES_BOTON_OPCION)}-{num}");
                if (motivo is not null) { b.AddAttribute(i++, "disabled", true); b.AddAttribute(i++, "title", motivo); }
                b.AddAttribute(i++, "onclick", EventCallback.Factory.Create(this, () => OnAccion.InvokeAsync(boton))); b.AddContent(i++, boton.DES_BOTON_OPCION); b.CloseElement();
            }
        }
    }

    H Prepara(bool acciones = true)
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<ShortcutService>(); Services.AddScoped<LimitesService>();
        if (acciones) ComponentFactories.Add<AccionesBotones, AccionesLetras>(); else ComponentFactories.AddStub<AccionesBotones>();
        ComponentFactories.AddStub<TituloPagina>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        return h;
    }

    /// <summary>El numerico del estado (ESTANDAR.ESTADOS) para un alias, como lo sembro el script: GIR=1 ... ANU=11.</summary>
    static short Num(string alias) => (short)(Array.IndexOf(new[] { "GIR", "ACE", "COB", "DSC", "GAR", "END", "DEV", "PRT", "REN", "PAG", "ANU" }, alias) + 1);

    static LetraLista L(decimal n, string estado, string num = "L-1", decimal saldo = 1000, DateTime? venc = null, bool vencida = false, int dias = 0) => new()
    {
        NUM_LETRA = n, COD_CLASE_OPERACION = "LPCOB", COD_TIPO_OPERACION = "LCCLI", DES_TIPO_OPERACION = "Letras de clientes", COD_TIPO_LETRA = "PLZ", DES_TIPO_LETRA = "A plazo fijo", NUM_LETRA_CAMBIO = num, COD_ENTIDAD = 7, DES_ENTIDAD = "CLIENTE UNO", FEC_EMISION = new DateTime(2026, 11, 1),
        FEC_VENCIMIENTO = venc ?? new DateTime(2026, 12, 1), COD_MONEDA = "PEN", VAL_NOMINAL = 1000, VAL_SALDO = saldo, COD_ESTADO = Num(estado), COD_ESTADO_ALIAS = estado, FLG_VENCIDA = vencida, NUM_DIAS_VENCIDA = dias
    };

    static LetraFicha Ficha(string estado = "GIR", decimal saldo = 1000)
    {
        var c = new LetraCabecera { NUM_LETRA = 1, COD_CLASE_OPERACION = "LPCOB", COD_TIPO_OPERACION = "LCCLI", DES_TIPO_OPERACION = "Letras de clientes", COD_TIPO_LETRA = "PLZ", NUM_LETRA_CAMBIO = "L-1", COD_ENTIDAD = 7, DES_ENTIDAD = "CLIENTE UNO", FEC_EMISION = new DateTime(2026, 11, 1),
            FEC_VENCIMIENTO = new DateTime(2026, 12, 1), COD_MONEDA = "PEN", VAL_NOMINAL = 1000, VAL_SALDO = saldo, COD_ESTADO = Num(estado), COD_ESTADO_ALIAS = estado, PRC_INTERES = 1.5m };
        return new LetraFicha { Cabecera = c };
    }

    static LetraComprobante Fac(decimal n, decimal total, decimal disponible, decimal canjeado = 0) => new() { NUM_REGISTRO = n, COD_TIPO_COMPROBANTE_PAGO = "FT", NUM_COMPROBANTE_PAGO = $"F001-{n}", COD_MONEDA = "PEN", VAL_TOTAL = total, VAL_DISPONIBLE = disponible, VAL_CANJEADO = canjeado };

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
    static MudNumericField<decimal?> Num(IRenderedComponent<MudDialogProvider> p, string campo) => p.FindComponents<MudNumericField<decimal?>>().First(x => x.Instance.UserAttributes.TryGetValue("data-campo", out var o) && (string?)o == campo).Instance;

    // en el documento (componente suelto, no dialogo)
    static AriaCombo<ComboboxItem> ComboD<T>(IRenderedComponent<T> c, string etiqueta) where T : IComponent => c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == etiqueta).Instance;
    static MudNumericField<decimal?> NumDoc<T>(IRenderedComponent<T> c, string campo) where T : IComponent => c.FindComponents<MudNumericField<decimal?>>().First(x => x.Instance.UserAttributes.TryGetValue("data-campo", out var o) && (string?)o == campo).Instance;
    static MudNumericField<decimal> NumImp<T>(IRenderedComponent<T> c, string campo) where T : IComponent => c.FindComponents<MudNumericField<decimal>>().First(x => x.Instance.UserAttributes.TryGetValue("data-campo", out var o) && (string?)o == campo).Instance;
    static MudTextField<string> Texto<T>(IRenderedComponent<T> c, string etiqueta) where T : IComponent => c.FindComponents<MudTextField<string>>().First(x => x.Instance.Label == etiqueta).Instance;

    // ── lista ──
    [Fact]
    public void LaPantalla_ListaLasLetras_ConVencidaSaldoYBotonesSegunElEstado()
    {
        var h = Prepara();
        h.Lista = new() { L(1, "GIR"), L(2, "ACE", "L-2", 800, new DateTime(2026, 10, 1), true, 59), L(3, "PAG", "L-3", 0), L(4, "REN", "L-4", 0) };
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("L-2"), TimeSpan.FromSeconds(5));
        Assert.Contains("CLIENTE UNO", c.Markup); Assert.Contains("1,000.00", c.Markup); Assert.Contains("vencida 59 d", c.Markup);
        Assert.Contains("4 letras · saldo 1,800.00", c.Markup);                                                           // el saldo no cuenta las pagadas ni renovadas
        Assert.NotNull(c.Find("[data-boton='Modificar-1']")); Assert.Empty(c.FindAll("[data-boton='Modificar-2']"));      // modificar solo en GIR
        Assert.NotNull(c.Find("[data-boton='Consultar-3']"));
        Assert.Empty(c.FindAll("[data-boton='Movimiento-1']"));                                                            // los movimientos son del documento, no de la fila
        var titulos = c.FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains("Cliente", titulos); Assert.Contains("Vencimiento", titulos); Assert.Contains("Saldo", titulos); Assert.Contains("Tipo de operación", titulos); Assert.Contains("Tipo de letra", titulos); Assert.DoesNotContain("Proveedor", titulos);
        Assert.Contains("LCCLI - Letras de clientes", c.Markup); Assert.Contains("A plazo fijo", c.Markup);
        Assert.Equal(1, c.FindAll("[data-celda='estado']").Count(x => x.TextContent.Contains("Pagada")));
    }

    [Fact]
    public void LaPantallaPorPagar_UsaSuClase_YDiceProveedor()
    {
        var h = Prepara();
        var c = RenderComponent<FinanzasLetrasPorPagar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => h.Gets.Any(g => g.Contains("/letras-cambio/LPPAG?")), TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.Contains("/letras-cambio/LPPAG/loadcombos"));
        Assert.Contains("Proveedor", c.FindAll("th").Select(x => x.TextContent.Trim())); Assert.Equal("LPPAG", c.FindComponent<LetrasCambioPagina>().Instance.Clase);
        Assert.Contains("Letras por pagar", c.FindAll("[role='tab'], .mud-tab").Select(x => x.TextContent.Trim()));
    }

    [Fact]
    public void ElFiltroDeEstado_PideSoloEseEstado()
    {
        var h = Prepara();
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("Estado"), TimeSpan.FromSeconds(5));
        var estado = c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Estado").Instance;
        Assert.Equal(12, estado.Items.Count());
        c.InvokeAsync(() => estado.ValueChanged.InvokeAsync("DSC"));
        c.WaitForState(() => h.Gets.Any(g => g.Contains("COD_ESTADO_ALIAS=DSC")), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ElEstado_SaleDeLaTablaEstados_ConSuTextoYSuColor_ElFiltroTambien()
    {
        var h = Prepara();
        var l = L(1, "ACE"); l.COD_TIPO_ESTADO = 99; l.DES_ESTADO = "Lista para el banco"; l.DES_BACKCOLOR = "#123456"; l.DES_FORECOLOR = "#fefefe";
        h.Lista = new() { l, L(2, "GIR") };
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.FindAll("[data-celda='estado']").Count == 2, TimeSpan.FromSeconds(5));
        var celdas = c.FindAll("[data-celda='estado']");
        Assert.Contains("Lista para el banco", celdas[0].TextContent); Assert.Contains("#123456", celdas[0].GetAttribute("style")); Assert.Contains("#fefefe", celdas[0].GetAttribute("style"));
        Assert.Contains("Girada", celdas[1].TextContent); Assert.True(string.IsNullOrEmpty(celdas[1].GetAttribute("style")) || !celdas[1].GetAttribute("style")!.Contains("#123456"));   // sin colores en la tabla: el chip de siempre
        Assert.Equal("Aceptada (en cartera)", c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Estado").Instance.Items.First(i => i.Id == "ACE").Texto);
    }

    [Fact]
    public void ElFiltroDeEstado_UsaLosTextosDeLaTablaEstados()
    {
        var h = Prepara();
        var c = RenderComponent<LetrasCambioPagina>(p => p.Add(x => x.Clase, "LPCOB"));
        c.WaitForState(() => c.FindComponents<AriaCombo<ComboboxItem>>().Any(x => x.Instance.Label == "Estado" && x.Instance.Items.Count() == 12), TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { "", "GIR", "ACE", "COB", "DSC", "GAR", "END", "DEV", "PRT", "REN", "PAG", "ANU" }, c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Estado").Instance.Items.Select(i => i.Id).ToArray());
    }

    [Fact]
    public void ElFiltroDeTipoDeOperacion_ViveEnLaLista_ConLosTiposDeLaClase()
    {
        var h = Prepara();
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.FindComponents<AriaCombo<ComboboxItem>>().Any(x => x.Instance.Label == "Tipo de operación" && x.Instance.Items.Count() == 2), TimeSpan.FromSeconds(5));
        var tipo = c.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label == "Tipo de operación").Instance;
        Assert.Equal(new[] { "", "LCCLI" }, tipo.Items.Select(x => x.Id).ToArray()); Assert.Equal("LCCLI - Letras de clientes", tipo.Items.Last().Texto);
        c.InvokeAsync(() => tipo.ValueChanged.InvokeAsync("LCCLI"));
        c.WaitForState(() => h.Gets.Any(g => g.Contains("COD_TIPO_OPERACION=LCCLI")), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SiLaClaseNoTieneTiposConfigurados_Avisa()
    {
        var h = Prepara(); h.SinTipos = true;
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("no tiene tipos de operacion"), TimeSpan.FromSeconds(5));
        Assert.Contains("no tiene tipos de operacion", c.Find("[data-aviso='sin-tipos']").TextContent);
    }

    // ── el documento en su solapa ──
    [Fact]
    public void Nuevo_AbreElDocumentoEnLaSegundaSolapa_YCerrarVuelveALaLista()
    {
        var h = Prepara(); h.Lista = new() { L(1, "GIR") };
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("L-1"), TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-documento='letra']"));
        c.Find("[data-boton='Nuevo-']").Click();
        c.WaitForState(() => c.FindAll("[data-documento='letra']").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Contains("Girar letra", c.Markup); Assert.NotNull(c.Find("[data-aviso='sin-grabar']"));
        c.Find("[data-accion='cerrar']").Click();
        c.WaitForState(() => c.FindAll("[data-documento='letra']").Count == 0, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Modificar_AbreLaLetraEnSuSolapa_ConLasSolapasDelDetalle()
    {
        var h = Prepara(); h.Lista = new() { L(1, "GIR") }; h.Ficha = Ficha("GIR");
        h.Ficha.Documentos = new() { Fac(11, 800, 800, 500) };
        h.Disponibles = new() { Fac(11, 800, 800), Fac(12, 300, 300) };
        var c = RenderComponent<FinanzasLetrasPorCobrar>(p => p.Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B"));
        c.WaitForState(() => c.Markup.Contains("L-1"), TimeSpan.FromSeconds(5));
        c.Find("[data-boton='Modificar-1']").Click();
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Contains("Documentos asociados (1)", c.Markup); Assert.Contains("Facturas (2)", c.Markup); Assert.Contains("Historial (0)", c.Markup);
        Assert.Contains("Letra L-1", c.Markup);
    }

    // ── ficha (el documento solo) ──
    IRenderedComponent<LetraDocumento> Doc(H h, CrudModo modo, string clase = "LPCOB", LetraLista? item = null, string? tipoSugerido = null)
    {
        var c = RenderComponent<LetraDocumento>(p =>
        {
            p.Add(x => x.Clase, clase).Add(x => x.Modo, modo).Add(x => x.Combos, Combos()).Add(x => x.CodAplicacion, "A").Add(x => x.CodOpcionAplicacion, "B");
            if (item is not null) p.Add(x => x.Item, item);
            if (tipoSugerido is not null) p.Add(x => x.CodTipoOperacionSugerido, tipoSugerido);
        });
        if (modo != CrudModo.Create) c.WaitForState(() => c.FindAll("[data-seccion='estado']").Count == 1, TimeSpan.FromSeconds(5));
        return c;
    }

    [Fact]
    public async Task Girar_ElTipoDeOperacionLaMonedaYElTipoDeLetraSeEligenSolos_PideLoQueFalta_YGrabaLaCabecera()
    {
        var h = Prepara();
        var dlg = RenderComponent<MudDialogProvider>();
        h.Ficha = Ficha("GIR"); h.Ficha.Cabecera.NUM_LETRA_CAMBIO = "L-77";
        var c = Doc(h, CrudModo.Create);
        Assert.Equal("LCCLI", ComboD(c, "Tipo de operación").Value);                                                          // un solo tipo en la clase: ya elegido
        Assert.Equal("PLZ", ComboD(c, "Tipo de letra").Value);                                                               // y el tipo de letra es otro dato, a plazo por defecto
        Assert.Equal(new[] { "PLZ", "VIS" }, ComboD(c, "Tipo de letra").Items.Select(x => x.Id).ToArray());
        Assert.Equal(new[] { "LCCLI" }, ComboD(c, "Tipo de operación").Items.Select(x => x.Id).ToArray());
        Assert.NotNull(c.Find("[data-aviso='sin-grabar']")); Assert.Empty(c.FindAll("[data-solapa]"));                      // sin cabecera grabada no hay solapas
        Assert.Equal("Grabar cabecera", c.Find("[data-accion='guardar']").TextContent.Trim());
        await c.InvokeAsync(() => c.Find("form").Submit());
        Assert.Empty(h.Llamadas);
        await c.InvokeAsync(() => Texto(c, "N° de la letra").ValueChanged.InvokeAsync("L-77"));
        await c.InvokeAsync(() => ComboD(c, "Moneda").ValueChanged.InvokeAsync("PEN"));
        await c.InvokeAsync(() => ComboD(c, "Cliente (nombre o documento)").ValueChanged.InvokeAsync("7"));
        await c.InvokeAsync(() => c.Find("form").Submit());
        dlg.WaitForState(() => dlg.Markup.Contains("valor nominal debe ser mayor a cero"), TimeSpan.FromSeconds(5));                  // lo ultimo que falta
        Assert.Empty(h.Llamadas);
        await c.InvokeAsync(() => NumDoc(c, "nominal").ValueChanged.InvokeAsync(1000m));
        await c.InvokeAsync(() => c.Find("form").Submit());
        c.WaitForState(() => h.Llamadas.Count == 1 && c.FindAll("[data-solapa]").Count == 3, TimeSpan.FromSeconds(5));
        Assert.Equal("POST /api/v1/finanzas/letras-cambio/LPCOB", h.Llamadas[0]);
        var b = Cuerpo(h);
        Assert.Equal("LCCLI", P(b, "COD_TIPO_OPERACION").GetString()); Assert.Equal("PLZ", P(b, "COD_TIPO_LETRA").GetString()); Assert.Equal("L-77", P(b, "NUM_LETRA_CAMBIO").GetString());
        Assert.Equal(7m, P(b, "COD_ENTIDAD").GetDecimal()); Assert.Equal("PEN", P(b, "COD_MONEDA").GetString()); Assert.Equal(1000m, P(b, "VAL_NOMINAL").GetDecimal());
        Assert.Empty(c.FindAll("[data-aviso='sin-grabar']"));                                                                // grabada: ya hay solapas, estado y botones de flujo
        Assert.Equal("Guardar cambios", c.Find("[data-accion='guardar']").TextContent.Trim()); Assert.NotNull(c.Find("[data-boton='Aceptar-1']"));
        Assert.Contains(h.Gets, g => g.EndsWith("/letras-cambio/LPCOB/1"));
    }

    [Fact]
    public async Task Girar_ElTipoSugeridoPorElFiltroDeLaListaSeUsa()
    {
        var h = Prepara();
        var c = RenderComponent<LetraDocumento>(p => p.Add(x => x.Modo, CrudModo.Create).Add(x => x.Clase, "LPCOB")
            .Add(x => x.Combos, new LetraCombos { TIPOS = new() { new() { COD_TIPO_OPERACION = "A" }, new() { COD_TIPO_OPERACION = "B" } }, TIPOS_LETRA = Combos().TIPOS_LETRA, MONEDAS = Combos().MONEDAS }).Add(x => x.CodTipoOperacionSugerido, "B"));
        Assert.Equal("B", ComboD(c, "Tipo de operación").Value);
        var c2 = RenderComponent<LetraDocumento>(p => p.Add(x => x.Modo, CrudModo.Create).Add(x => x.Clase, "LPCOB")
            .Add(x => x.Combos, new LetraCombos { TIPOS = new() { new() { COD_TIPO_OPERACION = "A" }, new() { COD_TIPO_OPERACION = "B" } }, TIPOS_LETRA = Combos().TIPOS_LETRA, MONEDAS = Combos().MONEDAS }));
        Assert.True(string.IsNullOrEmpty(ComboD(c2, "Tipo de operación").Value));                                            // dos tipos y ninguno sugerido: se elige
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Girar_UnaLetraALaVista_VenceElDiaDeLaEmision_YNoSePideElVencimiento()
    {
        var h = Prepara(); h.Ficha = Ficha("GIR");
        var c = Doc(h, CrudModo.Create);
        await c.InvokeAsync(() => ComboD(c, "Tipo de letra").ValueChanged.InvokeAsync("VIS"));
        var venc = c.FindComponents<MudDatePicker>().First(x => x.Instance.Label!.StartsWith("Vencimiento")).Instance;
        Assert.True(venc.Disabled); Assert.Contains("el día de la emisión", venc.Label);
        await c.InvokeAsync(() => ComboD(c, "Tipo de letra").ValueChanged.InvokeAsync("PLZ"));
        Assert.False(c.FindComponents<MudDatePicker>().First(x => x.Instance.Label == "Vencimiento").Instance.Disabled);
        await c.InvokeAsync(() => ComboD(c, "Tipo de letra").ValueChanged.InvokeAsync("VIS"));
        await c.InvokeAsync(() => Texto(c, "N° de la letra").ValueChanged.InvokeAsync("V-1"));
        await c.InvokeAsync(() => ComboD(c, "Moneda").ValueChanged.InvokeAsync("PEN"));
        await c.InvokeAsync(() => ComboD(c, "Cliente (nombre o documento)").ValueChanged.InvokeAsync("7"));
        await c.InvokeAsync(() => NumDoc(c, "nominal").ValueChanged.InvokeAsync(300m));
        c.Find("form").Submit();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h); Assert.Equal("VIS", P(b, "COD_TIPO_LETRA").GetString()); Assert.Equal(P(b, "FEC_EMISION").GetDateTime().Date, P(b, "FEC_VENCIMIENTO").GetDateTime().Date);
    }

    [Fact]
    public void LaFichaDeUnaPorPagar_PideAlProveedor()
    {
        var h = Prepara();
        var c = Doc(h, CrudModo.Create, "LPPAG");
        Assert.Contains(c.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Proveedor (nombre o documento)");
    }

    [Fact]
    public void Modificar_CargaLaLetra_LaGuardaConPut_YMuestraLasDosSolapasDeFacturas()
    {
        var h = Prepara();
        h.Ficha = Ficha("GIR"); h.Ficha.Documentos = new() { Fac(11, 800, 800, 500) };
        h.Disponibles = new() { Fac(11, 800, 800), Fac(12, 300, 300) };
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Equal("L-1", Texto(c, "N° de la letra").Value); Assert.Equal(1000m, NumDoc(c, "nominal").Value); Assert.Equal(1.5m, NumDoc(c, "interes").Value);
        Assert.Equal("LCCLI", ComboD(c, "Tipo de operación").Value); Assert.Equal("PLZ", ComboD(c, "Tipo de letra").Value);
        Assert.Contains("&NUM_LETRA=1", h.Gets.First(g => g.Contains("/documentos-disponibles")));
        // documentos asociados: la factura anexada con su importe y el total
        Assert.Equal(1, c.FindAll("span[data-documento-anexado]").Count); Assert.Contains("F001-11", c.Find("span[data-documento-anexado='11']").Closest("tr")!.TextContent); Assert.Contains("500.00", c.Find("span[data-documento-anexado='11']").Closest("tr")!.TextContent);
        Assert.Contains("Canjeado 500.00 de 1,000.00 · sin canjear 500.00", c.Find("[data-campo='total-canje']").TextContent);
        // facturas: la anexada lo dice y se actualiza; la libre se propone por lo que falta (500) sin pasar de lo disponible (300)
        Assert.Contains("Anexada 500.00", c.Find("span[data-factura='11']").Closest("tr")!.TextContent); Assert.Equal("Actualizar", c.Find("[data-accion='anexar-11']").TextContent.Trim());
        Assert.Equal(500m, NumImp(c, "importe-11").Value); Assert.Equal(300m, NumImp(c, "importe-12").Value); Assert.Equal("Anexar", c.Find("[data-accion='anexar-12']").TextContent.Trim());
        c.Find("form").Submit();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/letras-cambio/LPCOB/1", h.Llamadas[0]); Assert.Equal(1m, P(Cuerpo(h), "NUM_LETRA").GetDecimal()); Assert.Equal("LCCLI", P(Cuerpo(h), "COD_TIPO_OPERACION").GetString());
    }

    [Fact]
    public void LasTresSolapas_SonGrillasEstandar_ConOrdenFiltroTamanoYPie()
    {
        var h = Prepara();
        h.Ficha = Ficha("GIR"); h.Ficha.Documentos = new() { Fac(11, 800, 800, 500) };
        h.Ficha.Movimientos = new() { new() { NUM_MOVIMIENTO = 1, COD_ACCION = "ACE", COD_ESTADO_ANTERIOR = Num("GIR"), COD_ESTADO_NUEVO = Num("ACE"), COD_ESTADO_ANTERIOR_ALIAS = "GIR", COD_ESTADO_NUEVO_ALIAS = "ACE", FEC_MOVIMIENTO = new DateTime(2026, 11, 2), VAL_IMPORTE = 40 }, new() { NUM_MOVIMIENTO = 2, COD_ACCION = "PAG", COD_ESTADO_ANTERIOR = Num("ACE"), COD_ESTADO_NUEVO = Num("ACE"), COD_ESTADO_ANTERIOR_ALIAS = "ACE", COD_ESTADO_NUEVO_ALIAS = "ACE", FEC_MOVIMIENTO = new DateTime(2026, 11, 3), VAL_IMPORTE = 60 } };
        h.Disponibles = new() { Fac(11, 800, 800), Fac(12, 300, 250) };
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Single(c.FindComponents<GridTabla<LetraComprobante>>()); Assert.Single(c.FindComponents<GridTabla<LetraDocumento.Factura>>()); Assert.Single(c.FindComponents<GridTabla<LetraMovimiento>>());
        Assert.Equal("letra-documentos", c.FindComponent<GridTabla<LetraComprobante>>().Instance.Clave); Assert.Equal("letra-facturas", c.FindComponent<GridTabla<LetraDocumento.Factura>>().Instance.Clave); Assert.Equal("letra-historial", c.FindComponent<GridTabla<LetraMovimiento>>().Instance.Clave);
        // cada grilla con el filtro tipo Excel y la flecha de orden por columna
        Assert.True(c.FindComponent<GridTabla<LetraComprobante>>().FindAll("[data-columna]").Count >= 3); Assert.True(c.FindComponent<GridTabla<LetraMovimiento>>().FindAll("[data-columna]").Count >= 7);
        Assert.True(c.FindComponent<GridTabla<LetraDocumento.Factura>>().FindAll("[data-columna]").Count >= 5);
        var titulos = c.FindComponent<GridTabla<LetraDocumento.Factura>>().FindAll("th").Select(x => x.TextContent.Trim()).ToList();
        Assert.Contains("Disponible", titulos); Assert.Contains("Importe a canjear", titulos); Assert.Contains("Acciones", titulos);
        // los pies
        Assert.Contains("1 documentos · total de las facturas 800.00", c.Find("[data-pie='documentos']").TextContent);
        Assert.Contains("2 facturas · disponible 1,050.00 · ya anexado a esta letra 500.00", c.Find("[data-pie='facturas']").TextContent);
        Assert.Contains("2 movimientos · importe movido 100.00", c.Find("[data-pie='historial']").TextContent);
    }

    [Fact]
    public void Anexar_EnviaLaFactura_ConSuImporte_YRefrescaLaFicha()
    {
        var h = Prepara();
        h.Ficha = Ficha("GIR"); h.Disponibles = new() { Fac(12, 300, 300) };
        h.FichaTras = Ficha("GIR"); h.FichaTras.Documentos = new() { Fac(12, 300, 300, 300) };
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Contains("La letra no tiene facturas anexadas", c.Find("[data-aviso='sin-documentos']").TextContent);
        c.InvokeAsync(() => NumImp(c, "importe-12").ValueChanged.InvokeAsync(250m));
        c.Find("[data-accion='anexar-12']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/letras-cambio/LPCOB/1/documentos", h.Llamadas[0]);
        var docs = P(Cuerpo(h), "DOCUMENTOS"); Assert.Equal(1, docs.GetArrayLength()); Assert.Equal(12m, P(docs[0], "NUM_REGISTRO").GetDecimal()); Assert.Equal(250m, P(docs[0], "VAL_CANJEADO").GetDecimal());
        c.WaitForState(() => c.FindAll("span[data-documento-anexado]").Count == 1, TimeSpan.FromSeconds(5));                  // la ficha devuelta ya la trae
        Assert.Contains(Services.GetRequiredService<ISnackbar>().ShownSnackbars, s => s.Message.Contains("Factura anexada"));
    }

    [Fact]
    public async Task Anexar_NoSePasaDeLoDisponible_NiDelNominal()
    {
        var h = Prepara(); var dlg = RenderComponent<MudDialogProvider>();
        h.Ficha = Ficha("GIR"); h.Ficha.Documentos = new() { Fac(11, 900, 900, 900) }; h.Disponibles = new() { Fac(11, 900, 900), Fac(12, 300, 300) };
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Equal(100m, NumImp(c, "importe-12").Value);                                                                   // falta 100 para el nominal
        await c.InvokeAsync(() => NumImp(c, "importe-12").ValueChanged.InvokeAsync(301m));
        c.Find("[data-accion='anexar-12']").Click();
        dlg.WaitForState(() => dlg.Markup.Contains("queda disponible"), TimeSpan.FromSeconds(5));
        await c.InvokeAsync(() => NumImp(c, "importe-12").ValueChanged.InvokeAsync(200m));
        c.Find("[data-accion='anexar-12']").Click();
        dlg.WaitForState(() => dlg.Markup.Contains("supera el valor nominal"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void Quitar_SacaLaFacturaDeLaLetra()
    {
        var h = Prepara();
        h.Ficha = Ficha("ACE"); h.Ficha.Documentos = new() { Fac(11, 800, 800, 500) }; h.Disponibles = new() { Fac(11, 800, 800) };
        h.FichaTras = Ficha("ACE");
        var c = Doc(h, CrudModo.Update, item: L(1, "ACE"));                                                                  // aceptada: todavia se anexa y se quita
        c.WaitForState(() => c.FindAll("span[data-documento-anexado]").Count == 1, TimeSpan.FromSeconds(5));
        c.Find("[data-accion='quitar-11']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/letras-cambio/LPCOB/1/documentos/11/quitar", h.Llamadas[0]);
        c.WaitForState(() => c.FindAll("span[data-documento-anexado]").Count == 0, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ConLaLetraEnCobranza_YaNoSeAnexaNiSeQuita_YLaCabeceraNoSeEdita()
    {
        var h = Prepara();
        h.Ficha = Ficha("COB"); h.Ficha.Documentos = new() { Fac(11, 800, 800, 500) }; h.Disponibles = new() { Fac(11, 800, 800), Fac(12, 300, 300) };
        var c = Doc(h, CrudModo.Update, item: L(1, "COB"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 2, TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-accion='anexar-12']")); Assert.Empty(c.FindAll("[data-accion='quitar-11']")); Assert.Contains("ya no se anexan", c.Find("[data-aviso='facturas-cerradas']").TextContent);
        Assert.Empty(c.FindAll("[data-accion='guardar']")); Assert.True(ComboD(c, "Tipo de operación").Disabled); Assert.True(ComboD(c, "Tipo de letra").Disabled);
        Assert.True(Texto(c, "N° de la letra").Disabled);
    }

    [Fact]
    public void ConLaLetraAceptada_LaCabeceraNoSeEdita_PeroLasFacturasSi()
    {
        var h = Prepara();
        h.Ficha = Ficha("ACE"); h.Disponibles = new() { Fac(12, 300, 300) };
        var c = Doc(h, CrudModo.Update, item: L(1, "ACE"));
        c.WaitForState(() => c.FindAll("span[data-factura]").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Empty(c.FindAll("[data-accion='guardar']")); Assert.True(Texto(c, "N° de la letra").Disabled); Assert.NotNull(c.Find("[data-accion='anexar-12']"));
    }

    [Fact]
    public void Consultar_MuestraEstadoSaldoVencimientoEHistorial_SinGuardarNiAnexar()
    {
        var h = Prepara();
        h.Ficha = Ficha("DSC", 800); h.Ficha.Cabecera.FLG_VENCIDA = true; h.Ficha.Cabecera.NUM_DIAS_VENCIDA = 12; h.Ficha.Cabecera.COD_BANCO = "002"; h.Ficha.Cabecera.NUM_CUENTA_BANCARIA = "1212";
        h.Ficha.Movimientos = new() { new() { NUM_MOVIMIENTO = 1, COD_ACCION = "ACE", COD_ESTADO_ANTERIOR = Num("GIR"), COD_ESTADO_NUEVO = Num("ACE"), COD_ESTADO_ANTERIOR_ALIAS = "GIR", COD_ESTADO_NUEVO_ALIAS = "ACE", FEC_MOVIMIENTO = new DateTime(2026, 11, 2) },
                                       new() { NUM_MOVIMIENTO = 2, COD_ACCION = "DSC", COD_ESTADO_ANTERIOR = Num("ACE"), COD_ESTADO_NUEVO = Num("DSC"), COD_ESTADO_ANTERIOR_ALIAS = "ACE", COD_ESTADO_NUEVO_ALIAS = "DSC", FEC_MOVIMIENTO = new DateTime(2026, 11, 3), VAL_IMPORTE = 474, NUM_OPERACION = 55, DES_OBSERVACION = "Letra L-1" } };
        h.Disponibles = new() { Fac(12, 300, 300) };
        var c = Doc(h, CrudModo.Read, item: L(1, "DSC"));
        c.WaitForState(() => c.Markup.Contains("Historial (2)"), TimeSpan.FromSeconds(5));
        Assert.Contains("En descuento", c.Find("[data-campo='estado']").TextContent); Assert.Contains("Saldo 800.00 de 1,000.00", c.Find("[data-campo='saldo']").TextContent);
        Assert.Contains("12 días", c.Find("[data-campo='vencida']").TextContent); Assert.Contains("002 · 1212", c.Markup);
        Assert.Equal(2, c.FindAll("span[data-movimiento]").Count); Assert.Contains("Aceptada (en cartera) → En descuento", c.Find("span[data-movimiento='2']").Closest("tr")!.TextContent); Assert.Contains("474.00", c.Find("span[data-movimiento='2']").Closest("tr")!.TextContent);
        Assert.Empty(c.FindAll("[data-accion='guardar']")); Assert.Empty(c.FindAll("[data-accion^='anexar']")); Assert.Equal("Cerrar", c.Find("[data-accion='cerrar']").TextContent.Trim());
    }

    [Fact]
    public void UnaLetraEndosada_DiceAQuienSeEndoso()
    {
        var h = Prepara(); h.Ficha = Ficha("END"); h.Ficha.Cabecera.DES_ENTIDAD_ENDOSATARIO = "PROVEEDOR DOS";
        var c = Doc(h, CrudModo.Read, item: L(1, "END"));
        Assert.Contains("Endosada a PROVEEDOR DOS", c.Find("[data-campo='endosatario']").TextContent);
    }

    // ── botones de flujo del documento ──
    [Fact]
    public void LosBotonesDeFlujo_SeDeshabilitanSegunElEstado_ConSuMotivo()
    {
        var h = Prepara(); h.Ficha = Ficha("GIR");
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        Assert.False(c.Find("[data-boton='Aceptar-1']").HasAttribute("disabled")); Assert.False(c.Find("[data-boton='Anular-1']").HasAttribute("disabled"));
        foreach (var m in new[] { "Cobranza", "Descontar", "Endosar", "Pagar", "Devolver", "Renovar" }) Assert.True(c.Find($"[data-boton='{m}-1']").HasAttribute("disabled"), m);
        Assert.Contains("Girada", c.Find("[data-boton='Cobranza-1']").GetAttribute("title"));
    }

    [Fact]
    public void LosBotonesDeFlujo_UnaLetraAceptadaPuedeIrACobranzaDescuentoEndosoPagoRenovacionOAnulacion_NoAceptarseDeNuevo()
    {
        var h = Prepara(); h.Ficha = Ficha("ACE");
        var c = Doc(h, CrudModo.Update, item: L(1, "ACE"));
        Assert.True(c.Find("[data-boton='Aceptar-1']").HasAttribute("disabled")); Assert.True(c.Find("[data-boton='Devolver-1']").HasAttribute("disabled"));
        foreach (var m in new[] { "Cobranza", "Descontar", "Endosar", "Pagar", "Renovar", "Anular" }) Assert.False(c.Find($"[data-boton='{m}-1']").HasAttribute("disabled"), m);
    }

    [Fact]
    public void ElBotonAceptar_AbreElDialogoDeEsaAccion_YAlRegistrarRecargaLaLetra()
    {
        var h = Prepara(); h.Ficha = Ficha("GIR");
        var prov = RenderComponent<MudDialogProvider>();
        var c = Doc(h, CrudModo.Update, item: L(1, "GIR"));
        var antes = h.Gets.Count(g => g.EndsWith("/letras-cambio/LPCOB/1"));
        c.Find("[data-boton='Aceptar-1']").Click();
        prov.WaitForState(() => prov.Markup.Contains("data-campo=\"registrar\""), TimeSpan.FromSeconds(5));
        Assert.Contains("Aceptación", prov.Markup); Assert.Contains("L-1", prov.Markup);
        h.Ficha = Ficha("ACE");
        prov.Find("[data-campo='registrar']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1 && c.Find("[data-campo='estado']").TextContent.Contains("Aceptada"), TimeSpan.FromSeconds(5));
        Assert.True(h.Gets.Count(g => g.EndsWith("/letras-cambio/LPCOB/1")) > antes);
        Assert.Equal("PUT /api/v1/finanzas/letras-cambio/LPCOB/1/movimiento", h.Llamadas[0]); Assert.Equal("ACE", P(Cuerpo(h), "COD_ACCION").GetString());
    }

    // ── dialogo de la accion ──
    IRenderedComponent<MudDialogProvider> AbreAccion(H h, string accion, string estado, decimal saldo = 1000, string clase = "LPCOB")
    {
        h.Ficha = Ficha(estado, saldo); h.Ficha.Cabecera.COD_CLASE_OPERACION = clase;
        var prov = Abre<LetraAccionDialog>(new DialogParameters { ["Clase"] = clase, ["NumLetra"] = 1m, ["Accion"] = accion, ["Combos"] = Combos() });
        prov.WaitForState(() => prov.Markup.Contains("data-campo=\"registrar\""), TimeSpan.FromSeconds(5));
        return prov;
    }

    [Fact]
    public void Aceptar_NoPideNada_YLlamaConLaAccion()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "ACE", "GIR");
        Assert.Contains("Girada", prov.Find("[data-campo='estado']").TextContent);
        Assert.Empty(prov.FindAll("[data-campo='voucher']")); Assert.Empty(prov.FindAll("[data-campo='importe']")); Assert.DoesNotContain(prov.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Tipo de operación (movimiento)");
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("PUT /api/v1/finanzas/letras-cambio/LPCOB/1/movimiento", h.Llamadas[0]); Assert.Equal("ACE", P(Cuerpo(h), "COD_ACCION").GetString());
        Assert.Contains(Services.GetRequiredService<ISnackbar>().ShownSnackbars, s => s.Message.Contains("Aceptación registrada"));
    }

    [Fact]
    public void Cobranza_PideLaCuentaDeLaMonedaDeLaLetra()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "COB", "ACE");
        Assert.Equal(new[] { "002|1212" }, Combo(prov, "Cuenta bancaria de la empresa").Items.Select(x => x.Id).ToArray());                // la cuenta en dolares no sale para una letra en soles
        Assert.Equal("002|1212", Combo(prov, "Cuenta bancaria de la empresa").Value);                                                          // una sola: elegida
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("002", P(Cuerpo(h), "COD_BANCO").GetString()); Assert.Equal("1212", P(Cuerpo(h), "NUM_CUENTA_BANCARIA").GetString()); Assert.Equal("COB", P(Cuerpo(h), "COD_ACCION").GetString());
    }

    [Fact]
    public async Task Descuento_ElTipoDeCajaYBancosEsDeIngreso_ElNetoSeMuestra_YPideVoucher()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "DSC", "ACE");
        Assert.Equal(new[] { "LTCBR", "LTDSC" }, Combo(prov, "Tipo de operación de Caja y Bancos").Items.Select(x => x.Id).ToArray());      // solo de ingreso
        Assert.Null(Combo(prov, "Tipo de operación de Caja y Bancos").Value);                                                                   // dos: se elige
        await prov.InvokeAsync(() => Num(prov, "intereses").ValueChanged.InvokeAsync(20m)); await prov.InvokeAsync(() => Num(prov, "comision").ValueChanged.InvokeAsync(5m)); await prov.InvokeAsync(() => Num(prov, "itf").ValueChanged.InvokeAsync(1m));
        Assert.Contains("974.00", prov.Find("[data-campo='neto']").TextContent);
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("Elige el tipo de operación de Caja y Bancos"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
        await Elige(prov, "Tipo de operación de Caja y Bancos", "LTDSC");
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("voucher"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
        await prov.InvokeAsync(() => Num(prov, "voucher").ValueChanged.InvokeAsync(6001m));
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h); Assert.Equal("DSC", P(b, "COD_ACCION").GetString()); Assert.Equal("LTDSC", P(b, "COD_TIPO_OPERACION_BANCO").GetString()); Assert.Equal(6001m, P(b, "NUM_OPERACION_BANCARIA").GetDecimal());
        Assert.Equal(20m, P(b, "VAL_INTERESES").GetDecimal()); Assert.Equal(5m, P(b, "VAL_COMISION").GetDecimal()); Assert.Equal(1m, P(b, "VAL_ITF").GetDecimal());
    }

    [Fact]
    public async Task Cobro_ProponeElSaldo_ElTipoDeBancoDeLaLetra_NoPermiteMas()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "PAG", "COB", 600);
        Assert.Equal(600m, Num(prov, "importe").Value); Assert.Contains("Importe que entra", prov.Markup);
        Assert.Equal("LTCBR", Combo(prov, "Tipo de operación de Caja y Bancos").Value);                                                        // el sincronizado del tipo de operacion de la letra
        await prov.InvokeAsync(() => Num(prov, "voucher").ValueChanged.InvokeAsync(5001m)); await prov.InvokeAsync(() => Num(prov, "importe").ValueChanged.InvokeAsync(601m));
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("supera el saldo"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
        await prov.InvokeAsync(() => Num(prov, "importe").ValueChanged.InvokeAsync(250m));
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h); Assert.Equal("PAG", P(b, "COD_ACCION").GetString()); Assert.Equal(250m, P(b, "VAL_IMPORTE").GetDecimal()); Assert.Equal("LTCBR", P(b, "COD_TIPO_OPERACION_BANCO").GetString());
    }

    [Fact]
    public void PagarUnaPorPagar_SaleLaPlata_YOfreceSoloTiposDeSalida()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "PAG", "ACE", 300, "LPPAG");
        Assert.Contains("Importe que sale", prov.Markup);
        Assert.Equal(new[] { "LTDEV", "LTPGO" }, Combo(prov, "Tipo de operación de Caja y Bancos").Items.Select(x => x.Id).ToArray());
        Assert.Null(Combo(prov, "Tipo de operación de Caja y Bancos").Value);                                                                   // la letra de la prueba es de cobrar: su tipo de banco no sirve aqui, se elige
    }

    [Fact]
    public async Task PagarUnaDescontada_NoPideCuentaNiImporteNiTipoDeBanco()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "PAG", "DSC", 500);
        Assert.Empty(prov.FindAll("[data-campo='importe']")); Assert.Empty(prov.FindAll("[data-campo='voucher']")); Assert.DoesNotContain(prov.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Tipo de operación de Caja y Bancos"); Assert.Contains("su banco", prov.Find("[data-campo='sin-caja']").TextContent);
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Devolucion_OfreceTiposDeSalida_YMuestraLoQueSale()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "DEV", "DSC", 500);
        Assert.Equal(new[] { "LTDEV", "LTPGO" }, Combo(prov, "Tipo de operación de Caja y Bancos").Items.Select(x => x.Id).ToArray());
        await prov.InvokeAsync(() => Num(prov, "comision").ValueChanged.InvokeAsync(3m));
        Assert.Contains("503.00", prov.Find("[data-campo='devolucion']").TextContent);
    }

    [Fact]
    public async Task Renovacion_PideLetraNueva_MuestraSuNominal_YEnvia()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "REN", "PRT", 800);
        await prov.InvokeAsync(() => Num(prov, "intereses").ValueChanged.InvokeAsync(10m)); await prov.InvokeAsync(() => Num(prov, "comision").ValueChanged.InvokeAsync(5m));
        Assert.Contains("815.00", prov.Find("[data-campo='nominal-nuevo']").TextContent);
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("letra nueva"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
        await prov.InvokeAsync(() => prov.FindComponents<MudTextField<string>>().First(x => x.Instance.Label == "N° de la letra nueva").Instance.ValueChanged.InvokeAsync("R-1"));
        await prov.InvokeAsync(() => prov.FindComponents<MudDatePicker>().First(x => x.Instance.Label == "Nuevo vencimiento").Instance.DateChanged.InvokeAsync(DateTime.Today.AddDays(30)));
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = Cuerpo(h); Assert.Equal("REN", P(b, "COD_ACCION").GetString()); Assert.Equal("R-1", P(b, "NUM_LETRA_CAMBIO_NUEVA").GetString()); Assert.Equal(10m, P(b, "VAL_INTERESES").GetDecimal());
    }

    [Fact]
    public async Task Endoso_PideLaEntidad_YAnular_LaJustificacion()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "END", "ACE");
        Assert.Contains(prov.FindComponents<AriaCombo<ComboboxItem>>(), x => x.Instance.Label == "Endosar a (nombre o documento)");
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => prov.Markup.Contains("se endosa"), TimeSpan.FromSeconds(5));
        var anu = AbreAccion(h, "ANU", "GIR");
        Assert.Contains("Justificación", anu.Markup);
        anu.Find("[data-campo='registrar']").Click();
        anu.WaitForState(() => anu.Markup.Contains("justificación de la anulación"), TimeSpan.FromSeconds(5));
        Assert.Empty(h.Llamadas);
        await Task.CompletedTask;
    }

    [Fact]
    public void UnErrorDelServidor_SeMuestra_YElDialogoSigueAbierto()
    {
        var h = Prepara();
        var prov = AbreAccion(h, "ACE", "GIR");
        h.PutStatus = HttpStatusCode.BadRequest;
        prov.Find("[data-campo='registrar']").Click();
        prov.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.NotNull(prov.Find("[data-campo='registrar']"));
    }
}
