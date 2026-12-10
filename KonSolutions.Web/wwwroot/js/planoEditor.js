// Editor de polígonos sobre el plano de un nivel (PlanoZonificacion.razor).
//
// A diferencia de ariaCombo.js / dictadoVoz.js, este NO se registra con un <script> en
// index.html: es un módulo ES que el componente carga con import() la primera vez que se
// usa. Así no hay que acordarse de tocar index.html al desplegar, y el archivo solo se
// descarga cuando alguien abre la pantalla del plano.
//
// Blazor entrega OffsetX/OffsetY relativos al elemento que recibió el evento, que no sirve
// acá: el <svg> se escala con CSS (width:100%) y además puede estar dentro de un contenedor
// con scroll o del zoom de la app. getScreenCTM() es la única forma confiable de pasar de
// coordenadas de pantalla al sistema del viewBox contemplando todas esas transformaciones.

// Devuelve la posición del puntero NORMALIZADA (0..1) respecto del viewBox del <svg>,
// como arreglo [x, y]: un arreglo se deserializa igual en cualquier versión de
// System.Text.Json, sin depender de cómo se llamen las propiedades del objeto.
// Se recorta a [0,1] para que un arrastre que sale del plano deje el vértice pegado
// al borde en vez de fugarse fuera de la imagen.
export function puntoNormalizado(svg, clientX, clientY) {
    if (!svg || typeof svg.getScreenCTM !== 'function') return [0, 0];
    const ctm = svg.getScreenCTM();
    if (!ctm) return [0, 0];

    let local;
    if (typeof svg.createSVGPoint === 'function') {
        const punto = svg.createSVGPoint();
        punto.x = clientX;
        punto.y = clientY;
        local = punto.matrixTransform(ctm.inverse());
    } else {
        // createSVGPoint está deprecado; DOMPoint es el reemplazo moderno.
        local = new DOMPoint(clientX, clientY).matrixTransform(ctm.inverse());
    }

    const caja = svg.viewBox && svg.viewBox.baseVal ? svg.viewBox.baseVal : null;
    const ancho = caja && caja.width ? caja.width : (svg.clientWidth || 1);
    const alto = caja && caja.height ? caja.height : (svg.clientHeight || 1);

    return [
        Math.min(1, Math.max(0, local.x / ancho)),
        Math.min(1, Math.max(0, local.y / alto))
    ];
}

// Mientras se arrastra un vértice el puntero se sale del SVG con facilidad (sobre todo al
// trabajar cerca de los bordes del plano). setPointerCapture redirige todos los eventos al
// elemento hasta soltar, así el arrastre no se corta a mitad de camino ni queda "pegado"
// porque el pointerup ocurrió fuera.
export function capturarPuntero(el, pointerId) {
    try { el?.setPointerCapture?.(pointerId); } catch { /* el puntero ya se soltó */ }
}

export function liberarPuntero(el, pointerId) {
    try {
        if (el?.hasPointerCapture?.(pointerId)) el.releasePointerCapture(pointerId);
    } catch { /* ya liberado */ }
}

// Arrastrar unidades comerciales desde el panel al plano (ComercialUnidadesComercialesPlanoDialog.razor).
// NO usa el drag & drop de HTML5 (poco fiable dentro de diálogos y distinto en cada navegador): sigue el puntero con eventos de puntero.
// Cada elemento con data-arrastre-unidad="<número>" se puede arrastrar; al soltarlo sobre el contenedor del plano llama a SoltarUnidad(num, clientX, clientY) del componente.
export function habilitarArrastreUnidades(dotnetRef, contenedorPlano) {
    if (window.__kxArrastreUnidades) { window.__kxArrastreUnidades.ref = dotnetRef; window.__kxArrastreUnidades.plano = contenedorPlano; return; }
    var est = window.__kxArrastreUnidades = { ref: dotnetRef, plano: contenedorPlano, num: null, x0: 0, y0: 0, ghost: null, activo: false };
    var limpiar = function () {
        if (est.ghost && est.ghost.parentNode) est.ghost.parentNode.removeChild(est.ghost);
        est.ghost = null; est.num = null; est.activo = false;
        document.body.style.userSelect = '';
        if (est.plano && est.plano.isConnected) est.plano.style.outline = '';
    };
    var sobrePlano = function (x, y) {
        if (!est.plano || !est.plano.isConnected) return false;
        var r = est.plano.getBoundingClientRect();
        return x >= r.left && x <= r.right && y >= r.top && y <= r.bottom;
    };
    document.addEventListener('pointerdown', function (e) {
        if (e.button !== 0) return;
        var t = e.target && e.target.closest ? e.target.closest('[data-arrastre-unidad]') : null;
        if (!t || e.target.closest('button')) return;   // los botones de la fila (Colocar) siguen siendo clic normal
        est.num = parseInt(t.getAttribute('data-arrastre-unidad'), 10);
        est.x0 = e.clientX; est.y0 = e.clientY; est.activo = false;
        est.texto = (t.textContent || '').trim().replace(/\s+/g, ' ').substring(0, 40);
    }, true);
    document.addEventListener('pointermove', function (e) {
        if (est.num == null) return;
        if (!est.activo) {
            if (Math.abs(e.clientX - est.x0) + Math.abs(e.clientY - est.y0) < 6) return;   // todavía es un clic
            est.activo = true;
            document.body.style.userSelect = 'none';
            var g = document.createElement('div');
            g.textContent = est.texto;
            g.style.cssText = 'position:fixed;z-index:99999;pointer-events:none;padding:4px 10px;border-radius:6px;background:#12405f;color:#fff;font:600 12px sans-serif;box-shadow:0 2px 8px rgba(0,0,0,.35);opacity:.92;';
            document.body.appendChild(g); est.ghost = g;
        }
        e.preventDefault();
        est.ghost.style.left = (e.clientX + 12) + 'px'; est.ghost.style.top = (e.clientY + 12) + 'px';
        if (est.plano && est.plano.isConnected) est.plano.style.outline = sobrePlano(e.clientX, e.clientY) ? '3px solid #2563eb' : '';
    }, true);
    document.addEventListener('pointerup', function (e) {
        if (est.num == null) return;
        var num = est.num, activo = est.activo, dentro = sobrePlano(e.clientX, e.clientY);
        limpiar();
        if (activo && dentro && est.ref) est.ref.invokeMethodAsync('SoltarUnidad', num, e.clientX, e.clientY);
    }, true);
    document.addEventListener('pointercancel', limpiar, true);
}

// Pantalla completa del plano de unidades comerciales: el plano y el panel de unidades se estiran hasta los botones del diálogo
// (que quedan al pie de la ventana), midiendo la posición real del borde superior de los botones en vez de suponer cuánto ocupan el título, los combos y los avisos.
// Se vuelve a medir al redimensionar la ventana. Con completa=false se quitan las alturas y manda el CSS normal.
export function ajustarAltoPlanoUnidades(elementos, completa) {
    window.__kxPlanoUnidades = { elementos: (elementos || []).filter(Boolean), completa: !!completa };
    var aplicar = function () {
        var e = window.__kxPlanoUnidades;
        if (!e) return;
        e.elementos.forEach(function (el) {
            if (!el || !el.isConnected) return;
            if (!e.completa) { el.style.height = ''; el.style.maxHeight = ''; return; }
            var dlg = el.closest ? el.closest('.mud-dialog') : null;
            // el límite es el borde SUPERIOR de los botones (Cerrar / Guardar): el contenedor de acciones puede ser más alto que los botones, por eso se miden ellos
            var botones = dlg ? dlg.querySelectorAll('.mud-dialog-actions button') : [];
            var topBotones = window.innerHeight;
            botones.forEach(function (b) { var r = b.getBoundingClientRect(); if (r.height > 0 && r.top < topBotones) topBotones = r.top; });
            var pie = 40;   // el texto de ayuda bajo el plano + un respiro
            var alto = Math.max(200, topBotones - el.getBoundingClientRect().top - pie);
            el.style.maxHeight = alto + 'px';
            el.style.height = alto + 'px';
        });
    };
    aplicar();
    if (!window.__kxPlanoUnidadesResize) {
        window.__kxPlanoUnidadesResize = true;
        window.addEventListener('resize', function () { if (window.__kxPlanoUnidades && window.__kxPlanoUnidades.completa) ajustarAltoPlanoUnidades(window.__kxPlanoUnidades.elementos, true); });
    }
}

// Posición en pantalla de un elemento (para pegar la ficha de una unidad a su costado): [left, top, width, height, anchoVentana, altoVentana].
export function rectElemento(el) {
    if (!el) return null;
    var r = el.getBoundingClientRect();
    return [r.left, r.top, r.width, r.height, window.innerWidth, window.innerHeight];
}
