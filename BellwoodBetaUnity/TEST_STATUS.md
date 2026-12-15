# Estado de pruebas Unity

- [x] Proyecto Unity 2022.3.62f1 y estructura de Assets.
- [x] Controlador de tercera persona con CharacterController, gravedad y salto.
- [x] Cámara de seguimiento con bloqueo de colisión.
- [x] Controles táctiles: joystick, arrastre de cámara, correr, saltar y Omnitrix.
- [x] Avatar procedural con jerarquía de pivotes.
- [x] Generador de siete clips Legacy .anim: Idle, Walk, Run, Jump, Fall, Land y Omnitrix.
- [x] Controlador que selecciona los clips según movimiento, salto, caída, aterrizaje y activación.
- [x] Generador de escena urbana y método de compilación Android ARM64.
- [x] Workflow de GitHub Actions para Unity Android.
- [ ] Abrir con Unity Editor y validar compilación C#.
- [ ] Ejecutar Play Mode y comprobar transiciones de animación.
- [ ] Generar APK Android real.
- [ ] Instalar y probar APK en Android.
- [ ] Sustituir placeholder por un modelo humanoide final autorizado.

## Bloqueo conocido

El último intento de GitHub Actions se detuvo en la comprobación de licencia: no están configurados UNITY_LICENSE, UNITY_EMAIL ni UNITY_PASSWORD. Unity Builder no llegó a ejecutarse. No significa que el código tenga errores de compilación; significa que la compilación Unity aún no ha sido validada y no existe un APK Unity probado.