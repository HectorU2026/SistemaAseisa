(() => {
    'use strict';
    const generico = estado => ({400:'Revise los datos e intente nuevamente.',401:'Inicie sesión nuevamente para continuar.',403:'No tiene permisos para realizar esta operación.',404:'El recurso solicitado no está disponible.',409:'Los datos o el estado actual impiden completar esta operación.',429:'Espere unos minutos antes de intentarlo nuevamente.',500:'Ocurrió un error inesperado.',503:'Servicio temporalmente no disponible.',504:'Se agotó el tiempo de espera.'}[estado] || 'No fue posible completar la solicitud.');
    const seguro = texto => typeof texto === 'string' && texto.length <= 500 && !/exception|stack|\bdbo\.|SqlClient|\bSQL\b|<[^>]+>|https?:\/\/|Bearer\s|eyJ[\w-]+\.|token\s*[=:]|server=|password=/i.test(texto);
    async function leerRespuesta(respuesta, escritura = false) {
        const tipo = respuesta.headers.get('content-type') || '';
        let datos;
        if (!tipo.includes('json') || respuesta.redirected) throw new Error(generico(respuesta.status >= 400 ? respuesta.status : 503) + (escritura ? ' Verifique el resultado antes de repetir la operación.' : ''));
        try { datos = await respuesta.json(); } catch { throw new Error(generico(503) + (escritura ? ' Verifique el resultado antes de repetir la operación.' : '')); }
        if (!respuesta.ok) {
            const candidato = datos?.mensaje || datos?.detail;
            const mensaje = respuesta.status < 500 && seguro(candidato) ? candidato : generico(respuesta.status);
            throw Object.assign(new Error(mensaje + (escritura && respuesta.status >= 500 ? ' Verifique el resultado antes de repetir la operación.' : '')), { estado: respuesta.status });
        }
        return datos;
    }
    function mostrar(contenedor, mensaje, tipo = 'danger') {
        if (!contenedor) return;
        contenedor.textContent = seguro(mensaje) ? mensaje : generico(500);
        contenedor.className = 'alert alert-' + (['success','warning','danger','info'].includes(tipo) ? tipo : 'danger');
        contenedor.setAttribute('role', tipo === 'success' ? 'status' : 'alert');
    }
    globalThis.AseisaMensajes = Object.freeze({ leerRespuesta, mostrar });
})();