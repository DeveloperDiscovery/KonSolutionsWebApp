using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;
using Xunit.Abstractions;

/// <summary>Las pantallas CRUD migradas a GridTabla se abren con datos y muestran su grilla (con una fila por registro y sin romper en las celdas).</summary>
public class PaginasGridTablaMigradasTests : TestContext
{
    private readonly ITestOutputHelper _o;
    public PaginasGridTablaMigradasTests(ITestOutputHelper o) { _o = o; }

    public static IEnumerable<object[]> Paginas() => new (string Ns, string Nombre)[] { ("Entorno", "AplicacionesOpcionesAprobaciones"), ("Seguridad", "Roles"), ("Seguridad", "Perfiles"), ("Estandar", "Sucursales"), ("Contabilidad", "CuentasContables"), ("Estandar", "EstadosEstandar"), ("Logistica", "StocksAlmacen"), ("Comercial", "CPE_Recibidos"), ("Rfid", "Etiquetas"), ("Logistica", "GRE_Recibidas"), ("Seguridad", "Usuarios"), ("Logistica", "FlujosAprobacion"), ("Proyectos", "ProyectoCostos"), ("Proyectos", "ProyectoCompromisos"), ("Zonificacion", "TiposZonificacion"), ("Externo", "Snippets"), ("Entorno", "PathFiles"), ("Entorno", "Servidores"), ("Finanzas", "Bancos"), ("Finanzas", "TiposCuentasBancarias"), ("Logistica", "TiposRequerimiento"), ("Logistica", "TiposLoteControl"), ("Logistica", "TiposReservaStock"), ("Logistica", "TiposAlmacen"), ("Logistica", "TiposUbicacion"), ("Estandar", "Monedas"), ("Estandar", "Entidades"), ("Estandar", "TiposVias"), ("Estandar", "TiposOperacion"), ("Estandar", "TipoDocumentoIdentidad"), ("Estandar", "Ubigeos"), ("Estandar", "TiposEntidad"), ("Estandar", "Sexos"), ("Estandar", "Paises"), ("Comercial", "SolicitudesComercialesCliente"), ("Comercial", "SolicitudesComercialesDependencia"), ("Comercial", "SolicitudesComerciales"), ("Contabilidad", "AsientosContables"), ("Contabilidad", "TiposCuentaContable"), ("Seguridad", "RegistroFacialSeguridad"), ("Logistica", "InventariosAlmacenesPuntoTomaPersonalGrid"), ("Logistica", "InventariosAlmacenesPuntoTomaGrid"), ("Logistica", "Transportes"), ("Logistica", "GuiasRemisionSeries"), ("Logistica", "TiposTransporte"), ("Logistica", "Inventarios"), ("Logistica", "TiposInventario"), ("Logistica", "InventariosAlmacenesPuntoTomaEquiposAsignadosGrid"), ("Logistica", "InventariosAlmacenesPuntoTomaConteoGrid"), ("Proyectos", "TiposProyecto"), ("Proyectos", "ProyectosRolesCategorias"), ("Proyectos", "ProyectosRoles"), ("Proyectos", "Feriados"), ("Proyectos", "ProyectosUnidadesMedida"), ("Proyectos", "PlantillasDocumento"), ("Proyectos", "ProyectosImpactoRiesgo"), ("Proyectos", "ProyectosProbabilidadRiesgo"), ("Proyectos", "TiposDocumentoCompromiso"), ("Sunat", "RegimenesTributarios"), ("Sunat", "CubsoSunat"), ("Entorno", "TiposNotificaciones"), ("Entorno", "BancoColores"), ("Entorno", "TiposLectura"), ("Ingenieria", "TiposDesarrollo"), ("Ingenieria", "TiposEspecificacionTecnica"), ("Ingenieria", "GruposEspecificacionTecnicaGrupos"), ("Ingenieria", "TiposDiseno"), ("Ingenieria", "TiposMerma"), ("Estandar", "TiposProducto"), ("Estandar", "SubFamiliasProducto"), ("Estandar", "TiposComprobantesPago"), ("Estandar", "TiposSucursales"), ("Estandar", "TiposPersonas"), ("Estandar", "FamiliasProducto"), ("Estandar", "TiposUso"), ("Estandar", "Anos"), ("Estandar", "TiposMenuOpciones"), ("Estandar", "Meses"), ("Estandar", "TiposConfiguracion"), ("Estandar", "TablasTiposEstado"), ("Estandar", "TablasTiposMotivo"), ("Finanzas", "TiposConceptosFinancieros"), ("Comercial", "FormasPago"), ("Comercial", "TiposMedioContacto"), ("Comercial", "TiposValorCalculo"), ("Comercial", "TiposPedidoComercial"), ("Comercial", "ComercialUnidadesComerciales"), ("Comercial", "TiposPos"), ("Comercial", "FasesIncoterm"), ("Comercial", "ComercialTiposTransporte"), ("Comercial", "ComercialTiposUnidadComercial"), ("Comercial", "TiposDescuento"), ("Comercial", "TiposPrecio"), ("Comercial", "TiposDireccion"), ("Comercial", "CondicionesPago"), ("Administracion", "Cargos"), ("Administracion", "TiposCargoAdministrativo"), ("Rrhh", "TiposZona"), ("Contabilidad", "CuentasNaturaleza"), ("Contabilidad", "TiposCentroCosto"), ("Seguridad", "TiposOpciones"), ("Seguridad", "Aplicaciones"), ("Seguridad", "ComplejidadPassword"), ("Seguridad", "BotonesEstandar"), ("Produccion", "TiposLineaProduccion"), ("Produccion", "ClasesProceso"), }.Select(p => new object[] { p.Ns, p.Nombre });

    /// <summary>Responde a todo GET con un registro vacio (todas las propiedades en su valor por defecto): es la fila mas dificil para una celda.</summary>
    class Servidor : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            object data = r.Method == HttpMethod.Get ? new object[] { new { } } : true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) });
        }
    }

    /// <summary>Sesion de prueba: solo lo que las pantallas consultan para saber quien es el usuario.</summary>
    class AuthFalso : IAuthService
    {
        public Task<(bool ok, string? error)> LoginAsync(KONSolutions.Shared.Models.Auth.LoginRequest request) => Task.FromResult((true, (string?)null));
        public Task LogoutAsync(bool conservarCacheMenu = false, bool notificar = true) => Task.CompletedTask;
        public Task<KONSolutions.Shared.Models.Auth.UsuarioSesion?> GetSesionAsync() => Task.FromResult<KONSolutions.Shared.Models.Auth.UsuarioSesion?>(new KONSolutions.Shared.Models.Auth.UsuarioSesion());
        public Task<(bool ok, string? error)> ValidarPasswordAsync(string codUsuario, string password) => Task.FromResult((true, (string?)null));
        public byte[]? LogoDependenciaEnMemoria => null;
    }

    [Theory]
    [MemberData(nameof(Paginas))]
    public void LaPaginaMigradaDibujaSuGrillaConUnaFila(string ns, string nombre)
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton(new HttpClient(new Servidor()) { BaseAddress = new Uri("http://x/") });
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<EtiquetasService>();
        Services.AddScoped<AccessLogService>(); Services.AddScoped<ControlCambiosClientService>(); Services.AddScoped<LimitesService>();
        Services.AddScoped<ShortcutService>(); Services.AddScoped<GrillaLayoutService>(); Services.AddScoped<UsuarioService>();
        Services.AddScoped<MenuService>(); Services.AddScoped<TransicionMenuService>(); Services.AddScoped<WorkspaceTabService>(); Services.AddScoped<BiometriaService>(); Services.AddSingleton<IAuthService, AuthFalso>();
        Services.AddAuthorizationCore();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.AccionesBotones>(); ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.TituloPagina>();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        var tipo = typeof(KONSolutions.Web.Services.ConfigService).Assembly.GetType("KONSolutions.Web.Pages." + ns.Replace('/', '.') + "." + nombre)
                   ?? throw new Exception("No existe la pagina " + ns + "/" + nombre);
        // Cada catalogo que la pagina inyecta se arma con una ruta cualquiera (el servidor falso responde a todo).
        foreach (var prop in tipo.GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
        {
            if (prop.GetCustomAttributes(typeof(InjectAttribute), true).Length == 0) continue;
            var t = prop.PropertyType;
            if (!t.IsGenericType || t.GetGenericTypeDefinition() != typeof(CatalogoService<,>)) continue;
            Services.AddScoped(t, sp => Activator.CreateInstance(t, sp.GetRequiredService<HttpClient>(), sp.GetRequiredService<AccessLogService>(), sp.GetRequiredService<ErrorLogService>(), "api/v1/x", "X")!);
        }
        RenderComponent<MudBlazor.MudPopoverProvider>();
        var c = RenderComponent<DynamicComponent>(p => p.Add(x => x.Type, tipo));
        c.WaitForState(() => c.FindAll("[data-resizable-grid]").Count > 0 || c.Markup.Contains("mud-alert"), TimeSpan.FromSeconds(5));
        Assert.True(c.FindAll("[data-resizable-grid]").Count > 0, "La pagina no dibujo su grilla: " + nombre);
        c.WaitForState(() => c.FindAll("tbody tr").Count > 0, TimeSpan.FromSeconds(5));
        Assert.True(c.FindAll("tbody tr").Count >= 1, "La grilla no dibujo la fila de prueba: " + nombre);
    }
}
