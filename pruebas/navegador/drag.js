function habilitarArrastreUnidades(dotnetRef, contenedorPlano) {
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

