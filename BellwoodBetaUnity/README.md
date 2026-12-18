# GALVAN Rebuild — Unity Android

Proyecto Unity 2022.3.62f1 para una reconstrucción fan-made de jugabilidad 3D en Android.

## Incluye actualmente

- Movimiento en tercera persona con CharacterController, salto y gravedad.
- Cámara con seguimiento, colisión y control del cursor.
- Menú inicial con Jugar, Opciones y Salir; pausa y reanudación.
- Controles táctiles de movimiento, cámara, correr, saltar, Omnitrix y menú.
- Avatar humano provisional con pivotes articulados.
- Escena urbana inicial generada desde Editor.
- Selector del Omnitrix con seis ranuras y carga de prefabs desde Resources.

## Añadir modelos de alienígenas

Para que una forma pueda transformarse, crea un prefab del modelo con escala y orientación corregidas y colócalo en:

`Assets/Resources/AlienForms/Form01.prefab`

Repite usando `Form02` hasta `Form06`. Conserva el CharacterController y los scripts de movimiento en el objeto raíz del jugador; el prefab del alienígena se instancia como visual hijo.

Los seis nombres son ranuras temporales, no una lista confirmada de los alienígenas de GALVAN 0.19. Los modelos, rigs, clips y materiales definitivos aún no están incluidos.

## Compilación APK

El workflow manual de GitHub Actions usa GameCI y requiere los secretos privados de licencia Unity. La salida configurada es `Builds/Android/GalvanRebuild.apk`. Consulta `../CLOUD_BUILD.md` para la configuración y el estado del proceso.

La compilación C#, Play Mode y el APK todavía deben validarse con una ejecución real de Unity.
