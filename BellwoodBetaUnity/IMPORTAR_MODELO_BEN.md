# Importar el modelo de Ben cuando tengamos el FBX

El prototipo ya es jugable con un avatar provisional. Para sustituirlo por Ben:

1. Descarga el archivo FBX del creador desde Sketchfab y conserva el archivo de licencia/atribución.
2. Copia el FBX y todas sus texturas PNG a `Assets/BellwoodBeta/Characters/Ben/`.
3. En Unity, selecciona el FBX y abre la pestaña Rig.
4. Prueba `Animation Type: Humanoid`, pulsa Apply y comprueba que Unity reconoce el Avatar. Si falla, usa Generic y ajusta el controlador al esqueleto.
5. Crea un prefab del modelo y colócalo como hijo del objeto `Player - Ben placeholder`.
6. Desactiva o elimina el objeto visual provisional, pero conserva en la raíz `CharacterController` y `ThirdPersonController`.
7. Ajusta el `CharacterController` para que coincida con la altura del modelo.
8. Añade los clips de Idle, Walk, Run, Jump, Fall, Land y Wrist/Omnitrix Activation a un Animator Controller.
9. Ajusta las transiciones y el Avatar Mask si hace falta. Prueba el movimiento y corrige la orientación del modelo (algunos FBX miran hacia +Z y otros hacia -Z).

La beta no incluye esos clips externos todavía. Las animaciones actuales del personaje provisional se calculan mediante transforms en `HeroAnimationController.cs`.
