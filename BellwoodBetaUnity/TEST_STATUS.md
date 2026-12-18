# Estado de desarrollo y pruebas — GALVAN Rebuild

## Integrado en la rama galvan-unity-rebuild

- [x] Proyecto Unity 2022.3.62f1 y estructura de Assets.
- [x] Controlador de tercera persona con CharacterController, gravedad y salto.
- [x] Cámara de seguimiento con colisión.
- [x] Controles táctiles: joystick, arrastre de cámara, correr, saltar y Omnitrix.
- [x] Avatar humano provisional con jerarquía de pivotes y clips Legacy generados.
- [x] Escena urbana inicial generada desde Editor.
- [x] Selector del Omnitrix conectado a la escena.
- [x] Carga de prefabs desde Assets/Resources/AlienForms/Form01...Form06.
- [x] Configuración del identificador Android y salida APK ARM64.
- [x] Workflow manual de GitHub Actions para Android APK.

## Pendiente de verificación / contenido

- [ ] Abrir con Unity Editor 2022.3.62f1 y validar compilación C#.
- [ ] Ejecutar Play Mode y verificar cámara, controles y selector.
- [ ] Añadir modelos autorizados de Ben y alienígenas.
- [ ] Añadir animaciones Humanoid finales y conectarlas al rig correcto.
- [ ] Reconstruir mapa, edificios e interiores basándose en referencias.
- [ ] Añadir NPCs, vehículos, misiones, audio, efectos y menús definitivos.
- [ ] Configurar secretos privados de licencia Unity en GitHub Actions.
- [ ] Generar APK real mediante Actions.
- [ ] Instalar y probar el APK en Android.

## Bloqueo de compilación conocido

GameCI requiere una licencia Unity válida. La workflow comprueba los secretos `UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD`. Si faltan, el job finaliza antes de abrir Unity. No compartas estos valores por chat ni los subas al repositorio.

## Honestidad de estado

El código fuente se ha modificado en GitHub, pero todavía no se ha ejecutado Unity Editor en este entorno. Por ello no se afirma que compile, que el Play Mode funcione ni que exista un APK probado.
