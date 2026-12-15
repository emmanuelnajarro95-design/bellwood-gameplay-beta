# BELLWOOD — Gameplay Beta (Unity)

Proyecto base de Unity **2022.3.62f1** para una beta de jugabilidad 3D en tercera persona, con teclado y controles táctiles Android.

## Qué incluye el código

- Controlador de personaje basado en `CharacterController`.
- Cámara de tercera persona con giro por ratón en PC y arrastre táctil en Android.
- Movimiento WASD/flechas y joystick táctil.
- Correr, saltar y activar el dispositivo de muñeca con teclado o botones táctiles.
- Animaciones procedurales provisionales de reposo, caminar, correr, salto, caída, aterrizaje y activación.
- Avatar humanoide provisional generado con geometría 3D y ropa verde/negra.
- Generador de un bloque urbano de prueba con calles, aceras, edificios provisionales, farolas y árboles.

## Estado del personaje y del mundo

El proyecto no contiene un modelo descargado ni oficial de Ben Tennyson. Usa un avatar provisional original. Los edificios también son volúmenes de prueba: no representan una recreación final ni fiel de Bellwood.

## Escena

El paquete no incluye un archivo de escena `.unity` ya generado. Al abrir el proyecto en Unity Editor, el script `BuildBetaScene` intenta crear automáticamente la escena si todavía no existe. También se puede crear desde:

`Bellwood Beta > Create or Rebuild Gameplay Scene`

El menú `Bellwood Beta > Build Android APK` prepara y compila el APK ARM64 cuando Unity Editor tiene instalado el soporte Android necesario.

## Controles

### PC
| Entrada | Acción |
|---|---|
| WASD / flechas | Movimiento relativo a cámara |
| Shift izquierdo | Correr |
| Espacio | Saltar |
| Ratón | Girar cámara |
| Q | Activar Omnitrix (efecto provisional) |
| Esc | Bloquear/liberar cursor |

### Android
| Control táctil | Acción |
|---|---|
| Joystick izquierdo | Mover |
| Arrastrar zona derecha | Girar cámara |
| Correr | Mantener velocidad de carrera |
| Saltar | Saltar |
| Omni | Animación de activación provisional |

## Compilación Android

Se incluye `Assets/BellwoodBeta/Editor/AndroidBuild.cs`, que configura Android ARM64 e intenta generar:

`Builds/Android/BellwoodGameplayBeta.apk`

También existe un workflow de GitHub Actions en el repositorio principal: `.github/workflows/build-android.yml`. Su primera ejecución no llegó a Unity porque faltaban los tres secretos de licencia requeridos por GameCI (`UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD`). No hay APK generado todavía.

La alternativa investigada es Unity Build Automation, que puede leer automáticamente este repositorio público. Antes de lanzar un build hay que comprobar la cuenta y la cuota gratuita de Unity.

## Estado de pruebas

No se ha ejecutado Unity Editor en este entorno. Siguen pendientes la compilación C#, Play Mode, la compilación APK y las pruebas reales en Redmi A5. Consulta `TEST_STATUS.md`, `UPLOAD_AUDIT.md` y `../CLOUD_BUILD.md`.