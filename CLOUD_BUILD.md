# Compilar Bellwood en la nube desde Android

La vía pensada para este proyecto es **Unity Build Automation (UBA)**, que descarga el repositorio y compila en máquinas de Unity en la nube. No requiere instalar Unity Editor en el Redmi.

## Datos del proyecto ya comprobados

- Repositorio: `emmanuelnajarro95-design/bellwood-gameplay-beta`
- Rama: `main`
- Carpeta del proyecto Unity: `BellwoodBetaUnity`
- Versión detectada en `ProjectSettings/ProjectVersion.txt`: `2022.3.62f1`
- Plataforma deseada: Android
- Salida deseada: APK (no AAB)

## Conectar el repositorio privado sin buscarlo en un selector

En Unity Dashboard > Development > Build Automation > Source control:

1. En el proveedor, elegir **Manual setup > Git**.
2. En la URL del proveedor escribir:
   `git@github.com:emmanuelnajarro95-design/bellwood-gameplay-beta.git`
3. Unity Build Automation genera y muestra una clave SSH pública para el acceso al repositorio.
4. En GitHub, abrir el repositorio > Settings > Deploy keys > Add deploy key. Pegar esa clave y dejar desactivado **Allow write access**. Para una compilación manual solo hace falta lectura.
5. Volver a Unity Build Automation y guardar la conexión.

Este método evita depender de que el repositorio aparezca en el selector de GitHub. No se comparte la contraseña de GitHub ni un token en el chat.

## Configurar el objetivo Android

Crear una configuración con estos valores:

- Nombre: `Bellwood Android APK`
- Rama: `main`
- Project subfolder path: `BellwoodBetaUnity`
- Unity version: activar detección automática (el repositorio declara `2022.3.62f1`)
- Plataforma: Android
- APK: dejar desactivada la opción de generar Android App Bundle (.aab)
- Auto-build: desactivado inicialmente; lanzar las compilaciones manualmente.

La escena de prueba se genera mediante el script `BuildBetaScene` al inicializar el Editor. El personaje y los edificios siguen siendo provisionales; este flujo no los convierte en modelos finales.

## Costes y límites

Unity DevOps tiene una cuota gratuita compartida, pero Build Automation mide minutos de máquina y almacenamiento. Antes de lanzar una compilación hay que revisar **Manage organization > Usage allowance** y **Cost and usage**. No activar pago por uso ni añadir método de pago para este proyecto.

## Estado

Este documento describe la ruta y los valores preparados a partir de la estructura actual del repositorio. La conexión SSH, la configuración del objetivo y una compilación real todavía no se han completado ni verificado.
