# Auditoría de carga del proyecto

## Resultado

- ZIP de origen: integridad comprobada correctamente.
- Archivos fuente subidos a GitHub: 16 archivos del proyecto, incluyendo 8 scripts C#.
- Proyecto declarado: Unity 2022.3.62f1.
- `Packages/manifest.json`: JSON válido.
- Estructura mínima `Assets/`, `Packages/` y `ProjectSettings/`: presente.
- Escena `.unity`: no incluida en el paquete; el Editor debe generarla con `BuildBetaScene`.
- Workflow de GitHub Actions: no incluido; se corrigió la documentación para no afirmar lo contrario.
- APK: no generado.

## Límites de esta verificación

No hay Unity Editor ni compilador C# disponible en este entorno. Por eso no se afirma que los scripts compilen ni que Play Mode funcione. Tampoco se ha podido medir rendimiento o validar controles en un teléfono Android.

## Siguiente revisión necesaria

1. Abrir `BellwoodBetaUnity` con Unity 2022.3.62f1.
2. Esperar a que termine la importación de Assets.
3. Revisar la Console y corregir cualquier error de compilación.
4. Confirmar que se genera `Assets/BellwoodBeta/Scenes/BellwoodGameplayBeta.unity`.
5. Ejecutar Play Mode y comprobar movimiento, cámara y controles.
6. Solo después, preparar y ejecutar la compilación Android ARM64.
