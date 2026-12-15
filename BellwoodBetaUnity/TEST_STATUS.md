# Estado de pruebas

- [x] Estructura base del proyecto Unity 2022.3.62f1 presente.
- [x] Scripts originales y generador de escena presentes.
- [x] Controles de teclado implementados en código.
- [x] Entrada táctil inicial implementada: joystick, giro de cámara y botones correr/saltar/Omnitrix.
- [x] Método de compilación Android APK presente.
- [x] Workflow de GitHub Actions para Android presente en `.github/workflows/build-android.yml`.
- [ ] Configurar los secretos de licencia requeridos para GameCI.
- [ ] Ejecutar Unity Editor y comprobar compilación C#.
- [ ] Ejecutar Play Mode y verificar que la escena se genera correctamente.
- [ ] Ejecutar una compilación Android real.
- [ ] Instalar y probar el APK en Redmi A5; medir FPS y ajustar calidad.
- [ ] Integrar el modelo 3D de Ben elegido y sus animaciones.
- [ ] Verificar la conexión de Unity Build Automation y realizar una compilación de prueba.

## Resultado del primer intento de CI

La ejecución de GitHub Actions se detuvo en el paso de comprobación de licencia. Faltaban los secretos `UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD`; el paso `game-ci/unity-builder` no llegó a ejecutarse. Esto no es todavía un error de compilación C# ni prueba que el proyecto compile.

No se ha generado APK. No interpretar los elementos implementados en código como pruebas aprobadas.