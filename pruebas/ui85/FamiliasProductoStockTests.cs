using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;
using Familia = KONSolutions.Shared.Models.Estandar.FamiliasProducto;

/// <summary>Familia de productos: control de stock / produccion a pedido inmediato / programado. Solo una, y solo si la familia es un bien.</summary>
public class FamiliasProductoStockTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Escrituras = new(), Cuerpos = new(); public Familia? Fresco;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            if (r.Method != HttpMethod.Get) { Escrituras.Add(r.Method + " " + r.RequestUri!.PathAndQuery); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = new { Estado = "OK" } }) }; }
            var u = r.RequestUri!.PathAndQuery;
            object? d = u.Contains("loadcombos", StringComparison.OrdinalIgnoreCase) ? new { CodTipoEstado = 0, Grupos = new object[0], TiposProducto = new object[0], Cubso = new object[0], TiposValorCalculo = new object[0], UnidadesMedida = new object[0], Estados = new object[0] }
                : u.Contains("/procesos/combobox", StringComparison.OrdinalIgnoreCase) ? new object[] { new { Id = "COCIN", Texto = "COCINA" }, new { Id = "BARRA", Texto = "BARRA" } }
                : u.Contains("combobox", StringComparison.OrdinalIgnoreCase) ? new object[0] : (object?)Fresco;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
    }
    IRenderedComponent<MudDialogProvider>? _dlg; H _h = new();
    async Task Abre(Familia item)
    {
        _h = new H { Fresco = item };
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>(); Services.AddScoped<AccessLogService>(); Services.AddScoped<ColorClipboardService>();
        Services.AddScoped(sp => new CatalogoService<KONSolutions.Shared.Models.Entorno.BancoColor, KONSolutions.Shared.Models.Entorno.BancoColorDto>(sp.GetRequiredService<HttpClient>(), sp.GetRequiredService<AccessLogService>(), sp.GetRequiredService<ErrorLogService>(), ApiRoutes.Entorno.BancoColores, "BANCO_COLORES"));
        ComponentFactories.AddStub<CrudDialogActions>("<button data-accion='guardar' type='submit'>Guardar</button>");
        ComponentFactories.AddStub<EstadoCombo>(); ComponentFactories.AddStub<CrudDialogTitle>(); ComponentFactories.AddStub<CampoTexto>(); ComponentFactories.AddStub<ImagePicker>(); ComponentFactories.AddStub<PanelAuditoria>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); _dlg = RenderComponent<MudDialogProvider>();
        await Services.GetRequiredService<IDialogService>().ShowAsync<FamiliasProductoDialog>("Familia", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update });
        for (var i = 0; i < 60 && _dlg.FindAll("[data-opcion]").Count < 4; i++) await Task.Delay(40);
        _dlg.Render();
    }
    static Familia F(bool? bien, bool cs = false, bool pi = false, bool pp = false) => new() { COD_GRUPO_PRODUCTO = "00024", COD_FAMILIA_PRODUCTO = "00001", COD_FAMILIA_PRODUCTO_ALIAS = "A1", DES_FAMILIA_PRODUCTO = "COMBOS", FLG_BIEN = bien, FLG_CONTROL_STOCK = cs, FLG_PRODUCCION_A_PEDIDO_INMEDIATO = pi, FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = pp, COD_TIPO_PRODUCTO = "T", COD_PARTIDA_ARANCELARIA = "1" };
    MudRadioGroup<string> Grupo => _dlg!.FindComponent<MudRadioGroup<string>>().Instance;
    bool Desactivada(string op) => _dlg!.FindComponents<MudRadio<string>>().First(r => r.Instance.Value == (op == "ninguna" ? "" : op)).Instance.Disabled;

    [Fact]
    public void Reglas_SoloUnaOpcion_YSoloBienes()
    {
        var m = F(true); Assert.Equal("", FamiliasProductoReglas.Opcion(m));
        FamiliasProductoReglas.Aplicar(m, FamiliasProductoReglas.ControlStock); Assert.Equal("stock", FamiliasProductoReglas.Opcion(m)); Assert.True(m.FLG_CONTROL_STOCK); Assert.False(m.FLG_PRODUCCION_A_PEDIDO_INMEDIATO); Assert.False(m.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO);
        FamiliasProductoReglas.Aplicar(m, FamiliasProductoReglas.PedidoProgramado); Assert.False(m.FLG_CONTROL_STOCK); Assert.True(m.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO); Assert.Equal("programado", FamiliasProductoReglas.Opcion(m));
        FamiliasProductoReglas.Aplicar(m, FamiliasProductoReglas.PedidoInmediato); Assert.True(m.FLG_PRODUCCION_A_PEDIDO_INMEDIATO); Assert.False(m.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO);
        FamiliasProductoReglas.CambiaBien(m, false); Assert.Equal("", FamiliasProductoReglas.Opcion(m)); Assert.False(m.FLG_PRODUCCION_A_PEDIDO_INMEDIATO);        // deja de ser bien: se apagan
        FamiliasProductoReglas.Aplicar(m, FamiliasProductoReglas.ControlStock); Assert.False(m.FLG_CONTROL_STOCK);                                                   // no bien: no se puede marcar
        FamiliasProductoReglas.CambiaBien(m, true); FamiliasProductoReglas.Aplicar(m, FamiliasProductoReglas.ControlStock); Assert.True(m.FLG_CONTROL_STOCK);
        FamiliasProductoReglas.Aplicar(m, null); Assert.Equal("", FamiliasProductoReglas.Opcion(m));
    }

    [Fact]
    public async Task Dialogo_MuestraLaOpcionDeLaFamilia_ElegirOtraApagaLaAnterior_YSeGuardaConLasTresBanderas()
    {
        await Abre(F(true, cs: true));
        Assert.Equal("stock", Grupo.Value);
        await _dlg!.InvokeAsync(() => Grupo.ValueChanged.InvokeAsync("inmediato")); _dlg.Render();
        Assert.Equal("inmediato", Grupo.Value);
        _dlg.Find("form").Submit(); for (var i = 0; i < 60 && _h.Escrituras.Count == 0; i++) await Task.Delay(40);
        using var doc = JsonDocument.Parse(_h.Cuerpos[0]); JsonElement P(string n) => doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).Value;
        Assert.False(P("FLG_CONTROL_STOCK").GetBoolean()); Assert.True(P("FLG_PRODUCCION_A_PEDIDO_INMEDIATO").GetBoolean()); Assert.False(P("FLG_PRODUCCION_A_PEDIDO_PROGRAMADO").GetBoolean());
    }

    [Fact]
    public async Task Dialogo_SiNoEsBien_LasOpcionesEstanDeshabilitadas_YAlDejarDeSerBienSeApagan()
    {
        await Abre(F(false));
        foreach (var o in new[] { "ninguna", "stock", "inmediato", "programado" }) Assert.True(Desactivada(o), o);
        await Abre2Bien();
    }

    async Task Abre2Bien()
    {
        // al marcar "Bien" las opciones se habilitan; al desmarcarlo, la opcion elegida se apaga
        var sw = _dlg!.FindComponents<MudSwitch<bool?>>().First(); await _dlg.InvokeAsync(() => sw.Instance.ValueChanged.InvokeAsync(true)); _dlg.Render();
        foreach (var o in new[] { "ninguna", "stock", "inmediato", "programado" }) Assert.False(Desactivada(o), o);
        await _dlg.InvokeAsync(() => Grupo.ValueChanged.InvokeAsync("stock")); _dlg.Render(); Assert.Equal("stock", Grupo.Value);
        await _dlg.InvokeAsync(() => sw.Instance.ValueChanged.InvokeAsync(false)); _dlg.Render();
        Assert.Equal("", Grupo.Value); foreach (var o in new[] { "stock", "programado" }) Assert.True(Desactivada(o), o);
    }

    [Fact]
    public async Task Proceso_LaFamiliaMuestraSuProceso_SeCambia_YSeGuardaConElProceso()
    {
        var f = F(true, pi: true); f.COD_PROCESO = "COCIN"; await Abre(f);
        var combo = _dlg!.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label.StartsWith("Proceso"));
        Assert.Equal("COCIN", combo.Instance.Value);
        await _dlg.InvokeAsync(() => combo.Instance.ValueChanged.InvokeAsync("BARRA"));
        _dlg.Find("form").Submit(); for (var i = 0; i < 60 && _h.Escrituras.Count == 0; i++) await Task.Delay(40);
        using var doc = JsonDocument.Parse(_h.Cuerpos[0]); Assert.Equal("BARRA", doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "COD_PROCESO", StringComparison.OrdinalIgnoreCase)).Value.GetString());
    }

    [Fact]
    public async Task Proceso_SinProceso_SeEnviaVacio_ParaQuitarloSiLoTenia()
    {
        await Abre(F(true, pi: true));
        var combo = _dlg!.FindComponents<AriaCombo<ComboboxItem>>().First(x => x.Instance.Label.StartsWith("Proceso")); Assert.True(string.IsNullOrEmpty(combo.Instance.Value));
        _dlg.Find("form").Submit(); for (var i = 0; i < 60 && _h.Escrituras.Count == 0; i++) await Task.Delay(40);
        using var doc = JsonDocument.Parse(_h.Cuerpos[0]); Assert.Equal("", doc.RootElement.EnumerateObject().First(p => string.Equals(p.Name, "COD_PROCESO", StringComparison.OrdinalIgnoreCase)).Value.GetString());
    }
}
