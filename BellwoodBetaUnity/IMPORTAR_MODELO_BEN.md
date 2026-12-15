# Sustituir el avatar provisional por un modelo 3D humanoide

1. Copia el FBX y sus texturas a Assets/BellwoodBeta/Characters/Ben/.
2. En Unity, selecciona el FBX, abre Rig y elige Animation Type: Humanoid.
3. Pulsa Apply y comprueba que Unity reconoce el Avatar.
4. Crea un prefab del modelo y colócalo como hijo del objeto Player - Ben placeholder.
5. Desactiva el avatar provisional generado por ProceduralHeroBuilder, pero conserva en la raíz CharacterController, ThirdPersonController y el seguimiento de cámara.
6. Ajusta la altura y el centro del CharacterController al cuerpo del nuevo modelo.
7. Usa un Animator Controller con clips Humanoid compatibles con el Avatar importado.

## Importante sobre los clips actuales

HeroAnimationAssetBuilder.cs genera siete clips Legacy (Idle, Walk, Run, Jump, Fall, Land y Omnitrix) sobre los pivotes del avatar provisional. No son clips Humanoid y no se retargetean automáticamente al FBX final. Para el modelo definitivo deben importarse animaciones compatibles y conectarse mediante Animator.