using KONSolutions.Shared.Models.Comercial;
using KONSolutions.Web.Pages.Comercial;
using Xunit;

/// <summary>Vista por matriz de un documento: reagrupa las líneas por bloque, filas = marca/modelo, columnas = tallas, con totales.</summary>
public class PedidoMatrizVistaTests
{
    static RcPedidoValor V(int sec, string esp, string tipo, int item, string des, string desEsp, int ord) => new() { NUM_SECUENCIA = sec, COD_ESPECIFICACION_TECNICA = esp, DES_ESPECIFICACION_TECNICA = desEsp, COD_TIPO_REGISTRO_DATOS = tipo, COD_GRUPO_ESPECIFICACION_TECNICA = 1, DES_GRUPO_ESPECIFICACION_TECNICA = "Calzado", NUM_ORDEN_PRESENTACION = ord, COD_ITEM_TECNICO = item, DES_ITEM_TECNICO = des };

    [Fact]
    public void Reagrupa_lineas_en_filas_y_columnas_con_totales()
    {
        var m = new RcPedidoMatriz();
        m.LINEAS.AddRange(new[] {
            new RcPedidoLinea { NUM_SECUENCIA = 1, CAN_PRODUCTO = 10, PRE_UNITARIO = 50 }, new RcPedidoLinea { NUM_SECUENCIA = 2, CAN_PRODUCTO = 5, PRE_UNITARIO = 50 },
            new RcPedidoLinea { NUM_SECUENCIA = 3, CAN_PRODUCTO = 7, PRE_UNITARIO = 60 }, new RcPedidoLinea { NUM_SECUENCIA = 4, CAN_PRODUCTO = 3 } });
        m.VALORES.AddRange(new[] {
            V(1, "1", "DAT", 1, "ALLICE", "MARCAS", 1), V(1, "3", "COL", 38, "38", "TALLAS", 3),
            V(2, "1", "DAT", 1, "ALLICE", "MARCAS", 1), V(2, "3", "COL", 36, "36", "TALLAS", 3),
            V(3, "1", "DAT", 2, "GIUSEPPI", "MARCAS", 1), V(3, "3", "COL", 36, "36", "TALLAS", 3) });
        var (bloques, sin) = PedidoMatrizVista.Armar(m);
        Assert.Equal(1, sin);
        var b = Assert.Single(bloques);
        Assert.Equal(new[] { "36", "38" }, b.Columnas.Select(c => c.Etiqueta));
        Assert.Equal(2, b.Rows.Count);
        Assert.Equal(15, b.Rows[0].Total);
        Assert.Equal(22, b.Total);
        Assert.Equal(12, b.TotalColumna(b.Columnas[0].Clave));
    }

    [Fact]
    public void LaFilaTrae_FamiliaSubFamiliaYTodasLasEspecificaciones_YGuardaLaSecuenciaDeCadaCelda()
    {
        var m = new RcPedidoMatriz();
        m.LINEAS.Add(new RcPedidoLinea { NUM_SECUENCIA = 7, CAN_PRODUCTO = 4, PRE_UNITARIO = 9, COD_FAMILIA_PRODUCTO = "00002", DES_FAMILIA_PRODUCTO = "POLO", COD_SUB_FAMILIA_PRODUCTO = "00003", DES_SUB_FAMILIA_PRODUCTO = "PIQUE MANGA CORTA" });
        m.VALORES.AddRange(new[] { V(7, "1", "DAT", 1, "DISCOVERY", "MARCAS", 1), V(7, "2", "DAT", 10, "TULSA", "MODELOS", 2), V(7, "9", "FIL", 5, "NAVY", "COLORES DE PRENDA", 3), V(7, "3", "COL", 36, "XS", "TALLAS", 4) });
        var (b, _) = PedidoMatrizVista.Armar(m);
        var fila = Assert.Single(b[0].Rows);
        Assert.Equal("POLO", fila.Familia); Assert.Equal("PIQUE MANGA CORTA", fila.SubFamilia);
        Assert.Equal(new[] { "MARCAS", "MODELOS", "COLORES DE PRENDA" }, b[0].Filas.Select(f => f.Descripcion));
        Assert.Equal("TULSA", fila.Etiquetas["2"]);
        Assert.Equal(new[] { 7 }, fila.Celdas.Values.Single().Secuencias);
    }

    [Fact]
    public void Suma_lineas_repetidas_en_la_misma_celda()
    {
        var m = new RcPedidoMatriz();
        m.LINEAS.AddRange(new[] { new RcPedidoLinea { NUM_SECUENCIA = 1, CAN_PRODUCTO = 4 }, new RcPedidoLinea { NUM_SECUENCIA = 2, CAN_PRODUCTO = 6 } });
        foreach (var s in new[] { 1, 2 }) { m.VALORES.Add(V(s, "1", "DAT", 1, "ALLICE", "MARCAS", 1)); m.VALORES.Add(V(s, "3", "COL", 36, "36", "TALLAS", 3)); }
        var (b, _) = PedidoMatrizVista.Armar(m);
        Assert.Single(b[0].Rows); Assert.Equal(10, b[0].Total);
    }
}

/// <summary>Ítems que el cliente tiene registrados (colores, tallas) y no vienen en el catálogo de la especificación.</summary>
public class ItemsClienteHelperTests
{
    static KONSolutions.Shared.Models.Comercial.EspecificacionesItemsTecnicosTreeList I(string cod, string des, string ep, bool? hab = true, int? ord = null) => new() { COD_KEY = "k" + cod, DES_KEY = des, COD_ITEM = cod, COD_EP = ep, COD_KEY_TYPE = "2", FLG_HABILITADO = hab, NUM_ORDEN_PRESENTACION = ord };

    [Fact]
    public void Toma_los_items_habilitados_de_la_especificacion_en_orden()
    {
        var arbol = new[] { I("2", "S", "00003", true, 1), I("1", "XS", "00003", true, 0), I("3", "M", "00003", false), I("9", "NAVY", "00009") };
        var r = KONSolutions.Web.Services.ItemsClienteHelper.DeEspecificacion(arbol, "00003");
        Assert.Equal(new[] { "XS", "S" }, r.Select(x => x.DES_KEY));
    }

    [Fact]
    public void Une_con_el_catalogo_sin_repetir()
    {
        var cat = new List<KONSolutions.Shared.Models.Comercial.EspecificacionesItemsTecnicosTreeList> { I("1", "XS", "00003") };
        var r = KONSolutions.Web.Services.ItemsClienteHelper.Unir(cat, new() { I("1", "XS", "00003"), I("2", "S", "00003") });
        Assert.Equal(2, r.Count);
    }
}
