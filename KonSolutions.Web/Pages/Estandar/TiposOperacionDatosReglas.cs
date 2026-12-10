using System.Text.Json;
using TipoOperacionModel = KONSolutions.Shared.Models.Estandar.TipoOperacion;

namespace KONSolutions.Web.Pages.Estandar;

/// <summary>Un dato de un tipo de operacion que la matriz permite cambiar: una marca (casilla), un codigo elegido de una lista (<see cref="Origen"/>: formas, estados, entidades, productos, pedidos, precios,
/// condiciones, clases, sincronizados, tiposMotivo o motivos) o un texto.</summary>
public sealed record CampoDato(string Id, string Titulo, string? Origen = null, bool EsTexto = false) { public bool EsMarca => Origen is null && !EsTexto; }

/// <summary>Reglas de la matriz «Datos del tipo»: que celdas se pueden cambiar, que arrastra cada cambio y el cuerpo que se envia. La base y la API vuelven a exigirlas todas (50750, 50820-50825).</summary>
public static class TiposOperacionDatosReglas
{
    public static readonly IReadOnlyList<CampoDato> Campos = new List<CampoDato>
    {
        new("FLG_POSITIVO", "Positivo"), new("FLG_PROVISION", "Provisión"), new("FLG_CANCELACION", "Cancelación"), new("FLG_BIEN", "Bien"), new("FLG_DEVOLUCION", "Devolución"),
        new("FLG_CARGO", "Cargo"), new("FLG_ANULACION", "Anulación"), new("FLG_ANTICIPO", "Anticipo"), new("FLG_EXTORNO", "Extorno"), new("FLG_CENTRO_COSTO", "Centro de costo"),
        new("FLG_PROYECTO", "Proyecto"), new("FLG_LOTE_CONTROL", "Lote"), new("FLG_COMERCIO_EXTERIOR", "Comercio exterior"), new("FLG_INCIDENCIA_PRODUCTO", "Incidencia de producto"),
        new("FLG_ATIENDE_REQUERIMIENTO_COMPRA", "Atiende requerimiento"), new("FLG_COMPARACION_PRECIOS_COMPRA", "Compara precios"),
        new("FLG_CAJA", "Caja"), new("FLG_BANCO", "Banco"), new("FLG_PAGO_ENTIDAD", "Pago a entidad"), new("FLG_TRANSFERENCIA", "Transferencia"), new("FLG_ENTRE_EMPRESA", "Entre cuentas de la empresa"), new("FLG_DEPOSITO_CUENTA", "Depósito en cuenta"), new("FLG_RENDICION_CUENTAS", "Rendición de cuentas"),
        new("DES_TIPO_OPERACION", "Descripción", null, true), new("COD_TIPO_OPERACION_SUNAT", "Tipo de operación SUNAT", null, true),
        new("COD_TIPO_ENTIDAD", "Tipo de entidad", "entidades"), new("COD_TIPO_PRODUCTO_DEFECTO", "Tipo de producto por defecto", "productos"),
        new("COD_TIPO_PEDIDO_COMERCIAL", "Tipo de pedido comercial", "pedidos"), new("COD_TIPO_PRECIO", "Tipo de precio", "precios"), new("COD_CONDICION_PAGO", "Condición de pago", "condiciones"),
        new("COD_FORMA_PAGO", "Forma de pago", "formas"),
        new("COD_CLASE_OPERACION_SINCRONIZADA", "Clase sincronizada", "clases"), new("COD_TIPO_OPERACION_SINCRONIZADA", "Tipo sincronizado", "sincronizados"),
        new("COD_TIPO_MOTIVO", "Tipo de motivo", "tiposMotivo"), new("COD_MOTIVO_DEFAULT", "Motivo por defecto", "motivos"),
        new("COD_TIPO_ESTADO_RELACIONADO", "Estado del documento", "estados"), new("COD_TIPO_ESTADO_DETALLE_RELACIONADO", "Estado de las líneas", "estados"),
        new("COD_TIPO_ESTADO_PAGO", "Estado de pago", "estados"), new("COD_TIPO_ESTADO_CONCILIACION", "Estado de conciliación", "estados"),
        new("COD_ESTADO", "Estado", "estadosTipo"),
    };

    public static CampoDato Campo(string id) => Campos.First(c => c.Id == id);

    public static bool? Marca(TipoOperacionModel t, string id) => (bool?)typeof(TipoOperacionModel).GetProperty(id)!.GetValue(t);
    /// <summary>El valor del dato como texto (el codigo de la lista o el texto); null o vacio = sin valor.</summary>
    public static string? Valor(TipoOperacionModel t, string id) => typeof(TipoOperacionModel).GetProperty(id)!.GetValue(t)?.ToString();

    /// <summary>Datos que la base exige (llenos): descripcion, tipo SUNAT, tipo de entidad y tipo de producto.</summary>
    public static bool Obligatorio(string id) => id is "DES_TIPO_OPERACION" or "COD_TIPO_OPERACION_SUNAT" or "COD_TIPO_ENTIDAD" or "COD_TIPO_PRODUCTO_DEFECTO";

    static bool CajaOBanco(TipoOperacionModel t) => t.FLG_CAJA == true || t.FLG_BANCO == true;

    /// <summary>Por que la celda no se puede cambiar (null = se puede).</summary>
    public static string? Bloqueo(TipoOperacionModel t, string id) => id switch
    {
        "COD_FORMA_PAGO" or "FLG_PAGO_ENTIDAD" => !CajaOBanco(t) && (id == "COD_FORMA_PAGO" ? t.COD_FORMA_PAGO is null : t.FLG_PAGO_ENTIDAD != true) ? "Solo en un tipo de Caja o de Banco." : null,
        "FLG_TRANSFERENCIA" => t.FLG_TRANSFERENCIA == true ? null
            : !CajaOBanco(t) ? "Solo en un tipo de Caja o de Banco."
            : string.IsNullOrWhiteSpace(t.COD_CLASE_OPERACION_SINCRONIZADA) || string.IsNullOrWhiteSpace(t.COD_TIPO_OPERACION_SINCRONIZADA) ? "Falta la clase y el tipo sincronizados (donde se registra la contrapartida): ábrelo en Modificar."
            : null,
        "COD_TIPO_OPERACION_SINCRONIZADA" => string.IsNullOrWhiteSpace(t.COD_CLASE_OPERACION_SINCRONIZADA) ? "Elige primero la clase sincronizada." : null,
        "COD_MOTIVO_DEFAULT" => t.COD_TIPO_MOTIVO is null ? "Elige primero el tipo de motivo." : null,
        "FLG_ENTRE_EMPRESA" => t.FLG_ENTRE_EMPRESA == true || t.FLG_TRANSFERENCIA == true ? null : "Solo en un tipo de Transferencia.",
        _ => null
    };

    /// <summary>Por que el cambio propuesto no se acepta (null = se acepta).</summary>
    public static string? Rechazo(TipoOperacionModel t, string id, object? valor)
    {
        var b = Bloqueo(t, id);
        if (b is not null) return b;                                   // (una marca ya puesta nunca esta bloqueada, asi que quitarla siempre se puede)
        if (Obligatorio(id) && string.IsNullOrWhiteSpace(valor?.ToString())) return "Este dato es obligatorio.";
        if (id is "COD_CLASE_OPERACION_SINCRONIZADA" or "COD_TIPO_OPERACION_SINCRONIZADA" && t.FLG_TRANSFERENCIA == true && string.IsNullOrWhiteSpace(valor?.ToString())) return "Con transferencia la clase y el tipo sincronizados son obligatorios: quita primero la transferencia.";
        return null;
    }

    /// <summary>Copia del tipo con el cambio y lo que arrastra: caja y banco son excluyentes, pago a entidad y transferencia tambien, devolucion y cargo tambien; sin caja ni banco se limpian pago, transferencia y forma de pago.</summary>
    /// <param name="tipoEstadoTabla">El tipo de estado de la tabla (ESTANDAR.TABLAS_TIPOS_ESTADO: activo / inactivo): al elegir el Estado del tipo se graba junto con su COD_TIPO_ESTADO.</param>
    public static TipoOperacionModel Aplicar(TipoOperacionModel t, string id, object? valor, int? tipoEstadoTabla = null)
    {
        var c = JsonSerializer.Deserialize<TipoOperacionModel>(JsonSerializer.Serialize(t))!;
        var p = typeof(TipoOperacionModel).GetProperty(id)!;
        var tipo = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        object? v = valor;
        if (tipo == typeof(int)) v = int.TryParse(valor?.ToString(), out var n) ? n : (int?)null;
        else if (tipo == typeof(string)) v = valor?.ToString() ?? "";
        p.SetValue(c, v);
        switch (id)
        {
            case "COD_CLASE_OPERACION_SINCRONIZADA": c.COD_TIPO_OPERACION_SINCRONIZADA = ""; break;
            case "COD_TIPO_MOTIVO": c.COD_MOTIVO_DEFAULT = null; break;
            case "COD_ESTADO": if (c.COD_ESTADO is not null && tipoEstadoTabla is not null) c.COD_TIPO_ESTADO = tipoEstadoTabla; else if (c.COD_ESTADO is null) c.COD_TIPO_ESTADO = null; break;
            case "FLG_CAJA" when valor is true: c.FLG_BANCO = false; break;
            case "FLG_BANCO" when valor is true: c.FLG_CAJA = false; break;
            case "FLG_PAGO_ENTIDAD" when valor is true: c.FLG_TRANSFERENCIA = false; break;
            case "FLG_TRANSFERENCIA" when valor is true: c.FLG_PAGO_ENTIDAD = false; break;
            case "FLG_DEVOLUCION" when valor is true: c.FLG_CARGO = false; break;
            case "FLG_CARGO" when valor is true: c.FLG_DEVOLUCION = false; break;
        }
        if (!CajaOBanco(c)) { c.FLG_PAGO_ENTIDAD = false; c.FLG_TRANSFERENCIA = false; c.COD_FORMA_PAGO = null; }
        if (c.FLG_TRANSFERENCIA != true) c.FLG_ENTRE_EMPRESA = false;                    // entre cuentas de la empresa solo existe con transferencia
        return c;
    }

    /// <summary>Titulos de los datos obligatorios que estan vacios (el procedimiento los exige llenos).</summary>
    public static List<string> Faltantes(TipoOperacionModel t) => Campos.Where(c => Obligatorio(c.Id) && string.IsNullOrWhiteSpace(Valor(t, c.Id))).Select(c => c.Titulo).ToList();

    /// <summary>Lo mismo que envia el dialogo de Modificar.</summary>
    public static object Dto(TipoOperacionModel m) => new
    {
        m.COD_CLASE_OPERACION, m.COD_TIPO_OPERACION, m.DES_TIPO_OPERACION,
        m.FLG_POSITIVO, m.FLG_PROVISION, m.FLG_CANCELACION, m.FLG_BIEN,
        m.FLG_DEVOLUCION, m.FLG_ANULACION, m.FLG_ANTICIPO, m.FLG_CENTRO_COSTO,
        m.FLG_PROYECTO, m.FLG_LOTE_CONTROL, m.FLG_CAJA, m.FLG_BANCO, m.FLG_EXTORNO,
        m.FLG_COMERCIO_EXTERIOR,
        m.FLG_ATIENDE_REQUERIMIENTO_COMPRA, m.FLG_COMPARACION_PRECIOS_COMPRA, m.FLG_INCIDENCIA_PRODUCTO,
        m.FLG_CARGO, m.COD_TIPO_MOTIVO, m.COD_MOTIVO_DEFAULT,
        m.COD_TIPO_OPERACION_SUNAT, m.COD_TIPO_ENTIDAD, m.COD_TIPO_PRODUCTO_DEFECTO,
        m.COD_TIPO_PEDIDO_COMERCIAL, m.COD_TIPO_PRECIO, m.COD_CONDICION_PAGO,
        m.COD_CLASE_OPERACION_SINCRONIZADA, m.COD_TIPO_OPERACION_SINCRONIZADA,
        m.COD_TIPO_ESTADO_RELACIONADO, m.COD_TIPO_ESTADO_DETALLE_RELACIONADO, m.COD_TIPO_ESTADO_PAGO, m.COD_TIPO_ESTADO_CONCILIACION, m.COD_FORMA_PAGO, m.FLG_PAGO_ENTIDAD, m.FLG_TRANSFERENCIA, m.FLG_ENTRE_EMPRESA, m.FLG_DEPOSITO_CUENTA, m.FLG_RENDICION_CUENTAS,
        m.COD_TIPO_ESTADO, m.COD_ESTADO
    };

    /// <summary>Copia los campos que la matriz toca desde el resultado hacia el tipo de la lista (para que la grilla normal se vea al dia).</summary>
    public static void Copiar(TipoOperacionModel origen, TipoOperacionModel destino)
    {
        foreach (var c in Campos) typeof(TipoOperacionModel).GetProperty(c.Id)!.SetValue(destino, typeof(TipoOperacionModel).GetProperty(c.Id)!.GetValue(origen));
    }
}
