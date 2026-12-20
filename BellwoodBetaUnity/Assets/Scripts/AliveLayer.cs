using System.Collections.Generic;
using UnityEngine;

/// Capa de "vida" encima de las animaciones (se aplica en LateUpdate, despues del Animation):
///  - respiracion y balanceo del torso, hombros, brazos casi quietos pero vivos
///  - la cabeza sigue a la camara cuando esta de frente, ojos con movimientos rapidos (sacadas)
///  - parpadeo, cejas, sonrisa y boca con "ruido" suave, y expresiones (CARA, golpe, salto)
///  - inclinacion del cuerpo por aceleracion al correr y frenar
[DefaultExecutionOrder(50)]
public class AliveLayer : MonoBehaviour
{
    public enum Mood { Neutral, Happy, Surprised, Angry, Wink, Effort }

    public PlayerController player;
    public BenRig rig;
    public Transform camTransform;

    [Range(0f, 1f)] public float Weight = 1f;   // BenAnimator lo baja durante los gestos largos
    public float EyesDown;                       // 0..1 mira hacia abajo (revisando el reloj)

    Transform spine, spine1, spine2, neck, head, lShoulder, rShoulder, lArm, rArm, lFore, rFore, lHand, rHand;
    SkinnedMeshRenderer face;
    readonly Dictionary<string, int> idx = new Dictionary<string, int>();
    float[] target, cur;

    float headYaw, headPitch;
    float leanP, leanR;
    float blinkT = 2f, blinkPhase = -1f;
    bool doubleBlink;
    float gazeT, gx, gy, gxs, gys;
    Mood mood = Mood.Neutral;
    float moodTimer, moodAmt;
    int nextCara;

    static readonly string[] FACE_ORDER = {
        "blink_l", "blink_r", "wide_l", "wide_r", "squint_l", "squint_r", "lid_down_l", "lid_down_r",
        "brow_up_l", "brow_up_r", "brow_down_l", "brow_down_r", "brow_squeeze_l", "brow_squeeze_r",
        "glabella_up", "glabella_down", "jaw_open", "jaw_left", "jaw_right", "smile_l", "smile_r",
        "frown_l", "frown_r", "lip_wide_l", "lip_wide_r", "upper_lip_up_l", "upper_lip_up_r",
        "lower_lip_down_l", "lower_lip_down_r", "cheek_up_l", "cheek_up_r", "nose_wrinkle",
        "phoneme_oo", "phoneme_fv", "phoneme_mbp", "phoneme_ch", "look_up", "look_down", "look_left", "look_right" };

    public void Setup(BenRig r)
    {
        rig = r;
        spine = r.B("Spine"); spine1 = r.B("Spine1"); spine2 = r.B("Spine2");
        neck = r.B("Neck"); head = r.B("Head");
        lShoulder = r.B("LeftShoulder"); rShoulder = r.B("RightShoulder");
        lArm = r.B("LeftArm"); rArm = r.B("RightArm");
        lFore = r.B("LeftForeArm"); rFore = r.B("RightForeArm");
        lHand = r.B("LeftHand"); rHand = r.B("RightHand");
        face = r.faceSmr;
        if (face != null && face.sharedMesh != null)
        {
            Mesh m = face.sharedMesh;
            int n = m.blendShapeCount;
            for (int i = 0; i < n; i++) idx[m.GetBlendShapeName(i)] = i;
            // si glTFast no puso los nombres ("target_0"...), usamos el orden conocido
            if (!idx.ContainsKey("blink_l") && n == FACE_ORDER.Length)
            {
                idx.Clear();
                for (int i = 0; i < n; i++) idx[FACE_ORDER[i]] = i;
            }
            target = new float[n]; cur = new float[n];
        }
        blinkT = Random.Range(1.5f, 3.5f);
        if (Camera.main != null) camTransform = Camera.main.transform;
    }

    public void SetMood(Mood m, float seconds)
    {
        mood = m; moodTimer = seconds;
    }

    /// Boton CARA: cicla entre sonrisa, sorpresa, enojo y guiño.
    public void NextExpression()
    {
        Mood[] order = { Mood.Happy, Mood.Surprised, Mood.Angry, Mood.Wink };
        SetMood(order[nextCara % order.Length], 2.2f);
        nextCara++;
    }

    void T(string name, float v)
    {
        int i;
        if (target != null && idx.TryGetValue(name, out i)) target[i] = Mathf.Max(target[i], Mathf.Clamp01(v));
    }

    void LateUpdate()
    {
        if (rig == null || player == null) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        float w = Weight;
        float still = 1f - Mathf.Clamp01(player.HSpeed / 1.4f);
        bool air = !player.Grounded && player.AirTime > 0.1f;

        // ---------- respiracion / balanceo ----------
        float br = Mathf.Sin(t * 1.75f);
        float n1 = (Mathf.PerlinNoise(t * 0.31f, 1.7f) - 0.5f) * 2f;
        float n2 = (Mathf.PerlinNoise(t * 0.27f, 8.3f) - 0.5f) * 2f;
        float n3 = (Mathf.PerlinNoise(t * 0.45f, 4.1f) - 0.5f) * 2f;

        // inclinacion por aceleracion
        Vector3 la = player.visual != null ? player.visual.InverseTransformDirection(player.Accel) : Vector3.zero;
        float wantP = Mathf.Clamp(la.z * 0.30f, -4f, 6f);
        float wantR = Mathf.Clamp(-la.x * 0.25f, -4f, 4f);
        leanP = Mathf.Lerp(leanP, wantP, 1f - Mathf.Exp(-9f * dt));
        leanR = Mathf.Lerp(leanR, wantR, 1f - Mathf.Exp(-9f * dt));
        float lw = Mathf.Lerp(1f, 0.6f, Weight < 0.5f ? 1f : 0f);

        BenRig.Add(spine, rig.D(leanP * 0.4f * lw, 0f, leanR * 0.4f * lw));
        BenRig.Add(spine1, rig.D(br * 0.55f * w + leanP * 0.3f * lw, n1 * 1.2f * w * still, n2 * 1.0f * w * still + leanR * 0.3f * lw));
        BenRig.Add(spine2, rig.D(br * 0.75f * w + leanP * 0.3f * lw, n1 * 1.5f * w * still, n3 * 0.8f * w * still));

        // hombros (suben al respirar)
        float sh = (br * 0.5f + 0.5f) * 1.6f * w;
        BenRig.Add(lShoulder, rig.D(0f, 0f, sh));
        BenRig.Add(rShoulder, rig.D(0f, 0f, -sh));

        // brazos: casi quietos pero con vida
        float am = still * w;
        BenRig.Add(lArm, rig.D(n1 * 1.8f * am + br * 0.5f * am, n2 * 1.2f * am, n3 * 1.0f * am));
        BenRig.Add(rArm, rig.D(-n2 * 1.8f * am + br * 0.5f * am, -n3 * 1.2f * am, -n1 * 1.0f * am));
        BenRig.Add(lFore, rig.D(n3 * 2.2f * am, 0f, 0f));
        BenRig.Add(rFore, rig.D(n2 * 2.2f * am, 0f, 0f));
        BenRig.Add(lHand, rig.D(n2 * 3f * am, n1 * 2f * am, n3 * 3f * am));
        BenRig.Add(rHand, rig.D(n1 * 3f * am, n3 * 2f * am, n2 * 3f * am));

        // ---------- cabeza: sigue a la camara si esta de frente ----------
        float wantYaw = 0f, wantPitch = 0f;
        if (head != null && camTransform != null && player.visual != null)
        {
            Vector3 toCam = camTransform.position - head.position;
            Vector3 loc = player.visual.InverseTransformDirection(toCam);
            float ang = Mathf.Atan2(loc.x, loc.z) * Mathf.Rad2Deg;           // + = hacia +X del visual
            float amount = Mathf.Clamp01((115f - Mathf.Abs(ang)) / 35f);   // solo si la camara esta delante / al lado
            float horiz = new Vector2(loc.x, loc.z).magnitude;
            float pit = Mathf.Atan2(-loc.y, horiz) * Mathf.Rad2Deg;         // + = mirar abajo
            float leftSign = rig.flipX ? -1f : 1f;                           // izquierda de Ben en el espacio del visual
            wantYaw = Mathf.Clamp(ang * leftSign, -55f, 55f) * amount;
            wantPitch = Mathf.Clamp(pit, -20f, 20f) * amount;
        }
        float hw = Mathf.Lerp(0.25f, 1f, Weight);
        if (player.Attacking || air) hw *= 0.2f;
        headYaw = Mathf.Lerp(headYaw, wantYaw * hw, 1f - Mathf.Exp(-4.5f * dt));
        headPitch = Mathf.Lerp(headPitch, wantPitch * hw, 1f - Mathf.Exp(-4.5f * dt));
        // el movimiento propio del cuello (muy pequeño) tambien da vida
        float nodP = n2 * 2.0f * w * still + br * 0.4f * w;
        float nodY = n1 * 3.0f * w * still;
        BenRig.Add(neck, rig.D(headPitch * 0.35f + nodP * 0.4f, headYaw * 0.35f + nodY * 0.4f, n3 * 1.0f * w * still));
        BenRig.Add(head, rig.D(headPitch * 0.65f + nodP * 0.6f, headYaw * 0.65f + nodY * 0.6f, n3 * 1.5f * w * still));

        if (face != null && target != null) UpdateFace(dt, t, n1, n2, n3, still, air);
    }

    void UpdateFace(float dt, float t, float n1, float n2, float n3, float still, bool air)
    {
        for (int i = 0; i < target.Length; i++) target[i] = 0f;

        // ---------- parpadeo ----------
        blinkT -= dt;
        if (blinkT <= 0f && blinkPhase < 0f)
        {
            blinkPhase = 0f;
            doubleBlink = Random.value < 0.22f;
        }
        if (blinkPhase >= 0f)
        {
            blinkPhase += dt / 0.17f;
            float b = Mathf.Sin(Mathf.Clamp01(blinkPhase) * Mathf.PI);
            if (mood == Mood.Wink && moodTimer > 0f) { T("blink_l", b); }
            else { T("blink_l", b); T("blink_r", b); }
            if (blinkPhase >= 1f)
            {
                blinkPhase = -1f;
                blinkT = doubleBlink ? 0.12f : Random.Range(1.8f, 5f);
                doubleBlink = false;
            }
        }

        // ---------- ojos: sacadas ----------
        gazeT -= dt;
        if (gazeT <= 0f)
        {
            gazeT = Random.Range(0.5f, 2.4f);
            gxs = Random.Range(-0.55f, 0.55f);
            gys = Random.Range(-0.35f, 0.4f);
            if (Random.value < 0.35f) { gxs *= 0.3f; gys *= 0.3f; }
        }
        gx = Mathf.Lerp(gx, gxs, 1f - Mathf.Exp(-22f * dt));
        gy = Mathf.Lerp(gy, gys, 1f - Mathf.Exp(-22f * dt));
        float ex = gx * Weight + Mathf.Clamp(headYaw / 40f, -1f, 1f) * 0.6f;     // + = izquierda de Ben
        float ey = gy * Weight - Mathf.Clamp(headPitch / 30f, -1f, 1f) * 0.4f;
        if (player.Attacking || !player.Grounded) { ex *= 0.2f; ey *= 0.2f; }
        if (ex >= 0f) T("look_left", ex); else T("look_right", -ex);
        if (ey >= 0f) T("look_up", ey); else T("look_down", -ey);
        T("look_down", EyesDown);

        // ---------- cara base ----------
        float run = Mathf.Clamp01((player.HSpeed - 2.5f) / 1.8f);
        T("smile_l", 0.10f + (n1 * 0.5f + 0.5f) * 0.18f);
        T("smile_r", 0.10f + (n2 * 0.5f + 0.5f) * 0.18f);
        T("brow_up_l", Mathf.Max(0f, n2) * 0.22f);
        T("brow_up_r", Mathf.Max(0f, n3) * 0.22f);
        T("jaw_open", 0.04f + Mathf.Max(0f, Mathf.Sin(Time.time * 1.75f)) * 0.04f);

        if (run > 0.01f)
        {
            T("brow_down_l", 0.25f * run); T("brow_down_r", 0.25f * run);
            T("jaw_open", 0.14f * run + Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.08f * run);
            T("squint_l", 0.15f * run); T("squint_r", 0.15f * run);
        }
        if (air)
        {
            T("wide_l", 0.5f); T("wide_r", 0.5f);
            T("brow_up_l", 0.5f); T("brow_up_r", 0.5f);
            T("jaw_open", 0.22f);
        }

        // ---------- humor (CARA / golpe / salto) ----------
        if (moodTimer > 0f) { moodTimer -= dt; moodAmt = Mathf.MoveTowards(moodAmt, 1f, 7f * dt); }
        else moodAmt = Mathf.MoveTowards(moodAmt, 0f, 4f * dt);
        float m = moodAmt;
        if (m > 0.001f)
        {
            switch (mood)
            {
                case Mood.Happy:
                    T("smile_l", m); T("smile_r", m); T("cheek_up_l", m * 0.6f); T("cheek_up_r", m * 0.6f);
                    T("brow_up_l", m * 0.3f); T("brow_up_r", m * 0.3f); T("lip_wide_l", m * 0.4f); T("lip_wide_r", m * 0.4f);
                    break;
                case Mood.Surprised:
                    T("wide_l", m); T("wide_r", m); T("brow_up_l", m); T("brow_up_r", m); T("jaw_open", m * 0.5f);
                    break;
                case Mood.Angry:
                    T("brow_down_l", m); T("brow_down_r", m); T("glabella_down", m); T("frown_l", m * 0.5f); T("frown_r", m * 0.5f);
                    T("squint_l", m * 0.5f); T("squint_r", m * 0.5f); T("upper_lip_up_l", m * 0.4f); T("upper_lip_up_r", m * 0.4f);
                    T("nose_wrinkle", m * 0.4f);
                    break;
                case Mood.Wink:
                    T("blink_l", m); T("smile_r", m * 0.85f); T("cheek_up_l", m * 0.6f); T("cheek_up_r", m * 0.3f);
                    T("brow_down_l", m * 0.3f); T("brow_up_r", m * 0.3f);
                    break;
                case Mood.Effort:
                    T("brow_down_l", m * 0.8f); T("brow_down_r", m * 0.8f); T("brow_squeeze_l", m * 0.6f); T("brow_squeeze_r", m * 0.6f);
                    T("jaw_open", m * 0.3f); T("squint_l", m * 0.4f); T("squint_r", m * 0.4f);
                    break;
            }
        }

        // ---------- aplicar con suavizado ----------
        for (int i = 0; i < target.Length; i++)
        {
            float rate = 14f;
            cur[i] = Mathf.Lerp(cur[i], target[i], 1f - Mathf.Exp(-rate * dt));
            face.SetBlendShapeWeight(i, cur[i] * 100f);
        }
    }
}
