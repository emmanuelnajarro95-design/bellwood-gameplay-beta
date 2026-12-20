# Ben 10 – Beta Unity (base jugable)

Ben corre, salta, golpea y hace gestos cuando está quieto. Controles táctiles + teclado.
Todo se arma por código: **no hay que crear escenas ni arrastrar nada**, solo abrir el proyecto y dar Play.

> ⚠️ Esta versión se escribió sin poder abrir Unity (no hay Unity donde la preparé). La revisé a mano y con
> pruebas estáticas, pero puede salir algún error la primera vez. Abajo hay una tabla con los fallos probables y cómo arreglarlos.

## 1. Instalar

1. Instala **Unity Hub** y una versión **2022.3 LTS** o **Unity 6**.
2. Descomprime esta carpeta. En Unity Hub: **Add > Add project from disk** y elige la carpeta `Ben10_Unity`.
   (Si pide cambiar de versión de Unity, acepta la que tengas instalada.)
3. Espera a que Unity descargue los paquetes (**glTFast** e **Input System**). Es lo que lee los archivos `.glb`.
4. Si sale un aviso de "enable new input backends": **Yes**. Mejor aún: *Edit > Project Settings > Player >
   Other Settings > Active Input Handling = Both*.
5. Si Ben no aparece o Unity dice que no pudo cargarlo: *Assets > Reimport All*.
6. Abre cualquier escena (o una nueva) y pulsa **Play**.

## 2. Controles

| Táctil | Teclado / mouse |
|---|---|
| Joystick flotante (mitad izquierda). Empújalo a tope para **correr** | WASD o flechas, **Shift** corre |
| Arrastrar en la mitad derecha = **cámara** | Clic derecho + mover |
| **SALTO** (mantén para saltar más alto) | Espacio |
| **GOLPE** (toca varias veces = combo) | F o J |
| **CARA** (sonrisa, sorpresa, enojo, guiño) | E |
| **RELOJ** (hace el gesto del Omnitrix ya) | R |
| **ESTILO** (CINE / ANIME / NORMAL) | V |

Con el mouse en el editor también puedes "tocar" los botones de pantalla con clic izquierdo.

## 3. Qué trae

- **Animaciones** (hechas a mano sobre el modelo nuevo): correr inclinado y con zancada larga (como el video de muestra
  de Unreal), caminar, salto en 3 fases (impulso, aire, aterrizaje), caída, 2 golpes.
- **Gestos al estar quieto** (en orden, se repiten): mira alrededor (3.5 s) → **manos en la cintura, zapatea y revisa la hora** (8 s)
  → **juega con el Omnitrix: cruza el brazo, la otra mano aprieta, sale el núcleo, lo golpea y lo mete** (15 s) → se estira (24 s).
- **Omnitrix nuevo** (el de `classic-omnitrix.zip`) en la muñeca izquierda, con el núcleo verde que sale y entra sincronizado con la animación.
- **Capa de vida**: respiración, hombros, brazos casi quietos pero vivos, la cabeza sigue a la cámara cuando está de frente,
  ojos con movimientos rápidos, parpadeo, cejas, sonrisa y boca; inclinación al acelerar/frenar.
- **Estilos gráficos**: *CINE* (tonos lima/amarillo, bloom, niebla, viñeta, grano, barras) y *ANIME* (luz dorada, cel shading con bandas,
  contorno, sombras moradas, líneas de velocidad al correr, destello al golpear). *NORMAL* es sin estilizar.
- **Campo de pruebas**: piso con cuadrícula gris, paredes de 0.5 / 1 / 1.4 M, torre de 2.5 M con escalera, rampa,
  plataformas con huecos de 1.4 / 1.9 / 2.4 M y 3 muñecos para golpear.

## 4. Si algo falla

| Síntoma | Qué hacer |
|---|---|
| Mensaje "No se pudo cargar Ben.glb" | Revisa *Window > Package Manager* (glTFast), luego *Assets > Reimport All* |
| "no se encontraron sus animaciones" / Ben en T-pose | Selecciona `Assets/Resources/Ben.glb`, en el Inspector pon **Animation > Legacy**, **Apply** |
| Ben se ve blanco o rosa | Revisa que existan los 4 archivos en `Assets/Resources/Textures` y que los shaders de `Assets/Resources/Shaders` no tengan errores |
| El Omnitrix está al revés / mal puesto | `OmnitrixController.cs`: `AXIS_T` (posición en el antebrazo), `SCALE` (tamaño); si queda volteado, cambia `sx` por `-sx` |
| Izquierda y derecha invertidas en la cara o en la cabeza | `BenRig.cs`: la línea `r.flipX = d.x < 0f;` (prueba con `>`) |
| Va muy rápido o lento | `PlayerController.cs`: `walkSpeed`, `runSpeed`, `jumpHeight`, `gravity` |
| Sombras o brillo raros | Cambia de estilo (ESTILO/V). Si pasa en todos, avísame y lo ajusto |

Para compilar a **Android**: guarda una escena vacía (*File > Save As*), ponla en *File > Build Settings > Add Open Scenes*,
elige Android, orientación horizontal, y *Build*.

## 5. Dónde cambiar cosas

- `Assets/Scripts/StyleManager.cs` – colores y valores de los 3 estilos.
- `Assets/Scripts/PlayerController.cs` – velocidad, salto, golpes.
- `Assets/Scripts/BenAnimator.cs` – cuándo empiezan los gestos (`SCHED`).
- `Assets/Scripts/AliveLayer.cs` – respiración, ojos, expresiones.
- `Assets/Scripts/LevelBuilder.cs` – el campo de pruebas.
- `Assets/Resources/Ben.glb` – modelo con 52 huesos (nombres Mixamo) y 40 expresiones de cara; 13 animaciones.

## 6. Siguiente

- Trepar y vaulting sobre paredes de 1 M y 2.5 M (como en el video de Unreal).
- Los **aliens** (transformación con el Omnitrix).
- Tus mapas de 400 MB: mándame uno de muestra para ver cómo meterlo.
