using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Administracion;
using KONSolutions.Web.Pages.Administracion;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Programacion de turnos: cada cajero lleva su caja (de la sucursal y zona del turno); una caja un solo cajero por turno; los demas trabajadores no llevan caja.</summary>
public class ProgramacionCajaTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Gets = new(), Llamadas = new(), Cuerpos = new();
        public List<ProgramacionTrabajador> Trabajadores = new()
        {
            new() { COD_ENTIDAD = 89, DES_NOMBRE_COMPLETO = "TORRES PATRICIA", DES_CARGOS = "CAJERO", DES_AREAS = "CAJA", FLG_CAJERO = true },
            new() { COD_ENTIDAD = 93, DES_NOMBRE_COMPLETO = "GARCIA MARIA", DES_CARGOS = "CAJERO", DES_AREAS = "CAJA", FLG_CAJERO = true },
            new() { COD_ENTIDAD = 50, DES_NOMBRE_COMPLETO = "MENDOZA SOFIA", DES_CARGOS = "MOZO", DES_AREAS = "SALON" },
        };
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = true }) }; }
            Gets.Add(u);
            object d = u.Contains("/programacion-turnos/cajas") ? new List<ComboboxItem> { new() { Id = "00001", Texto = "CAJA 1 PISO 1 (serie 2)" }, new() { Id = "00002", Texto = "CAJA 1 PISO 2 (serie 3)" } }
                : u.Contains("/programacion-turnos/trabajadores") ? Trabajadores
                : u.Contains("/combobox/") ? new List<ComboboxItem> { new() { Id = "000", Texto = "PISO 1" }, new() { Id = "001", Texto = "PISO 2" } }
                : u.Contains("/lineas") || u.Contains("/roles") ? new List<object>()
                : new List<ComboboxItem> { new() { Id = "00003", Texto = "RESTAURANTE MAYOLO" } };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = d }) };
        }
    }

    IRenderedComponent<MudDialogProvider>? _dlg;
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

    static ProgramacionTurno Fila(decimal ent, string nombre, string? caja = null) => new() { COD_SUCURSAL = "00003", COD_ZONIFICACION = "000", FEC_TURNO = new DateTime(2026, 11, 23), COD_TURNO = "002", COD_ENTIDAD_TRABAJADOR = ent, DES_NOMBRE_COMPLETO = nombre, COD_CAJA = caja, DES_CARGOS = ent == 50 ? "MOZO" : "CAJERO", DES_AREAS = ent == 50 ? "SALON" : "CAJA" };

    async Task<IRenderedComponent<MudDialogProvider>> Abre(List<ProgramacionTurno>? existentes = null)
    {
        var ds = Services.GetRequiredService<IDialogService>();
        var p = new DialogParameters { ["Fecha"] = new DateTime(2026, 11, 23), ["SucursalInicial"] = "00003", ["ZonaInicial"] = "000", ["TurnoInicial"] = "002", ["HastaInicial"] = (DateTime?)new DateTime(2026, 11, 23) };
        if (existentes is not null) p["Existentes"] = existentes;
        await ds.ShowAsync<ProgramacionTurnosAsignarDialog>("Turno", p, new DialogOptions { MaxWidth = MaxWidth.Large });
        for (var i = 0; i < 50 && !(_dlg!.Markup.Contains("MENDOZA SOFIA")); i++) await Task.Delay(40);
        _dlg!.Render();
        return _dlg;
    }

    static async Task Espera(Func<bool> c) { for (var i = 0; i < 50 && !c(); i++) await Task.Delay(40); }
    IEnumerable<AngleSharp.Dom.IElement> Filas(IRenderedComponent<MudDialogProvider> d) => d.FindAll("tbody tr").Where(t => t.QuerySelector("td") is not null);
    static AngleSharp.Dom.IElement Fila(IRenderedComponent<MudDialogProvider> d, string nombre) => d.FindAll("tbody tr").First(t => t.TextContent.Contains(nombre));
    void Marca(IRenderedComponent<MudDialogProvider> d, string nombre) { Fila(d, nombre).Click(); d.Render(); }
    static IEnumerable<AriaCombo<ComboboxItem>> CombosCaja(IRenderedComponent<MudDialogProvider> d) => d.FindComponents<AriaCombo<ComboboxItem>>().Where(x => x.Instance.Label == "Caja").Select(x => x.Instance);

    [Fact]
    public async Task Cajas_SeCargan_PorSucursalYZona_DeLaProgramacionApi()
    {
        var h = Prepara(); await Abre();
        Assert.Contains(h.Gets, g => g.Contains("/programacion-turnos/cajas") && g.Contains("sucursal=00003") && g.Contains("zona=000"));
    }

    [Fact]
    public async Task Cajero_Marcado_PideSuCaja_ElMozoNo()
    {
        Prepara(); var d = await Abre();
        Assert.Empty(CombosCaja(d)); Marca(d, "MENDOZA SOFIA"); Assert.Empty(CombosCaja(d));       // el mozo no lleva caja
        Assert.Null(d.FindAll("[data-aviso='caja']").FirstOrDefault());
        Marca(d, "TORRES PATRICIA");
        Assert.Single(CombosCaja(d)); Assert.Contains("elige la caja de TORRES PATRICIA", d.Find("[data-aviso='caja']").TextContent);
        Assert.Equal(2, CombosCaja(d).First().Items.Count());
    }

    [Fact]
    public async Task DosCajeros_CadaUnoConSuCaja_Guardan_ConSuCajaCadaUno()
    {
        var h = Prepara(); var d = await Abre();
        Marca(d, "TORRES PATRICIA"); Marca(d, "GARCIA MARIA"); Marca(d, "MENDOZA SOFIA");
        Assert.Equal(2, CombosCaja(d).Count());
        var combos = CombosCaja(d).ToList(); await d.InvokeAsync(() => combos[0].ValueChanged.InvokeAsync("00001")); d.Render();
        Assert.Contains("elige la caja de TORRES PATRICIA", d.Find("[data-aviso='caja']").TextContent);
        combos = CombosCaja(d).ToList(); await d.InvokeAsync(() => combos[1].ValueChanged.InvokeAsync("00001")); d.Render();
        Assert.Contains("La caja 00001 la tendrían 2 cajeros", d.Find("[data-aviso='caja']").TextContent);
        combos = CombosCaja(d).ToList(); await d.InvokeAsync(() => combos[1].ValueChanged.InvokeAsync("00002")); d.Render();
        Assert.Empty(d.FindAll("[data-aviso='caja']"));
        d.FindAll("button").First(b => b.TextContent.Contains("Asignar")).Click(); await Espera(() => h.Llamadas.Count == 1);
        Assert.Equal("POST /api/v1/administracion/programacion-turnos/lote", h.Llamadas[0]);
        var b = h.Cuerpos[0]; Assert.Contains("\"COD_CAJA\":\"00001\"", b, StringComparison.OrdinalIgnoreCase); Assert.Contains("\"COD_CAJA\":\"00002\"", b, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(b, "\"COD_CAJA\":null", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Count);   // el mozo sin caja
    }

    [Fact]
    public async Task Modificar_CargaLaCajaDeCadaCajeroYLaConserva()
    {
        var h = Prepara();
        var d = await Abre(new() { Fila(89, "TORRES PATRICIA", "00001"), Fila(93, "GARCIA MARIA", "00002"), Fila(50, "MENDOZA SOFIA") });
        await Espera(() => CombosCaja(d).Count() == 2); d.Render();
        var combos = CombosCaja(d).ToList();
        Assert.Equal(2, combos.Count); Assert.Equal(new[] { "00001", "00002" }, combos.Select(c => c.Value).OrderBy(x => x).ToArray());
        Assert.Empty(d.FindAll("[data-aviso='caja']"));                                  // dos cajeros con cajas distintas: se puede guardar
    }

    [Fact]
    public async Task Modificar_AgregarUnTrabajadorNuevo_NoPierdeLasCajasDeLosDemas()
    {
        var h = Prepara();
        var d = await Abre(new() { Fila(89, "TORRES PATRICIA", "00001") });
        Marca(d, "MENDOZA SOFIA"); await Espera(() => h.Gets.Count > 0);
        Assert.Single(CombosCaja(d)); Assert.Equal("00001", CombosCaja(d).First().Value); Assert.Empty(d.FindAll("[data-aviso='caja']"));
        d.FindAll("button").First(b => b.TextContent.Contains("Guardar cambios")).Click(); await Espera(() => h.Llamadas.Count == 1);
        Assert.Equal("PUT /api/v1/administracion/programacion-turnos/modificar", h.Llamadas[0]);
        var b = h.Cuerpos[0]; Assert.Contains("\"COD_ENTIDAD_TRABAJADOR\":50", b, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"COD_ENTIDAD_TRABAJADOR\":89", System.Text.RegularExpressions.Regex.Replace(b, "\"AGREGAR\".*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline), StringComparison.OrdinalIgnoreCase);   // la cajera existente no se quita ni se vuelve a agregar
    }
}
