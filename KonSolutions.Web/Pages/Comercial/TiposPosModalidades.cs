using TiposPosModelo = KONSolutions.Shared.Models.Comercial.TiposPos;
using MudBlazor;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Una modalidad de punto de venta (COMERCIAL.TIPOS_POS.FLG_*): clave, etiqueta, icono y como se lee / escribe en el modelo. Un tipo de POS tiene UNA modalidad.</summary>
public sealed record ModalidadPos(string Clave, string Etiqueta, string Icono, Func<TiposPosModelo, bool?> Get, Action<TiposPosModelo, bool?> Set);

public static class TiposPosModalidades
{
    public static readonly IReadOnlyList<ModalidadPos> Todas = new List<ModalidadPos>
    {
        new("VENTA_MENUDEO", "Venta al menudeo", Icons.Material.Filled.Storefront, m => m.FLG_VENTA_MENUDEO, (m, v) => m.FLG_VENTA_MENUDEO = v),
        new("PEDIDO_VENTA_RESTAURANTE", "Pedido de venta restaurante", Icons.Material.Filled.Restaurant, m => m.FLG_PEDIDO_VENTA_RESTAURANTE, (m, v) => m.FLG_PEDIDO_VENTA_RESTAURANTE = v),
        new("PEDIDO_VENTA_POR_MAYOR", "Pedido de venta por mayor", Icons.Material.Filled.Warehouse, m => m.FLG_PEDIDO_VENTA_POR_MAYOR, (m, v) => m.FLG_PEDIDO_VENTA_POR_MAYOR = v),
        new("RETAIL", "Retail", Icons.Material.Filled.ShoppingBag, m => m.FLG_RETAIL, (m, v) => m.FLG_RETAIL = v),
        new("SUPERMARKET", "Supermarket", Icons.Material.Filled.LocalGroceryStore, m => m.FLG_SUPERMARKET, (m, v) => m.FLG_SUPERMARKET = v),
        new("FARMACIA", "Farmacia", Icons.Material.Filled.LocalPharmacy, m => m.FLG_FARMACIA, (m, v) => m.FLG_FARMACIA = v),
        new("HOTEL", "Hotel", Icons.Material.Filled.Hotel, m => m.FLG_HOTEL, (m, v) => m.FLG_HOTEL = v),
        new("SAUNA", "Sauna", Icons.Material.Filled.HotTub, m => m.FLG_SAUNA, (m, v) => m.FLG_SAUNA = v),
        new("PELUQUERIA", "Peluquería", Icons.Material.Filled.ContentCut, m => m.FLG_PELUQUERIA, (m, v) => m.FLG_PELUQUERIA = v),
        new("SERVICIOS", "Servicios", Icons.Material.Filled.MiscellaneousServices, m => m.FLG_SERVICIOS, (m, v) => m.FLG_SERVICIOS = v),
        new("RENTA", "Renta", Icons.Material.Filled.KeyboardReturn, m => m.FLG_RENTA, (m, v) => m.FLG_RENTA = v),
        new("PANADERIA", "Panadería", Icons.Material.Filled.BakeryDining, m => m.FLG_PANADERIA, (m, v) => m.FLG_PANADERIA = v),
        new("AUTOSERVICIO", "Autoservicio", Icons.Material.Filled.PointOfSale, m => m.FLG_AUTOSERVICIO, (m, v) => m.FLG_AUTOSERVICIO = v),
    };

    /// <summary>La modalidad que tiene el tipo de POS (la primera marcada) o null.</summary>
    public static ModalidadPos? De(TiposPosModelo m) => Todas.FirstOrDefault(x => x.Get(m) == true);

    /// <summary>Deja marcada solo la modalidad elegida (null = ninguna).</summary>
    public static void Elegir(TiposPosModelo m, string? clave) { foreach (var x in Todas) x.Set(m, x.Clave == clave); }
}
