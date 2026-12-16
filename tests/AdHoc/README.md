# Regresiones Ad-Hoc

`dotnet run --project tests/AdHoc -c Release` y `node tests/AdHoc/constructor.cjs`.

Sin SQL ni Azure: genera archivos Excel/PDF reales en TEMP; usa el Flujo real con doble de DA. Valida metadatos, tipos, cultura, 16 columnas e identificación, vacío, nulos, límites, códigos y empresa enviada a DA. JavaScript ejecutado con DOM controlado; no es navegador remoto. El recorrido Razor con antiforgery está en tests/ReportesVentas/Web. La suite general incorpora ambos ejecutores.

No acredita autenticación SQL real ni joins instalados. Consulte ADHOC-ESTABILIZACION.md para las relaciones e instantáneas implementadas en fase 2 y el cierre manual en Azure. El runner general no ejecuta SQL: la verificación real de joins se conserva en la suite optativa descrita abajo.

## Integración SQL optativa

`tests/AdHoc/SQL` sólo admite instancia `(localdb)\ASEISA_AdHoc_Test_<14 dígitos>` y base `ASEISA_AdHoc_Pruebas_<14 dígitos>`, autenticación integrada y Persist Security Info=false. El arranque exige base sintética vacía antes de cargar la fixture. No forma parte del runner general.

La opción `--scripts` sólo ejecuta pruebas de migración en esa base sintética existente: adapta las guardas de destino en memoria, conserva archivos Azure intactos, prueba aprobación, repetición, rollback y reversión. Nunca definir ASEISA_ADHOC_SQL con datos reales. El esquema debe proceder de la copia Sql160 sin PostDeploy. No acredita autenticación SQL real.
