# Compilar Bellwood en la nube desde Android

La vía alternativa es **Unity Build Automation (UBA)**. Unity descarga el repositorio y compila en sus máquinas en la nube; no hace falta instalar Unity Editor en el Redmi.

## Datos verificados del proyecto

- Repositorio público: `emmanuelnajarro95-design/bellwood-gameplay-beta`
- Rama: `main`
- Carpeta del proyecto Unity: `BellwoodBetaUnity`
- Versión declarada: `2022.3.62f1` en `ProjectSettings/ProjectVersion.txt`
- Plataforma: Android
- Salida requerida: APK, no AAB

## Repositorio

Como el repositorio es **público**, la documentación de Unity indica que Build Automation puede conectarse automáticamente y que se puede omitir la configuración de claves SSH. No hace falta crear una deploy key ni entregar un token de GitHub para leer este repositorio público.

En Unity Dashboard > Development > Build Automation, comprueba Source control y selecciona el repositorio público. Si ya aparece conectado, no cambies el método de acceso.

## Configuración del objetivo Android

Usa estos valores:

- Nombre: `Bellwood Android APK`
- Rama: `main`
- Project subfolder path: `BellwoodBetaUnity`
- Unity version: detección automática desde `ProjectVersion.txt` o versión explícita `2022.3.62f1`
- Plataforma: Android
- Desactivar la opción de generar Android App Bundle (.aab), para solicitar APK
- Auto-build: desactivado mientras se valida la primera compilación

El método de compilación `BellwoodAndroidBuild.Build` genera una escena de prueba y configura ARM64. El proyecto todavía no ha demostrado que compile correctamente dentro de Unity Editor.

## Cuota y costes

Unity DevOps comparte una cuota gratuita entre sus servicios, pero Build Automation mide minutos de máquina, concurrencia y almacenamiento. Antes de iniciar una compilación, revisa en el Dashboard de la organización **Usage allowance** y **Cost and usage**. No actives pago por uso ni aceptes un cargo para este proyecto.

## Estado comprobado

- El workflow de GitHub Actions está presente en `.github/workflows/build-android.yml`.
- Su última ejecución se detuvo antes de abrir Unity porque faltan los secretos de licencia requeridos por GameCI.
- UBA es la alternativa que conviene verificar con la cuenta de Unity, pero no se ha confirmado aquí que la conexión de origen esté lista ni que exista un APK.
- No se ha generado ni probado ningún APK.

Fuentes oficiales: [Conectar control de versiones](https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system), [Configurar una compilación](https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview), [Cuota y uso](https://docs.unity.com/en-us/build-automation/pricing-and-usage).