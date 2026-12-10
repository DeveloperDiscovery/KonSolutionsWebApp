using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Pages.Logistica;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using TipoMov = KONSolutions.Shared.Models.Logistica.TiposMovimiento;

/// <summary>Matriz «Datos del tipo» de Tipos de Movimiento (almacen y produccion): reglas y pantalla.</summary>
public class TiposMovimientoMatrizDatosTests : TestContext
{
    static TipoMov T(string cod = "001", Action<TipoMov>? f = null)
    {
        var t = new TipoMov { COD_CLASE_MOVIMIENTO = "ALM", COD_TIPO_MOVIMIENTO = cod, DES_TIPO_MOVIMIENTO = "Tipo " + cod };
        f?.Invoke(t); return t;
    }

    // ── reglas ──
    [Fact]
    public void Aplicar_LosTresAlcancesSonUnaEleccion_YSinTransferenciaSeLimpian()
    {
        var t = T(f: x => { x.FLG_TRANSFERENCIA = true; x.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL = true; });
        var c = TiposMovimientoDatosReglas.Aplicar(t, "FLG_TRANSFERENCIA_SUCURSALES_EMPRESA", true);
        Assert.True(c.FLG_TRANSFERENCIA_SUCURSALES_EMPRESA); Assert.False(c.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL); Assert.False(c.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN);
        var u = TiposMovimientoDatosReglas.Aplicar(t, "FLG_TRANSFERENCIA_UBICACIONES_ALMACEN", true);
        Assert.True(u.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN); Assert.False(u.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL);
        var a = TiposMovimientoDatosReglas.Aplicar(T(f: x => { x.FLG_TRANSFERENCIA = true; x.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN = true; }), "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL", true);
        Assert.True(a.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL); Assert.False(a.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN);
        var sin = TiposMovimientoDatosReglas.Aplicar(t, "FLG_TRANSFERENCIA", false);
        Assert.False(sin.FLG_TRANSFERENCIA); Assert.False(sin.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL); Assert.False(sin.FLG_TRANSFERENCIA_SUCURSALES_EMPRESA); Assert.False(sin.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN);
        Assert.True(t.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL);                                                                          // el original no se toca
        Assert.True(TiposMovimientoDatosReglas.Aplicar(t, "FLG_PRODUCCION", true).FLG_PRODUCCION);
        Assert.True(TiposMovimientoDatosReglas.Aplicar(t, "FLG_TRANSFERENCIA", true).FLG_TRANSFERENCIA_ALMACENES_SUCURSAL);              // marcar transferencia no borra su alcance
    }

    [Fact]
    public void Aplicar_OtroTipoDeMotivoBorraElMotivo_YLasListasGuardanSuCodigo()
    {
        var m = TiposMovimientoDatosReglas.Aplicar(T(f: x => { x.COD_TIPO_MOTIVO_DESTINO = 20; x.COD_MOTIVO_DEFECTO = 31; }), "COD_TIPO_MOTIVO_DESTINO", "21");
        Assert.Equal(21, m.COD_TIPO_MOTIVO_DESTINO); Assert.Null(m.COD_MOTIVO_DEFECTO);
        Assert.Equal(7, TiposMovimientoDatosReglas.Aplicar(T(), "COD_TIPO_ESTADO_RELACIONADO", "7").COD_TIPO_ESTADO_RELACIONADO);
        Assert.Equal("R", TiposMovimientoDatosReglas.Aplicar(T(), "COD_REQUISITO_LECTURA", "R").COD_REQUISITO_LECTURA);
        Assert.Equal("5", TiposMovimientoDatosReglas.Aplicar(T(), "COD_TIPO_ENTIDAD_ASOCIADA", "5").COD_TIPO_ENTIDAD_ASOCIADA);
        Assert.Null(TiposMovimientoDatosReglas.Aplicar(T(f: x => x.COD_TIPO_ESTADO_RELACIONADO = 7), "COD_TIPO_ESTADO_RELACIONADO", null).COD_TIPO_ESTADO_RELACIONADO);
    }

    [Fact]
    public void Bloqueo_Y_Rechazo()
    {
        Assert.Contains("Transferencia", TiposMovimientoDatosReglas.Bloqueo(T(), "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL"));
        Assert.Contains("Transferencia", TiposMovimientoDatosReglas.Bloqueo(T(), "FLG_TRANSFERENCIA_UBICACIONES_ALMACEN"));
        Assert.Contains("Transferencia", TiposMovimientoDatosReglas.Bloqueo(T(), "FLG_TRANSFERENCIA_SUCURSALES_EMPRESA"));
        Assert.Null(TiposMovimientoDatosReglas.Bloqueo(T(f: x => x.FLG_TRANSFERENCIA = true), "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL"));
        Assert.Null(TiposMovimientoDatosReglas.Bloqueo(T(f: x => x.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL = true), "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL"));       // ya marcado: se puede quitar
        Assert.Contains("tipo de motivo", TiposMovimientoDatosReglas.Bloqueo(T(), "COD_MOTIVO_DEFECTO"));
        Assert.Null(TiposMovimientoDatosReglas.Bloqueo(T(f: x => x.COD_TIPO_MOTIVO_DESTINO = 20), "COD_MOTIVO_DEFECTO"));
        Assert.Null(TiposMovimientoDatosReglas.Bloqueo(T(), "FLG_PRODUCCION"));
        Assert.NotNull(TiposMovimientoDatosReglas.Rechazo(T(), "DES_TIPO_MOVIMIENTO", " "));
        Assert.Null(TiposMovimientoDatosReglas.Rechazo(T(), "DES_OBSERVACION", ""));
        Assert.Null(TiposMovimientoDatosReglas.Rechazo(T(), "COD_TIPO_ENTIDAD_ASOCIADA", null));
        Assert.NotNull(TiposMovimientoDatosReglas.Rechazo(T(), "FLG_TRANSFERENCIA_UBICACIONES_ALMACEN", true));
    }

    [Fact]
    public void Dto_LlevaTodoLoDelDialogo_YLosOpcionalesVaciosVanNulos()
    {
        var t = T(f: x => { x.COD_TIPO_ENTIDAD_ASOCIADA = ""; x.DES_OBSERVACION = " "; x.COD_REQUISITO_LECTURA = "O"; x.COD_TIPO_ESTADO = 1; x.COD_ESTADO = 2; x.FLG_PRODUCCION = true; });
        var d = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(TiposMovimientoDatosReglas.Dto(t))).RootElement;
        foreach (var n in new[] { "COD_CLASE_MOVIMIENTO", "COD_TIPO_MOVIMIENTO", "DES_TIPO_MOVIMIENTO", "FLG_PRODUCCION", "FLG_TRANSFERENCIA_UBICACIONES_ALMACEN", "COD_TIPO_ESTADO_RELACIONADO", "COD_TIPO_MOTIVO_DESTINO", "COD_MOTIVO_DEFECTO", "IMG_ICONO", "COD_ESTADO", "COD_REQUISITO_LECTURA", "COD_TIPO_MOVIMIENTO_SINCRONIZADO" })
            Assert.True(d.TryGetProperty(n, out _), n);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("COD_TIPO_ENTIDAD_ASOCIADA").ValueKind); Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("DES_OBSERVACION").ValueKind);
        Assert.Equal("O", d.GetProperty("COD_REQUISITO_LECTURA").GetString());
        var destino = T(); TiposMovimientoDatosReglas.Copiar(t, destino);
        Assert.True(destino.FLG_PRODUCCION); Assert.Null(destino.COD_ESTADO);                                                          // solo los campos de la matriz
    }

    // ── pantalla ──
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new(); public List<string> Cuerpos = new(); public List<string> Gets = new(); public HttpStatusCode Responde = HttpStatusCode.OK;
        public Dictionary<string, TipoMov> Frescos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); if (Responde != HttpStatusCode.OK) return new HttpResponseMessage(Responde) { Content = JsonContent.Create(new { Success = false, Message = "La base dijo que no." }) }; }
            else Gets.Add(u);
            object data = r.Method != HttpMethod.Get ? true
                : u.Contains("tipos-movimiento/loadcombos") ? new { TiposEntidades = new[] { new { Id = "1", Texto = "CLIENTE" } }, TiposMotivos = new[] { new { Id = "20", Texto = "MOTIVO DE ALMACEN" } }, TiposEstados = new[] { new { Id = "88", Texto = "ESTADO DE ORDEN" } } }
                : u.Contains("motivos/por-tipo/20") ? new[] { new { COD_MOTIVO = (int?)31, DES_MOTIVO = "AJUSTE" } }
                : u.Contains("tipos-movimiento/") && u.Split('/').Length >= 6 ? (object)(Frescos.TryGetValue(u.Split('/')[^1].Split('?')[0], out var f) ? f : new object())
                : new object[0];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    H Prepara()
    {
        var h = new H();
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        return h;
    }

    static TipoMov Fresco(TipoMov t) => System.Text.Json.JsonSerializer.Deserialize<TipoMov>(System.Text.Json.JsonSerializer.Serialize(t))!;
    IRenderedComponent<TiposMovimientoMatrizDatos> Pinta(List<TipoMov> tipos, H? h = null, bool soloLectura = false)
    {
        if (h is not null) foreach (var t in tipos) h.Frescos[t.COD_TIPO_MOVIMIENTO] = Fresco(t);
        return RenderComponent<TiposMovimientoMatrizDatos>(p => p.Add(x => x.CodClase, "ALM").Add(x => x.Tipos, tipos).Add(x => x.ReadOnly, soloLectura));
    }
    static System.Text.Json.JsonElement P(System.Text.Json.JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public void LaMatriz_FilasPorTipo_ColumnasPorDato_YSeTranspone()
    {
        Prepara();
        var c = Pinta(new() { T("001", x => x.FLG_PRODUCCION = true), T("002") });
        Assert.Equal(new[] { "001", "002" }, c.FindAll("tbody tr").Select(r => r.GetAttribute("data-fila")).ToArray());
        Assert.Equal(TiposMovimientoDatosReglas.Campos.Count, c.FindAll("thead th").Count);
        Assert.True(c.Find("[data-celda='001|FLG_PRODUCCION'] input").HasAttribute("checked")); Assert.False(c.Find("[data-celda='002|FLG_PRODUCCION'] input").HasAttribute("checked"));
        c.Find("[data-transponer]").Click();
        Assert.Equal("si", c.Find("[data-matriz]").GetAttribute("data-transpuesta"));
        Assert.Equal(TiposMovimientoDatosReglas.Campos.Where(x => x.Id != "DES_TIPO_MOVIMIENTO").Select(x => x.Id).ToArray(), c.FindAll("tbody tr").Select(r => r.GetAttribute("data-fila")).ToArray());
        Assert.Equal(3, c.FindAll("thead th").Count);
        Assert.True(c.Find("[data-celda='001|FLG_PRODUCCION'] input").HasAttribute("checked"));
    }

    [Fact]
    public void TodosLosCombosDelDialogo_EstanEnLaMatriz_ConSusListas()
    {
        Prepara();
        var c = Pinta(new() { T("001", x => { x.COD_TIPO_MOTIVO_DESTINO = 20; }), T("002") });
        c.WaitForState(() => c.FindAll("[data-celda='001|COD_MOTIVO_DEFECTO'] option").Count == 2, TimeSpan.FromSeconds(5));
        foreach (var id in new[] { "COD_TIPO_ENTIDAD_ASOCIADA", "COD_TIPO_MOVIMIENTO_SINCRONIZADO", "COD_REQUISITO_LECTURA", "COD_TIPO_ESTADO_RELACIONADO", "COD_TIPO_MOTIVO_DESTINO", "COD_MOTIVO_DEFECTO" }) Assert.NotNull(c.Find($"[data-celda='001|{id}'] select"));
        Assert.NotNull(c.Find("th.mtd-fila [data-celda='001|DES_TIPO_MOVIMIENTO'] input[type='text']")); Assert.NotNull(c.Find("[data-celda='001|DES_OBSERVACION'] input[type='text']"));
        Assert.Contains("CLIENTE", c.Find("[data-celda='001|COD_TIPO_ENTIDAD_ASOCIADA']").TextContent); Assert.Contains("ESTADO DE ORDEN", c.Find("[data-celda='001|COD_TIPO_ESTADO_RELACIONADO']").TextContent);
        Assert.Contains("O - Optativa", c.Find("[data-celda='001|COD_REQUISITO_LECTURA']").TextContent); Assert.Contains("MOTIVO DE ALMACEN", c.Find("[data-celda='001|COD_TIPO_MOTIVO_DESTINO']").TextContent);
        Assert.Contains("AJUSTE", c.Find("[data-celda='001|COD_MOTIVO_DEFECTO']").TextContent);
        Assert.Contains("002 · Tipo 002", c.Find("[data-celda='001|COD_TIPO_MOVIMIENTO_SINCRONIZADO']").TextContent);                   // los tipos de la misma clase
    }

    [Fact]
    public void MarcarUnaCasilla_LeeElRegistroFresco_Y_GuardaConPutALaRutaDeTiposDeMovimiento()
    {
        var h = Prepara();
        var enLista = T("001"); var fresco = T("001", x => { x.COD_REQUISITO_LECTURA = "O"; x.COD_TIPO_ENTIDAD_ASOCIADA = "1"; });
        var c = Pinta(new() { enLista }); h.Frescos["001"] = fresco;
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.WaitForState(() => c.FindAll("[data-guardar='001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Contains(h.Gets, g => g.EndsWith("/tipos-movimiento/ALM/001"));
        Assert.Equal("PUT /api/v1/logistica/tipos-movimiento", h.Llamadas[0]);
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.True(P(b, "FLG_PRODUCCION").GetBoolean()); Assert.Equal("O", P(b, "COD_REQUISITO_LECTURA").GetString()); Assert.Equal("1", P(b, "COD_TIPO_ENTIDAD_ASOCIADA").GetString());   // lo que la lista no traia sale del registro fresco
        c.WaitForState(() => enLista.FLG_PRODUCCION == true, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ElegirDeUnaLista_Y_EditarUnTexto_Guardan()
    {
        var h = Prepara();
        var tipo = T("001");
        var c = Pinta(new() { tipo }, h);
        c.WaitForState(() => c.FindAll("[data-celda='001|COD_REQUISITO_LECTURA'] option").Count == 4, TimeSpan.FromSeconds(5));
        c.Find("[data-celda='001|COD_REQUISITO_LECTURA'] select").Change("R");
        c.WaitForState(() => c.FindAll("[data-guardar='001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("R", P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement, "COD_REQUISITO_LECTURA").GetString());
        c.WaitForState(() => tipo.COD_REQUISITO_LECTURA == "R", TimeSpan.FromSeconds(5));
        c.Find("[data-celda='001|DES_TIPO_MOVIMIENTO'] input").Change("  Salida por produccion ");
        c.WaitForState(() => c.FindAll("[data-guardar='001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 2, TimeSpan.FromSeconds(5));
        Assert.Equal("Salida por produccion", P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[1]).RootElement, "DES_TIPO_MOVIMIENTO").GetString());
    }

    [Fact]
    public void UnaCeldaBloqueada_NoSeCambia_LaDescripcionNoSeVacia_YLaBaseQueRechazaNoCambiaNada()
    {
        var h = Prepara();
        var tipo = T("001");
        var c = Pinta(new() { tipo }, h);
        var alcance = c.Find("[data-celda='001|FLG_TRANSFERENCIA_ALMACENES_SUCURSAL']");
        Assert.True(alcance.QuerySelector("input")!.HasAttribute("disabled")); Assert.Contains("Transferencia", alcance.GetAttribute("title"));
        Assert.True(c.Find("[data-celda='001|COD_MOTIVO_DEFECTO'] select").HasAttribute("disabled"));
        c.Find("[data-celda='001|DES_TIPO_MOVIMIENTO'] input").Change("");
        Thread.Sleep(200);
        Assert.Empty(h.Llamadas);
        h.Responde = HttpStatusCode.BadRequest;
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.WaitForState(() => c.FindAll("[data-guardar='001']").Count > 0, TimeSpan.FromSeconds(5)); c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Thread.Sleep(200);
        Assert.NotEqual(true, tipo.FLG_PRODUCCION);
    }

    [Fact]
    public void UnValorFueraDeLaLista_SeMuestraIgual_YSoloLecturaNoDejaCambiar()
    {
        var h = Prepara();
        var c = Pinta(new() { T("001", x => x.COD_TIPO_ENTIDAD_ASOCIADA = "99") });
        c.WaitForState(() => c.FindAll("[data-celda='001|COD_TIPO_ENTIDAD_ASOCIADA'] option").Count >= 2, TimeSpan.FromSeconds(5));
        Assert.Contains(c.FindAll("[data-celda='001|COD_TIPO_ENTIDAD_ASOCIADA'] option"), o => o.GetAttribute("value") == "99" && o.HasAttribute("selected"));
        var l = Pinta(new() { T("002") }, h, soloLectura: true);
        Assert.All(l.FindAll("[data-celda] input"), i => Assert.True(i.HasAttribute("disabled")));
        Assert.All(l.FindAll("[data-celda] select"), i => Assert.True(i.HasAttribute("disabled")));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void LosCambios_QuedanPendientes_ConDiscoJuntoALaDescripcion_ySeGuardanJuntosEnUnPut()
    {
        var h = Prepara();
        var tipo = T("001", x => x.FLG_TRANSFERENCIA = true);
        var c = Pinta(new() { tipo, T("002") }, h);
        Assert.Empty(c.FindAll("[data-guardar]"));
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.Find("[data-celda='001|FLG_TRANSFERENCIA_ALMACENES_SUCURSAL'] input").Change(true);
        Assert.Empty(h.Llamadas); Assert.Equal("si", c.Find("[data-celda='001|FLG_PRODUCCION']").GetAttribute("data-cambiada"));
        Assert.NotNull(c.Find("tr[data-fila='001'] th.mtd-fila [data-guardar='001']")); Assert.Empty(c.FindAll("[data-guardar='002']"));
        c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        var b = System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement;
        Assert.True(P(b, "FLG_PRODUCCION").GetBoolean()); Assert.True(P(b, "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL").GetBoolean());
        c.WaitForState(() => c.FindAll("[data-guardar]").Count == 0, TimeSpan.FromSeconds(5));
        Assert.Single(h.Llamadas);
    }

    [Fact]
    public void Descartar_Y_Transpuesta()
    {
        var h = Prepara();
        var tipo = T("001");
        var c = Pinta(new() { tipo }, h);
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.Find("[data-descartar='001']").Click();
        Assert.Empty(c.FindAll("[data-guardar]")); Assert.NotEqual(true, tipo.FLG_PRODUCCION);
        c.Find("[data-transponer]").Click();
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        Assert.NotNull(c.Find("thead th [data-guardar='001']"));
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void LaDescripcion_SeEditaEnLaCabeceraDeLaFila_ConElDisco_YNoEsUnaColumna()
    {
        var h = Prepara();
        var tipo = T("001");
        var c = Pinta(new() { tipo, T("002") }, h);
        Assert.Empty(c.FindAll("td[data-celda$='DES_TIPO_MOVIMIENTO']"));
        c.Find("tr[data-fila='001'] th.mtd-fila [data-celda='001|DES_TIPO_MOVIMIENTO'] input").Change(" Salida por produccion ");
        Assert.Empty(h.Llamadas); Assert.Contains("mtd-cambio", c.Find("[data-celda='001|DES_TIPO_MOVIMIENTO']").ClassName);
        c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Llamadas.Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal("Salida por produccion", P(System.Text.Json.JsonDocument.Parse(h.Cuerpos[0]).RootElement, "DES_TIPO_MOVIMIENTO").GetString());
        c.WaitForState(() => tipo.DES_TIPO_MOVIMIENTO == "Salida por produccion", TimeSpan.FromSeconds(5));
        c.Find("[data-celda='002|DES_TIPO_MOVIMIENTO'] input").Change("  ");                                  // vacia: no se acepta
        Assert.Empty(c.FindAll("[data-guardar]"));
    }

    [Fact]
    public void VolverAlValorOriginalQuitaLoPendiente_YSiFaltaLaDescripcionDelRegistroDiceCualEs()
    {
        var h = Prepara();
        var enLista = T("001"); var fresco = T("001", x => x.DES_TIPO_MOVIMIENTO = "");                       // el registro fresco no tiene descripcion
        var c = Pinta(new() { enLista }); h.Frescos["001"] = fresco;
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(false);
        Assert.Empty(c.FindAll("[data-guardar]"));
        c.Find("[data-celda='001|FLG_PRODUCCION'] input").Change(true);
        c.Find("[data-guardar='001']").Click();
        c.WaitForState(() => h.Gets.Any(g => g.EndsWith("/tipos-movimiento/ALM/001")), TimeSpan.FromSeconds(5));
        Thread.Sleep(300);
        Assert.Empty(h.Llamadas); Assert.Single(c.FindAll("[data-guardar]"));
        Assert.NotEmpty(TiposMovimientoDatosReglas.Faltantes(fresco)); Assert.Contains("Descripción", TiposMovimientoDatosReglas.Faltantes(fresco));
    }
}
