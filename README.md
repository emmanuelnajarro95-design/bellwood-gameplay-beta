# GALVAN Rebuild — Unity / Android

Rama de trabajo: `galvan-unity-rebuild`

Este proyecto es una reconstrucción fan-made basada en referencias públicas y materiales que se puedan usar legalmente. No es un producto oficial ni contiene el código fuente original de GALVAN 0.19.

## Base técnica

- Unity Editor: **6000.0.58f2** (confirmado en `ProjectSettings/ProjectVersion.txt`)
- Plataforma objetivo: Android, APK
- Arquitectura y backend configurados por el hook de Unity Build Automation: ARM64 + IL2CPP
- Proyecto Unity dentro del repositorio: `BellwoodBetaUnity/`
- Renderizado: la preparación del proyecto genera y configura URP.

## Primera base jugable

- Controlador de tercera persona con CharacterController, gravedad y salto.
- Cámara de seguimiento con colisión.
- Joystick táctil, giro de cámara, correr y saltar.
- Avatar humano provisional generado por código.
- Escena urbana de bloque inicial, generada desde Editor.
- Selector del Omnitrix preparado para cargar prefabs de alienígenas desde `Assets/Resources/AlienForms/`.

## Lo que falta en el juego

- Modelos definitivos de Ben y los alienígenas, con rigs y animaciones.
- Mapa fiel de Bellwood y sus interiores.
- Transformaciones completas, poderes y efectos.
- NPCs, vehículos, misiones, progresión, audio y menús finales.
- Pruebas de Unity Editor, Play Mode y Android físico.

El selector del Omnitrix es un sistema de integración: hasta que se incorporen los prefabs de alienígenas, las ranuras informan que falta el modelo y no simulan una transformación final.

## Compilar en Unity Cloud

La vía solicitada es **Unity Dashboard → Build Automation**, no GitHub Actions.

- Rama: `galvan-unity-rebuild`
- Project subfolder path en el target: `BellwoodBetaUnity`
- Target: Android APK
- Unity: `6000.0.58f2`
- Pre-Export Method: `AlienGenesis.EditorTools.GalvanUnityCloudBuild.PreExport`

El método de preparación está en `Assets/Ben10/Editor/GalvanUnityCloudBuild.cs`. La configuración inicial del repositorio y del target todavía debe completarse en Unity Dashboard. Los pasos exactos están en [CLOUD_BUILD.md](CLOUD_BUILD.md).

No se afirma que haya un APK hasta que Build Automation termine correctamente y el archivo esté disponible en Artifacts.

## Privacidad y derechos

El repositorio de GitHub está configurado actualmente como **público**. No subas contraseñas, licencias, tokens ni archivos de firma. Consulta `Assets/Ben10/Licenses` y los créditos del juego; Ben 10 y sus personajes pertenecen a sus titulares de derechos. No publiques ni vendas el prototipo ni materiales de terceros sin permiso.
