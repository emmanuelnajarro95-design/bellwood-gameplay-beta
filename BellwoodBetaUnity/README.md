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
- Método de compilación Android ARM64.

## Estado del personaje y del mundo

El proyecto no contiene un modelo descargado ni oficial de Ben Tennyson. Usa un avatar provisional original. Los edificios también son volúmenes de prueba: no representan una recreación final ni fiel de Bellwood.

Existe un candidato de referencia de Ben Tennyson de Alien Force, pero no se ha descargado ni integrado. Consulta `THIRD_PARTY_ASSETS.md` y `IMPORTAR_MODELO_BEN.md` antes de utilizar cualquier modelo externo.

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

No se incluye un workflow de GitHub Actions. Unity Build Automation tampoco está conectado ni configurado. Antes de usar un servicio de compilación en la nube, revisa acceso, cuota, licencias y posibles cargos. No subas credenciales ni archivos de licencia al repositorio.

## Estado de pruebas

El ZIP de origen pasó la comprobación de integridad y `Packages/manifest.json` se pudo leer como JSON válido. Eso no demuestra que Unity compile el código. No se ha ejecutado Unity Editor en este entorno; por tanto, siguen pendientes la compilación C#, Play Mode, la compilación APK y las pruebas reales en Redmi A5. Consulta `TEST_STATUS.md` y `UPLOAD_AUDIT.md`.
