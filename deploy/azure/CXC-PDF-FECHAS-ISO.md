# CxC: PDF vacío y fechas ISO — 2026-12-14

## Corrección y alcance

La API rechazaba Clientes vacío al exportar PDF. Ahora distingue un resultado vacío válido de un contrato nulo/inválido. El PDF vacío usa el diseño compartido de CxP en modo compacto: una página, tres indicadores cero, fecha, cliente, criterio de vencimiento, filtro de vencidas y mensaje informativo. Si la moneda base está documentada en EMPRESA, ReportesDA la obtiene parametrizada por empresa sobre la conexión existente y la comunica como Resumen.MonedaBase (campo opcional de API/Web); sólo se usa como referencia en el PDF sin documentos. No rellena monedas históricas, no mezcla divisas ni cambia el cálculo de cartera. Sin moneda conocida muestra ceros y «Sin documentar», sin atribuir CRC ni símbolos. Los reportes con facturas mantienen sus importes por moneda.

Los retornos de error de CxC, CxP, Balance General, Estado de Resultados y Balance de Comprobación serializan explícitamente sus fechas/fechas opcionales como yyyy-MM-dd con InvariantCulture. CxC conserva IdCliente, SoloVencidas, FechaCorte, OrdenarPor y Ascendente en sus dos formularios y redirecciones. El selector conserva una referencia genérica honesta al cliente seleccionado cuando no figura en la lista de pendientes; no inventa su nombre. Las fechas de formularios/enlaces de CxC/CxP y el servicio CxC usan también formato invariable. No se sustituyen fechas inválidas por la actual ni se retiran validaciones.

Se conserva MonedaEmpresa sin reconstruir conexiones desde ConnectionString, sin MARS ni PersistSecurityInfo=true. Ningún procedimiento, tabla, restricción, catálogo, credencial, dato histórico ni saldo se modificó. No se ejecutaron scripts SQL. No hay sincronización SQL para esta entrega. El mínimo sigue siendo .NET/Core/ASP.NET Core 10.0.15 con LatestPatch, framework-dependent y NuGet corregido; la deuda temporal de seguridad sigue vigente.

## Archivos de esta incidencia

- ASEISA.API/API/Controllers/ReportesController.cs: permitir PDF vacío válido.
- ASEISA.API/Servicio/ExportadorCuentasPorCobrar.cs: indicadores cero, referencia monetaria documentada, mensaje y modo compacto.
- ASEISA.API/DA/ReportesDA.cs: moneda empresarial sólo para cartera vacía sobre la conexión ya corregida.
- ASEISA.API/Abstracciones/Modelos/ReporteCuentaPorCobrarModels.cs y su equivalente en Web: MonedaBase opcional.
- ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml y .cshtml.cs; ReporteCuentasPorPagar.cshtml y .cshtml.cs; BalanceGeneral.cshtml.cs; EstadoResultados.cshtml.cs; BalanceComprobacion.cshtml.cs: serialización y conservación de filtros.
- ASEISA.Web/Web/Servicios/ReportesApiService.cs: fecha CxC con cultura explícita.
- tests/FechasReportes/Program.cs: API con/sin facturas y con/sin moneda documentada.
- tests/ReportesVentas/Web/Program.cs: Razor real, antiforgery, es-CR/en-US, fallos de PDF/Excel y retornos de los cinco reportes. Ubicación/entorno de prueba configurables para cargar ensamblados publicados sin modificar la aplicación.
- tests/PublicacionCartera: ejecutor optativo de los procesos de ZIP.
- Esta guía, MODULO-REPORTES.md y MODULO-CONTABILIDAD.md: cierre y limitaciones.

## Evidencia y límites

Las pruebas API usan un doble explícito de DA para generar casos con facturas, sin facturas, CRC y moneda desconocida; no alteran datos. Las pruebas Razor usan dependencias HTTP simuladas y mantienen model binding, políticas de roles y antiforgery. Cubren es-CR y en-US, 503 real simulado y fechas conservadas al seguir el retorno. Las pruebas no acreditan que cualquier problema de exportación deba ocultarse: los errores reales siguen devolviendo error/retorno, en lugar de un archivo vacío ficticio.

El ejecutor PublicacionCartera inicia API-extraida y Web-extraida, Release/Production/HTTPS, comprueba CoreCLR 10.0.15 de ambos procesos y genera Excel/PDF desde la fixture LocalDB existente con todas las facturas pagadas. Seguridad (login y sesión) está simulada localmente; no se inicializó ni alteró un usuario real. El proxy de prueba sólo permite GET hacia la API real, y simula 503 únicamente para verificar retornos. No equivale a probar Seguridad.API real ni autenticación SQL de Azure. Se conservaron las conexiones reales y no se accedió a Azure.

Los ejecutores no preparan ni publican esquema, ni crean empresas, pagos o facturas. La regresión ReportesConexion valida sólo lecturas y compara la huella de asientos/facturas/pagos/movimientos antes y después. Permanece la limitación de autenticación integrada de LocalDB; no se afirma un login SQL real. Los contratos SQL y scripts anteriores conservaron sus hashes.

## Publicación manual y reversión

1. Conservar los paquetes actualmente desplegados (API-MonedaEmpresa y el Web temporal anterior) y sus hashes. Verificar SHA256.json de esta entrega.
2. En ventana controlada publicar primero API-CxC-PDF-ISO-net10.0.15.zip únicamente en aseisa-api; después Web-CxC-PDF-ISO-net10.0.15.zip únicamente en aseisa-web. No actualizar aseisa-seguridad, variables de entorno ni base de datos. No reenviar los scripts SQL anteriores.
3. El operador puede usar Azure CLI: az webapp deploy --resource-group rg-aseisa --name aseisa-api --src-path "RUTA_API_ZIP" --type zip --restart true; luego el mismo comando con --name aseisa-web y RUTA_WEB_ZIP. Ejecutar por separado y comprobar cada resultado. Codex no ejecutó estos comandos.
4. Verificar login y, con Administrador/Contador, CxC en 2026-12-14: cero pendientes, Excel y PDF descargables; PDF una página, ceros, filtros y CRC si está configurada. Verificar fecha/cliente/vencidas/orden al aplicar filtros y al regresar de un error. No provocar errores modificando credenciales de producción.
5. Comprobar CxC con datos sólo cuando existan documentos legítimos pendientes o en entorno de prueba autorizado; no repetir cobros ni modificar la factura pagada para probar un reporte. Verificar separación por moneda, CxP y los otros reportes, Libro Mayor y Efectivo. Revisar permisos y separación empresarial.
6. Ante regresión, republicar los ZIP anteriores en las dos aplicaciones. No hay datos ni esquema que revertir. No restaurar la base ni cambiar credenciales para revertir esta corrección de presentación/serialización. Mantener Seguridad intacta.
7. Resolver después de la presentación la deuda de runtime siguiendo SEGURIDAD-CVE-2026-128145.md. La auditoría NuGet no elimina el riesgo del runtime 10.0.15.

No hubo despliegue, escrituras financieras, ejecución de scripts SQL, commits ni push. Sólo se generaron dos ZIP nuevos; los paquetes anteriores y el trabajo pendiente se conservaron.

## Cierre de validación

- Suite general: 34 suites, 7586 comprobaciones aprobadas y 0 fallidas.
- FechasReportes: 75 (incluidas en la suite general); también repetidas con API/Servicio/contratos exactos extraídos del ZIP, con DA simulada y datos con/sin pendientes.
- Razor: 349 (incluidas en la suite general); también repetidas en Production con Web.dll exacto del ZIP, antiforgery, es-CR y en-US. El primer intento del ejecutor copiado no encontró sus recursos; se parametrizó sólo su raíz y se repitió satisfactoriamente. No fue un fallo del ERP.
- Procesos API/Web desde ZIP: 25 aprobadas (incluye PDF/Excel anónimo 401 y Auxiliar 403), fixture existente de cartera pagada, Seguridad simulada local y errores 503 inducidos por proxy sólo de pruebas.
- MonedaEmpresa: 144 aprobadas sobre el nuevo ZIP de API, consultas consecutivas y exportaciones de los reportes afectados; dos guardas se repiten en la suite general. Sin cambios en la huella financiera.
- PDF vacío con CRC, sin moneda y final desde Web: una página, mensaje, filtros y fecha comprobados mediante lectura del PDF. Excel vacío válido conservando el comportamiento existente (Reporte/Filtros; no se impone una hoja Resumen inexistente cuando no hay filas).
- Release API/Web sin errores; advertencias previas NU1510/nulabilidad permanecen sin suprimir. Auditorías NuGet de ambas aplicaciones sin dependencias vulnerables informadas; riesgo residual del runtime 10.0.15 aceptado temporalmente, sin afirmar su corrección.
- No se ejecutó el antiguo integrador que instala/repara esquema o fixtures SQL; se usaron sólo consultas sobre la fixture ya existente. No hay cambios SQL para publicar.


Entrega: C:\Users\jacru\AppData\Local\Temp\ASEISA-CxC-PDF-ISO-20261214-133653
[
  {
    "Archivo": "API-CxC-PDF-ISO-net10.0.15.zip",
    "Bytes": 55309900,
    "SHA256": "241160FEE88EC00BC9B8EF1B6DE761EEC818F58D1A9D22B3E6A8B028B976AC9D"
  },
  {
    "Archivo": "Web-CxC-PDF-ISO-net10.0.15.zip",
    "Bytes": 7766058,
    "SHA256": "4BDCC80492F1F4B94116F762ECF0DE612C94566A3843214C060970C6CE5157E0"
  }
]
