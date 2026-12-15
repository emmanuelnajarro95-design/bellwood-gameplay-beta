# BELLWOOD — Gameplay Beta (Unity)

Proyecto nativo de Unity 2022.3.62f1 para una beta de jugabilidad 3D en tercera persona y Android.

## Incluye

- Movimiento con CharacterController, gravedad, salto y giro según cámara.
- Cámara de tercera persona con seguimiento y colisión.
- Controles Android: joystick, cámara táctil, correr, saltar y activar el reloj.
- Avatar original provisional con pivotes articulados.
- Siete clips Legacy de Unity generados en Editor: Idle, Walk, Run, Jump, Fall, Land y Omnitrix.
- Escena urbana de prueba con calles, edificios, aceras, árboles e iluminación.
- Compilación Android ARM64 mediante el método BellwoodAndroidBuild.

## Límites

El avatar es un placeholder procedural; no es el modelo oficial de Ben 10 ni un FBX humanoide final. Los clips .anim se enlazan a los pivotes de ese placeholder y no se retargetean automáticamente a otro esqueleto. La escena y las animaciones se generan desde el Editor de Unity.

## Versión

Unity 2022.3.62f1.

## Compilación APK

El workflow de GitHub Actions usa GameCI y requiere una licencia Unity Personal/Pro válida configurada como secretos de GitHub. No se debe guardar una contraseña ni una licencia en el repositorio. El último intento de build de Unity no llegó al compilador porque faltaban esos secretos; no hay un APK Unity confirmado.