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

/// <summary>Tipos de Operacion: el tipo de estado de pago y el de conciliacion son obligatorios cuando hay provision (script 211).</summary>
public class TipoOperacionEstadosTests : TestContext
{
    class H : HttpMessageHandler
    {
        public List<string> Llamadas = new();
        public List<string> Cuerpos = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var u = r.RequestUri!.PathAndQuery;
            if (r.Method != HttpMethod.Get) { Llamadas.Add(r.Method + " " + u); Cuerpos.Add(r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)); }
            object data = u.Contains("formas-pago/combobox") ? new[] { new { Id = "9201", Texto = "EFECTIVO" }, new { Id = "9202", Texto = "TRANSFERENCIA" } }
                        : u.Contains("tipos-estados/combobox") || u.Contains("estados/combobox") ? new[] { new { Id = "9101", Texto = "PAGO" }, new { Id = "9102", Texto = "CONCILIACION" } }
                        : u.Contains("tipos-motivos/combobox") ? new object[0]
                        : u.Contains("loadcombos") ? new { } : r.Method == HttpMethod.Get ? new object[0] : (object)true;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Success = true, Data = data }) };
        }
    }

    /// <summary>El pie del dialogo, con un boton que confirma (el real depende de seguridad y menu).</summary>
    class PieFalso : ComponentBase
    {
        [Parameter] public CrudModo Modo { get; set; }
        [Parameter] public bool Saving { get; set; }
        [Parameter] public bool SubmitButton { get; set; }
        [Parameter] public EventCallback OnConfirm { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }
        [Parameter] public RenderFragment? LeftContent { get; set; }
        [Parameter] public string? CodAplicacion { get; set; }
        [Parameter] public string? CodOpcionAplicacion { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            b.OpenElement(0, "button"); b.AddAttribute(1, "data-accion", "confirmar"); b.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => OnConfirm.InvokeAsync())); b.AddContent(3, "Guardar"); b.CloseElement();
        }
    }

    (IRenderedComponent<MudDialogProvider> prov, H h) Abre(TipoOperacion item)
    {
        var h = new H();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(h) { BaseAddress = new Uri("http://x/") });
        Services.AddBlazoredLocalStorage();
        Services.AddScoped<ErrorLogService>(); Services.AddScoped<ConfigService>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.CampoTexto>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.EstadoCombo>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.PanelAuditoria>();
        ComponentFactories.AddStub<KONSolutions.Web.Pages.Shared.CrudDialogTitle>();
        ComponentFactories.Add<KONSolutions.Web.Pages.Shared.CrudDialogActions, PieFalso>();
        var prov = RenderComponent<MudDialogProvider>();
        RenderComponent<MudPopoverProvider>(); RenderComponent<MudSnackbarProvider>();
        var ds = Services.GetRequiredService<IDialogService>();
        prov.InvokeAsync(() => ds.ShowAsync<TipoOperacionDialog>("t", new DialogParameters { ["Item"] = item, ["Modo"] = CrudModo.Update, ["CodClaseOperacion"] = "CMPRS", ["DesClaseOperacion"] = "Compras" }));
        prov.WaitForState(() => prov.Markup.Contains("Tipo de estado de pago"), TimeSpan.FromSeconds(5));
        return (prov, h);
    }

    static TipoOperacion Tipo(bool provision, int? pago = null, int? conciliacion = null, bool caja = false, bool banco = false, int? formaPago = null, bool pagoEntidad = false, bool transferencia = false) => new()
    {
        COD_CLASE_OPERACION = "CMPRS", COD_TIPO_OPERACION = "C1", DES_TIPO_OPERACION = "Compra", COD_TIPO_OPERACION_SUNAT = "01", COD_TIPO_ENTIDAD = "PRV", COD_TIPO_PRODUCTO_DEFECTO = "BIE", FLG_PROVISION = provision, FLG_CAJA = caja, FLG_BANCO = banco, COD_FORMA_PAGO = formaPago, FLG_PAGO_ENTIDAD = pagoEntidad, FLG_TRANSFERENCIA = transferencia, COD_TIPO_ESTADO_PAGO = pago, COD_TIPO_ESTADO_CONCILIACION = conciliacion
    };

    IRenderedComponent<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>> Combo(IRenderedComponent<MudDialogProvider> p, string etiqueta)
        => p.FindComponents<KONSolutions.Web.Pages.Shared.AriaCombo<KONSolutions.Shared.Common.ComboboxItem>>().First(x => x.Instance.Label == etiqueta);

    [Fact]
    public void LosDosCombos_NoSonObligatorios_SinProvision()
    {
        var (sin, _) = Abre(Tipo(false));
        Assert.False(Combo(sin, "Tipo de estado de pago").Instance.Obligatorio);
        Assert.False(Combo(sin, "Tipo de estado de conciliación").Instance.Obligatorio);
    }

    [Fact]
    public void LosDosCombos_NoSonObligatorios_NiConProvision_YMuestranLoGuardado()
    {
        var (prov, _) = Abre(Tipo(true, 9101, 9102));
        Assert.False(Combo(prov, "Tipo de estado de pago").Instance.Obligatorio);
        Assert.False(Combo(prov, "Tipo de estado de conciliación").Instance.Obligatorio);
        Assert.Equal("9101", Combo(prov, "Tipo de estado de pago").Instance.Value);
        Assert.Equal("9102", Combo(prov, "Tipo de estado de conciliación").Instance.Value);
    }

    [Theory]
    [InlineData(9101, null)] [InlineData(null, 9102)] [InlineData(null, null)]
    public void ConProvision_SinUnoOAmbosEstados_IgualGuarda(int? pago, int? concil)
    {
        var (prov, h) = Abre(Tipo(true, pago, concil));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.StartsWith("PUT ", h.Llamadas.Single());
        Assert.DoesNotContain("Faltan datos obligatorios", prov.Markup);
    }

    [Fact]
    public void ConProvisionYEstados_GuardaConLosDosTiposDeEstado()
    {
        var (prov, h) = Abre(Tipo(true, 9101, 9102));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.StartsWith("PUT ", h.Llamadas.Single());
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        long Num(string n) => cuerpo.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value.GetInt64();
        Assert.Equal(9101, Num("COD_TIPO_ESTADO_PAGO"));
        Assert.Equal(9102, Num("COD_TIPO_ESTADO_CONCILIACION"));
    }

    [Fact]
    public void SinProvision_GuardaSinPedirLosEstados()
    {
        var (prov, h) = Abre(Tipo(false));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        Assert.Single(h.Llamadas);
    }

    [Fact]
    public async Task CajaYBancoSonExcluyentes_PeroPuedenQuedarLosDosApagados()
    {
        var (prov, _) = Abre(Tipo(false));
        MudSwitch<bool?> Sw(string etiqueta) => prov.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == etiqueta).Instance;
        await prov.InvokeAsync(() => Sw("Caja").ValueChanged.InvokeAsync(true));
        Assert.True(Sw("Caja").Value); Assert.NotEqual(true, Sw("Banco").Value);
        await prov.InvokeAsync(() => Sw("Banco").ValueChanged.InvokeAsync(true));        // prender Banco apaga Caja
        prov.WaitForState(() => Sw("Caja").Value != true);
        Assert.True(Sw("Banco").Value);
        await prov.InvokeAsync(() => Sw("Banco").ValueChanged.InvokeAsync(false));       // ninguno es valido
        prov.WaitForState(() => Sw("Banco").Value != true);
        Assert.NotEqual(true, Sw("Caja").Value);
        await prov.InvokeAsync(() => Sw("Caja").ValueChanged.InvokeAsync(true));         // y al reves
        prov.WaitForState(() => Sw("Caja").Value == true);
        await prov.InvokeAsync(() => Sw("Banco").ValueChanged.InvokeAsync(true));
        prov.WaitForState(() => Sw("Caja").Value != true);
        await prov.InvokeAsync(() => Sw("Caja").ValueChanged.InvokeAsync(true));         // prender Caja apaga Banco
        prov.WaitForState(() => Sw("Banco").Value != true);
        Assert.True(Sw("Caja").Value);
    }

    [Fact]
    public void LaFormaDePagoSoloSeActivaConCajaOBanco()
    {
        var (sin, _) = Abre(Tipo(false));
        Assert.True(Combo(sin, "Forma de pago (caja o banco)").Instance.Disabled);
        var (caja, _) = new TipoOperacionEstadosTests().Abre(Tipo(false, caja: true));
        Assert.False(Combo(caja, "Forma de pago (caja o banco)").Instance.Disabled);
        var (banco, _) = new TipoOperacionEstadosTests().Abre(Tipo(false, banco: true, formaPago: 9202));
        Assert.False(Combo(banco, "Forma de pago (caja o banco)").Instance.Disabled);
        Assert.Equal("9202", Combo(banco, "Forma de pago (caja o banco)").Instance.Value);
        Assert.Equal(2, Combo(banco, "Forma de pago (caja o banco)").Instance.Items.Count());       // el catalogo de formas de pago
    }

    [Fact]
    public async Task AlApagarCajaYBanco_LaFormaDePagoSeQuita_YNoSeEnvia()
    {
        var (prov, h) = Abre(Tipo(false, caja: true, formaPago: 9201));
        MudSwitch<bool?> Sw(string e) => prov.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        await prov.InvokeAsync(() => Sw("Caja").ValueChanged.InvokeAsync(false));
        prov.WaitForState(() => Combo(prov, "Forma de pago (caja o banco)").Instance.Disabled);
        Assert.Null(Combo(prov, "Forma de pago (caja o banco)").Instance.Value);
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        Assert.Equal(System.Text.Json.JsonValueKind.Null, cuerpo.EnumerateObject().First(x => x.Name.Equals("COD_FORMA_PAGO", StringComparison.OrdinalIgnoreCase)).Value.ValueKind);
    }

    [Fact]
    public async Task CambiarDeCajaABanco_ConservaLaFormaDePago()
    {
        var (prov, _) = Abre(Tipo(false, caja: true, formaPago: 9201));
        MudSwitch<bool?> Sw(string e) => prov.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        await prov.InvokeAsync(() => Sw("Banco").ValueChanged.InvokeAsync(true));         // apaga Caja pero sigue habiendo banco
        prov.WaitForState(() => Sw("Caja").Value != true);
        Assert.Equal("9201", Combo(prov, "Forma de pago (caja o banco)").Instance.Value);
        Assert.False(Combo(prov, "Forma de pago (caja o banco)").Instance.Disabled);
    }

    [Fact]
    public void ConCajaYFormaDePago_GuardaLaFormaDePago()
    {
        var (prov, h) = Abre(Tipo(false, caja: true, formaPago: 9201));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        Assert.Equal(9201, cuerpo.EnumerateObject().First(x => x.Name.Equals("COD_FORMA_PAGO", StringComparison.OrdinalIgnoreCase)).Value.GetInt32());
    }

    [Fact]
    public void PagoAEntidadYTransferencia_SoloSeActivanConCajaOBanco()
    {
        var (sin, _) = Abre(Tipo(false));
        MudSwitch<bool?> Sw0(string e) => sin.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        Assert.True(Sw0("Pago a entidad").Disabled); Assert.True(Sw0("Transferencia").Disabled);
        var (banco, _) = new TipoOperacionEstadosTests().Abre(Tipo(false, banco: true, pagoEntidad: true));
        MudSwitch<bool?> Sw1(string e) => banco.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        Assert.False(Sw1("Pago a entidad").Disabled); Assert.False(Sw1("Transferencia").Disabled);
        Assert.True(Sw1("Pago a entidad").Value);
    }

    [Fact]
    public async Task PagoAEntidadYTransferencia_SonExcluyentes_YSeQuitanSinCajaNiBanco()
    {
        var (prov, _) = Abre(Tipo(false, caja: true));
        MudSwitch<bool?> Sw(string e) => prov.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        await prov.InvokeAsync(() => Sw("Pago a entidad").ValueChanged.InvokeAsync(true));
        Assert.True(Sw("Pago a entidad").Value);
        await prov.InvokeAsync(() => Sw("Transferencia").ValueChanged.InvokeAsync(true));       // apaga Pago a entidad
        prov.WaitForState(() => Sw("Pago a entidad").Value != true);
        Assert.True(Sw("Transferencia").Value);
        await prov.InvokeAsync(() => Sw("Pago a entidad").ValueChanged.InvokeAsync(true));      // y al reves
        prov.WaitForState(() => Sw("Transferencia").Value != true);
        await prov.InvokeAsync(() => Sw("Caja").ValueChanged.InvokeAsync(false));               // sin caja ni banco se quitan
        prov.WaitForState(() => Sw("Pago a entidad").Value != true);
        Assert.NotEqual(true, Sw("Transferencia").Value);
        Assert.True(Sw("Pago a entidad").Disabled);
    }

    [Fact]
    public async Task UnaTransferencia_PideLaClaseYElTipoSincronizados()
    {
        var (prov, _) = Abre(Tipo(false, caja: true));
        Assert.False(Combo(prov, "Clase de operación sincronizada").Instance.Obligatorio);
        MudSwitch<bool?> Sw(string e) => prov.FindComponents<MudSwitch<bool?>>().First(x => x.Instance.Label == e).Instance;
        await prov.InvokeAsync(() => Sw("Transferencia").ValueChanged.InvokeAsync(true));
        prov.WaitForState(() => Combo(prov, "Clase de operación sincronizada").Instance.Obligatorio);
        Assert.True(Combo(prov, "Tipo de operación sincronizada").Instance.Obligatorio);
    }

    [Fact]
    public void ElPagoAEntidadYLaTransferencia_SeGuardan()
    {
        var (prov, h) = Abre(Tipo(false, banco: true, pagoEntidad: true));
        prov.Find("[data-accion='confirmar']").Click();
        prov.WaitForState(() => h.Llamadas.Count > 0, TimeSpan.FromSeconds(5));
        var cuerpo = System.Text.Json.JsonDocument.Parse(h.Cuerpos.Single()).RootElement;
        bool V(string n) => cuerpo.EnumerateObject().First(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Value.ValueKind == System.Text.Json.JsonValueKind.True;
        Assert.True(V("FLG_PAGO_ENTIDAD")); Assert.False(V("FLG_TRANSFERENCIA"));
    }
}
