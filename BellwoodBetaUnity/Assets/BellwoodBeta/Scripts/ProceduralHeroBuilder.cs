using UnityEngine;

/// <summary>
/// Builds the temporary GALVAN human player when no imported humanoid FBX is present.
/// Uses smooth primitive meshes and a named bone-like hierarchy so the animation clips
/// in HeroAnimationAssetBuilder can drive the limbs.
/// </summary>
public static class ProceduralHeroBuilder
{
    public static HeroAnimationController Build(Transform root)
    {
        Material skin = MakeMaterial("GALVAN - warm skin", new Color(0.72f, 0.47f, 0.32f));
        Material hair = MakeMaterial("GALVAN - dark hair", new Color(0.075f, 0.045f, 0.035f));
        Material jacket = MakeMaterial("GALVAN - green jacket", new Color(0.055f, 0.31f, 0.12f));
        Material jacketLight = MakeMaterial("GALVAN - jacket panels", new Color(0.10f, 0.43f, 0.18f));
        Material shirt = MakeMaterial("GALVAN - black shirt", new Color(0.025f, 0.035f, 0.04f));
        Material pants = MakeMaterial("GALVAN - charcoal trousers", new Color(0.075f, 0.09f, 0.12f));
        Material shoe = MakeMaterial("GALVAN - trainers", new Color(0.82f, 0.85f, 0.82f));
        Material sole = MakeMaterial("GALVAN - shoe soles", new Color(0.12f, 0.13f, 0.14f));
        Material white = MakeMaterial("GALVAN - eyes", new Color(0.93f, 0.91f, 0.84f));
        Material iris = MakeMaterial("GALVAN - irises", new Color(0.20f, 0.34f, 0.20f));
        Material dark = MakeMaterial("GALVAN - details", new Color(0.025f, 0.025f, 0.03f));
        Material omnitrix = MakeMaterial("GALVAN - Omnitrix", new Color(0.05f, 0.95f, 0.20f), true);

        Transform body = MakeGroup("BodyPivot", root, new Vector3(0f, 0.99f, 0f));
        CreatePart("Torso", body, PrimitiveType.Capsule, new Vector3(0f, 0.02f, 0f), new Vector3(0.57f, 0.48f, 0.30f), jacket);
        CreatePart("Inner shirt", body, PrimitiveType.Capsule, new Vector3(0f, -0.01f, 0.125f), new Vector3(0.25f, 0.40f, 0.12f), shirt);
        CreatePart("Jacket left panel", body, PrimitiveType.Sphere, new Vector3(-0.16f, 0.06f, 0.16f), new Vector3(0.16f, 0.35f, 0.045f), jacketLight);
        CreatePart("Jacket right panel", body, PrimitiveType.Sphere, new Vector3(0.16f, 0.06f, 0.16f), new Vector3(0.16f, 0.35f, 0.045f), jacketLight);
        CreatePart("Waist", body, PrimitiveType.Capsule, new Vector3(0f, -0.39f, 0f), new Vector3(0.39f, 0.16f, 0.25f), pants);
        CreatePart("Belt buckle", body, PrimitiveType.Cube, new Vector3(0f, -0.37f, 0.258f), new Vector3(0.10f, 0.075f, 0.025f), omnitrix);

        Transform neck = MakeGroup("Neck", body, new Vector3(0f, 0.43f, 0f));
        CreatePart("Neck", neck, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.13f, 0.16f, 0.13f), skin);

        Transform head = MakeGroup("Head", body, new Vector3(0f, 0.68f, 0f));
        CreatePart("Face", head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.37f, 0.285f), skin);
        CreatePart("Hair cap", head, PrimitiveType.Sphere, new Vector3(0f, 0.145f, -0.005f), new Vector3(0.315f, 0.205f, 0.30f), hair);
        CreatePart("Hair fringe", head, PrimitiveType.Sphere, new Vector3(0f, 0.105f, 0.205f), new Vector3(0.235f, 0.095f, 0.105f), hair);
        CreatePart("Left side hair", head, PrimitiveType.Sphere, new Vector3(-0.265f, 0.015f, -0.005f), new Vector3(0.075f, 0.18f, 0.18f), hair);
        CreatePart("Right side hair", head, PrimitiveType.Sphere, new Vector3(0.265f, 0.015f, -0.005f), new Vector3(0.075f, 0.18f, 0.18f), hair);
        CreatePart("Left ear", head, PrimitiveType.Sphere, new Vector3(-0.292f, -0.035f, 0f), new Vector3(0.065f, 0.09f, 0.075f), skin);
        CreatePart("Right ear", head, PrimitiveType.Sphere, new Vector3(0.292f, -0.035f, 0f), new Vector3(0.065f, 0.09f, 0.075f), skin);
        CreatePart("Left eye white", head, PrimitiveType.Sphere, new Vector3(-0.078f, 0.018f, 0.249f), new Vector3(0.066f, 0.043f, 0.025f), white);
        CreatePart("Right eye white", head, PrimitiveType.Sphere, new Vector3(0.078f, 0.018f, 0.249f), new Vector3(0.066f, 0.043f, 0.025f), white);
        CreatePart("Left iris", head, PrimitiveType.Sphere, new Vector3(-0.073f, 0.015f, 0.272f), new Vector3(0.025f, 0.031f, 0.012f), iris);
        CreatePart("Right iris", head, PrimitiveType.Sphere, new Vector3(0.083f, 0.015f, 0.272f), new Vector3(0.025f, 0.031f, 0.012f), iris);
        CreatePart("Left pupil", head, PrimitiveType.Sphere, new Vector3(-0.073f, 0.015f, 0.282f), new Vector3(0.012f, 0.020f, 0.008f), dark);
        CreatePart("Right pupil", head, PrimitiveType.Sphere, new Vector3(0.083f, 0.015f, 0.282f), new Vector3(0.012f, 0.020f, 0.008f), dark);
        CreatePart("Nose", head, PrimitiveType.Sphere, new Vector3(0f, -0.055f, 0.265f), new Vector3(0.045f, 0.065f, 0.045f), skin);
        CreatePart("Mouth", head, PrimitiveType.Sphere, new Vector3(0f, -0.145f, 0.248f), new Vector3(0.075f, 0.018f, 0.012f), dark);

        Transform leftArm = MakeGroup("LeftArmPivot", body, new Vector3(-0.36f, 0.34f, 0f));
        CreatePart("Left shoulder", leftArm, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.19f, 0.20f, 0.19f), jacket);
        CreatePart("Left upper arm", leftArm, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.145f, 0.27f, 0.145f), jacket);
        Transform leftForearm = MakeGroup("LeftForearm", leftArm, new Vector3(0f, -0.40f, 0f));
        CreatePart("Left forearm", leftForearm, PrimitiveType.Capsule, new Vector3(0f, -0.17f, 0f), new Vector3(0.12f, 0.23f, 0.12f), skin);
        CreatePart("Left hand", leftForearm, PrimitiveType.Sphere, new Vector3(0f, -0.36f, 0.015f), new Vector3(0.13f, 0.14f, 0.11f), skin);
        CreatePart("Omnitrix strap", leftForearm, PrimitiveType.Cube, new Vector3(0f, -0.055f, 0f), new Vector3(0.17f, 0.105f, 0.15f), dark);
        CreatePart("Omnitrix dial", leftForearm, PrimitiveType.Cylinder, new Vector3(0f, -0.055f, 0.082f), new Vector3(0.082f, 0.024f, 0.082f), omnitrix);

        Transform rightArm = MakeGroup("RightArmPivot", body, new Vector3(0.36f, 0.34f, 0f));
        CreatePart("Right shoulder", rightArm, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.19f, 0.20f, 0.19f), jacket);
        CreatePart("Right upper arm", rightArm, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.145f, 0.27f, 0.145f), jacket);
        Transform rightForearm = MakeGroup("RightForearm", rightArm, new Vector3(0f, -0.40f, 0f));
        CreatePart("Right forearm", rightForearm, PrimitiveType.Capsule, new Vector3(0f, -0.17f, 0f), new Vector3(0.12f, 0.23f, 0.12f), skin);
        CreatePart("Right hand", rightForearm, PrimitiveType.Sphere, new Vector3(0f, -0.36f, 0.015f), new Vector3(0.13f, 0.14f, 0.11f), skin);

        Transform leftLeg = MakeGroup("LeftLegPivot", body, new Vector3(-0.16f, -0.43f, 0f));
        CreatePart("Left thigh", leftLeg, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.25f, 0.17f), pants);
        CreatePart("Left knee", leftLeg, PrimitiveType.Sphere, new Vector3(0f, -0.46f, 0.015f), new Vector3(0.145f, 0.14f, 0.15f), pants);
        CreatePart("Left lower leg", leftLeg, PrimitiveType.Capsule, new Vector3(0f, -0.68f, 0f), new Vector3(0.13f, 0.28f, 0.13f), pants);
        CreatePart("Left trainer", leftLeg, PrimitiveType.Sphere, new Vector3(0f, -0.94f, 0.085f), new Vector3(0.15f, 0.105f, 0.235f), shoe);
        CreatePart("Left sole", leftLeg, PrimitiveType.Capsule, new Vector3(0f, -0.99f, 0.085f), new Vector3(0.15f, 0.035f, 0.23f), sole);

        Transform rightLeg = MakeGroup("RightLegPivot", body, new Vector3(0.16f, -0.43f, 0f));
        CreatePart("Right thigh", rightLeg, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.25f, 0.17f), pants);
        CreatePart("Right knee", rightLeg, PrimitiveType.Sphere, new Vector3(0f, -0.46f, 0.015f), new Vector3(0.145f, 0.14f, 0.15f), pants);
        CreatePart("Right lower leg", rightLeg, PrimitiveType.Capsule, new Vector3(0f, -0.68f, 0f), new Vector3(0.13f, 0.28f, 0.13f), pants);
        CreatePart("Right trainer", rightLeg, PrimitiveType.Sphere, new Vector3(0f, -0.94f, 0.085f), new Vector3(0.15f, 0.105f, 0.235f), shoe);
        CreatePart("Right sole", rightLeg, PrimitiveType.Capsule, new Vector3(0f, -0.99f, 0.085f), new Vector3(0.15f, 0.035f, 0.23f), sole);

        HeroAnimationController anim = root.gameObject.AddComponent<HeroAnimationController>();
        anim.body = body;
        anim.head = head;
        anim.leftArm = leftArm;
        anim.rightArm = rightArm;
        anim.leftForearm = leftForearm;
        anim.rightForearm = rightForearm;
        anim.leftLeg = leftLeg;
        anim.rightLeg = rightLeg;
        return anim;
    }

    private static Transform MakeGroup(string name, Transform parent, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static GameObject CreatePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = mat;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            if (Application.isPlaying) Object.Destroy(collider);
            else Object.DestroyImmediate(collider);
        }
        return part;
    }

    private static Material MakeMaterial(string name, Color color, bool emission = false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.color = color;
        if (emission && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.8f);
        }
        return material;
    }
}