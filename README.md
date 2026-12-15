# Bellwood Gameplay Beta — Unity Android

Repositorio privado de preparación para el prototipo Bellwood en Unity 2022.3.62f1.

## Paquete local verificado

Existe un paquete ZIP de proyecto Unity (`Bellwood_Gameplay_Beta_Unity_AndroidReady.zip`) con 26 entradas: scripts de movimiento en tercera persona, cámara, controles táctiles, animación procedural provisional, generador de escena y método de compilación Android. El ZIP pasa la comprobación de integridad y su `Packages/manifest.json` es JSON válido.

## Estado real

- El paquete contiene un avatar humanoide provisional; no incluye un modelo final de Ben Tennyson.
- La escena de prueba se genera desde el Editor al abrir el proyecto; no se ha ejecutado Unity Editor en este entorno.
- No se ha verificado compilación C#, Play Mode, controles en dispositivo ni rendimiento en Redmi A5.
- No existe un APK compilado.
- El ZIP no contiene el workflow de GitHub Actions que se menciona en parte de la documentación del paquete; no debe asumirse que ese workflow ya está configurado.
- El código fuente del paquete todavía no está subido a este repositorio.

## Próximo paso

Añadir el proyecto Unity completo al repositorio y conectar el repositorio a Unity Build Automation. Antes de iniciar una compilación Android, revisar cuotas y cualquier posible cargo de Unity DevOps. No activar servicios de pago ni introducir credenciales en archivos versionados.
