(() => {
    const limpiar = raiz => raiz.querySelectorAll('input[type="password"]').forEach(c => { c.value = ''; });
    document.querySelectorAll('.usuarios-page .modal').forEach(m => m.addEventListener('hidden.bs.modal', () => limpiar(m)));
    window.addEventListener('pagehide', () => limpiar(document));
    window.addEventListener('pageshow', () => limpiar(document));
})();