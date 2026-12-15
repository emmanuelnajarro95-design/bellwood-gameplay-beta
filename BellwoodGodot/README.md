# Bellwood Gameplay Beta - Godot port

Port a Godot 4.8 de la beta de gameplay que estaba en Unity. Se conserva el alcance del prototipo original, sin presentar el avatar ni los edificios provisionales como modelos finales.

## Contenido portado

- Controlador de tercera persona con caminar, correr, salto y gravedad.
- Cámara de seguimiento con giro por ratón o arrastre táctil y corrección de colisión.
- Controles Android: joystick izquierdo, zona derecha para cámara y botones correr, saltar y Omnitrix.
- Avatar humanoide provisional construido con mallas 3D, ropa verde/negra y Omnitrix en la muñeca.
- Animaciones procedurales provisionales de reposo, caminar, correr, salto, caída, aterrizaje y activación del Omnitrix.
- Bloque urbano de prueba con calles, aceras, edificios, ventanas, señalización vial, farolas y árboles.
- HUD con indicaciones de controles.
- Preset Android ARM64 y compilación remota mediante GitHub Actions.

## Elementos provisionales

El port todavía no contiene un modelo 3D definitivo de Ben, animaciones externas ni una recreación final de Bellwood. La ciudad conserva el bloque geométrico de prueba del prototipo Unity. Las mallas y animaciones procedurales se reconstruyeron en GDScript; no son una conversión automática de escenas Unity.

## Proyecto

Abrir project.godot con Godot 4.8 estable. La escena principal es scenes/main.tscn.

## APK Android

El workflow build-godot-android.yml prepara Godot 4.8 y las herramientas Android en un runner de GitHub Actions, importa el proyecto y exporta un APK ARM64 de depuración. El archivo se publica como artifact de la ejecución. Es una compilación de prueba, no una versión firmada para Play Store.

## Estado de pruebas

La importación y exportación deben confirmarse ejecutando el workflow. No se debe considerar terminado hasta que la acción termine correctamente y el APK se descargue y se instale en un dispositivo.
