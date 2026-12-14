# Regresión de conexiones de reportes

Sin variable ASEISA_PRUEBA_CONEXION_REPORTES ejecuta sólo las guardas de fuente. Con ella ejecuta consultas y procedimientos exclusivamente de lectura sobre una fixture sintética existente ASEISA_Cobros_Pruebas_yyyyMMddHHmmss. Rechaza Azure, servidores externos, PersistSecurityInfo=true y MARS. No crea bases, usuarios, logins, tablas ni datos. ASEISA_PRUEBA_SALIDA_REPORTES indica una carpeta temporal para Excel/PDF.

Acepta LocalDB integrada o, para reproducir autenticación SQL real, un servidor loopback sintético independiente preparado previamente por el operador. En este último caso proporcionar una conexión con login SQL exclusivo y permisos sólo sobre la fixture; no pasar contraseñas por argumentos ni guardarlas en archivos/Git/logs. El ejecutor identifica explícitamente el modo utilizado. La ejecución integrada NO acredita un login SQL real: añade una credencial aleatoria ignorada por Windows para verificar que SqlClient la oculta tras abrir, y que el código no necesita recuperarla.

Ejecutar con el host privado .NET 10.0.15, desde la raíz del repositorio. Las salidas se escriben fuera del repositorio. Las exportaciones no alteran datos; se compara una huella de asientos/facturas/cobros antes y después.
