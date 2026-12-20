# Homelander – Beta 2 (Unity)

Un plano vacío, Homelander y 6 muñecos de práctica con física. Solo hay: **moverse, saltar y golpear**.

## Cómo abrirlo

1. Instala **Unity 2022.3 LTS** (o Unity 6) desde Unity Hub.
2. Unity Hub → **Add → Add project from disk** → elige esta carpeta (`Homelander_Unity`).
3. Espera a que Unity descargue los paquetes (glTFast e Input System). La primera vez tarda unos minutos.
   - Si pregunta por "enable the new input backends" → **Yes**.
4. Abre cualquier escena (o la vacía) y dale **Play**. No hay que armar nada: todo se crea por código.

Si algo sale mal: **Assets → Reimport All** y Play otra vez.

## Controles

| Acción | Celular | Teclado / mouse |
|---|---|---|
| Mover | joystick (mitad izquierda) | WASD / flechas |
| Caminar / trotar / correr | empuja el joystick poco / medio / a tope | trotar; **Shift** = correr |
| Cámara | arrastra la mitad derecha | clic derecho + mouse |
| Saltar | botón **SALTO** (mantén = más alto) | Espacio |
| Golpear | botón **GOLPE** | F o J |

- Golpear seguido encadena **Jab → Cruzado** (el cruzado pega más fuerte).
- Si hay un muñeco cerca, Homelander se gira solo hacia él.
- Los muñecos salen volando, ruedan, parpadean en blanco, y a los ~3 s se levantan y vuelven a su lugar.
- Arriba se ve el contador de **GOLPES** y el **COMBO**.

## De dónde sale cada cosa

- **Modelo**: Homelander (el que mandaste), reescalado a 1.85 m. Está en `Assets/Resources/Homelander.glb`.
- **Animaciones**: *Universal Animation Library* 1 y 2 (Quaternius, licencia CC0), pasadas al esqueleto de Homelander.
  Clips: Idle, Walk, Jog, Sprint, Jump Start / Loop / Land, Punch Jab, Punch Cross. La capa tiene su propio vaivén en cada clip.
  Están en `Assets/Resources/HomelanderAnim.bytes` y las reproduce `HomelanderAnimator.cs` moviendo los huesos directo
  (no usa el sistema de animación de Unity, así que no hay que tocar ningún ajuste del .glb).
- **Textura**: `Assets/Resources/Textures/Homelander_Atlas.jpg`.

## Si algo falla

- **Mensaje "No se pudo cargar Homelander.glb"** → falta glTFast: Window → Package Manager → busca *glTFast* (debe ser 6.x). Luego Assets → Reimport All.
- **Mensaje "no se pudo preparar su animación"** → dice cuántos huesos encontró; Assets → Reimport All y Play otra vez.
- **Todo rosa / magenta** → el proyecto debe ser **Built-in Render Pipeline** (el de un proyecto 3D normal, no URP ni HDRP).
- **Teclas/touch no responden** → Edit → Project Settings → Player → *Active Input Handling* = **Both**.
- **Se ve muy rápido o lento** → los números están al inicio de `PlayerController.cs` (velocidades, salto, gravedad) y `HomelanderAnimator.cs` (velocidad de los clips).

## Texto chiquito de abajo (depuración)

Abajo a la izquierda sale una línea con: tipo de entrada, dedos tocando, joystick, si está en el suelo, la animación actual y cuántos huesos encontró.
Si algo se ve mal, mándame una captura con esa línea visible.

## Dónde cambiar cosas

| Qué | Archivo |
|---|---|
| Velocidades, salto, golpes | `PlayerController.cs` |
| Qué clip se reproduce en cada momento | `HomelanderAnimator.cs` |
| Muñecos (cantidad, posición, fuerza del golpe) | `GameRoot.cs` (`BuildDummies`) y `Dummy.cs` |
| Cámara | `ThirdPersonCamera.cs` |
| Botones táctiles | `InputHub.cs` |

> Esta versión no se pudo probar dentro del editor de Unity (solo revisé el código y las animaciones por separado), así que puede haber algún detalle que ajustar en la primera prueba.
