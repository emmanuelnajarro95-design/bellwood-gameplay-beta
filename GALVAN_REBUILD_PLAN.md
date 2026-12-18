# GALVAN Rebuild — Unity / Android

Rama de trabajo: `galvan-unity-rebuild`

Este proyecto es una reconstrucción fan-made basada en referencias públicas y materiales que se puedan usar legalmente. No es un producto oficial ni contiene el código fuente original de GALVAN 0.19.

## Base técnica

- Unity Editor: **2022.3.62f1**
- Plataforma: Android, APK
- Arquitectura: ARM64
- Render pipeline actual: Built-in (todavía no se ha migrado a URP)
- Proyecto Unity: `BellwoodBetaUnity/`

## Primera base jugable

- Controlador de tercera persona con CharacterController, gravedad y salto.
- Cámara de seguimiento con colisión.
- Joystick táctil, giro de cámara, correr y saltar.
- Avatar humano provisional generado por código.
- Escena urbana de bloque inicial, generada desde Editor.
- Selector del Omnitrix preparado para cargar prefabs de alienígenas desde `Assets/Resources/AlienForms/`.

## Lo que falta

- Modelos definitivos de Ben y los alienígenas, con rigs y animaciones.
- Mapa fiel de Bellwood y sus interiores.
- Transformaciones completas, poderes y efectos.
- NPCs, vehículos, misiones, progresión, audio y menús finales.
- Pruebas de Unity Editor, Play Mode y Android físico.

El selector del Omnitrix es un sistema de integración: hasta que se incorporen los prefabs de alienígenas, las ranuras informan que falta el modelo y no simulan una transformación final.

## Preparar una compilación APK

El workflow está en `.github/workflows/build-android.yml` y genera `GalvanRebuild.apk` como artefacto de GitHub Actions.

1. En GitHub, abre **Settings → Secrets and variables → Actions**.
2. Configura `UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD` siguiendo el procedimiento de GameCI para la licencia de Unity.
3. Nunca pegues esos datos en el chat ni los guardes como archivos dentro del repositorio.
4. Abre **Actions → GALVAN Android APK → Run workflow** y selecciona la rama `galvan-unity-rebuild`.
5. Al terminar correctamente, descarga `GALVAN-Android-APK` desde Artifacts.

Si esos secretos todavía no están configurados, la compilación se detendrá antes de iniciar Unity. No se afirma que exista un APK hasta que Actions termine correctamente.

## Privacidad

El repositorio de GitHub está configurado actualmente como **público**. No se deben subir contraseñas, licencias, tokens ni material del que no tengas permiso de distribución.

---
## Fases de desarrollo

1. **Base jugable:** movimiento, cámara, controles táctiles, escena de pruebas y selector del Omnitrix.
2. **Personajes:** Ben final, rigs, animaciones, transformación y reversión.
3. **Mundo:** blockout de Bellwood, edificios, interiores, calles, navegación y puntos de interés.
4. **Contenido:** alienígenas, poderes, NPCs, vehículos, misiones, coleccionables y audio.
5. **Pulido Android:** optimización, calidad visual, rendimiento, memoria y pruebas en dispositivo.

Las fases no se consideran terminadas hasta que el proyecto se abra y se pruebe en Unity.