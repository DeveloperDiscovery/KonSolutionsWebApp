// Ficha flotante de la Programacion de turnos: queda PEGADA al turno sobre el que esta el mouse
// y se acomoda para que NUNCA se recorte (a la derecha del turno; si no cabe, a la izquierda;
// y se sube lo necesario para que entre en alto). #app tiene transform:scale (appZoom.js), asi que
// las coordenadas reales se dividen entre la escala antes de asignarlas a un elemento fixed.
export function ubicar(anclaId, popId) {
        var a = document.getElementById(anclaId), p = document.getElementById(popId);
        if (!a || !p) return;
        var scale = (window.appZoom && typeof window.appZoom.getScale === 'function') ? (window.appZoom.getScale() || 1) : 1;
        var r = a.getBoundingClientRect();
        p.style.position = 'fixed';
        p.style.left = '0px'; p.style.top = '0px';
        var w = p.offsetWidth * scale, h = p.offsetHeight * scale;
        var vw = window.innerWidth, vh = window.innerHeight, m = 8;
        var x = r.right + m;
        if (x + w > vw - m) x = r.left - w - m;      // a la izquierda del turno
        if (x < m) x = Math.max(m, Math.min(vw - w - m, r.left));   // ultimo recurso
        var y = r.top;
        if (y + h > vh - m) y = vh - h - m;          // sube lo necesario
        if (y < m) y = m;
        p.style.left = (x / scale) + 'px';
        p.style.top = (y / scale) + 'px';
        p.style.visibility = 'visible';
}
