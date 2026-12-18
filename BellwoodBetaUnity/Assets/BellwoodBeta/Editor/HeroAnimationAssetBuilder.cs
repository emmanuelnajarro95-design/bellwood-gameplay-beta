#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class HeroAnimationAssetBuilder
{
    private const string Folder = "Assets/BellwoodBeta/Animations";

    public static void Configure(GameObject hero)
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/BellwoodBeta", "Animations");

        Animation animation = hero.GetComponent<Animation>();
        if (animation == null) animation = hero.AddComponent<Animation>();
        animation.playAutomatically = true;
        animation.animatePhysics = false;

        Add(animation, Create("Idle", true,
            Track("BodyPivot", "localPosition.y", Key(0f, 0.99f), Key(0.3f, 1.005f), Key(0.6f, 0.99f), Key(0.9f, 1.005f), Key(1.2f, 0.99f)),
            Track("BodyPivot/Head", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.6f, 1.5f), Key(1.2f, 0f))));

        Add(animation, Create("Walk", true,
            Track("BodyPivot/LeftLegPivot", "localEulerAnglesRaw.x", Key(0f, -27f), Key(0.2375f, 0f), Key(0.475f, 27f), Key(0.7125f, 0f), Key(0.95f, -27f)),
            Track("BodyPivot/RightLegPivot", "localEulerAnglesRaw.x", Key(0f, 27f), Key(0.2375f, 0f), Key(0.475f, -27f), Key(0.7125f, 0f), Key(0.95f, 27f)),
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, 22f), Key(0.2375f, 0f), Key(0.475f, -22f), Key(0.7125f, 0f), Key(0.95f, 22f)),
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, -22f), Key(0.2375f, 0f), Key(0.475f, 22f), Key(0.7125f, 0f), Key(0.95f, -22f)),
            Track("BodyPivot", "localPosition.y", Key(0f, 0.99f), Key(0.2375f, 1.015f), Key(0.475f, 0.99f), Key(0.7125f, 1.015f), Key(0.95f, 0.99f))));

        Add(animation, Create("Run", true,
            Track("BodyPivot/LeftLegPivot", "localEulerAnglesRaw.x", Key(0f, -43f), Key(0.155f, 0f), Key(0.31f, 43f), Key(0.465f, 0f), Key(0.62f, -43f)),
            Track("BodyPivot/RightLegPivot", "localEulerAnglesRaw.x", Key(0f, 43f), Key(0.155f, 0f), Key(0.31f, -43f), Key(0.465f, 0f), Key(0.62f, 43f)),
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, 34f), Key(0.155f, 0f), Key(0.31f, -34f), Key(0.465f, 0f), Key(0.62f, 34f)),
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, -34f), Key(0.155f, 0f), Key(0.31f, 34f), Key(0.465f, 0f), Key(0.62f, -34f)),
            Track("BodyPivot", "localPosition.y", Key(0f, 0.98f), Key(0.155f, 1.035f), Key(0.31f, 0.98f), Key(0.465f, 1.035f), Key(0.62f, 0.98f))));

        Add(animation, Create("Jump", false,
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, -20f), Key(0.18f, -92f), Key(0.42f, -78f)),
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, -20f), Key(0.18f, -92f), Key(0.42f, -78f)),
            Track("BodyPivot/LeftLegPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.2f, -15f), Key(0.42f, -12f)),
            Track("BodyPivot/RightLegPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.2f, 15f), Key(0.42f, 12f)),
            Track("BodyPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.2f, -8f), Key(0.42f, -5f))));

        Add(animation, Create("Fall", true,
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, -28f), Key(0.35f, -36f), Key(0.7f, -28f)),
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, -28f), Key(0.35f, -36f), Key(0.7f, -28f)),
            Track("BodyPivot/LeftLegPivot", "localEulerAnglesRaw.x", Key(0f, -8f), Key(0.35f, 8f), Key(0.7f, -8f)),
            Track("BodyPivot/RightLegPivot", "localEulerAnglesRaw.x", Key(0f, 8f), Key(0.35f, -8f), Key(0.7f, 8f)),
            Track("BodyPivot", "localEulerAnglesRaw.x", Key(0f, -10f), Key(0.35f, -14f), Key(0.7f, -10f))));

        Add(animation, Create("Land", false,
            Track("BodyPivot", "localPosition.y", Key(0f, 0.99f), Key(0.08f, 0.86f), Key(0.2f, 0.96f), Key(0.32f, 0.99f)),
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, -35f), Key(0.12f, 18f), Key(0.32f, 0f)),
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, -35f), Key(0.12f, 18f), Key(0.32f, 0f)),
            Track("BodyPivot/LeftLegPivot", "localEulerAnglesRaw.x", Key(0f, 20f), Key(0.16f, -8f), Key(0.32f, 0f)),
            Track("BodyPivot/RightLegPivot", "localEulerAnglesRaw.x", Key(0f, 20f), Key(0.16f, -8f), Key(0.32f, 0f))));

        Add(animation, Create("Omnitrix", false,
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.22f, -64f), Key(0.58f, -64f), Key(0.78f, 0f)),
            Track("BodyPivot/LeftArmPivot/LeftForearm", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.22f, -48f), Key(0.58f, -48f), Key(0.78f, 0f)),
            Track("BodyPivot/Head", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.3f, 12f), Key(0.58f, 12f), Key(0.78f, 0f))));

        Add(animation, Create("Punch", false,
            Track("BodyPivot/RightArmPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.10f, -82f), Key(0.22f, -24f), Key(0.42f, 0f)),
            Track("BodyPivot/RightArmPivot/RightForearm", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.10f, -22f), Key(0.22f, -8f), Key(0.42f, 0f)),
            Track("BodyPivot", "localEulerAnglesRaw.y", Key(0f, 0f), Key(0.10f, -9f), Key(0.22f, 5f), Key(0.42f, 0f)),
            Track("BodyPivot/LeftArmPivot", "localEulerAnglesRaw.x", Key(0f, 0f), Key(0.10f, 12f), Key(0.22f, 0f), Key(0.42f, 0f))));

        animation.clip = animation.GetClip("Idle");
        animation.Play("Idle");
        EditorUtility.SetDirty(hero);
        AssetDatabase.SaveAssets();
    }

    private static void Add(Animation animation, AnimationClip clip)
    {
        string path = Folder + "/" + clip.name + ".anim";
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        animation.AddClip(clip, clip.name);
    }

    private static AnimationClip Create(string name, bool loop, params CurveTrack[] tracks)
    {
        AnimationClip clip = new AnimationClip { name = name, frameRate = 30f, legacy = true, wrapMode = loop ? WrapMode.Loop : WrapMode.Once };
        foreach (CurveTrack track in tracks)
            clip.SetCurve(track.path, typeof(Transform), track.property, new AnimationCurve(track.keys));
        clip.EnsureQuaternionContinuity();
        return clip;
    }

    private static CurveTrack Track(string path, string property, params Keyframe[] keys) => new CurveTrack(path, property, keys);
    private static Keyframe Key(float time, float value) => new Keyframe(time, value);

    private sealed class CurveTrack
    {
        public readonly string path;
        public readonly string property;
        public readonly Keyframe[] keys;
        public CurveTrack(string path, string property, Keyframe[] keys)
        {
            this.path = path;
            this.property = property;
            this.keys = keys;
        }
    }
}
#endif