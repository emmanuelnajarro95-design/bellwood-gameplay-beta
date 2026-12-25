# BEN 10: ALIEN GENESIS  -  proyecto de Unity (prototipo de fans)

Pantalla de título con Ben y Gwen (Kevin con su lugar vacío) y un juego de mundo abierto en tercera persona:
recoge los **56 núcleos Omnitrix** (44 en la ciudad y 12 flotando en el mar), usa los poderes del Omnitrix
(Velocidad, Salto, Planeo), nada, trepa a la orilla y cambia la hora y el clima.

## Qué hay dentro (es un proyecto de Unity completo)
- `Assets/`, `Packages/manifest.json` y `ProjectSettings/`: es una carpeta de proyecto real, se abre directo con Unity Hub.
- `Assets/Ben10/Scripts` y `Assets/Ben10/Editor`: todo el código (C#, namespace `AlienGenesis`).
- `Assets/Ben10/Map`: el mapa de Liberty City ya convertido a trozos (`map_chunks.bytes`), sus texturas y datos (`map_meta.json`).
- `Assets/Resources/Ben10`: Ben y Gwen (malla, huesos, animaciones, texturas), audio, interfaz y fuentes.
- `Assets/SkyWeather`: ciclo día/noche y clima (paquete que enviaste, sin la carpeta DalytriaMCP ni los tests).
- `Assets/Water`, `Assets/Materials`, `Assets/WaterShowcase`, `Assets/Textures`, `Assets/Editor`: sistema de agua (paquete que enviaste).

## Cómo abrirlo
Los ZIP vienen en varias partes porque el chat limita cada archivo a 30 MB. **Descomprime todas en la misma carpeta**; todas traen la carpeta `Ben10_AlienGenesis` y se mezclan solas.

1. Instala **Unity 6** (6000.x) con Unity Hub. Para el teléfono agrega el módulo **Android Build Support** (con OpenJDK y Android SDK).
2. Unity Hub → *Add* → *Add project from disk* → elige la carpeta `Ben10_AlienGenesis`. Si el Hub dice que falta la versión 6000.0.58f2, elige **otra versión de Unity 6** que tengas instalada y acepta actualizar.
3. Ábrelo. La primera vez Unity descarga URP, importa todo (el mapa pesa ~50 MB, tarda unos minutos) y **se prepara solo**: crea materiales, activa URP y el agua, y genera las escenas `Title` y `Game` (barra de progreso "Ben10"). Al terminar deja abierta la escena `Title`: pulsa **Play**.
   - Si no arrancó solo: menú **Ben10 > Construir TODO**.
   - Alternativa clásica: crea un proyecto con la plantilla *Universal 3D*, ciérralo, copia `Assets` encima y ábrelo.
4. Si Unity muestra errores rojos de compilación, copia el texto exacto de la consola y mándamelo: el código se escribió sin poder compilarlo aquí.

Por defecto el proyecto usa el *Input Manager* clásico. Si tu Unity tiene activado solo el *Input System* nuevo, instala el paquete "Input System" desde Package Manager (el código soporta ambos).

## Controles
- **Teléfono**: joystick flotante (mitad izquierda), arrastrar a la derecha para mirar, SALTAR, hexágono = cambiar poder del Omnitrix, botón de pausa arriba a la derecha.
- **PC (para probar)**: WASD/flechas, Espacio saltar, E cambia poder, clic derecho + ratón para mirar, Esc pausa. Mando: stick izq./der., A, Y, Start.

## Jugabilidad
- Núcleos verdes en tierra, azules en el agua (hay que nadar). Una flecha arriba indica el más cercano.
- Omnitrix: **Velocidad** (doble de rápido, también nadando), **Salto** (saltos gigantes), **Planeo** (mantén SALTAR en el aire). Cada uno gasta energía; con 10, 25 y 40 núcleos el Omnitrix mejora (más energía).
- En el agua, empuja contra la orilla o pulsa SALTAR para trepar. Si te atoras: Pausa > REAPARECER.
- Pausa: personaje Ben/Gwen, clima, hora, calidad (Baja/Media/Alta), volumen, créditos. El progreso se guarda solo (CONTINUAR en el título).
- Al juntar los 56 núcleos sale la pantalla de victoria con tu tiempo (récord guardado).

## Teléfono (Android)
Menú **Ben10 > Configurar Android (ARM64 + IL2CPP)**, luego *File > Build Profiles* (o *Build Settings*) > Android > Build And Run con la depuración USB activada.
Empieza en calidad Media (o Baja con poca RAM). Si va lento, baja a **Baja** en Opciones: reduce distancia del mapa, sombras y cambia el agua por una más simple.

## Kevin
Su lugar sigue vacío con el letrero "KEVIN (modelo pendiente)". Cuando tengas su modelo: haz un prefab y arrástralo al campo **Kevin Prefab** del objeto `Titulo` en la escena `Title` (o llámalo `kevin` y ponlo en `Assets/Resources/Ben10/Characters`). Quedará de pie en su plataforma azul y el letrero desaparece.

## Ajustes útiles
- Nivel del mar: `Assets/Ben10/Map/map_meta.json` → `"sea"` (-9). Los núcleos de agua se colocan a ese nivel.
- Duración del día: en la escena `Game`, objeto "Sky & Weather" → *Minutes Per Day* (12).
- Material del agua: `Assets/WaterShowcase/M_Water_*_Plane.mat` (puedes cambiarlo en `GameAssets`, carpeta `Assets/Resources/Ben10`).

## Límites conocidos (honestos)
- El código C# no se pudo compilar ni probar dentro de Unity; las animaciones y la reconstrucción del esqueleto sí se verificaron con un exportador de prueba (error máx. ~2 cm).
- El modelo del mapa que bajaste de Sketchfab trae ~65 % de las superficies (casi todos los edificios) fundidas en un solo material sin textura; el archivo no dice qué textura iba en cada pared. Las asigné automáticamente según la escala y orientación del UV de cada superficie (aprendido de las partes que sí traían textura), así que se ve coherente pero **no es idéntico a GTA III**. Los árboles son tarjetas con hojas transparentes que dibujé yo (no son las originales).
- El mapa es grande: en teléfonos modestos usa calidad Baja.
- La carpeta `DalytriaMCP` que venía dentro del paquete SkyWeather (un script de JavaScript "puente MCP") **no se incluyó ni se ejecutó**.

## Créditos y derechos
Ver `Assets/Ben10/Licenses` y la pantalla *Créditos* del juego. Mapa CC-BY-4.0 (Father Of The Poor), agua de LazySakana (créditos obligatorios si se vende), Sky and Weather (MIT), fuentes OFL.
Ben 10 y sus personajes pertenecen a Cartoon Network / Warner Bros. Discovery; los modelos vienen de Fortnite (Epic Games); el mapa se basa en una obra de Rockstar Games.
Es un prototipo de fans para uso personal: **no lo publiques ni lo vendas** sin permiso de los dueños de esos materiales.
