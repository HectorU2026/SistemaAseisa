document.addEventListener("DOMContentLoaded", function () {
    const inputBuscar = document.getElementById("txtBuscarReporte");
    const btnLimpiar = document.getElementById("btnLimpiarBusqueda");
    const alertaSinResultados = document.getElementById("sinResultadosBusqueda");
    const lblContador = document.getElementById("contadorResultadosBusqueda");

    if (!inputBuscar) return;

    const normalizar = (texto) =>
        (texto || "")
            .toString()
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .trim();

    function ejecutarBusqueda() {
        const termino = normalizar(inputBuscar.value);

        if (btnLimpiar) {
            btnLimpiar.classList.toggle("d-none", termino.length === 0);
        }

        let totalCoincidencias = 0;

        // 1. Reportes agrupados en tarjetas (.proveedor-card: CxC, CxP, Estado de Resultados)
        const cards = document.querySelectorAll(".reporte-container .proveedor-card");
        if (cards.length > 0) {
            cards.forEach((card) => {
                const titulo = normalizar(card.querySelector(".proveedor-title")?.textContent);
                const coincideTitulo = termino.length > 0 && titulo.includes(termino);
                const filas = Array.from(card.querySelectorAll("tbody tr"));

                let filasVisiblesEnCard = 0;

                for (let i = 0; i < filas.length; i++) {
                    const fila = filas[i];

                    // Si la fila es una barra de progreso secundaria, hereda la visibilidad de su factura
                    if (fila.querySelector(".progress-container")) {
                        const filaAnterior = filas[i - 1];
                        if (filaAnterior) {
                            fila.style.display = filaAnterior.style.display;
                        }
                        continue;
                    }

                    // Ignorar filas de mensaje vacío interno
                    if (fila.children.length === 1 && fila.children[0].hasAttribute("colspan")) {
                        fila.style.display = termino.length === 0 ? "" : "none";
                        continue;
                    }

                    const textoFila = normalizar(fila.textContent);
                    const mostrarFila = termino.length === 0 || coincideTitulo || textoFila.includes(termino);

                    fila.style.display = mostrarFila ? "" : "none";
                    if (mostrarFila) {
                        filasVisiblesEnCard++;
                        totalCoincidencias++;
                    }
                }

                // Mostrar la tarjeta si no hay búsqueda, si coincide el título o si tiene filas coincidentes
                const mostrarCard = termino.length === 0 || coincideTitulo || filasVisiblesEnCard > 0;
                card.style.display = mostrarCard ? "" : "none";

                if (mostrarCard && filas.length === 0 && coincideTitulo) {
                    totalCoincidencias++;
                }
            });
        } else {
            // 2. Reportes con tablas estándar (Balance General, Balance de Comprobación, Libro Mayor, etc.)
            const filas = Array.from(document.querySelectorAll(".reporte-container table.table-reporte tbody tr"));

            filas.forEach((fila) => {
                // Conservar encabezados internos de sección (ej. "Pasivos", "Patrimonio") cuando no se busca
                const esSubheader = fila.children.length === 1 && fila.children[0].hasAttribute("colspan");
                if (esSubheader) {
                    fila.style.display = termino.length === 0 ? "" : "none";
                    return;
                }

                const textoFila = normalizar(fila.textContent);
                const mostrar = termino.length === 0 || textoFila.includes(termino);

                fila.style.display = mostrar ? "" : "none";
                if (mostrar) totalCoincidencias++;
            });
        }

        // 3. Mostrar/ocultar aviso de "No se encontraron resultados"
        if (alertaSinResultados) {
            const sinResultados = termino.length > 0 && totalCoincidencias === 0;
            alertaSinResultados.classList.toggle("d-none", !sinResultados);
        }

        if (lblContador) {
            if (termino.length > 0) {
                lblContador.textContent = `${totalCoincidencias} coincidencia(s)`;
                lblContador.classList.remove("d-none");
            } else {
                lblContador.classList.add("d-none");
            }
        }
    }

    inputBuscar.addEventListener("input", ejecutarBusqueda);

    // Permitir limpiar con tecla Escape
    inputBuscar.addEventListener("keydown", function (e) {
        if (e.key === "Escape") {
            inputBuscar.value = "";
            ejecutarBusqueda();
        }
    });

    if (btnLimpiar) {
        btnLimpiar.addEventListener("click", function () {
            inputBuscar.value = "";
            ejecutarBusqueda();
            inputBuscar.focus();
        });
    }
});