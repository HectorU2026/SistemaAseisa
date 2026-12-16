(() => {
    const panel = document.querySelector('[data-configuracion-contable]');
    if (!panel) return;
    const clave = panel.querySelector('[name="Configuracion.Clave"]');
    const diario = panel.querySelector('[name="Configuracion.Diario"]');
    const cuenta = panel.querySelector('[name="Configuracion.Cuenta"]');
    const ayuda = panel.querySelector('[data-ayuda-configuracion]');
    const actualizar = () => {
        const opcion = clave.selectedOptions[0];
        const sinCuenta = opcion?.dataset.sinCuenta === 'true';
        cuenta.disabled = sinCuenta; cuenta.required = !sinCuenta;
        panel.querySelector('[data-cuenta-configuracion]').hidden = sinCuenta;
        ayuda.textContent = opcion?.dataset.ayuda || '';
        for (const item of diario.options) {
            if (!item.value) continue;
            const compatible = item.dataset.activo === 'true' && (!opcion?.dataset.tipoDiario || item.dataset.tipo === opcion.dataset.tipoDiario);
            item.hidden = !compatible; item.disabled = !compatible;
        }
        // No seleccionar otro diario ni borrar valores automáticamente.
    };
    clave.addEventListener('change', actualizar);
    actualizar();
})();
