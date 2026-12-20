using System.Collections.Generic;
using UnityEngine;

/// Acceso a los huesos de Ben y conversion de ejes (glTF -> Unity).
/// glTFast invierte el eje X al importar (glTF es mano derecha, Unity mano izquierda), asi que
/// el lado IZQUIERDO de Ben queda en -X. Esto se detecta solo, midiendo los huesos del brazo.
public class BenRig
{
    public GameObject model;
    public Transform pivot;
    public Animation anim;
    public SkinnedMeshRenderer faceSmr;
    public bool flipX = true;

    readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();

    public static BenRig Build(GameObject modelInstance, Transform pivot)
    {
        BenRig r = new BenRig();
        r.model = modelInstance;
        r.pivot = pivot;
        foreach (Transform t in modelInstance.GetComponentsInChildren<Transform>(true))
            r.bones[t.name] = t;

        r.anim = modelInstance.GetComponentInChildren<Animation>(true);

        foreach (SkinnedMeshRenderer s in modelInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            s.updateWhenOffscreen = true;
            if (s.sharedMesh != null && s.sharedMesh.blendShapeCount > 0 && r.faceSmr == null)
                r.faceSmr = s;
        }

        Transform la = r.B("LeftArm");
        Transform ra = r.B("RightArm");
        if (la != null && ra != null)
        {
            Vector3 d = modelInstance.transform.InverseTransformPoint(la.position)
                      - modelInstance.transform.InverseTransformPoint(ra.position);
            r.flipX = d.x < 0f;
        }

        Transform foot = r.B("LeftFoot");
        Transform toe = r.B("LeftToeBase");
        if (foot != null && toe != null)
        {
            Vector3 f = pivot.InverseTransformDirection(toe.position - foot.position);
            if (f.z < -0.01f)
            {
                // el modelo mira hacia atras: lo giramos 180 grados
                modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelInstance.transform.localRotation;
                Debug.LogWarning("[Ben10] El modelo miraba hacia -Z, se giro 180 grados.");
            }
        }
        return r;
    }

    /// Hueso por nombre Mixamo (sin prefijo): "Hips", "LeftForeArm", ...
    public Transform B(string name)
    {
        Transform t;
        if (bones.TryGetValue("mixamorig_" + name, out t)) return t;
        if (bones.TryGetValue("mixamorig:" + name, out t)) return t;
        if (bones.TryGetValue(name, out t)) return t;
        return null;
    }

    /// Vector medido en espacio glTF -> espacio Unity del modelo.
    public Vector3 V(float x, float y, float z)
    {
        return new Vector3(flipX ? -x : x, y, z);
    }

    public Vector3 V(Vector3 v)
    {
        return V(v.x, v.y, v.z);
    }

    /// Rotacion pequeña en los ejes "de Ben":
    /// pitchDown = inclinar hacia adelante/abajo, yawLeft = girar hacia SU izquierda, rollLeftUp = subir su lado izquierdo.
    public Quaternion D(float pitchDown, float yawLeft, float rollLeftUp)
    {
        if (flipX) return Quaternion.Euler(pitchDown, -yawLeft, -rollLeftUp);
        return Quaternion.Euler(pitchDown, yawLeft, rollLeftUp);
    }

    /// Aplica una rotacion extra encima de lo que dejo la animacion.
    public static void Add(Transform bone, Quaternion delta)
    {
        if (bone != null) bone.localRotation = bone.localRotation * delta;
    }
}
