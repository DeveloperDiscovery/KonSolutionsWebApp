using System.Text.Json;
using KONSolutions.Web.Pages.Estandar;
using TiposMovimientoModel = KONSolutions.Shared.Models.Logistica.TiposMovimiento;

namespace KONSolutions.Web.Pages.Logistica;

/// <summary>Reglas de la matriz «Datos del tipo» de Tipos de Movimiento (almacen y produccion): que celdas se pueden cambiar, que arrastra cada cambio y el cuerpo que se envia (el mismo del dialogo de Modificar).</summary>
public static class TiposMovimientoDatosReglas
{
    public static readonly IReadOnlyList<CampoDato> Campos = new List<CampoDato>
    {
        new("FLG_POSITIVO", "Positivo"), new("FLG_TRANSFERENCIA", "Transferencia"), new("FLG_TRANSFERENCIA_SUCURSALES_EMPRESA", "Transf. entre sucursales"),
        new("FLG_TRANSFERENCIA_ALMACENES_SUCURSAL", "Transf. entre almacenes"), new("FLG_TRANSFERENCIA_UBICACIONES_ALMACEN", "Transf. entre ubicaciones"),
        new("FLG_COMERCIAL", "Comercial"), new("FLG_DEVOLUCION", "Devolución"), new("FLG_ANULACION", "Anulación"), new("FLG_CONSIGNACION", "Consignación"),
        new("FLG_AJUSTE_INVENTARIO", "Ajuste de inventario"), new("FLG_COMPROBANTE_RELACIONADO", "Comprobante relacionado"), new("FLG_VALOR_INVENTARIO", "Valor de inventario"),
        new("FLG_CONSIGNA_PROYECTO", "Consigna proyecto"), new("FLG_CONSIGNA_CENTRO_COSTO", "Consigna centro de costo"), new("FLG_CONSIGNA_LOTE_CONTROL", "Consigna lote"),
        new("FLG_DESTINO_AUTOMATICO", "Destino automático"), new("FLG_REQUIERE_CONFIRMACION_RECEPCION", "Confirma recepción"), new("FLG_CONTROL_CALIDAD", "Control de calidad"),
        new("FLG_REQUERIMIENTO", "Requerimiento"), new("FLG_PRODUCCION", "Producción"),
        new("DES_TIPO_MOVIMIENTO", "Descripción", null, true), new("DES_OBSERVACION", "Observación", null, true),
        new("COD_TIPO_ENTIDAD_ASOCIADA", "Tipo de entidad asociada", "entidades"), new("COD_TIPO_MOVIMIENTO_SINCRONIZADO", "Tipo de movimiento sincronizado", "sincronizados"),
        new("COD_REQUISITO_LECTURA", "Lectura de etiquetas", "lectura"), new("COD_TIPO_ESTADO_RELACIONADO", "Estado relacionado", "estados"),
        new("COD_TIPO_MOTIVO_DESTINO", "Tipo de motivo destino", "tiposMotivo"), new("COD_MOTIVO_DEFECTO", "Motivo por defecto", "motivos"),
    };

    static readonly string[] Alcances = { "FLG_TRANSFERENCIA_SUCURSALES_EMPRESA", "FLG_TRANSFERENCIA_ALMACENES_SUCURSAL", "FLG_TRANSFERENCIA_UBICACIONES_ALMACEN" };

    public static CampoDato Campo(string id) => Campos.First(c => c.Id == id);
    public static bool? Marca(TiposMovimientoModel t, string id) => (bool?)typeof(TiposMovimientoModel).GetProperty(id)!.GetValue(t);
    public static string? Valor(TiposMovimientoModel t, string id) => typeof(TiposMovimientoModel).GetProperty(id)!.GetValue(t)?.ToString();
    public static bool Obligatorio(string id) => id == "DES_TIPO_MOVIMIENTO";

    /// <summary>Por que la celda no se puede cambiar (null = se puede).</summary>
    public static string? Bloqueo(TiposMovimientoModel t, string id)
    {
        if (Alcances.Contains(id)) return t.FLG_TRANSFERENCIA == true || Marca(t, id) == true ? null : "Solo para tipos de Transferencia.";
        if (id == "COD_MOTIVO_DEFECTO") return t.COD_TIPO_MOTIVO_DESTINO is null ? "Elige primero el tipo de motivo destino." : null;
        return null;
    }

    /// <summary>Por que el cambio propuesto no se acepta (null = se acepta).</summary>
    public static string? Rechazo(TiposMovimientoModel t, string id, object? valor)
    {
        var b = Bloqueo(t, id);
        if (b is not null) return b;
        if (Obligatorio(id) && string.IsNullOrWhiteSpace(valor?.ToString())) return "Este dato es obligatorio.";
        return null;
    }

    /// <summary>Copia del tipo con el cambio y lo que arrastra: sin Transferencia se limpian sus tres alcances; los tres alcances son excluyentes (es UNA eleccion); otro tipo de motivo borra el motivo por defecto.</summary>
    public static TiposMovimientoModel Aplicar(TiposMovimientoModel t, string id, object? valor)
    {
        var c = JsonSerializer.Deserialize<TiposMovimientoModel>(JsonSerializer.Serialize(t))!;
        var p = typeof(TiposMovimientoModel).GetProperty(id)!;
        var tipo = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        object? v = valor;
        if (tipo == typeof(int)) v = int.TryParse(valor?.ToString(), out var n) ? n : (int?)null;
        else if (tipo == typeof(string)) v = valor?.ToString() ?? "";
        p.SetValue(c, v);
        if (id == "FLG_TRANSFERENCIA" && valor is not true) foreach (var a in Alcances) typeof(TiposMovimientoModel).GetProperty(a)!.SetValue(c, false);
        if (Alcances.Contains(id) && valor is true) foreach (var a in Alcances.Where(x => x != id)) typeof(TiposMovimientoModel).GetProperty(a)!.SetValue(c, false);
        if (id == "COD_TIPO_MOTIVO_DESTINO") c.COD_MOTIVO_DEFECTO = null;
        return c;
    }

    static string? NullSiVacio(string? v) => string.IsNullOrWhiteSpace(v) ? null : v;

    /// <summary>Titulos de los datos obligatorios que estan vacios (el procedimiento los exige llenos).</summary>
    public static List<string> Faltantes(TiposMovimientoModel t) => Campos.Where(c => Obligatorio(c.Id) && string.IsNullOrWhiteSpace(Valor(t, c.Id))).Select(c => c.Titulo).ToList();

    /// <summary>Lo mismo que envia el dialogo de Modificar.</summary>
    public static object Dto(TiposMovimientoModel m) => new
    {
        m.COD_CLASE_MOVIMIENTO, m.COD_TIPO_MOVIMIENTO, m.DES_TIPO_MOVIMIENTO,
        COD_TIPO_ENTIDAD_ASOCIADA = NullSiVacio(m.COD_TIPO_ENTIDAD_ASOCIADA),
        m.FLG_POSITIVO, m.FLG_TRANSFERENCIA, m.FLG_COMERCIAL, m.FLG_DEVOLUCION, m.FLG_ANULACION, m.FLG_CONSIGNACION, m.FLG_AJUSTE_INVENTARIO, m.FLG_COMPROBANTE_RELACIONADO, m.FLG_VALOR_INVENTARIO,
        m.FLG_CONSIGNA_PROYECTO, m.FLG_CONSIGNA_CENTRO_COSTO, m.FLG_CONSIGNA_LOTE_CONTROL, m.FLG_DESTINO_AUTOMATICO, m.FLG_REQUIERE_CONFIRMACION_RECEPCION, m.FLG_CONTROL_CALIDAD, m.FLG_REQUERIMIENTO, m.FLG_PRODUCCION,
        m.FLG_TRANSFERENCIA_SUCURSALES_EMPRESA, m.FLG_TRANSFERENCIA_ALMACENES_SUCURSAL, m.FLG_TRANSFERENCIA_UBICACIONES_ALMACEN,
        COD_TIPO_MOVIMIENTO_SINCRONIZADO = NullSiVacio(m.COD_TIPO_MOVIMIENTO_SINCRONIZADO),
        DES_OBSERVACION = NullSiVacio(m.DES_OBSERVACION),
        m.COD_TIPO_ESTADO_RELACIONADO, m.COD_TIPO_MOTIVO_DESTINO, m.COD_MOTIVO_DEFECTO, m.IMG_ICONO, m.COD_TIPO_ESTADO, m.COD_ESTADO,
        COD_REQUISITO_LECTURA = NullSiVacio(m.COD_REQUISITO_LECTURA),
    };

    /// <summary>Copia los campos que la matriz toca desde el resultado hacia el tipo de la lista.</summary>
    public static void Copiar(TiposMovimientoModel origen, TiposMovimientoModel destino)
    {
        foreach (var c in Campos) typeof(TiposMovimientoModel).GetProperty(c.Id)!.SetValue(destino, typeof(TiposMovimientoModel).GetProperty(c.Id)!.GetValue(origen));
    }
}
