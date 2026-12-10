using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

public class FakeMatrizProductos : HttpMessageHandler
{
    public List<(string M, string U, JsonElement? B)> Calls = new();
    public string? Falla;                       // mensaje con el que la API rechaza el guardado
    public Func<string, object[]>? Filas;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
    {
        var u = r.RequestUri!.PathAndQuery;
        JsonElement? body = r.Content is null ? null : JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct)).RootElement.Clone();
        Calls.Add((r.Method.Method, u, body));
        if (r.Method == HttpMethod.Get)
        {
            var nivel = u.Substring(u.LastIndexOf('/') + 1);
            object[] data = Filas is not null ? Filas(nivel) : nivel switch
            {
                "GRU" => new object[] { Fila("01", null, null, "BIENES", true), Fila("02", null, null, "SERVICIOS", false) },
                "FAM" => new object[] { Fila("01", "001", null, "ABARROTES", true), Fila("02", "001", null, "CONSULTORIA", false) },
                _ => new object[] { Fila("01", "001", "001", "ARROZ", false), Fila("01", "001", "002", "AZUCAR", false) },
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
        if (Falla is not null) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { Success = false, Message = Falla }) };
        var n = body!.Value.GetProperty("filas").GetArrayLength();
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = new { FILAS_ACTUALIZADAS = n } }) };
    }
    public static object Fila(string g, string? f, string? s, string des, bool bien) => new
    {
        COD_GRUPO_PRODUCTO = g, COD_FAMILIA_PRODUCTO = f, COD_SUB_FAMILIA_PRODUCTO = s, DES_GRUPO_PRODUCTO = "GRUPO " + g, DES_FAMILIA_PRODUCTO = f is null ? null : "FAMILIA " + f, DES_NIVEL = des,
        FLG_BIEN = bien, FLG_CONTROL_STOCK = false, FLG_PRODUCCION_A_PEDIDO_INMEDIATO = false, FLG_PRODUCCION_A_PEDIDO_PROGRAMADO = false,
        COD_TIPO_PRODUCTO = (string?)null, COD_TIPO_VALOR_CALCULO = (string?)null, COD_UNIDAD_MEDIDA = "NIU", COD_UNIDAD_MEDIDA_SECUNDARIA = (string?)null, COD_UNIDAD_MEDIDA_DESPACHO_ALMACEN = (string?)null,
        COD_PARTIDA_ARANCELARIA = (string?)null, COD_CUBSO = (string?)null, COD_TIPO_LECTURA = (string?)null, COD_TIPO_MATERIAL_DEFECTO = (string?)null
    };
}

public class MatrizProductosTests : TestContext
{
    FakeMatrizProductos _f = new();
    IRenderedComponent<MudSnackbarProvider> _snack = default!;
    static MatrizProductosListas Listas() => new()
    {
        UnidadesMedida = new() { new() { Id = "NIU", Texto = "UNIDAD" }, new() { Id = "KGM", Texto = "KILOGRAMO" } },
        TiposProducto = new() { new() { Id = "COM", Texto = "COMERCIAL" } },
    };

    IRenderedComponent<MatrizProductosNivel> Dibuja(string nivel)
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_f) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        RenderComponent<MudPopoverProvider>(); _snack = RenderComponent<MudSnackbarProvider>();
        var c = RenderComponent<MatrizProductosNivel>(p => p.Add(x => x.Nivel, nivel).Add(x => x.Listas, Listas()));
        c.WaitForState(() => c.FindAll("tbody tr").Count > 0);
        return c;
    }
    static void Marca(IRenderedComponent<MatrizProductosNivel> c, string celda, bool v) => c.Find($"td[data-celda='{celda}'] input[type=checkbox]").Change(v);
    static JsonElement Prop(JsonElement e, string n) => e.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value;
    static string Cambios(IRenderedComponent<MatrizProductosNivel> c) => c.Find("[data-cambios]").TextContent;

    [Fact]
    public void Grupos_filas_son_los_grupos_y_columnas_los_campos()
    {
        var c = Dibuja("GRU");
        Assert.Equal(2, c.FindAll("tbody tr").Count);
        Assert.Contains("Bien", c.Find("thead").TextContent);
        Assert.Contains("Partida arancelaria", c.Find("thead").TextContent);
        Assert.True(c.Find("td[data-celda='01:FLG_BIEN'] input").HasAttribute("checked"));
        Assert.False(c.Find("td[data-celda='02:FLG_BIEN'] input").HasAttribute("checked"));
    }

    [Fact]
    public void Transponer_intercambia_filas_y_columnas()
    {
        var c = Dibuja("GRU");
        c.Find("[data-transponer]").Click();
        Assert.Equal(6, c.FindAll("tbody tr").Count);                        // una fila por campo
        Assert.Equal("si", c.Find(".mtx-wrap").GetAttribute("data-transpuesta"));
        Assert.Contains("BIENES", c.Find("thead").TextContent);              // los grupos pasan a columnas
        c.Find("[data-transponer]").Click();
        Assert.Equal(2, c.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Marcar_no_guarda_hasta_pulsar_Guardar()
    {
        var c = Dibuja("GRU");
        Marca(c, "02:FLG_BIEN", true);
        Assert.Contains("1 cambio", Cambios(c));
        Assert.DoesNotContain(_f.Calls, x => x.M == "POST");                 // guardado a eleccion: nada se escribe solo
        Assert.False(c.Find("[data-guardar]").HasAttribute("disabled"));
    }

    [Fact]
    public void Guardar_envia_solo_lo_cambiado_y_lo_no_marcado_va_como_false()
    {
        var c = Dibuja("GRU");
        Marca(c, "01:FLG_BIEN", false);                                      // desmarcar un bien
        c.Find("[data-guardar]").Click();
        c.WaitForState(() => _f.Calls.Any(x => x.M == "POST"));
        var post = _f.Calls.Single(x => x.M == "POST");
        Assert.EndsWith("/guardar", post.U);
        Assert.Equal("GRU", Prop(post.B!.Value, "NIVEL").GetString());
        var filas = Prop(post.B!.Value, "FILAS");
        Assert.Equal(1, filas.GetArrayLength());                             // solo el grupo cambiado
        Assert.Equal("01", Prop(filas[0], "COD_GRUPO_PRODUCTO").GetString());
        Assert.Equal(JsonValueKind.False, Prop(filas[0], "FLG_BIEN").ValueKind);   // FALSE, no null
        Assert.Equal(JsonValueKind.False, Prop(filas[0], "FLG_CONTROL_STOCK").ValueKind);
        c.WaitForState(() => Cambios(c).Contains("0 cambio"));
    }

    [Fact]
    public void Descartar_vuelve_a_lo_original()
    {
        var c = Dibuja("GRU");
        Marca(c, "02:FLG_BIEN", true);
        c.Find("[data-descartar]").Click();
        Assert.Contains("0 cambio", Cambios(c));
        Assert.False(c.Find("td[data-celda='02:FLG_BIEN'] input").HasAttribute("checked"));
        Assert.Empty(_f.Calls.Where(x => x.M == "POST"));
    }

    [Fact]
    public void Familias_una_sola_bandera_y_solo_si_es_bien()
    {
        var c = Dibuja("FAM");
        Assert.True(c.Find("td[data-celda='02|001:FLG_CONTROL_STOCK'] input").HasAttribute("disabled"));   // no es bien
        Assert.False(c.Find("td[data-celda='01|001:FLG_CONTROL_STOCK'] input").HasAttribute("disabled"));
        Marca(c, "01|001:FLG_CONTROL_STOCK", true);
        Marca(c, "01|001:FLG_PRODUCCION_A_PEDIDO_INMEDIATO", true);          // reemplaza a la otra
        Assert.False(c.Find("td[data-celda='01|001:FLG_CONTROL_STOCK'] input").HasAttribute("checked"));
        Assert.True(c.Find("td[data-celda='01|001:FLG_PRODUCCION_A_PEDIDO_INMEDIATO'] input").HasAttribute("checked"));
        Marca(c, "01|001:FLG_BIEN", false);                                  // dejar de ser bien apaga las banderas
        Assert.False(c.Find("td[data-celda='01|001:FLG_PRODUCCION_A_PEDIDO_INMEDIATO'] input").HasAttribute("checked"));
        Assert.True(c.Find("td[data-celda='01|001:FLG_PRODUCCION_A_PEDIDO_INMEDIATO'] input").HasAttribute("disabled"));
    }

    [Fact]
    public void Subfamilias_cambia_una_lista_con_clic_y_se_marca_el_cambio()
    {
        var c = Dibuja("SUB");
        Assert.Equal(2, c.FindAll("tbody tr").Count);
        Assert.Contains("UNIDAD", c.Find("td[data-celda='01|001|001:COD_UNIDAD_MEDIDA']").TextContent);   // se ve el texto, no la lista
        Assert.Empty(c.FindAll("td select"));
        c.Find("td[data-celda='01|001|001:COD_UNIDAD_MEDIDA'] .mtx-val").Click();
        c.Find("select[data-editor='COD_UNIDAD_MEDIDA']").Change("KGM");
        Assert.Contains("KILOGRAMO", c.Find("td[data-celda='01|001|001:COD_UNIDAD_MEDIDA']").TextContent);
        Assert.Contains("1 cambio", Cambios(c));
    }

    [Fact]
    public void Volver_al_valor_original_quita_el_cambio()
    {
        var c = Dibuja("SUB");
        c.Find("td[data-celda='01|001|002:COD_PARTIDA_ARANCELARIA'] .mtx-val").Click();
        c.Find("input[data-editor='COD_PARTIDA_ARANCELARIA']").Change("1006.30");
        Assert.Contains("1 cambio", Cambios(c));
        c.Find("td[data-celda='01|001|002:COD_PARTIDA_ARANCELARIA'] .mtx-val").Click();
        c.Find("input[data-editor='COD_PARTIDA_ARANCELARIA']").Change("");
        Assert.Contains("0 cambio", Cambios(c));
    }

    [Fact]
    public void Si_la_API_rechaza_se_muestra_el_mensaje_y_se_conservan_los_cambios()
    {
        _f.Falla = "La familia 01-001: elige solo una.";
        var c = Dibuja("FAM");
        Marca(c, "01|001:FLG_CONTROL_STOCK", true);
        c.Find("[data-guardar]").Click();
        c.WaitForState(() => _snack.Markup.Contains("elige solo una"));
        Assert.Contains("1 cambio", Cambios(c));
    }

    [Fact]
    public void Familias_se_filtran_por_grupo()
    {
        var c = Dibuja("FAM");
        Assert.Equal(2, c.FindAll("tbody tr").Count);
        Assert.Equal(3, c.FindAll("[data-filtro-grupo] option").Count);                  // todos + 2 grupos
        Assert.Empty(c.FindAll("[data-filtro-familia]"));                                // las familias no se filtran por familia
        c.Find("[data-filtro-grupo]").Change("02");
        Assert.Single(c.FindAll("tbody tr")); Assert.Contains("CONSULTORIA", c.Find("tbody").TextContent);
        c.Find("[data-filtro-grupo]").Change("");
        Assert.Equal(2, c.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Grupos_no_tiene_filtro_de_grupo() => Assert.Empty(Dibuja("GRU").FindAll("[data-filtro-grupo]"));

    [Fact]
    public void Subfamilias_se_filtran_por_grupo_y_por_familia()
    {
        _f.Filas = n => n != "SUB" ? new object[0] : new object[]
        {
            FakeMatrizProductos.Fila("01", "001", "001", "ARROZ", false), FakeMatrizProductos.Fila("01", "002", "001", "LECHE", false),
            FakeMatrizProductos.Fila("02", "001", "001", "ASESORIA", false),
        };
        var c = Dibuja("SUB");
        Assert.Equal(3, c.FindAll("tbody tr").Count);
        c.Find("[data-filtro-grupo]").Change("01");
        Assert.Equal(2, c.FindAll("tbody tr").Count);
        Assert.Equal(3, c.FindAll("[data-filtro-familia] option").Count);               // todas + las 2 familias del grupo 01
        c.Find("[data-filtro-familia]").Change("01|002");
        Assert.Single(c.FindAll("tbody tr")); Assert.Contains("LECHE", c.Find("tbody").TextContent);
        c.Find("[data-filtro-grupo]").Change("02");                                      // cambiar de grupo limpia la familia
        Assert.Single(c.FindAll("tbody tr")); Assert.Contains("ASESORIA", c.Find("tbody").TextContent);
    }

    [Fact]
    public void Filtro_deja_solo_las_filas_que_coinciden()
    {
        var c = Dibuja("SUB");
        c.Find("[data-filtro] input, input[data-filtro]").Input("AZUC");
        c.WaitForState(() => c.FindAll("tbody tr").Count == 1);
        Assert.Contains("AZUCAR", c.Find("tbody").TextContent);
    }
}

public class MatrizProductosReglasTests
{
    [Fact] public void Las_banderas_de_stock_solo_en_familias_y_bienes()
    {
        var f = new MatrizProductoFila { FLG_BIEN = false };
        MatrizProductosReglas.SetBool("FAM", f, "FLG_CONTROL_STOCK", true);
        Assert.False(f.FLG_CONTROL_STOCK);
        f.FLG_BIEN = true;
        MatrizProductosReglas.SetBool("FAM", f, "FLG_PRODUCCION_A_PEDIDO_PROGRAMADO", true);
        Assert.True(f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO);
        MatrizProductosReglas.SetBool("FAM", f, "FLG_CONTROL_STOCK", true);
        Assert.True(f.FLG_CONTROL_STOCK); Assert.False(f.FLG_PRODUCCION_A_PEDIDO_PROGRAMADO);
    }
    [Fact] public void Cambio_ignora_vacio_contra_null()
    {
        var a = new MatrizProductoFila { COD_CUBSO = "" }; var b = new MatrizProductoFila { COD_CUBSO = null };
        Assert.False(MatrizProductosReglas.Cambio("GRU", a, b));
        a.COD_CUBSO = "1"; Assert.True(MatrizProductosReglas.Cambio("GRU", a, b));
    }
}
