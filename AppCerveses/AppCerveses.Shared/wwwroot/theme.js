// Gestió del tema (clar/fosc) i petites interaccions natives.
// El tema es desa a localStorage i s'aplica com a data-bs-theme a <html>
// (Bootstrap 5.3 hi reacciona, i la nostra capa de variables també).

const KEY = 'ac-theme';

export function get() {
    return document.documentElement.getAttribute('data-bs-theme') || 'light';
}

export function set(theme) {
    const t = theme === 'dark' ? 'dark' : 'light';
    document.documentElement.setAttribute('data-bs-theme', t);
    try { localStorage.setItem(KEY, t); } catch { /* mode privat */ }
    return t;
}

export function toggle() {
    return set(get() === 'dark' ? 'light' : 'dark');
}

// Vibració curta de confirmació (mòbil). No fa res si no se suporta.
export function vibrate(ms) {
    try { if (navigator.vibrate) navigator.vibrate(ms || 30); } catch { /* ignora */ }
}
