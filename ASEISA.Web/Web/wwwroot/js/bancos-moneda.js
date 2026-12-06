(function (root) {
    'use strict';
    function simbolo(moneda) {
        const codigo = (moneda || '').trim().toUpperCase();
        return codigo === 'CRC' ? '₡' : codigo === 'USD' ? '$' : codigo;
    }
    function monedaOperacion(factura, banco) { return factura || banco || ''; }
    root.BancosMoneda = { simbolo, monedaOperacion };
    if (!root.document) return;
    function iniciar() {
        const doc = root.document, cuenta = doc.getElementById('Cuenta_Moneda'),
            factura = doc.getElementById('selectFactura'), banco = doc.getElementById('Pago_IdCuentaBancaria');
        const seleccion = select => select?.selectedOptions?.[0]?.dataset.moneda || '';
        function actualizar() {
            const moneda = cuenta ? cuenta.value : monedaOperacion(seleccion(factura), seleccion(banco));
            doc.querySelectorAll('[data-simbolo-moneda]').forEach(el => { el.textContent = simbolo(moneda); });
        }
        [cuenta, factura, banco].forEach(select => select?.addEventListener('change', actualizar));
        actualizar();
    }
    if (root.document.readyState === 'loading') root.document.addEventListener('DOMContentLoaded', iniciar);
    else iniciar();
})(typeof window !== 'undefined' ? window : globalThis);
