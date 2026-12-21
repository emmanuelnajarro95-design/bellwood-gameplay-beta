# UE Archive Explorer Mobile

Prototipo Android independiente de Bellwood. Interfaz táctil .NET MAUI y motor de lectura CUE4Parse para inspeccionar índices de archivos de Unreal Engine.

## Estado
- Importar varios archivos relacionados desde el selector de Android.
- Copiarlos al almacenamiento privado usando streams.
- Elegir una versión de Unreal Engine.
- Inicializar CUE4Parse y listar las rutas de paquetes detectadas.

Todavía no incluye visor 3D, exportación de modelos, detección automática de versión ni flujo de claves AES. La compatibilidad con compresión Oodle nativa en Android no está verificada.

## Compilar
El workflow `.github/workflows/build-ue-archive-explorer.yml` compila un APK ARM64 con GitHub Actions. Ejecuta el workflow manualmente desde Actions o haz un cambio dentro de esta carpeta.

## Relación con FModel
No es un port directo de la aplicación de escritorio FModel. FModel usa WPF para Windows. Este proyecto reutiliza CUE4Parse como biblioteca de lectura y crea una interfaz MAUI independiente. Snooper no se incluye: su renderizador requiere OpenGL 4.6 y bindless textures, así que hará falta un visor móvil diferente.

CUE4Parse está bajo Apache-2.0. FModel está bajo GPL-3.0. Consulta los repositorios originales y sus avisos antes de redistribuir binarios o código.

- https://github.com/4sval/FModel
- https://github.com/FabianFG/CUE4Parse
- https://github.com/FModel/Snooper

Usa únicamente archivos de juegos a los que tengas derecho de acceso. Este programa no evita controles de acceso ni descifra archivos protegidos sin las claves correspondientes.
