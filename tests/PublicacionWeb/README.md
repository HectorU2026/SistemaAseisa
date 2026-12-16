# Pruebas del ZIP Web

Ejecutor optativo con escrituras exclusivamente en LocalDB privada. No forma parte de Ejecutar-Regresiones.ps1. Requiere .NET 10, certificado localhost previamente confiable, puertos 18581/18583/18584/18585 libres, dos paquetes API v2 con SHA256.json y el original Web.zip v2, y una fixture sintética de Plataforma previamente preparada en ASEISA_AdminEmpresa_Pruebas_yyyyMMddHHmmss.

La fixture debe contener super@example.invalid como superadministrador y una empresa activa; nunca usar identidades reales. El programa rechaza servidores externos, autenticación SQL y bases operativas. Genera una contraseña sólo en memoria para el actor sintético, restaura su hash en finally, conserva las altas/auditoría sintéticas y detiene los procesos hijos. El correo permanece deshabilitado. Para repetir sin contaminar una prueba inicial, preparar otra fixture aislada; no vaciar ni reutilizar una base operativa.

```powershell
dotnet run --project tests/PublicacionWeb/PublicacionWeb.csproj -c Release -- --zip '<ZIP definitivo>' --entrega-v2 '<carpeta v2 con manifiesto>' --conexion-aislada '<conexión integrada a pipe de LocalDB y fixture sintética>' --salida '<carpeta nueva>'
```

No ingresar contraseñas en argumentos: la conexión aceptada usa autenticación integrada. El pipe cambia al reiniciar LocalDB. La salida y los archivos extraídos permanecen fuera del repositorio. El SHA final debe coincidir antes y después de la prueba. No declara verificado Azure: ejecuta las DLL exactas de los ZIP locales en Production/HTTPS.

Para probar también la API principal nueva desde su ZIP, establecer ASEISA_PRUEBA_API_ZIP con la ruta local del artefacto. Se conserva Seguridad v2 y el catálogo original para comparación; el log registra la sustitución. Las variables son sólo del ejecutor local y no se configuran en Azure.

La variable opcional ASEISA_PRUEBA_SEGURIDAD_ZIP permite probar también Seguridad desde su ZIP final. API y Seguridad se extraen en directorios limpios, sin superponer el paquete v2. Utilice SDK 10.0.405/runtime 10.0.16; se comprueba el CoreCLR cargado por los tres procesos. ASEISA_PRUEBA_API_ZIP selecciona la API final.

Excepción 2026-12-14: esta variante verifica CoreCLR 10.0.15 por autorización temporal. Ejecútela con el host privado 10.0.15; mantenga NuGet corregido. Las instrucciones previas de 10.0.16 corresponden a la entrega anterior.
