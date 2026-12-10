using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using Bunit;
using KONSolutions.Shared.Models;
using KONSolutions.Shared.Models.Estandar;
using KONSolutions.Web.Pages.Estandar;
using KONSolutions.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

/// <summary>Estados: consulta y baja usan el mismo dialogo que el alta y la edicion (solo cambia el modo).</summary>
public class EstadoDialogModosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new();
        public List<string> Cuerpos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + r.RequestUri!.PathAndQuery); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); }
            object data = r.Method == HttpMethod.Get ? new object[0] : (object)true;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    class PieFalso : ComponentBase
    {
        [Parameter] public CrudModo Modo { get; set; }
        [Parameter] public bool Saving { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }
        [Parameter] public RenderFragment? LeftContent { get; set; }
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            b.OpenElement(0, "button"); b.AddAttribute(1, "type", "submit"); b.AddAttribute(2, "data-accion", "confirmar"); b.AddAttribute(3, "data-modo", Modo.ToString()); b.AddContent(4, "Aceptar"); b.CloseElement();
        }
    }

    (IRenderedComponent<MudDialogProvider> prov, H h) Abre(CrudModo? modo, bool conItem = true)
    {
        var h = new H();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>(); Services.AddScoped<AccessLogService>(); Services.AddScoped<EstadoService>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.CampoTexto>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.PanelAuditoria>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.CrudDialogTitle>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.ImagePicker>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.ColorConSwatch>();
        ComponentFactories.Add<KONSolutions.Web.Pages.Shared.CrudDialogActions, PieFalso>();
        var prov = RenderComponent<MudDialogProvider>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        var item = new Estado { COD_TIPO_ESTADO = 456, COD_ESTADO = 1, DES_ESTADO = "PENDIENTE DE PAGO", FLG_DEFAULT = true, DES_BACKCOLOR = "#faf6ac", DES_FORECOLOR = "#144063" };
        var p = new DialogParameters { ["CodTipoEstado"] = 456 };
        if (conItem) p["Item"] = item;
        if (modo is not null) p["Modo"] = modo.Value;
        prov.InvokeAsync(() => ds.ShowAsync<EstadoDialog>("t", p));
        prov.WaitForState(() => prov.Markup.Contains("Dispara correo"), TimeSpan.FromSeconds(5));
        return (prov, h);
    }

    /// <summary>Todos los campos del formulario (interruptores y numerico) estan deshabilitados.</summary>
    static bool TodoDeshabilitado(IRenderedComponent<MudDialogProvider> p)
    {
        var campos = p.FindAll("input");
        return campos.Count >= 7 && campos.All(x => x.HasAttribute("disabled"));
    }

    [Fact]
    public void Consulta_MuestraElMismoDialogoConTodoDeshabilitado_YNoGuarda()
    {
        var (prov, h) = Abre(CrudModo.Read);
        Assert.Equal("Read", prov.Find("[data-accion='confirmar']").GetAttribute("data-modo"));
        Assert.Contains("Dispara correo", prov.Markup);                 // los mismos campos que en la edicion, no una tabla aparte
        Assert.True(TodoDeshabilitado(prov));
        prov.Find("[data-accion='confirmar']").Click();
        Assert.Empty(h.Llamadas);
    }

    [Fact]
    public void Baja_MuestraElDialogoDeshabilitado_YEliminaElEstadoAlConfirmar()
    {
        var (prov, h) = Abre(CrudModo.Delete);
        Assert.Equal("Delete", prov.Find("[data-accion='confirmar']").GetAttribute("data-modo"));
        Assert.True(TodoDeshabilitado(prov));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.EndsWith("/estandar/estados/456/1", h.Llamadas.Single());
        Assert.StartsWith("DELETE ", h.Llamadas.Single());
    }

    [Fact]
    public void Edicion_SigueHabilitada_YGuarda()
    {
        var (prov, h) = Abre(null);
        Assert.Equal("Update", prov.Find("[data-accion='confirmar']").GetAttribute("data-modo"));
        Assert.False(TodoDeshabilitado(prov));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.DoesNotContain("DELETE", h.Llamadas.Single());
        Assert.EndsWith("/estandar/estados", h.Llamadas.Single());
        Assert.Contains("\"esNuevo\":false", h.Cuerpos.Single(), StringComparison.OrdinalIgnoreCase);     // editar no crea
    }

    [Fact]
    public void SinItem_EsAlta()
    {
        var (prov, h) = Abre(null, conItem: false);
        Assert.Equal("Create", prov.Find("[data-accion='confirmar']").GetAttribute("data-modo"));
        Assert.False(TodoDeshabilitado(prov));
    }
}
