using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Common;
using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Reglas de reparto de propinas (pantalla aparte): generales o por sucursal, % del mozo, empresa, flag del mozo en el saldo y cargos.</summary>
public class PosPropinasReglasTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<(string Metodo, string Url, string Cuerpo)> Escrituras = new(); public List<string> Urls = new();
        public bool SucursalPropia;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery; Urls.Add(u);
            if (r.Method != HttpMethod.Get) { Escrituras.Add((r.Method.Method, u, r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct))); return Json(new { Success = true, Data = 1 }); }
            object data = u.Contains("/propinas/reglas") ? Reglas(u) : u.Contains("sucursales/combobox") ? new[] { new ComboboxItem { Id = "00001", Texto = "CENTRAL" }, new ComboboxItem { Id = "00002", Texto = "MIRAFLORES" } } : new object[0];
            return Json(new { Success = true, Data = data });
        }
        static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = JsonContent.Create(o) };
        PosPropReglas Reglas(string u)
        {
            var suc = u.Contains("sucursal=") ? u.Substring(u.IndexOf("sucursal=") + 9) : "";
            var propia = suc == "" || (suc == "00002" && SucursalPropia);
            return new PosPropReglas { COD_SUCURSAL = suc, FLG_PROPIA = propia, TAS_MOZO = suc == "00002" && SucursalPropia ? 25 : 40, TAS_EMPRESA = 0, FLG_MOZO_SALDO = true, VAL_PUNTOS_MOZO = 2,
                Cargos = { new() { COD_CARGO = 109, DES_CARGO = "JEFE DE COCINA", FLG_PARTICIPA = true, COD_MODO = "P", VAL_VALOR = 3, PERSONAS = 2 }, new() { COD_CARGO = 112, DES_CARGO = "PORTERO", FLG_PARTICIPA = false, COD_MODO = "P", VAL_VALOR = 1, PERSONAS = 1 } } };
        }
    }
    H _h = new();
    static async Task Espera(Func<bool> c) { for (var i = 0; i < 80 && !c(); i++) await Task.Delay(40); }
    async Task<IRenderedComponent<PosPropinasReglas>> Dibuja()
    {
        Services.AddMudServices(); JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_h) { BaseAddress = new Uri("http://x/") }); Services.AddBlazoredLocalStorage(); Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>(); RenderComponent<MudDialogProvider>();
        var c = RenderComponent<PosPropinasReglas>(p => p.Add(x => x.CodAplicacion, "COM").Add(x => x.CodOpcionAplicacion, "PROPR"));
        await Espera(() => c.FindAll("[data-panel='reglas']").Count == 1); c.Render(); return c;
    }

    [Fact]
    public async Task Generales_SeEditanSeGuardanYSePuedenVerTodosLosCargos()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "109" }, c.FindAll("[data-tabla='cargos'] tr[data-cargo]").Select(e => e.GetAttribute("data-cargo")!).ToArray());
        c.Find("[data-campo='todos-cargos']").Change(true); Assert.Equal(2, c.FindAll("[data-tabla='cargos'] tr[data-cargo]").Count);
        c.Find("tr[data-cargo='112'] [data-campo='participa']").Change(true); c.Find("tr[data-cargo='112'] [data-campo='modo']").Change("F"); c.Find("tr[data-cargo='112'] [data-campo='valor']").Change("12.5");
        c.Find("[data-campo='tas-mozo']").Change("35"); c.Find("[data-campo='tas-empresa']").Change("5"); c.Find("[data-campo='flg-mozo-saldo']").Change(false);
        Assert.True(c.Find("[data-campo='puntos-mozo']").HasAttribute("disabled"));
        c.Find("[data-accion='guardar-reglas']").Click(); await Espera(() => _h.Escrituras.Count == 1 && c.FindAll("[data-ok]").Count == 1);
        Assert.Equal("PUT", _h.Escrituras[0].Metodo); Assert.EndsWith("/propinas/reglas", _h.Escrituras[0].Url);
        var cu = _h.Escrituras[0].Cuerpo; Assert.Contains("35", cu); Assert.Contains("112", cu); Assert.Contains("12.5", cu); Assert.Contains("\"F\"", cu);
        c.Find("[data-campo='buscar-cargo']").Input("portero"); Assert.Single(c.FindAll("[data-tabla='cargos'] tr[data-cargo]"));
    }

    [Fact]
    public async Task PorSucursal_SinReglasPropias_UsaLasGeneralesYAlGuardarCreaLasSuyas()
    {
        var c = await Dibuja(); Assert.Equal(3, c.FindAll("[data-campo='sucursal'] option").Count);
        c.Find("[data-campo='sucursal']").Change("00002"); await Espera(() => _h.Urls.Any(u => u.Contains("sucursal=00002")));
        await Espera(() => c.FindAll("[data-usa-generales]").Count == 1); Assert.Empty(c.FindAll("[data-accion='quitar-propias']"));
        c.Find("[data-campo='tas-mozo']").Change("30"); c.Find("[data-accion='guardar-reglas']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.EndsWith("/propinas/reglas?sucursal=00002", _h.Escrituras[0].Url); Assert.Contains("30", _h.Escrituras[0].Cuerpo);
    }

    [Fact]
    public async Task PorSucursal_ConReglasPropias_PuedeVolverALasGenerales()
    {
        _h.SucursalPropia = true; var c = await Dibuja();
        c.Find("[data-campo='sucursal']").Change("00002"); await Espera(() => c.FindAll("[data-propias]").Count == 1); Assert.Equal("25", c.Find("[data-campo='tas-mozo']").GetAttribute("value"));
        _h.SucursalPropia = false; c.Find("[data-accion='quitar-propias']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Equal("DELETE", _h.Escrituras[0].Metodo); Assert.EndsWith("/propinas/reglas?sucursal=00002", _h.Escrituras[0].Url); await Espera(() => c.FindAll("[data-usa-generales]").Count == 1);
    }

    [Fact]
    public async Task Periodicidad_SeEligeYSeGuarda()
    {
        var c = await Dibuja();
        Assert.Equal(new[] { "L", "T", "D", "S", "M" }, c.FindAll("[data-periodicidad] [data-periodicidad-opcion]").Select(e => e.GetAttribute("data-periodicidad-opcion")!).ToArray());
        c.Find("[data-periodicidad-opcion='T']").Click(); Assert.Contains("no se cierra", c.Find("[data-periodicidad-ayuda]").TextContent);
        c.Find("[data-periodicidad-opcion='S']").Click(); Assert.Equal("true", c.Find("[data-periodicidad-opcion='S']").GetAttribute("aria-pressed"));
        c.Find("[data-accion='guardar-reglas']").Click(); await Espera(() => _h.Escrituras.Count == 1);
        Assert.Contains("\"COD_PERIODICIDAD\":\"S\"", _h.Escrituras[0].Cuerpo, StringComparison.OrdinalIgnoreCase);
    }
}
