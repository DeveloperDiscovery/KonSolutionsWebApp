using KONSolutions.Shared.Models.Comercial;

namespace KONSolutions.Web.Pages.Comercial;

/// <summary>Línea que el mozo arma y todavía no envió a la cocina. Al enviar la comanda pasa a ser una línea de la cuenta (pedido).</summary>
public class PosLineaPendiente
{
    public string COD_PRODUCTO { get; set; } = string.Empty;
    public string? DES_PRODUCTO { get; set; }
    public decimal PRE_UNITARIO { get; set; }
    public decimal Cantidad { get; set; } = 1;
    /// <summary>Observación de preparación para la cocina (sin cebolla, término medio...).</summary>
    public string? Observacion { get; set; }
    /// <summary>Cambios de componentes del combo elegidos: componente -> producto por el que se cambia (de su misma sub familia).</summary>
    public Dictionary<string, string> Cambios { get; set; } = new();
    /// <summary>Opciones / adicionales elegidos para el plato (grupo + opcion) y su recargo por unidad.</summary>
    public List<PosModificadorSelDto> Opciones { get; set; } = new();
    public decimal Recargo { get; set; }
    public decimal Importe => Math.Round(Cantidad * (PRE_UNITARIO + Recargo), 2);
}

/// <summary>Reglas del POS sin pantalla: carta, comanda en armado y totales. Los precios de la carta ya incluyen IGV.</summary>
public static class PosReglas
{
    public const string Mosaicos = "mosaicos";
    public const string Carrusel = "carrusel";
    public const decimal TasaIgv = 0.18m;
    public const int PorPaginaCarrusel = 3;
    public const string ClaveModo = "pos-carta-modo";
    public const string ClaveTactil = "pos-tactil";

    public static string NormalizaModo(string? modo) => string.Equals(modo, Carrusel, StringComparison.OrdinalIgnoreCase) ? Carrusel : Mosaicos;

    public static List<(string Cod, string Des)> Familias(IEnumerable<PosCartaItem> carta)
        => carta.Where(c => !string.IsNullOrEmpty(c.COD_FAMILIA_PRODUCTO)).GroupBy(c => c.COD_FAMILIA_PRODUCTO!).Select(g => (g.Key, g.First().DES_FAMILIA_PRODUCTO ?? g.Key)).OrderBy(x => x.Item2).ToList();

    public static List<PosCartaItem> Filtrar(IEnumerable<PosCartaItem> carta, string? familia, string? texto)
    {
        var q = carta;
        if (!string.IsNullOrEmpty(familia)) q = q.Where(c => c.COD_FAMILIA_PRODUCTO == familia);
        if (!string.IsNullOrWhiteSpace(texto)) { var t = texto.Trim(); q = q.Where(c => (c.DES_PRODUCTO ?? "").Contains(t, StringComparison.OrdinalIgnoreCase)); }
        return q.ToList();
    }

    /// <summary>Un plato sin observación se suma a la línea que ya está armada; con observación (o sobre una línea con observación) va aparte.</summary>
    public static void Agregar(List<PosLineaPendiente> lineas, PosCartaItem plato, IReadOnlyList<PosModificadorOpcion>? opciones = null)
    {
        var defectos = opciones is { Count: > 0 } ? Defectos(opciones) : new List<PosModificadorSelDto>();
        var ya = lineas.FirstOrDefault(l => l.COD_PRODUCTO == plato.COD_PRODUCTO && string.IsNullOrWhiteSpace(l.Observacion) && l.Cambios.Count == 0
            && l.Opciones.Count == defectos.Count && defectos.All(d => Elegida(l.Opciones, d.COD_GRUPO_MODIFICADOR, d.COD_MODIFICADOR)));
        if (ya is not null) ya.Cantidad += 1;
        else lineas.Add(new PosLineaPendiente { COD_PRODUCTO = plato.COD_PRODUCTO, DES_PRODUCTO = plato.DES_PRODUCTO, PRE_UNITARIO = plato.PRE_UNITARIO, Opciones = defectos, Recargo = opciones is { Count: > 0 } ? RecargoDe(opciones, defectos) : 0 });
    }

    /// <summary>Todas las lineas por enviar tienen elegidos los grupos obligatorios de su plato.</summary>
    public static bool PendientesCompletos(IEnumerable<PosLineaPendiente> pendientes, IEnumerable<PosModificadorOpcion> todas)
    {
        var lista = todas.ToList();
        return pendientes.All(l => OpcionesCompletas(OpcionesDe(lista, l.COD_PRODUCTO), l.Opciones));
    }

    public static void CambiarCantidad(List<PosLineaPendiente> lineas, PosLineaPendiente linea, decimal delta)
    {
        linea.Cantidad += delta;
        if (linea.Cantidad <= 0) lineas.Remove(linea);
    }

    public static PosComandaDto ArmaComanda(short mesa, IEnumerable<PosLineaPendiente> lineas, decimal? mozo = null, bool grabarPendiente = false, short? personas = null)
        => new() { COD_UNIDAD_COMERCIAL = mesa, COD_ENTIDAD_MOZO = mozo, GRABAR_PENDIENTE = grabarPendiente, CAN_PERSONAS = personas, Lineas = lineas.Select(l => new PosComandaLineaDto { COD_PRODUCTO = l.COD_PRODUCTO, CAN_PRODUCTO = l.Cantidad, DES_PREPARACION = string.IsNullOrWhiteSpace(l.Observacion) ? null : l.Observacion.Trim(), Cambios = CambiosDto(l.Cambios), Modificadores = l.Opciones.Select(o => new PosModificadorSelDto { COD_GRUPO_MODIFICADOR = o.COD_GRUPO_MODIFICADOR, COD_MODIFICADOR = o.COD_MODIFICADOR }).ToList() }).ToList() };

    /// <summary>Lineas de la cuenta grabadas pero aun no enviadas a la estacion (estado PEN).</summary>
    public static int PendientesDeEnviar(PosCuenta? cuenta) => cuenta?.Lineas.Count(l => l.COD_ESTADO_ALIAS == "PEN") ?? 0;

    /// <summary>Kilometros entre dos puntos (haversine) x el factor de recorrido; igual que FNC_COMERCIAL_DELIVERY_KM. Null si falta una coordenada.</summary>
    public static decimal? DistanciaKm(decimal? lat1, decimal? lon1, decimal? lat2, decimal? lon2, decimal factor = 1.3m)
    {
        if (lat1 is null || lon1 is null || lat2 is null || lon2 is null) return null;
        const double r = 6371.0088, p = Math.PI / 180.0;
        var dLat = ((double)lat2 - (double)lat1) * p; var dLon = ((double)lon2 - (double)lon1) * p;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos((double)lat1 * p) * Math.Cos((double)lat2 * p) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return Math.Round((decimal)(2 * r * Math.Asin(Math.Sqrt(Math.Min(1, a)))) * (factor <= 0 ? 1 : factor), 2);
    }

    public static decimal TotalCuenta(PosCuenta? cuenta, IEnumerable<PosLineaPendiente> pendientes)
        => (cuenta?.Lineas.Where(l => l.COD_ESTADO_ALIAS != "ANU").Sum(l => l.VAL_TOTAL) ?? 0) + pendientes.Sum(l => l.Importe);

    /// <summary>IGV contenido en un total que ya lo incluye.</summary>
    public static decimal IgvIncluido(decimal totalConIgv) => Math.Round(totalConIgv - totalConIgv / (1 + TasaIgv), 2);

    /// <summary>Página del carrusel: devuelve los platos de la página (ajustando el índice al rango válido).</summary>
    public static List<T> Pagina<T>(IReadOnlyList<T> items, ref int pagina, int porPagina = PorPaginaCarrusel)
    {
        var paginas = Math.Max(1, (items.Count + porPagina - 1) / porPagina);
        pagina = Math.Clamp(pagina, 0, paginas - 1);
        return items.Skip(pagina * porPagina).Take(porPagina).ToList();
    }
    public static int Paginas(int cantidad, int porPagina = PorPaginaCarrusel) => Math.Max(1, (cantidad + porPagina - 1) / porPagina);

    /// <summary>Icono del tipo de la unidad como data URI (null si el tipo no tiene imagen).</summary>
    public static string? IconoTipo(IReadOnlyDictionary<string, string> iconos, PosMesa m)
        => m.COD_TIPO_UNIDAD_COMERCIAL is { } t && iconos.TryGetValue(t.Trim(), out var src) ? src : null;

    // ── modificadores: opciones del plato, adicionales con precio, observaciones rapidas ──
    public record GrupoOpciones(string Cod, string Nombre, int Minimo, int Maximo, List<PosModificadorOpcion> Opciones)
    {
        public bool Obligatorio => Minimo >= 1;
        public string Regla => Maximo == 1 ? (Obligatorio ? "obligatorio, elige 1" : "elige 1") : (Minimo >= 1 ? $"elige de {Minimo} a {Maximo}" : $"hasta {Maximo}");
    }
    /// <summary>Las opciones que se ofrecen a un plato.</summary>
    public static List<PosModificadorOpcion> OpcionesDe(IEnumerable<PosModificadorOpcion> todas, string codProducto) => todas.Where(o => o.COD_PRODUCTO == codProducto).ToList();
    /// <summary>Las opciones agrupadas por grupo, en el orden que llegan.</summary>
    public static List<GrupoOpciones> Grupos(IEnumerable<PosModificadorOpcion> opciones)
        => opciones.GroupBy(o => o.COD_GRUPO_MODIFICADOR).Select(g => new GrupoOpciones(g.Key, g.First().DES_GRUPO_MODIFICADOR ?? g.Key, g.First().NUM_MINIMO, Math.Max((int)g.First().NUM_MAXIMO, 1), g.ToList())).ToList();
    /// <summary>Lo que viene marcado de entrada (opciones por defecto), sin pasar del maximo de cada grupo.</summary>
    public static List<PosModificadorSelDto> Defectos(IEnumerable<PosModificadorOpcion> opciones)
        => Grupos(opciones).SelectMany(g => g.Opciones.Where(o => o.FLG_DEFECTO).Take(g.Maximo)).Select(o => new PosModificadorSelDto { COD_GRUPO_MODIFICADOR = o.COD_GRUPO_MODIFICADOR, COD_MODIFICADOR = o.COD_MODIFICADOR }).ToList();
    public static bool Elegida(IEnumerable<PosModificadorSelDto> sel, string grupo, string cod) => sel.Any(x => x.COD_GRUPO_MODIFICADOR == grupo && x.COD_MODIFICADOR == cod);
    /// <summary>Marca o desmarca una opcion: en un grupo de una sola, reemplaza a la elegida; en uno de varias, no pasa del maximo.</summary>
    public static List<PosModificadorSelDto> Alternar(IEnumerable<PosModificadorOpcion> opciones, IEnumerable<PosModificadorSelDto> sel, string grupo, string cod)
    {
        var r = sel.ToList(); var g = Grupos(opciones).FirstOrDefault(x => x.Cod == grupo); if (g is null) return r;
        if (Elegida(r, grupo, cod)) { r.RemoveAll(x => x.COD_GRUPO_MODIFICADOR == grupo && x.COD_MODIFICADOR == cod); return r; }
        if (g.Maximo == 1) r.RemoveAll(x => x.COD_GRUPO_MODIFICADOR == grupo);
        else if (r.Count(x => x.COD_GRUPO_MODIFICADOR == grupo) >= g.Maximo) return r;
        r.Add(new PosModificadorSelDto { COD_GRUPO_MODIFICADOR = grupo, COD_MODIFICADOR = cod }); return r;
    }
    /// <summary>Grupos obligatorios a los que les falta elegir.</summary>
    public static List<string> Faltantes(IEnumerable<PosModificadorOpcion> opciones, IEnumerable<PosModificadorSelDto> sel)
        => Grupos(opciones).Where(g => g.Minimo >= 1 && sel.Count(x => x.COD_GRUPO_MODIFICADOR == g.Cod) < g.Minimo).Select(g => g.Nombre).ToList();
    public static bool OpcionesCompletas(IEnumerable<PosModificadorOpcion> opciones, IEnumerable<PosModificadorSelDto> sel) => Faltantes(opciones, sel).Count == 0;
    /// <summary>Recargo por unidad de lo elegido (adicionales con precio).</summary>
    public static decimal RecargoDe(IEnumerable<PosModificadorOpcion> opciones, IEnumerable<PosModificadorSelDto> sel)
        => opciones.Where(o => Elegida(sel, o.COD_GRUPO_MODIFICADOR, o.COD_MODIFICADOR)).Sum(o => o.VAL_PRECIO);
    /// <summary>Resumen corto de lo elegido: "Punto medio, + Salsa BBQ (+3.00)".</summary>
    public static string TextoOpciones(IEnumerable<PosModificadorOpcion> opciones, IEnumerable<PosModificadorSelDto> sel)
        => string.Join(", ", opciones.Where(o => Elegida(sel, o.COD_GRUPO_MODIFICADOR, o.COD_MODIFICADOR)).Select(o => o.VAL_PRECIO > 0 ? $"+ {o.DES_MODIFICADOR} (+{o.VAL_PRECIO.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)})" : o.DES_MODIFICADOR));
    /// <summary>Las opciones que ya tiene una linea registrada (JSON de la cuenta).</summary>
    public static List<PosModificadorSelDto> SeleccionDeJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return System.Text.Json.JsonSerializer.Deserialize<List<PosModificadorSelDto>>(json) ?? new(); } catch { return new(); }
    }
    /// <summary>Se pueden cambiar las opciones de una linea registrada si el plato las tiene y no esta servida ni anulada.</summary>
    public static bool PuedeOpciones(PosCuentaLinea l, bool tieneOpciones) => tieneOpciones && l.COD_ESTADO_ALIAS is not ("SER" or "ANU");
    /// <summary>Agrega una observacion rapida al texto de la observacion (separada por coma, sin repetirla).</summary>
    public static string AgregarObservacion(string? actual, string rapida)
    {
        rapida = rapida.Trim(); if (rapida.Length == 0) return actual ?? "";
        var a = (actual ?? "").Trim(); if (a.Length == 0) return rapida;
        if (a.Split(',').Select(x => x.Trim()).Contains(rapida, StringComparer.OrdinalIgnoreCase)) return a;
        return a.TrimEnd(',', ' ') + ", " + rapida;
    }

    // ── descuentos ──
    /// <summary>Se puede dar descuento a una linea que no este anulada.</summary>
    public static bool PuedeDescontar(PosCuentaLinea l) => l.COD_ESTADO_ALIAS != "ANU";
    /// <summary>Tipo P (%, de 0 a 100 sin llegar a 0) o M (monto mayor que cero), y motivo escrito.</summary>
    public static bool DescuentoValido(string tipo, decimal? valor, string? motivo)
        => valor is > 0 && (tipo == "M" || (tipo == "P" && valor <= 100)) && !string.IsNullOrWhiteSpace(motivo);
    /// <summary>Descuento que resultaria sobre el importe base (el monto no pasa del importe).</summary>
    public static decimal DescuentoEstimado(string tipo, decimal valor, decimal baseImporte)
        => baseImporte <= 0 ? 0m : Math.Min(baseImporte, tipo == "P" ? Math.Round(baseImporte * valor / 100m, 2, MidpointRounding.AwayFromZero) : valor);
    /// <summary>Texto del descuento de una linea para la grilla: "-10.00 (15%) · promo · manual".</summary>
    public static string TextoDescuento(PosCuentaLinea l)
    {
        if (l.VAL_DESCUENTO <= 0) return "";
        var partes = new List<string> { $"-{l.VAL_DESCUENTO.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} ({l.TAS_DESCUENTO.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%)" };
        if (!string.IsNullOrWhiteSpace(l.DES_PROMOCIONES)) partes.Add(l.DES_PROMOCIONES!.Trim());
        if (!string.IsNullOrWhiteSpace(l.DES_DESCUENTO_MANUAL)) partes.Add(l.DES_DESCUENTO_MANUAL!.Trim());
        if (l.VAL_DESCUENTO_CUENTA > 0) partes.Add("cuenta");
        return string.Join(" · ", partes);
    }

    public static bool Libre(PosMesa m) => m.NUM_PEDIDO_COMERCIAL is null;

    static string? Col(string? c) => string.IsNullOrWhiteSpace(c) ? null : c.Trim();
    /// <summary>Color de fondo de la unidad en el POS: el de su ESTADO (disponible, aperturada, con pedidos...); si el estado no tiene color, el de su zona (o el de la zona padre más cercana con color), luego el de su tipo de unidad; si ninguno, null (color por defecto).</summary>
    /// <summary>Estilo de cada boton de mozo para que TODOS quepan en una linea: reparten el ancho por igual y la letra se achica segun la cantidad y el nombre mas largo
    /// (ancho de contenedor en cqw; 0,6 em por letra aprox.), entre 0,5 y 0,8 rem.</summary>
    public static string EstiloMozoUnaLinea(int cantidad, int largoMayor)
    {
        var n = Math.Max(1, cantidad); var l = Math.Max(6, largoMayor);
        var fs = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"clamp(.5rem, calc((100cqw / {n} - 14px) / {l * 0.6:0.##}), .8rem)");
        return $"text-transform:none;flex:1 1 0;min-width:0;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;padding:2px 4px;line-height:1.2;font-size:{fs};";
    }

    /// <summary>Lo que se lee en la columna SUNAT de la pestana Facturacion.</summary>
    public static string EstadoSunat(PosFacturacionFila f)
    {
        if (!f.FLG_EMITIDO) return "";
        if (f.COD_ESTADO_ALIAS == "ACE") return "Aceptado";
        if (f.FLG_BOLETA) return "Va en el resumen diario";
        if (f.COD_ESTADO_ALIAS == "REC") return string.IsNullOrWhiteSpace(f.DES_RESPUESTA_SUNAT) ? "Rechazado" : $"Rechazado: {f.DES_RESPUESTA_SUNAT}";
        if (f.COD_ESTADO_ALIAS == "ANU") return "Anulado";
        return f.COD_RESULTADO_SUNAT == "ERR" ? "Error: reintentar" : "Por enviar";
    }

    /// <summary>La fila del detalle de la cuenta se pinta con los colores de su estado (fondo y texto; si el estado no trae texto, blanco o negro segun el fondo).</summary>
    public static string EstiloLinea(PosCuentaLinea l)
    {
        var fondo = Col(l.DES_BACKCOLOR); if (fondo is null) return "";
        var texto = Col(l.DES_FORECOLOR) ?? TextoSobre(fondo);
        return $"--fila-estado-fondo:{fondo};--fila-estado-texto:{texto};";   // variables: el CSS de las grillas fija el fondo con !important, asi que el color del estado entra por estas variables (ver app.css)
    }

    /// <summary>Blanco o negro, el que mejor se lee sobre ese fondo (#rgb o #rrggbb).</summary>
    public static string TextoSobre(string fondo)
    {
        var h = fondo.TrimStart('#');
        if (h.Length == 3) h = string.Concat(h.Select(c => $"{c}{c}"));
        if (h.Length < 6 || !int.TryParse(h[..6], System.Globalization.NumberStyles.HexNumber, null, out var v)) return "#ffffff";
        var lum = (0.299 * ((v >> 16) & 255) + 0.587 * ((v >> 8) & 255) + 0.114 * (v & 255)) / 255;
        return lum > 0.6 ? "#1d2733" : "#ffffff";
    }

    public static string? FondoMesa(PosMesa m) => Col(m.DES_BACKCOLOR) ?? Col(m.DES_BACKCOLOR_ZONA) ?? Col(m.DES_BACKCOLOR_TIPO);
    /// <summary>Color del texto sobre ese fondo: el de la misma procedencia que el fondo; si esa no lo trae, blanco. Sin fondo propio, el que haya o null.</summary>
    public static string? TextoMesa(PosMesa m)
    {
        if (Col(m.DES_BACKCOLOR) is not null) return Col(m.DES_FORECOLOR_ESTADO) ?? "#ffffff";
        if (Col(m.DES_BACKCOLOR_ZONA) is not null) return Col(m.DES_FORECOLOR_ZONA) ?? "#ffffff";
        if (Col(m.DES_BACKCOLOR_TIPO) is not null) return Col(m.DES_FORECOLOR_TIPO) ?? "#ffffff";
        return Col(m.DES_FORECOLOR_ESTADO) ?? Col(m.DES_FORECOLOR_ZONA) ?? Col(m.DES_FORECOLOR_TIPO);
    }
    /// <summary>Fragmento de estilo con fondo y texto de la unidad (vacío si no tiene colores).</summary>
    public static string ColoresMesa(PosMesa m)
        => (FondoMesa(m) is { } f ? $"background:{f};" : "") + (TextoMesa(m) is { } t ? $"color:{t};" : "");

    public static string TiempoAbierta(DateTime? apertura, DateTime ahora)
    {
        if (apertura is null) return "";
        var t = ahora - apertura.Value; if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00} min" : $"{(int)t.TotalMinutes} min";
    }

    // ── componentes de combo cambiables (FLG_CAMBIO): se cambian por otro producto de su sub familia ──
    public record PosOpcionCambio(string Comp, string Descripcion, List<(string Cod, string Des)> Alternos);

    /// <summary>Componentes cambiables de un combo y los productos por los que se pueden cambiar.</summary>
    public static List<PosOpcionCambio> OpcionesCambio(IEnumerable<PosComboCambioOpcion> todas, string producto)
        => todas.Where(o => o.COD_PRODUCTO == producto).GroupBy(o => o.COD_PRODUCTO_COMBO)
            .Select(g => new PosOpcionCambio(g.Key, g.First().DES_PRODUCTO_COMBO ?? g.Key, g.Select(o => (o.COD_PRODUCTO_ALTERNO, o.DES_PRODUCTO_ALTERNO ?? o.COD_PRODUCTO_ALTERNO)).OrderBy(x => x.Item2).ToList())).ToList();

    /// <summary>Solo los cambios reales (el componente cambiado por otro).</summary>
    public static List<PosCambioDto> CambiosDto(Dictionary<string, string> sel)
        => sel.Where(kv => !string.IsNullOrWhiteSpace(kv.Value) && kv.Value != kv.Key).Select(kv => new PosCambioDto { COD_PRODUCTO_COMBO = kv.Key, COD_PRODUCTO_CAMBIO = kv.Value }).ToList();

    /// <summary>Los cambios que ya tiene una linea registrada, leidos del texto de su preparacion ("... | CAMBIO: SOPA por CREMA; ...").</summary>
    public static Dictionary<string, string> CambiosActuales(string? preparacion, IEnumerable<PosOpcionCambio> opciones)
    {
        var r = new Dictionary<string, string>();
        var i = preparacion?.IndexOf("CAMBIO: ", StringComparison.Ordinal) ?? -1; if (i < 0) return r;
        foreach (var par in preparacion![(i + 8)..].Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            var k = par.IndexOf(" por ", StringComparison.Ordinal); if (k < 0) continue;
            var orig = par[..k].Trim(); var alt = par[(k + 5)..].Trim();
            var op = opciones.FirstOrDefault(o => o.Descripcion == orig); var a = op?.Alternos.FirstOrDefault(x => x.Des == alt);
            if (op is not null && a is { Cod: not null } && !string.IsNullOrEmpty(a.Value.Cod)) r[op.Comp] = a.Value.Cod;
        }
        return r;
    }

    /// <summary>Una linea de combo se puede cambiar mientras no este servida ni anulada.</summary>
    public static bool PuedeCambiar(PosCuentaLinea l, IEnumerable<PosComboCambioOpcion> todas) => PuedeAnular(l) && todas.Any(o => o.COD_PRODUCTO == l.COD_PRODUCTO);

    /// <summary>Una linea anulada se puede restaurar (vuelve a pendiente).</summary>
    public static bool PuedeRestaurar(PosCuentaLinea l) => l.COD_ESTADO_ALIAS == "ANU";

    public static bool PuedeAnular(PosCuentaLinea l) => l.COD_ESTADO_ALIAS is "PEN" or "ENV" or "PRE" or "LIS";

    /// <summary>Paso del salon: la linea lista se marca servida.</summary>
    public static (string Destino, string Texto)? PasoSalon(string? alias) => alias switch { "LIS" => ("SER", "Servida"), "PEN" => ("ENV", "Enviar"), _ => null };      // el mozo sirve lo listo y reenvia lo que la estacion le regreso

    /// <summary>Franja del turno para mostrar: "(06:00 - 14:00)".</summary>
    public static string Franja(TimeSpan? inicio, TimeSpan? final)
        => inicio is { } i && final is { } f ? $"({i:hh\\:mm} - {f:hh\\:mm})" : "";

    // ── mapa de la zona ──
    public const string VistaMapa = "mapa";
    public const string VistaLista = "lista";
    public static int MetrosACm(decimal? m) => m is > 0 ? (int)Math.Round(m.Value * 100) : 0;

    /// <summary>Una unidad se dibuja en el plano si tiene posición y medidas (en cm, desde la esquina superior izquierda, igual que en Unidades Comerciales).</summary>
    public static bool Ubicada(PosMesa m) => m.NUM_POSICION_SUPERIOR is not null && m.NUM_POSICION_IZQUIERDA is not null && m.NUM_LONGITUD_LARGO is > 0 && m.NUM_LONGITUD_ANCHO is > 0;

    /// <summary>Contenedor del plano: ocupa el ancho disponible pero nunca mas alto que la pantalla (descontando la cabecera), con la proporcion real del plano (ancho x largo en metros) y centrado; asi se ve completo, sin cortes.</summary>
    public static string EstiloContenedorPlano(PosPlano? p)
    {
        var ancho = (double)MetrosACm(p?.VAL_ANCHO_METROS); var largo = (double)MetrosACm(p?.VAL_LARGO_METROS);
        if (ancho <= 0 || largo <= 0) return "position:relative;width:100%;margin:0 auto;";
        var r = Math.Round(ancho / largo, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        return $"position:relative;margin:0;aspect-ratio:{r};width:min(100%, calc((100vh / var(--app-scale, 1) - {AlturaCabeceraPx}px) * {r}));";
    }
    public const int AlturaCabeceraPx = 140;

    /// <summary>Proporcion ancho/largo del plano (para que gridAutoAlto.js lo ajuste al espacio real: pegado a la izquierda, sin pasar del borde derecho ni del inferior).</summary>
    public static string RatioPlano(PosPlano? p)
    {
        var ancho = (double)MetrosACm(p?.VAL_ANCHO_METROS); var largo = (double)MetrosACm(p?.VAL_LARGO_METROS);
        return ancho <= 0 || largo <= 0 ? "" : Math.Round(ancho / largo, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Tamanos (en % del ALTO de la unidad, unidad cqh) para que el icono, el nombre y el total quepan dentro de la figura sin cortarse ni salirse:
    /// el nombre se reparte en las lineas que mejor le queden (parte por espacios) segun la proporcion ancho/largo real de la unidad y el espacio que dejan el icono y el total.</summary>
    public record TamanosMesa(double Icono, double Nombre, double Total, int Lineas);
    public static TamanosMesa TamanosEnPlano(PosMesa m, bool conIcono, bool conTotal)
    {
        double r = m.NUM_LONGITUD_ANCHO is > 0 && m.NUM_LONGITUD_LARGO is > 0 ? (double)m.NUM_LONGITUD_ANCHO!.Value / m.NUM_LONGITUD_LARGO!.Value : 1.0;   // ancho / alto de la figura
        const double ancho = 0.82;                                   // ancho de un caracter en mayusculas negrita (M, W y A son anchas), en alturas de letra: con holgura para que nunca se corte
        var nombre = (m.DES_UNIDAD_COMERCIAL ?? "").Trim();
        var icono = conIcono ? 0.34 : 0.0;
        var total = conTotal ? 0.2 : 0.0;
        double altoNombre = Math.Max(0.28, 0.92 - icono - total);     // fraccion del alto para el nombre
        var palabras = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double mejor = 0; int lineasMejor = 1;
        int maxPalabra = palabras.Length == 0 ? 1 : palabras.Max(w => w.Length);
        for (int l = maxPalabra; l <= Math.Max(maxPalabra, nombre.Length); l++)     // l = caracteres por linea
        {
            int lineas = 1, actual = 0;
            foreach (var w in palabras) { if (actual == 0) actual = w.Length; else if (actual + 1 + w.Length <= l) actual += 1 + w.Length; else { lineas++; actual = w.Length; } }
            double fuente = Math.Min(0.94 * r / (l * ancho), altoNombre / (lineas * 1.1));
            if (fuente > mejor) { mejor = fuente; lineasMejor = lineas; }
        }
        if (mejor <= 0) mejor = 0.2;
        mejor = Math.Min(mejor, 0.4);
        double totalFuente = Math.Min(0.94 * r / (Math.Max(5, 6) * ancho), 0.2 / 1.1);
        return new TamanosMesa(icono, mejor, totalFuente, lineasMejor);
    }
    public static string Cqh(double v) => (v * 100).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "cqh";

    public static bool HayPlano(PosPlano? p) => p?.IMG_PLANO is { Length: > 0 } && MetrosACm(p.VAL_ANCHO_METROS) > 0 && MetrosACm(p.VAL_LARGO_METROS) > 0;

    /// <summary>Posición y tamaño de la unidad sobre el plano, en porcentajes (el plano se escala a cualquier pantalla). Null si no se puede dibujar.</summary>
    public static string? EstiloEnPlano(PosMesa m, PosPlano? p)
    {
        if (!HayPlano(p) || !Ubicada(m)) return null;
        double ancho = MetrosACm(p!.VAL_ANCHO_METROS), largo = MetrosACm(p.VAL_LARGO_METROS);
        string Pct(double v) => (Math.Clamp(v, 0, 100)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "%";
        return $"left:{Pct(m.NUM_POSICION_IZQUIERDA!.Value / ancho * 100)};top:{Pct(m.NUM_POSICION_SUPERIOR!.Value / largo * 100)};width:{Pct(m.NUM_LONGITUD_ANCHO!.Value / ancho * 100)};height:{Pct(m.NUM_LONGITUD_LARGO!.Value / largo * 100)};";
    }

    /// <summary>La vista que se ofrece de entrada: el mapa si hay plano y alguna mesa ubicada; si no, la lista.</summary>
    public static string VistaInicial(PosPlano? p, IEnumerable<PosMesa> mesas) => HayPlano(p) && mesas.Any(Ubicada) ? VistaMapa : VistaLista;

    // ── familias como mosaicos de color (como el POS de referencia) ──
    public static readonly string[] Paleta = { "#f05a3c", "#ff9f43", "#8e0b34", "#00b050", "#1e90ff", "#d6006f", "#c8102e", "#d63ab5" };

    /// <summary>El color de fondo del mosaico de la familia: el de la tabla de familias; si no tiene, uno de la paleta (siempre el mismo para la misma posicion).</summary>
    public static string ColorFamilia(string? backcolor, int posicion) => !string.IsNullOrWhiteSpace(backcolor) ? backcolor.Trim() : Paleta[posicion % Paleta.Length];
    public static string TextoFamilia(string? forecolor) => !string.IsNullOrWhiteSpace(forecolor) ? forecolor.Trim() : "#ffffff";
    public static string Articulos(int n) => n == 1 ? "1 artículo" : $"{n} artículos";

    /// <summary>Tipo de la imagen por su cabecera (las de la tabla de familias son bytes sin nombre).</summary>
    public static string MimeImagen(byte[]? b)
        => b is null || b.Length < 4 ? "image/png"
         : b[0] == 0xFF && b[1] == 0xD8 ? "image/jpeg"
         : b[0] == 0x47 && b[1] == 0x49 ? "image/gif"
         : b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 ? "image/webp"
         : "image/png";

    public static int ContarFamilia(IEnumerable<PosCartaItem> carta, string grupo, string familia) => carta.Count(c => c.COD_GRUPO_PRODUCTO == grupo && c.COD_FAMILIA_PRODUCTO == familia);

    // ── fotos del plato como diapositivas: CODIGO, CODIGO-1, CODIGO-2... pasan solas (fundido), sin temporizador en la pagina ──
    public const int MaxDiapositivas = 8;
    public const int SegundosPorDiapositiva = 3;

    /// <summary>Keyframes de la secuencia para 2..MaxDiapositivas fotos: cada una se ve su parte del ciclo y funde con la siguiente.</summary>
    public static string CssDiapositivas()
    {
        var sb = new System.Text.StringBuilder();
        for (var n = 2; n <= MaxDiapositivas; n++)
        {
            var p = Math.Round(100.0 / n, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            var f = Math.Round(100.0 / n + 4, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            sb.Append($"@keyframes pos-dia-{n}{{0%{{opacity:0}}4%{{opacity:1}}{p}%{{opacity:1}}{f}%{{opacity:0}}100%{{opacity:0}}}}");
        }
        return sb.ToString();
    }

    /// <summary>Estilo de la diapositiva @i de @n: la primera se ve desde el inicio; todas comparten el ciclo con su retraso.</summary>
    public static string EstiloDiapositiva(int i, int n)
    {
        var baseE = "position:absolute;inset:0;width:100%;height:100%;object-fit:cover;display:block;";
        if (n < 2) return baseE;
        n = Math.Min(n, MaxDiapositivas);
        return baseE + $"opacity:0;animation:pos-dia-{n} {n * SegundosPorDiapositiva}s linear infinite;animation-delay:{(i * SegundosPorDiapositiva) - (i == 0 ? 0 : 0)}s;";
    }

    /// <summary>Las unidades sin ubicacion en el plano, agrupadas por su zona (nombre de la zona arriba de cada grupo).</summary>
    public static List<(string Zona, string Nombre, List<PosMesa> Mesas)> SinUbicarPorZona(IEnumerable<PosMesa> mesas)
        => mesas.Where(m => !Ubicada(m)).GroupBy(m => m.COD_ZONIFICACION ?? "").OrderBy(g => g.First().DES_ZONIFICACION ?? g.Key)
            .Select(g => (g.Key, string.IsNullOrWhiteSpace(g.First().DES_ZONIFICACION) ? (g.Key == "" ? "Sin zona" : g.Key) : g.First().DES_ZONIFICACION!, g.ToList())).ToList();

    /// <summary>Lineas del contenido de cada mesa con cuenta abierta.</summary>
    public static Dictionary<short, List<PosContenidoMesa>> AgrupaContenido(IEnumerable<PosContenidoMesa> filas)
        => filas.GroupBy(f => f.NUM_UNIDAD_COMERCIAL).ToDictionary(g => g.Key, g => g.ToList());

    /// <summary>Posicion de la ficha de una mesa del plano: el mismo left/top de la mesa, debajo de ella y sin su ancho ni alto.</summary>
    public static string PosicionFicha(string? estiloMesa)
    {
        if (string.IsNullOrEmpty(estiloMesa)) return "left:0;top:0;";
        var partes = estiloMesa.Split(';', StringSplitOptions.RemoveEmptyEntries).Where(x => x.StartsWith("left:") || x.StartsWith("top:"));
        return string.Join(";", partes) + ";transform:translateY(calc(100% + 4px));width:max-content;";
    }

    /// <summary>Componentes de cada combo por producto (solo los platos que tienen composición).</summary>
    public static Dictionary<string, List<PosComboItem>> AgrupaCombos(IEnumerable<PosComboItem> filas)
        => filas.GroupBy(f => f.COD_PRODUCTO).ToDictionary(g => g.Key, g => g.ToList());

    /// <summary>Numero de la comanda que se arma: la siguiente a la ultima enviada de la cuenta.</summary>
    public static int SiguienteComanda(PosCuenta? c) => (c?.Lineas.Select(l => (int?)l.NUM_COMANDA).Max() ?? 0) + 1;

    // ── cobro con varios medios de pago ──
    /// <summary>Pedidos (lineas) de la cuenta que aun no estan servidos ni anulados: mientras haya, no se paga ni se factura.</summary>
    public static int PedidosSinServir(PosCuenta? cuenta) => cuenta?.Lineas.Count(l => l.COD_ESTADO_ALIAS is not ("SER" or "ANU")) ?? 0;

    /// <summary>Se puede cobrar (y facturar) cuando la cuenta tiene consumo, no queda una comanda sin enviar y TODOS los pedidos estan servidos (SER) y/o anulados (ANU).</summary>
    public static bool PuedeCobrar(PosCuenta? cuenta, IEnumerable<PosLineaPendiente> pendientes)
        => cuenta?.Cabecera.NUM_PEDIDO_COMERCIAL is not null && !pendientes.Any() && PedidosSinServir(cuenta) == 0 && cuenta.Lineas.Where(l => l.COD_ESTADO_ALIAS != "ANU").Sum(l => l.VAL_TOTAL) > 0;

    /// <summary>Resumen del cobro: lo pagado contra el total, lo que falta o sobra y el vuelto (solo efectivo).</summary>
    public record PosCobroResumen(decimal Total, decimal Pagado, decimal Falta, decimal Exceso, decimal Vuelto, bool Valido, string? Motivo);

    public static PosCobroResumen ResumenCobro(decimal total, IEnumerable<PosCobroLinea> lineas)
    {
        var l = lineas.ToList(); total = Math.Round(total, 2);
        var pagado = Math.Round(l.Sum(x => x.Importe), 2);
        var falta = Math.Max(0, Math.Round(total - pagado, 2)); var exceso = Math.Max(0, Math.Round(pagado - total, 2));
        var vuelto = Math.Round(l.Sum(x => x.Vuelto), 2);
        string? motivo = null;
        if (total <= 0) motivo = "La cuenta no tiene consumo que cobrar.";
        else if (l.Count == 0) motivo = "Elige al menos un medio de pago.";
        else if (l.Any(x => x.Importe <= 0)) motivo = "Cada medio de pago necesita un importe mayor que cero.";
        else if (l.Any(x => x.Efectivo && x.RecibidoReal < x.Importe)) motivo = "Lo recibido en efectivo no puede ser menor que el importe.";
        else if (falta > 0) motivo = $"Falta cobrar {falta.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)}.";
        else if (exceso > 0) motivo = $"Los importes superan el total en {exceso.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)}.";
        return new PosCobroResumen(total, pagado, falta, exceso, vuelto, motivo is null, motivo);
    }

    /// <summary>Linea nueva para un medio de pago: su importe por defecto es lo que falta por cobrar.</summary>
    public static PosCobroLinea NuevaLineaCobro(PosFormaPago f, decimal total, IEnumerable<PosCobroLinea> actuales)
        => new() { COD_FORMA_PAGO = f.COD_FORMA_PAGO, DES_FORMA_PAGO = f.DES_FORMA_PAGO, Efectivo = f.FLG_EFECTIVO, Billetera = f.FLG_BILLETERA_ELECTRONICA, QrPlantilla = f.DES_QR_PLANTILLA, Importe = Math.Max(0, Math.Round(total - actuales.Sum(x => x.Importe), 2)) };

    public static PosCobrarDto ArmaCobro(short mesa, IEnumerable<PosCobroLinea> lineas, string? comprobante = null, PosCliente? cliente = null, decimal propina = 0, bool porConsumo = false)
        => new() { FLG_POR_CONSUMO = porConsumo && !string.IsNullOrEmpty(comprobante), VAL_PROPINA = propina > 0 ? Math.Round(propina, 2) : null, COD_TIPO_COMPROBANTE_PAGO = string.IsNullOrEmpty(comprobante) ? null : comprobante, COD_ENTIDAD_CLIENTE = string.IsNullOrEmpty(comprobante) ? null : cliente?.COD_ENTIDAD, COD_UNIDAD_COMERCIAL = mesa, Pagos = lineas.Select(l => new PosCobroPagoDto { COD_FORMA_PAGO = l.COD_FORMA_PAGO, VAL_IMPORTE = l.Importe, VAL_RECIBIDO = l.Efectivo ? l.RecibidoReal : null, DES_REFERENCIA = string.IsNullOrWhiteSpace(l.Referencia) ? null : l.Referencia.Trim() }).ToList() };

    /// <summary>Billetes por defecto si no se pudo leer el billetaje (COMERCIAL.BILLETAJE).</summary>
    /// <summary>La fecha de trabajo que se muestra en el POS (dd/MM/yyyy): la del turno; sin turno, hoy.</summary>
    public static string FechaSesion(DateTime? fecTurno, DateTime? hoy = null) => (fecTurno ?? hoy ?? DateTime.Today).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Porcentajes de propina que ofrece el POS.</summary>
    public static readonly decimal[] PropinasPct = { 5m, 10m, 15m };

    /// <summary>La propina de un porcentaje del consumo (2 decimales).</summary>
    public static decimal PropinaDe(decimal consumo, decimal pct) => consumo <= 0 || pct <= 0 ? 0m : Math.Round(consumo * pct / 100m, 2, MidpointRounding.AwayFromZero);

    public static readonly decimal[] BilletesPorDefecto = { 10m, 20m, 50m, 100m, 200m };
    public static readonly decimal[] MonedasPorDefecto = { 0.10m, 0.20m, 0.50m, 1m, 2m, 5m };

    /// <summary>Las monedas (de menor a mayor) del billetaje (todo lo que no es billete); sin datos validos, las de por defecto.</summary>
    public static decimal[] MonedasDe(IEnumerable<PosBilletaje>? billetaje)
    {
        var r = (billetaje ?? Enumerable.Empty<PosBilletaje>()).Where(x => x.COD_TIPO != "BIL" && x.VAL_DENOMINACION > 0).Select(x => x.VAL_DENOMINACION).Distinct().OrderBy(x => x).ToArray();
        return r.Length == 0 ? MonedasPorDefecto : r;
    }

    /// <summary>Color de la moneda (circular): plateadas las de centimos, doradas las de soles.</summary>
    public static string ColorMoneda(decimal v) => v < 1m ? "#aab2c0" : v < 5m ? "#d6b13c" : "#c7a84a";

    /// <summary>Los billetes (de menor a mayor) del billetaje; sin datos validos, los de por defecto.</summary>
    public static decimal[] BilletesDe(IEnumerable<PosBilletaje>? billetaje)
    {
        var r = (billetaje ?? Enumerable.Empty<PosBilletaje>()).Where(x => x.COD_TIPO == "BIL" && x.VAL_DENOMINACION > 0).Select(x => x.VAL_DENOMINACION).Distinct().OrderBy(x => x).ToArray();
        return r.Length == 0 ? BilletesPorDefecto : r;
    }

    /// <summary>Billetes y monedas del billetaje, de mayor a menor (para el conteo del cierre); sin datos validos, las de por defecto.</summary>
    public static decimal[] DenominacionesDe(IEnumerable<PosBilletaje>? billetaje)
    {
        var r = (billetaje ?? Enumerable.Empty<PosBilletaje>()).Where(x => x.VAL_DENOMINACION > 0).Select(x => x.VAL_DENOMINACION).Distinct().OrderByDescending(x => x).ToArray();
        return r.Length == 0 ? Denominaciones : r;
    }

    /// <summary>Montos que el cliente suele entregar en efectivo para pagar @importe: el exacto y los siguientes billetes del billetaje que lo cubren (hasta 4 montos).</summary>
    public static List<decimal> Billetes(decimal importe, IEnumerable<decimal>? billetes = null)
    {
        importe = Math.Round(importe, 2); var r = new List<decimal>();
        if (importe <= 0) return r;
        r.Add(importe);
        foreach (var d in (billetes ?? BilletesPorDefecto).Where(x => x > 0).OrderBy(x => x))
        {
            var b = Math.Ceiling(importe / d) * d;
            if (b > importe && !r.Contains(b)) r.Add(b);
            if (r.Count >= 4) break;
        }
        return r;
    }

    /// <summary>Cambio del efectivo recibido en una linea: el importe es lo recibido sin pasarse de lo que aun falta de la cuenta (el resto es vuelto).</summary>
    public static decimal ImporteDeEfectivo(decimal recibido, decimal total, decimal otrosImportes) => Math.Max(0, Math.Min(Math.Round(recibido, 2), Math.Round(total - otrosImportes, 2)));

    // ===== cierre y arqueo de caja =====
    /// <summary>Billetes y monedas que se cuentan al cerrar la caja (soles), de mayor a menor.</summary>
    public static readonly decimal[] Denominaciones = { 200m, 100m, 50m, 20m, 10m, 5m, 2m, 1m, 0.50m, 0.20m, 0.10m };

    /// <summary>Total del efectivo contado por denominaciones (cantidades negativas o vacias cuentan cero).</summary>
    public static decimal TotalConteo(IEnumerable<PosConteoItem> conteo) => conteo.Sum(c => c.VAL * Math.Max(0, c.CAN));

    /// <summary>Diferencia del arqueo: contado menos esperado (negativa = faltante, positiva = sobrante).</summary>
    public static decimal DiferenciaArqueo(decimal contado, decimal esperado) => Math.Round(contado - esperado, 2);

    /// <summary>La caja se cierra si no quedan cuentas abiertas, el contado es valido y, si hay diferencia, se explica el motivo.</summary>
    public static bool PuedeCerrarCaja(int cuentasAbiertas, decimal? contado, decimal esperado, string? motivo) =>
        cuentasAbiertas == 0 && contado is >= 0 && (DiferenciaArqueo(contado.Value, esperado) == 0 || !string.IsNullOrWhiteSpace(motivo));

    public static string TextoDiferencia(decimal dif) => dif == 0 ? "Cuadra" : dif < 0 ? $"Faltante {Math.Abs(dif).ToString("N2", System.Globalization.CultureInfo.InvariantCulture)}" : $"Sobrante {dif.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)}";

    // ===== comprobante y cliente del cobro =====
    public const string SinComprobante = "", Boleta = "BLETA", Factura = "FCTRA";
    /// <summary>Hasta este monto la boleta puede emitirse sin datos del cliente.</summary>
    public const decimal TopeBoletaSinDatos = 700m;
    public static bool DniValido(string? n) => n is { Length: 8 } && n.All(char.IsAsciiDigit);
    /// <summary>RUC de 11 digitos con digito verificador (modulo 11).</summary>
    public static bool RucValido(string? n)
    {
        if (n is not { Length: 11 } || !n.All(char.IsAsciiDigit)) return false;
        int[] w = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 }; var s = 0; for (var i = 0; i < 10; i++) s += (n[i] - '0') * w[i];
        var d = 11 - s % 11; if (d == 10) d = 0; else if (d == 11) d = 1;
        return d == n[10] - '0';
    }
    /// <summary>Tipo de documento que sugiere el numero digitado: 8 digitos = DNI (1), 11 = RUC (2).</summary>
    public static string? TipoDocPorNumero(string? n) => n is { } && n.All(char.IsAsciiDigit) ? (n.Length == 8 ? "1" : n.Length == 11 ? "2" : null) : null;
    /// <summary>Por que el documento escrito no sirve todavia (null = esta bien o aun no se escribio nada).</summary>
    public static string? MotivoDocumento(string tipo, string? n)
    {
        var d = (n ?? "").Trim(); if (d.Length == 0) return null;
        switch (tipo)
        {
            case "1": return DniValido(d) ? null : d.Any(c => !char.IsAsciiDigit(c)) ? "El DNI solo lleva números." : $"El DNI debe tener 8 dígitos (tiene {d.Length}).";
            case "2":
                if (d.Any(c => !char.IsAsciiDigit(c))) return "El RUC solo lleva números.";
                if (d.Length != 11) return $"El RUC debe tener 11 dígitos (tiene {d.Length}).";
                return RucValido(d) ? null : "El RUC no es válido (revisa el dígito verificador).";
            default: return d.Length <= (tipo == "4" ? 15 : 11) ? null : $"El documento es demasiado largo (máximo {(tipo == "4" ? 15 : 11)}).";
        }
    }

    public static bool DocumentoClienteValido(string tipo, string? n, string? nombre)
        => (tipo switch { "1" => DniValido(n), "2" => RucValido(n), _ => !string.IsNullOrWhiteSpace(n) && n!.Trim().Length <= (tipo == "4" ? 15 : 11) }) && (nombre?.Trim().Length ?? 0) >= 3;
    /// <summary>Motivo por el que el comprobante no se puede emitir con ese cliente (null = valido).</summary>
    public static string? MotivoComprobante(string comprobante, decimal total, PosCliente? cli)
    {
        if (comprobante == Factura && cli?.COD_TIPO_DOCUMENTO_IDENTIDAD != "2") return "La factura necesita un cliente con RUC.";
        if (comprobante == Boleta && total > TopeBoletaSinDatos && (cli is null || cli.COD_TIPO_DOCUMENTO_IDENTIDAD == "2")) return $"La boleta de más de {TopeBoletaSinDatos.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} necesita los datos del cliente (DNI, carnet o pasaporte).";
        return null;
    }

    /// <summary>Nombre del comprobante para mostrar en el resumen del pago.</summary>
    public static string TextoTipoComprobante(string? c) => c == Boleta ? "Boleta" : c == Factura ? "Factura" : "Ticket (sin comprobante)";

    // ── pago por clics: el monto a pagar no se escribe ──
    /// <summary>Lo que falta pagar de la cuenta con las lineas armadas.</summary>
    public static decimal Saldo(decimal total, IEnumerable<PosCobroLinea> lineas) => Math.Max(0, Math.Round(total - lineas.Sum(x => x.Importe), 2));

    /// <summary>Recalcula el importe del efectivo: exacto = lo que falta despues de los otros medios; si no, lo recibido sin pasarse de eso (el resto es vuelto).</summary>
    public static void RecalcularEfectivo(decimal total, IEnumerable<PosCobroLinea> lineas)
    {
        var l = lineas.ToList(); var otros = l.Where(x => !x.Efectivo).Sum(x => x.Importe);
        foreach (var e in l.Where(x => x.Efectivo))
        {
            var resto = Math.Max(0, Math.Round(total - otros, 2));
            e.Importe = e.Exacto || e.Recibido is null ? resto : Math.Min(Math.Round(e.Recibido.Value, 2), resto);
        }
    }

    private static PosCobroLinea LineaEfectivo(decimal total, IList<PosCobroLinea> lineas, PosFormaPago efectivo)
    {
        var e = lineas.FirstOrDefault(x => x.Efectivo);
        if (e is null) { e = new PosCobroLinea { COD_FORMA_PAGO = efectivo.COD_FORMA_PAGO, DES_FORMA_PAGO = efectivo.DES_FORMA_PAGO, Efectivo = true }; lineas.Add(e); }
        return e;
    }

    /// <summary>Un billete mas recibido en efectivo: suma a lo recibido; el importe es lo que le toca a la cuenta y el resto es vuelto.</summary>
    public static void AplicarBillete(decimal total, IList<PosCobroLinea> lineas, PosFormaPago efectivo, decimal denominacion)
    {
        var e = LineaEfectivo(total, lineas, efectivo); e.Exacto = false;
        if (e.Entregado.Count == 0 && e.Recibido is > 0) e.Entregado.Add(e.Recibido.Value);          // lo que ya habia recibido queda como una entrega
        e.Entregado.Add(denominacion); e.Recibido = Math.Round(e.Entregado.Sum(), 2);
        RecalcularEfectivo(total, lineas);
    }

    /// <summary>Quita UN billete o moneda de lo entregado (para corregir un error); sin nada entregado, el efectivo vuelve a calcularse solo.</summary>
    public static void QuitarBillete(decimal total, IList<PosCobroLinea> lineas, decimal denominacion)
    {
        var e = lineas.FirstOrDefault(x => x.Efectivo); if (e is null) return;
        var i = e.Entregado.LastIndexOf(denominacion); if (i >= 0) e.Entregado.RemoveAt(i);
        e.Recibido = e.Entregado.Count == 0 ? null : Math.Round(e.Entregado.Sum(), 2);
        RecalcularEfectivo(total, lineas);
    }

    /// <summary>Borra todo lo entregado en efectivo (el efectivo vuelve a calcularse solo).</summary>
    public static void LimpiarBilletes(decimal total, IList<PosCobroLinea> lineas)
    {
        var e = lineas.FirstOrDefault(x => x.Efectivo); if (e is null) return;
        e.Entregado.Clear(); e.Recibido = null; RecalcularEfectivo(total, lineas);
    }

    /// <summary>Efectivo por el monto exacto de lo que falta (sin vuelto).</summary>
    public static void AplicarExacto(decimal total, IList<PosCobroLinea> lineas, PosFormaPago efectivo)
    {
        var e = LineaEfectivo(total, lineas, efectivo); e.Exacto = true; e.Recibido = null; e.Entregado.Clear();
        RecalcularEfectivo(total, lineas);
    }

    /// <summary>Un medio que no es efectivo toma lo que falta; si ya estaba, completa lo que falta. Sin saldo no agrega nada (false).</summary>
    public static bool AgregarMedio(decimal total, IList<PosCobroLinea> lineas, PosFormaPago f)
    {
        var saldo = Saldo(total, lineas); if (saldo <= 0) return false;
        var ya = lineas.FirstOrDefault(x => x.COD_FORMA_PAGO == f.COD_FORMA_PAGO && !x.Efectivo);
        if (ya is not null) ya.Importe = Math.Round(ya.Importe + saldo, 2);
        else lineas.Add(new PosCobroLinea { COD_FORMA_PAGO = f.COD_FORMA_PAGO, DES_FORMA_PAGO = f.DES_FORMA_PAGO, Billetera = f.FLG_BILLETERA_ELECTRONICA, QrPlantilla = f.DES_QR_PLANTILLA, Importe = saldo });
        RecalcularEfectivo(total, lineas);
        return true;
    }

    /// <summary>Quita una linea y deja el efectivo con lo que ahora corresponde.</summary>
    public static void QuitarLinea(decimal total, IList<PosCobroLinea> lineas, PosCobroLinea l) { lineas.Remove(l); RecalcularEfectivo(total, lineas); }

    /// <summary>Color de cada billete del billetaje para los botones.</summary>
    public static string ColorBillete(decimal v) => v switch { <= 10m => "#b9823e", <= 20m => "#d9a521", <= 50m => "#9c5fb7", <= 100m => "#3f7bc7", _ => "#3f9d5e" };

    // ── contactos del cliente ──
    /// <summary>Deja al menos una fila de celular y una de correo para llenar (si ya hay de ese tipo, no agrega).</summary>
    public static void CompletaContactos(List<PosContacto> contactos, IEnumerable<PosTipoContacto> tipos)
    {
        var t = tipos.ToList();
        var celular = t.FirstOrDefault(x => x.FLG_TELEFONO && (x.DES_TIPO_MEDIO_CONTACTO ?? "").StartsWith("CELULAR", StringComparison.OrdinalIgnoreCase)) ?? t.FirstOrDefault(x => x.FLG_TELEFONO);
        var correo = t.FirstOrDefault(x => x.FLG_CORREO);
        if (celular is not null && !contactos.Any(c => c.COD_TIPO_MEDIO_CONTACTO == celular.COD_TIPO_MEDIO_CONTACTO)) contactos.Add(new PosContacto { COD_TIPO_MEDIO_CONTACTO = celular.COD_TIPO_MEDIO_CONTACTO });
        if (correo is not null && !contactos.Any(c => c.COD_TIPO_MEDIO_CONTACTO == correo.COD_TIPO_MEDIO_CONTACTO)) contactos.Add(new PosContacto { COD_TIPO_MEDIO_CONTACTO = correo.COD_TIPO_MEDIO_CONTACTO });
    }

    /// <summary>Lo que se guarda: los contactos con dato (se descartan las filas vacias).</summary>
    public static PosContactosGuardarDto ArmaContactos(IEnumerable<PosContacto> contactos)
        => new() { Contactos = contactos.Where(c => !string.IsNullOrWhiteSpace(c.DAT_TIPO_MEDIO_CONTACTO)).Select(c => new PosContacto { COD_TIPO_MEDIO_CONTACTO = c.COD_TIPO_MEDIO_CONTACTO, DAT_TIPO_MEDIO_CONTACTO = c.DAT_TIPO_MEDIO_CONTACTO!.Trim() }).ToList() };

    // ── dividir y unir cuentas ──
    /// <summary>Lineas de la cuenta que se pueden pasar a otra mesa (no anuladas).</summary>
    public static List<PosCuentaLinea> LineasMovibles(PosCuenta? c) => c?.Lineas.Where(l => l.COD_ESTADO_ALIAS != "ANU" && l.CAN_PRODUCTO > 0).ToList() ?? new();

    /// <summary>Mesas a las que se puede pasar: las otras mesas; para UNIR solo las que ya tienen cuenta abierta.</summary>
    public static List<PosMesa> DestinosMover(IEnumerable<PosMesa> mesas, short origen, bool unir)
        => mesas.Where(m => m.NUM_UNIDAD_COMERCIAL != origen && (!unir || !Libre(m))).OrderBy(m => m.DES_UNIDAD_COMERCIAL).ToList();

    /// <summary>Lo que se envia: sin lineas (null) = todas (unir); si no, las marcadas con su cantidad (sin cantidad = la linea entera).</summary>
    public static PosCuentaMoverDto ArmaMover(short origen, short destino, IEnumerable<PosCuentaLinea>? lineas, IReadOnlyDictionary<short, decimal> marcadas)
    {
        var dto = new PosCuentaMoverDto { COD_UNIDAD_ORIGEN = origen, COD_UNIDAD_DESTINO = destino };
        if (lineas is null) return dto;
        foreach (var l in lineas.Where(x => marcadas.ContainsKey(x.NUM_SECUENCIA)))
        {
            var c = marcadas[l.NUM_SECUENCIA];
            dto.Lineas.Add(new PosCuentaMoverLinea { NUM_SECUENCIA = l.NUM_SECUENCIA, CAN_PRODUCTO = c >= l.CAN_PRODUCTO ? null : c });
        }
        return dto;
    }

    /// <summary>El mozo que viene marcado al abrir la cuenta: el de la cuenta si sigue en el turno; si no, el que ya se habia elegido; si solo hay un mozo, ese.</summary>
    public static decimal? MozoInicial(IReadOnlyList<PosMozo> mozos, decimal? delaCuenta, decimal? elegido)
        => delaCuenta is { } c && mozos.Any(m => m.COD_ENTIDAD == c) ? c : elegido is { } e && mozos.Any(m => m.COD_ENTIDAD == e) ? e : mozos.Count == 1 ? mozos[0].COD_ENTIDAD : null;

    // ── pestanas del POS ──
    public const string ClaveCabeceraOculta = "pos_cab_oculta";
    public const string TabMesas = "mesas", TabActiva = "activa", TabFacturacion = "facturacion", TabCaja = "caja", TabPreparacion = "preparacion", TabDashboard = "dashboard", TabConsumo = "consumo", TabPropinas = "propinas", TabGastos = "gastos", TabCajaTurnos = "turnos", TabRendicion = "rendicion";
    public static readonly (string Clave, string Texto)[] Pestanas = { (TabMesas, "Mesas"), (TabActiva, "Mesa activa"), (TabFacturacion, "Facturado"), (TabCaja, "Cierre de Caja"), (TabPreparacion, "En Preparación"), (TabDashboard, "Dashboard"), (TabConsumo, "Consumo"), (TabPropinas, "Propinas"), (TabGastos, "Gastos"), (TabCajaTurnos, "Caja por turno") };

    public const string SubComandas = "comandas", SubCliente = "cliente", SubPago = "pago";
    /// <summary>Habilitacion de las fichas: con una mesa abierta solo quedan "Mesas" (para volver) y la propia mesa; las demas se habilitan al regresar al panel de mesas, y es ahi donde se deshabilita la mesa.</summary>
    public static bool PestanaHabilitada(string clave, bool hayMesa) => hayMesa ? clave is TabMesas or TabActiva : clave != TabActiva;

    public static readonly (string Clave, string Texto)[] SubPestanas = { (SubComandas, "Pedidos"), (SubCliente, "Cliente"), (SubPago, "Pago") };

    /// <summary>Paso del tablero de preparacion: enviada -> en preparacion -> lista -> servida.</summary>
    /// <summary>Acciones de una linea o componente en el tablero segun su estado: ENV (en preparacion, regresar, anular), PRE (terminado, regresar, anular), LIS (servida, regresar), PEN (enviar, anular).</summary>
    public static IReadOnlyList<(string Destino, string Texto)> AccionesPreparacion(string? alias) => alias switch
    {
        "PEN" => new[] { ("ENV", "Enviar"), ("ANU", "Anular") },
        "ENV" => new[] { ("PRE", "En preparación"), ("PEN", "Regresar"), ("ANU", "Anular") },
        "PRE" => new[] { ("LIS", "Terminado"), ("ENV", "Regresar a ENV"), ("ANU", "Anular") },
        "LIS" => new[] { ("SER", "Servida"), ("PRE", "Regresar a PRE") },
        "ANU" => new[] { ("PEN", "Restaurar") },
        _ => Array.Empty<(string, string)>()
    };

    /// <summary>La observacion que escribio el mozo en la preparacion de una linea (sin el tramo OPCIONES: ni CAMBIO: que se muestran aparte).</summary>
    public static string Observacion(string? preparacion)
    {
        if (string.IsNullOrWhiteSpace(preparacion)) return "";
        var t = preparacion!; var cortes = new[] { t.IndexOf("OPCIONES: ", StringComparison.Ordinal), t.IndexOf("CAMBIO: ", StringComparison.Ordinal) }.Where(i => i >= 0).ToList();
        if (cortes.Count > 0) t = t[..cortes.Min()];
        return t.Trim().TrimEnd('|').Trim();
    }

    // ===== Panel En preparacion en horas de mucha demanda: si las fichas de un estado exceden el alto de la pantalla, se reparten en 2 o mas columnas y el zoom se ajusta solo.
    public const double FichaAncho = 210, FichaSeparacion = 8, AltoReservado = 190, ZoomPanelMin = 0.5, ZoomPanelMax = 2.0;

    /// <summary>Alto estimado de la ficha de una linea (sin medirla): la cabecera, el producto y lo que lleve (mozo, opciones, observacion, botones).</summary>
    public static double AltoFicha(PosPreparacionLinea l)
        => 100 + (string.IsNullOrWhiteSpace(l.DES_MOZO) ? 0 : 15) + (string.IsNullOrWhiteSpace(l.DES_MODIFICADORES) ? 0 : 17) + (Observacion(l.DES_PREPARACION).Length > 0 ? 24 : 0)
           + (l.COD_ESTADO_ALIAS is "SER" or "ANU" ? 0 : 32) + (AccionesPreparacion(l.COD_ESTADO_ALIAS).Count > 0 ? 34 : 0) + 8;

    /// <summary>Columnas (1 a 6) en que se reparten las fichas de un estado para que no pasen del alto disponible.</summary>
    public static int SubColumnas(double altoFichas, double altoDisponible)
        => altoDisponible <= 0 ? 1 : Math.Clamp((int)Math.Ceiling(altoFichas / altoDisponible), 1, 6);

    /// <summary>Columnas por estado con un zoom dado (con mas zoom-out entran mas fichas por columna).</summary>
    public static int[] ColumnasPorEstado(IReadOnlyList<double> altoPorEstado, double alto, double zoom, double reservado = AltoReservado)
        => altoPorEstado.Select(h => SubColumnas(h, Math.Max(120, (alto - reservado) / Math.Max(zoom, 0.01)))).ToArray();

    /// <summary>Ancho (en pixeles sin zoom) que piden las columnas de todos los estados.</summary>
    public static double AnchoRequerido(IReadOnlyList<int> columnas)
        => columnas.Sum(c => c * FichaAncho + (c - 1) * FichaSeparacion + 16) + Math.Max(columnas.Count - 1, 0) * FichaSeparacion;

    /// <summary>Zoom automatico: el mayor (hasta 100 %) con el que todas las columnas entran en el ancho; baja de 5 en 5 % hasta el minimo.</summary>
    public static (double Zoom, int[] Columnas) AjusteAutomatico(IReadOnlyList<double> altoPorEstado, double ancho, double alto, double reservado = AltoReservado)
    {
        for (var z = 1.0; z >= ZoomPanelMin - 0.0001; z = Math.Round(z - 0.05, 2))
        {
            var cols = ColumnasPorEstado(altoPorEstado, alto, z, reservado);
            if (AnchoRequerido(cols) * z <= ancho) return (z, cols);
        }
        return (ZoomPanelMin, ColumnasPorEstado(altoPorEstado, alto, ZoomPanelMin, reservado));
    }

    /// <summary>Color de la ficha de un estado cuando Estados no trae uno (los mismos de los datos base).</summary>
    public static string ColorEstadoPorDefecto(string alias) => alias switch { "PEN" => "#64748b", "ENV" => "#2563eb", "PRE" => "#d97706", "LIS" => "#16a34a", "SER" => "#0f766e", "ANU" => "#334155", _ => "#64748b" };

    /// <summary>Titulo de la columna del tablero de cada estado.</summary>
    public static string TituloEstado(string alias) => alias switch { "PEN" => "Pendientes", "ENV" => "Enviadas", "PRE" => "En preparación", "LIS" => "Listas", "SER" => "Servidas", "ANU" => "Anuladas", _ => alias };

    /// <summary>Estados que se muestran por defecto si el usuario no tiene cargo configurado (ver COMERCIAL.POS_CARGOS_ESTADOS).</summary>
    public static readonly string[] EstadosTableroPorDefecto = { "ENV", "PRE", "LIS" };

    public static (string Destino, string Texto)? PasoPreparacion(string? alias) => alias switch { "ENV" => ("PRE", "Preparar"), "PRE" => ("LIS", "Lista"), "LIS" => ("SER", "Servida"), _ => null };

    /// <summary>Cuanto lleva esperando una linea: "5 min", "1 h 05 min".</summary>
    public static string TextoEspera(int minutos) => minutos < 60 ? $"{Math.Max(minutos, 0)} min" : $"{minutos / 60} h {minutos % 60:00} min";

    /// <summary>Semaforo de la espera: verde antes de @ambar minutos, ambar antes de @rojo, rojo despues (por defecto 10 y 20; se configura por proceso).</summary>
    /// <summary>Umbrales ambar y rojo de una linea: con lead time del producto, ambar desde el lead time y rojo desde 1.5 veces el lead time; sin el, los del proceso.</summary>
    public static (int Ambar, int Rojo) Umbrales(int? leadTime, int ambarProceso, int rojoProceso)
        => leadTime is > 0 ? (leadTime.Value, (int)Math.Ceiling(leadTime.Value * 1.5)) : (ambarProceso, rojoProceso);

    /// <summary>Color de espera de una linea del tablero segun el lead time de su producto (o los minutos del proceso).</summary>
    public static string ColorEspera(PosPreparacionLinea l, int ambarProceso = 10, int rojoProceso = 20)
    { var u = Umbrales(l.NUM_LEAD_TIME_MINUTOS, ambarProceso, rojoProceso); return ColorEspera(l.NUM_MINUTOS, u.Ambar, u.Rojo); }

    public static string ColorEspera(int minutos, int ambar = 10, int rojo = 20) => minutos < ambar ? "#16a34a" : minutos < rojo ? "#d97706" : "#dc2626";

    /// <summary>Texto del comprobante de una cuenta cobrada: el tipo y, si ya se emitio, su numero.</summary>
    public static string TextoComprobante(PosFacturacionFila f) => f.FLG_EMITIDO ? $"{f.DES_COMPROBANTE} {f.NUM_COMPROBANTE_PAGO}".Trim() : $"{f.DES_COMPROBANTE} · pendiente de emitir";
}

/// <summary>Medio de pago de un cobro en armado.</summary>
/// <summary>Lo que se arma en las sub pestanas Cliente y Pago de la mesa activa: comprobante, cliente, medios de pago y, ya cobrada, el resultado.</summary>
public class PosCobroEstado
{
    /// <summary>Boleta por defecto; la factura siempre lleva cliente con RUC.</summary>
    public string Comprobante { get; set; } = PosReglas.Boleta;
    public PosCliente? Cliente { get; set; }
    /// <summary>Boleta con los datos del cliente (false = a "Cliente varios", sin datos).</summary>
    public bool ConDatos { get; set; }
    /// <summary>Solo boleta: al imprimirla, en vez del detalle sale una sola linea "POR CONSUMO".</summary>
    public bool PorConsumo { get; set; }
    /// <summary>Tipos de medio de contacto (se cargan una vez): al cambiar de pestana el selector se dibuja de nuevo y necesita las descripciones ya listas.</summary>
    public List<PosTipoContacto> TiposContacto { get; } = new();
    /// <summary>Cliente de quien son los Contactos cargados: al volver a la pestana no se vuelven a pedir ni se pierde lo editado.</summary>
    public decimal? ContactosDe { get; set; }
    public List<PosCobroLinea> Lineas { get; } = new();
    public PosCobroResultado? Cobrado { get; set; }
    /// <summary>Propina de mozo elegida (0 = sin propina): se suma al consumo y entra al pedido como una linea aparte.</summary>
    public decimal Propina { get; set; }
    /// <summary>La sub pestana Pago solo se habilita al dar clic en el boton Cobrar (o en el pago desde Cliente).</summary>
    public bool PagoHabilitado { get; set; }
    /// <summary>Contactos (correo, celular...) del cliente elegido, tal como se editan en la sub pestana Cliente.</summary>
    public List<PosContacto> Contactos { get; } = new();
    /// <summary>Hay contactos sin guardar: se guardan al emitir el comprobante o con el boton Guardar contactos.</summary>
    public bool ContactosSucios { get; set; }
    public void Reiniciar() { Contactos.Clear(); ContactosDe = null; ContactosSucios = false; Comprobante = PosReglas.Boleta; ConDatos = false; PorConsumo = false; Cliente = null; Lineas.Clear(); Cobrado = null; Propina = 0; PagoHabilitado = false; }
}

public class PosCobroLinea
{
    public short COD_FORMA_PAGO { get; set; }
    public string? DES_FORMA_PAGO { get; set; }
    public bool Efectivo { get; set; }
    public decimal Importe { get; set; }
    /// <summary>Lo que entrega el cliente (solo efectivo); si no se indica, es el importe exacto.</summary>
    public decimal? Recibido { get; set; }
    /// <summary>Los billetes y monedas que fue entregando el cliente (100 + 50...): su suma es lo recibido.</summary>
    public List<decimal> Entregado { get; } = new();
    /// <summary>Efectivo "monto exacto": el importe es lo que falta de la cuenta y no hay vuelto.</summary>
    public bool Exacto { get; set; }
    /// <summary>Billetera electronica (Yape, Plin...): el cobro muestra el QR dinamico con el importe de esta linea.</summary>
    public bool Billetera { get; set; }
    /// <summary>Cadena del QR del comercio (EMV) de esta billetera.</summary>
    public string? QrPlantilla { get; set; }
    public string? Referencia { get; set; }
    public decimal RecibidoReal => Efectivo ? (Recibido ?? Importe) : Importe;
    public decimal Vuelto => Efectivo ? Math.Max(0, Math.Round(RecibidoReal - Importe, 2)) : 0;

}
