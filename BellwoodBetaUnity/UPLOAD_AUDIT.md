# Auditoría de carga y compilación del proyecto

## Resultado verificado

- ZIP de origen: integridad comprobada correctamente.
- Proyecto y scripts fuente subidos al repositorio público.
- Proyecto declarado: Unity 2022.3.62f1.
- `Packages/manifest.json`: JSON válido; actualmente no declara dependencias externas.
- Estructura `Assets/`, `Packages/` y `ProjectSettings/`: presente.
- Escena `.unity`: no incluida en el paquete; el Editor debe generarla con `BuildBetaScene`.
- Workflow de GitHub Actions: presente en `.github/workflows/build-android.yml`.
- Primera ejecución de Actions: se detuvo antes de Unity por ausencia de `UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD`.
- APK: no generado.

## Límites de esta verificación

No se ha ejecutado Unity Editor en este entorno. Por eso no se afirma que los scripts compilen ni que Play Mode funcione. Tampoco se ha podido medir rendimiento o validar controles en un teléfono Android.

## Siguientes comprobaciones necesarias

1. Configurar una licencia Unity válida de forma privada en el proveedor de compilación que se utilice.
2. Abrir el proyecto con Unity 2022.3.62f1 y revisar la Console.
3. Confirmar que se genera `Assets/BellwoodBeta/Scenes/BellwoodGameplayBeta.unity`.
4. Ejecutar Play Mode y comprobar movimiento, cámara y controles.
5. Ejecutar la compilación Android ARM64.
6. Instalar y probar el APK en Android.