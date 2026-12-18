# Compilación Android — GALVAN Rebuild

## Ruta configurada: GitHub Actions + GameCI

El proyecto Unity está en `BellwoodBetaUnity/` y usa Unity **2022.3.62f1**. El workflow de la rama `galvan-unity-rebuild` es:

`.github/workflows/build-android.yml`

Genera un **APK ARM64**, no un Android App Bundle. El archivo esperado es:

`BellwoodBetaUnity/Builds/Android/GalvanRebuild.apk`

GitHub Actions lo publica como artefacto `GALVAN-Android-APK` durante 14 días.

## Requisito que falta

GameCI necesita una licencia Unity válida para ejecutar el Editor en el runner. Para una licencia Personal, su guía oficial pide guardar estos valores como secretos del repositorio:

- `UNITY_LICENSE`: contenido del archivo de licencia `.ulf`.
- `UNITY_EMAIL`: correo de la cuenta Unity.
- `UNITY_PASSWORD`: contraseña de esa cuenta.

Añádelos únicamente desde GitHub **Settings → Secrets and variables → Actions**. Nunca los pegues en el chat ni los subas como archivos al repositorio. La guía oficial de GameCI describe la activación y los secretos: https://game.ci/docs/github/activation/

Cuando los tres secretos estén guardados:

1. Abre la pestaña **Actions** del repositorio.
2. Elige **GALVAN Android APK**.
3. Pulsa **Run workflow** y selecciona la rama `galvan-unity-rebuild`.
4. Si el trabajo termina en verde, descarga `GALVAN-Android-APK` desde los artefactos de esa ejecución.

## Alternativa: Unity Build Automation

Unity también permite conectar un repositorio GitHub a Unity Build Automation desde Unity Dashboard. Hay que configurar el origen y el objetivo Android desde la cuenta de Unity; esa conexión todavía no está configurada para este proyecto. Documentación oficial: https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system

## Estado honesto

Los intentos previos del workflow Unity terminaron en el paso de comprobación de licencia, antes de ejecutar el Editor. El workflow nuevo está configurado, pero todavía no se ha ejecutado en la rama `galvan-unity-rebuild`. No existe un APK generado ni probado hasta que una ejecución completa termine correctamente.
