# Bellwood Gameplay Beta — Unity Android

Repositorio privado del prototipo **Bellwood**, creado como proyecto separado en Unity.

## Proyecto subido

La carpeta [BellwoodBetaUnity](./BellwoodBetaUnity) contiene la base del juego:

- Unity Editor: **2022.3.62f1**.
- Controlador de tercera persona y cámara de seguimiento.
- Joystick táctil y botones para correr, saltar y Omnitrix.
- Avatar provisional con animaciones procedurales.
- Generador de una escena urbana de prueba.
- Configuración de compilación Android ARM64.

## Compilación remota

La ruta prevista para generar el APK sin instalar Unity en el teléfono es **Unity Build Automation**. El procedimiento exacto, con la URL SSH del repositorio y los valores Android del proyecto, está en [CLOUD_BUILD.md](./CLOUD_BUILD.md).

La conexión privada, la configuración del objetivo y una compilación real todavía no se han completado ni verificado. No se ha generado ni probado un APK.

## Estado y límites

- La escena se genera desde el script del Editor al inicializar el proyecto.
- El personaje y los edificios son provisionales; no hay un modelo final de Ben ni una recreación final de Bellwood.
- No se ha ejecutado Unity Editor, por lo que la compilación C# y Play Mode siguen sin verificar.
- No añadas contraseñas, tokens ni archivos de licencia al repositorio.
- Antes de lanzar una compilación remota, revisa la cuota gratuita y los posibles cargos de Unity DevOps desde el Dashboard.
