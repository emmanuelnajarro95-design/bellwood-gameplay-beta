using UnityEngine;

public static class ProceduralHeroBuilder
{
    public static HeroAnimationController Build(Transform root)
    {
        Material skin = MakeMaterial("Skin", new Color(0.78f, 0.55f, 0.39f));
        Material hair = MakeMaterial("Hair", new Color(0.18f, 0.11f, 0.07f));
        Material black = MakeMaterial("Dark fabric", new Color(0.045f, 0.055f, 0.065f));
        Material green = MakeMaterial("Jacket green", new Color(0.08f, 0.43f, 0.16f));
        Material pants = MakeMaterial("Pants", new Color(0.10f, 0.13f, 0.17f));
        Material white = MakeMaterial("Sneaker white", new Color(0.84f, 0.88f, 0.86f));
        Material omnitrix = MakeMaterial("Omnitrix green", new Color(0.05f, 0.95f, 0.25f), true);

        Transform body = MakeGroup("BodyPivot", root, new Vector3(0f, 0.99f, 0f));
        CreatePart("Torso", body, PrimitiveType.Capsule, new Vector3(0f, 0.02f, 0f), new Vector3(0.58f, 0.52f, 0.30f), green, false);
        CreatePart("Inner shirt", body, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.158f), new Vector3(0.23f, 0.55f, 0.035f), black, false);
        CreatePart("Belt", body, PrimitiveType.Cube, new Vector3(0f, -0.36f, 0f), new Vector3(0.48f, 0.09f, 0.29f), black, false);

        Transform head = MakeGroup("Head", body, new Vector3(0f, 0.67f, 0f));
        CreatePart("Face", head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.37f, 0.29f), skin, false);
        CreatePart("Hair cap", head, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f), new Vector3(0.32f, 0.22f, 0.31f), hair, false);
        CreatePart("Hair fringe", head, PrimitiveType.Cube, new Vector3(0f, 0.10f, 0.23f), new Vector3(0.28f, 0.10f, 0.10f), hair, false);
        CreatePart("Left eye", head, PrimitiveType.Sphere, new Vector3(-0.075f, 0.015f, 0.255f), new Vector3(0.045f, 0.035f, 0.018f), black, false);
        CreatePart("Right eye", head, PrimitiveType.Sphere, new Vector3(0.075f, 0.015f, 0.255f), new Vector3(0.045f, 0.035f, 0.018f), black, false);

        Transform leftArm = MakeGroup("LeftArmPivot", body, new Vector3(-0.37f, 0.37f, 0f));
        CreatePart("Left upper arm", leftArm, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.28f, 0.15f), green, false);
        Transform leftForearm = MakeGroup("LeftForearm", leftArm, new Vector3(0f, -0.40f, 0f));
        CreatePart("Left forearm", leftForearm, PrimitiveType.Capsule, new Vector3(0f, -0.18f, 0f), new Vector3(0.12f, 0.25f, 0.12f), skin, false);
        CreatePart("Left hand", leftForearm, PrimitiveType.Sphere, new Vector3(0f, -0.39f, 0f), new Vector3(0.14f, 0.13f, 0.12f), skin, false);
        CreatePart("Omnitrix strap", leftForearm, PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.17f, 0.11f, 0.15f), black, false);
        CreatePart("Omnitrix face", leftForearm, PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0.085f), new Vector3(0.085f, 0.025f, 0.085f), omnitrix, false);

        Transform rightArm = MakeGroup("RightArmPivot", body, new Vector3(0.37f, 0.37f, 0f));
        CreatePart("Right upper arm", rightArm, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.28f, 0.15f), green, false);
        Transform rightForearm = MakeGroup("RightForearm", rightArm, new Vector3(0f, -0.40f, 0f));
        CreatePart("Right forearm", rightForearm, PrimitiveType.Capsule, new Vector3(0f, -0.18f, 0f), new Vector3(0.12f, 0.25f, 0.12f), skin, false);
        CreatePart("Right hand", rightForearm, PrimitiveType.Sphere, new Vector3(0f, -0.39f, 0f), new Vector3(0.14f, 0.13f, 0.12f), skin, false);

        Transform leftLeg = MakeGroup("LeftLegPivot", body, new Vector3(-0.16f, -0.05f, 0f));
        CreatePart("Left thigh", leftLeg, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.24f, 0.17f), pants, false);
        CreatePart("Left lower leg", leftLeg, PrimitiveType.Capsule, new Vector3(0f, -0.62f, 0f), new Vector3(0.13f, 0.30f, 0.13f), pants, false);
        CreatePart("Left shoe", leftLeg, PrimitiveType.Cube, new Vector3(0f, -0.95f, 0.08f), new Vector3(0.25f, 0.13f, 0.39f), white, false);

        Transform rightLeg = MakeGroup("RightLegPivot", body, new Vector3(0.16f, -0.05f, 0f));
        CreatePart("Right thigh", rightLeg, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.24f, 0.17f), pants, false);
        CreatePart("Right lower leg", rightLeg, PrimitiveType.Capsule, new Vector3(0f, -0.62f, 0f), new Vector3(0.13f, 0.30f, 0.13f), pants, false);
        CreatePart("Right shoe", rightLeg, PrimitiveType.Cube, new Vector3(0f, -0.95f, 0.08f), new Vector3(0.25f, 0.13f, 0.39f), white, false);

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

    private static GameObject CreatePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, bool collider)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        Renderer r = part.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        Collider c = part.GetComponent<Collider>();
        if (c != null)
        {
            if (collider) c.enabled = true;
            else
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
        }
        return part;
    }

    private static Material MakeMaterial(string name, Color color, bool emission = false)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_Color")) mat.color = color;
        if (emission && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.6f);
        }
        return mat;
    }
}
