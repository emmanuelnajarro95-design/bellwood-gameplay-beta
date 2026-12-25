# Compilación Android — GALVAN con Unity Build Automation

**Este es el flujo solicitado: Unity Dashboard → Build Automation. No uses GitHub Actions para esta compilación.**

## Proyecto que debe compilarse

- Repositorio: https://github.com/emmanuelnajarro95-design/bellwood-gameplay-beta
- Rama: `galvan-unity-rebuild`
- Carpeta raíz del proyecto Unity dentro de esa rama: `BellwoodBetaUnity/`
- Versión de Unity: **6000.0.58f2**, tomada de `ProjectSettings/ProjectVersion.txt`
- Plataforma: Android
- Formato: **APK** (no AAB)
- Arquitectura y backend: **ARM64 + IL2CPP**
- Application ID: `com.fanproject.aliengenesis`
- SDK mínimo: Android API 26

La carpeta del proyecto dentro del repositorio conserva su nombre histórico `BellwoodBetaUnity`; el contenido que se compila es el de la rama **GALVAN** indicada arriba.

## Configuración única en Unity Dashboard

1. Abre Unity Dashboard y selecciona el proyecto de Unity al que quieres asociar GALVAN.
2. En **Development → Build Automation → Settings → Source control**, conecta GitHub y selecciona el repositorio anterior. El repositorio es público.
3. En **Development → Build Automation → Configurations**, crea un target Android con estos valores:

| Campo | Valor |
|---|---|
| Target name | `GALVAN Android APK` |
| Repository | `emmanuelnajarro95-design/bellwood-gameplay-beta` |
| Branch | `galvan-unity-rebuild` |
| Project subfolder path | `BellwoodBetaUnity` |
| Unity version | `6000.0.58f2` (o Auto detect) |
| Platform | Android |
| Output | APK; desactiva AAB |
| Auto-build | Desactivado; la compilación será manual |

4. En **Advanced settings → Pre-Export Method**, escribe exactamente:

```
AlienGenesis.EditorTools.GalvanUnityCloudBuild.PreExport
```

5. Deja la selección de escenas del target usando los Build Settings del proyecto. El método anterior genera y habilita `Assets/Scenes/Title.unity` y `Assets/Scenes/Game.unity`.
6. Para pruebas, usa una credencial de depuración generada por Unity. No uses una clave de publicación para una prueba y no compartas contraseñas ni archivos de firma en el repositorio.
7. Guarda el target. Después de esa configuración inicial, las siguientes compilaciones se lanzan desde **Build Automation → Build** en el target `GALVAN Android APK`; el APK terminado aparece en Build History / Artifacts.

## Enganche de compilación incluido en la rama

Archivo: `BellwoodBetaUnity/Assets/Ben10/Editor/GalvanUnityCloudBuild.cs`

El método Pre-Export:
- comprueba los archivos esenciales del mapa, personajes, interfaz y audio;
- genera materiales, datos y escenas mediante `Ben10Builder.BuildAll(false)`;
- configura Android, IL2CPP, ARM64, identificador de aplicación y SDK mínimo;
- comprueba que las escenas Title y Game estén habilitadas.

**No llama a `BuildPipeline.BuildPlayer()`**: Unity Build Automation debe ejecutar la compilación real después del Pre-Export.

## Estado real

El enganche específico para Unity Build Automation ya está añadido a la rama `galvan-unity-rebuild`. La conexión del repositorio y la creación del target dentro de Unity Dashboard todavía no están verificadas; tampoco hay un APK generado o probado. No marques el proyecto como listo hasta que el primer build de Unity Build Automation termine correctamente.

Documentación oficial:
- Conectar repositorio: https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- Configurar target: https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
- Pre-Export Method: https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process
