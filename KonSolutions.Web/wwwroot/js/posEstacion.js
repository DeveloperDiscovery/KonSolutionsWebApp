// Panel En preparacion / Estacion: mide el area visible (descontando el zoom de la app, que es transform:scale)
// y avisa cuando cambia el tamano de la ventana o el zoom, para repartir las columnas y ajustar el zoom del panel.
window.posEstacion = {
    ref: null, handler: null,
    medir: function () {
        var s = (window.appZoom && window.appZoom.currentScale) || 1;
        return [window.innerWidth / s, window.innerHeight / s];
    },
    registrar: function (ref) {
        this.quitar();
        this.ref = ref;
        var t = null;
        this.handler = function () { clearTimeout(t); t = setTimeout(function () { try { ref.invokeMethodAsync('OnVentana'); } catch (e) { } }, 150); };
        window.addEventListener('resize', this.handler);
        window.addEventListener('kon:zoom', this.handler);
    },
    // pantalla completa real del navegador (si lo permite); el panel ya ocupa toda la ventana con position:fixed
    pantallaCompleta: function (on) {
        try {
            if (on && !document.fullscreenElement && document.documentElement.requestFullscreen) document.documentElement.requestFullscreen().catch(function () { });
            else if (!on && document.fullscreenElement && document.exitFullscreen) document.exitFullscreen().catch(function () { });
        } catch (e) { }
    },
    quitar: function () {
        if (this.handler) { window.removeEventListener('resize', this.handler); window.removeEventListener('kon:zoom', this.handler); }
        this.handler = null; this.ref = null;
    }
};

// Arrastrar un plato de la carta: el "fantasma" que sigue al puntero es SOLO la imagen del producto (una miniatura redonda),
// no toda la ficha con su contorno. Si el plato no tiene foto, una miniatura con su nombre.
(function () {
    document.addEventListener('dragstart', function (e) {
        var tile = e.target && e.target.closest ? e.target.closest('[data-plato]') : null;
        if (!tile || !e.dataTransfer) return;
        try {
            e.dataTransfer.setData('text/plain', tile.getAttribute('data-plato') || '');   // Firefox exige datos para iniciar el arrastre
            e.dataTransfer.effectAllowed = 'copy';
            var img = tile.querySelector('img');
            var lado = 84;
            var ghost = document.createElement('div');
            ghost.style.cssText = 'position:fixed;top:-500px;left:-500px;width:' + lado + 'px;height:' + lado + 'px;border-radius:12px;overflow:hidden;box-shadow:0 4px 12px rgba(0,0,0,.35);background:linear-gradient(135deg,#64748b,#334155);color:#fff;font:700 11px sans-serif;display:flex;align-items:center;justify-content:center;text-align:center;padding:4px;box-sizing:border-box;';
            var src = img ? (img.currentSrc || img.src) : '';
            if (src) { ghost.style.background = 'url("' + src + '") center/cover no-repeat'; }
            else { ghost.textContent = (tile.getAttribute('title') || tile.getAttribute('data-plato') || '').substring(0, 28); }
            document.body.appendChild(ghost);
            e.dataTransfer.setDragImage(ghost, lado / 2, lado / 2);
            setTimeout(function () { if (ghost.parentNode) ghost.parentNode.removeChild(ghost); }, 0);
        } catch (err) { }
    }, true);
})();

// Arrastrar una ficha del panel En preparacion: el fantasma es una tarjeta pequena con SOLO ese item (mesa y producto),
// no la columna entera (con el zoom del panel el navegador dibujaba toda la columna).
(function () {
    document.addEventListener('dragstart', function (e) {
        var f = e.target && e.target.closest ? e.target.closest('[data-ficha-arrastre]') : null;
        if (!f || !e.dataTransfer) return;
        try {
            e.dataTransfer.setData('text/plain', f.getAttribute('data-ficha-arrastre') || '');
            e.dataTransfer.effectAllowed = 'move';
            var g = document.createElement('div');
            g.textContent = f.getAttribute('data-ficha-arrastre') || '';
            g.style.cssText = 'position:fixed;top:-500px;left:-500px;max-width:260px;padding:8px 12px;border-radius:8px;background:#334155;color:#fff;font:600 13px sans-serif;box-shadow:0 4px 12px rgba(0,0,0,.35);';
            document.body.appendChild(g);
            e.dataTransfer.setDragImage(g, 20, 14);
            setTimeout(function () { if (g.parentNode) g.parentNode.removeChild(g); }, 0);
        } catch (err) { }
    }, true);
})();
