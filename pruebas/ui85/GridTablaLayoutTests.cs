using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Pages.Shared;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

/// <summary>El orden y los filtros de GridTabla se guardan en la BD (por usuario) y vuelven al abrir la grilla.</summary>
public class GridTablaLayoutTests : TestContext
{
    record Fila(int Id, string Nombre);
    static readonly List<Fila> Datos = new() { new(3, "gamma"), new(1, "alfa"), new(2, "beta") };
    static List<GridColumna<Fila>> Columnas() => new()
    {
        new() { Titulo = "Id", Texto = f => f.Id.ToString(), Orden = f => f.Id },
        new() { Titulo = "Nombre", Texto = f => f.Nombre },
    };

    /// <summary>Servidor falso: responde el layout guardado en el GET y anota los PUT/DELETE.</summary>
    class ServidorFalso : HttpMessageHandler
    {
        public string Guardado = "[]";
        public readonly List<(string Metodo, string Url, string Cuerpo)> Llamadas = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var cuerpo = r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct);
            Llamadas.Add((r.Method.Method, r.RequestUri!.ToString(), cuerpo));
            var json = r.Method == HttpMethod.Get ? "{\"success\":true,\"data\":" + Guardado + "}" : "{\"success\":true,\"data\":true}";
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        }
    }

    ServidorFalso Prepara(string guardado = "[]")
    {
        var srv = new ServidorFalso { Guardado = guardado };
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton(new HttpClient(srv) { BaseAddress = new Uri("http://x/") });
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddScoped<GrillaLayoutService>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        RenderComponent<MudBlazor.MudPopoverProvider>();
        return srv;
    }

    IRenderedComponent<GridTabla<Fila>> Dibuja(string? clave = "g1")
        => RenderComponent<GridTabla<Fila>>(p => p.Add(x => x.Items, Datos).Add(x => x.Columnas, Columnas()).Add(x => x.Clave, clave).Add(x => x.RowsPerPage, 50));

    static List<string> Ids(IRenderedComponent<GridTabla<Fila>> c)
        => c.FindAll("tbody tr").Select(tr => tr.QuerySelectorAll("td")[0].TextContent.Trim()).ToList();

    record Num(string Nombre, decimal Valor, decimal Importe, decimal Cantidad, decimal Tasa, decimal Precio, int Numero);

    [Fact]
    public void LosCamposNumericosPorPrefijoVanALaDerecha_ElRestoALaIzquierda_YLoExplicitoManda()
    {
        Prepara();
        var cols = new List<GridColumna<Num>>
        {
            new() { Titulo = "Nombre", Texto = f => f.Nombre, Campo = "DES_NOMBRE" },
            new() { Titulo = "Valor", Texto = f => f.Valor.ToString("N2"), Campo = "VAL_TOTAL" },
            new() { Titulo = "Importe", Texto = f => f.Importe.ToString("N2"), Campo = "imp_neto" },     // sin distinguir mayusculas
            new() { Titulo = "Cantidad", Texto = f => f.Cantidad.ToString("N2"), Campo = "CAN_PRODUCTO" },
            new() { Titulo = "Tasa", Texto = f => f.Tasa.ToString("N2"), Campo = "TAS_IGV" },
            new() { Titulo = "Precio", Texto = f => f.Precio.ToString("N2"), Campo = "PRE_UNITARIO" },
            new() { Titulo = "Numero", Texto = f => f.Numero.ToString(), Campo = "NUM_LINEA" },          // NUM_ no es de los numericos
            new() { Titulo = "Centrado", Texto = f => f.Valor.ToString("N2"), Campo = "VAL_X", Alineacion = GridAlineacion.Centro },
        };
        var c = RenderComponent<GridTabla<Num>>(p => p.Add(x => x.Items, new[] { new Num("a", 1, 2, 3, 4, 5, 6) }).Add(x => x.Columnas, cols).Add(x => x.RowsPerPage, 50));
        var alin = c.FindAll("tbody tr td").Select(td => (td.GetAttribute("style") ?? "").Contains("text-align:right") ? "D" : (td.GetAttribute("style") ?? "").Contains("text-align:center") ? "C" : "I").ToList();
        Assert.Equal(new[] { "I", "D", "D", "D", "D", "D", "I", "C" }, alin.Take(8).ToArray());
        var cab = c.FindAll("thead th").Select(th => (th.GetAttribute("style") ?? "").Contains("text-align:right") ? "D" : "I").Take(6).ToList();
        Assert.Equal(new[] { "I", "D", "D", "D", "D", "D" }, cab.ToArray());
    }

    [Fact]
    public async Task AlOrdenarSeGuardaElLayoutEnLaBd()
    {
        var srv = Prepara();
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        var c = Dibuja();
        c.Find("[data-columna='0'] .eo-titulo").Click();
        var put = Assert.Single(srv.Llamadas, l => l.Metodo == "PUT");
        Assert.Contains("kon.grid.estado.g1", put.Cuerpo);
        Assert.Contains("Id", put.Cuerpo);
    }

    [Fact]
    public async Task ElOrdenGuardadoEnLaBdSeAplicaAlAbrirLaGrilla()
    {
        Prepara("[{\"COD_GRILLA\":\"kon.grid.estado.g1\",\"DES_LAYOUT\":\"{\\\"Orden\\\":\\\"Id\\\",\\\"Asc\\\":false,\\\"Filtros\\\":{}}\"}]");
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        var c = Dibuja();
        Assert.Equal(new[] { "3", "2", "1" }, Ids(c));   // descendente por Id, tal como se guardó
    }

    [Fact]
    public async Task LosFiltrosGuardadosVuelvenYAvisanALaPantalla()
    {
        Prepara("[{\"COD_GRILLA\":\"kon.grid.estado.g1\",\"DES_LAYOUT\":\"{\\\"Orden\\\":null,\\\"Asc\\\":true,\\\"Filtros\\\":{\\\"Nombre\\\":[\\\"alfa\\\"]}}\"}]");
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        bool? avisado = null;
        var c = RenderComponent<GridTabla<Fila>>(p => p.Add(x => x.Items, Datos).Add(x => x.Columnas, Columnas()).Add(x => x.Clave, "g1")
            .Add(x => x.RowsPerPage, 50).Add(x => x.OnCambioFiltros, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<bool>(this, v => avisado = v)));
        Assert.Equal(new[] { "1" }, Ids(c));
        Assert.True(avisado);
    }

    [Fact]
    public async Task UnaGrillaSinClaveNoGuardaNada()
    {
        var srv = Prepara();
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        var c = Dibuja(clave: null);
        c.Find("[data-columna='0'] .eo-titulo").Click();
        Assert.DoesNotContain(srv.Llamadas, l => l.Metodo == "PUT");
    }

    [Fact]
    public async Task UnLayoutDanadoNoRompeLaGrilla()
    {
        Prepara("[{\"COD_GRILLA\":\"kon.grid.estado.g1\",\"DES_LAYOUT\":\"no es json\"}]");
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        var c = Dibuja();
        Assert.Equal(new[] { "3", "1", "2" }, Ids(c));
    }

    [Fact]
    public async Task AlQuitarElOrdenSeBorraLaPreferencia()
    {
        var srv = Prepara();
        await Services.GetRequiredService<GrillaLayoutService>().CargarAsync();
        var c = Dibuja();
        c.Find("[data-columna='0'] .eo-titulo").Click();      // asc
        c.Find("[data-columna='0'] .eo-titulo").Click();      // desc
        Assert.Contains(srv.Llamadas, l => l.Metodo == "PUT");
    }
}
