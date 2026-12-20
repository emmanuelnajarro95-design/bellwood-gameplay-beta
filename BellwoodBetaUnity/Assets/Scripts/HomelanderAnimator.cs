using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// Reproductor de animaciones propio: NO usa el sistema de animacion de Unity ni la importacion del .glb
/// (por eso no depende de ningun ajuste del Inspector). Lee Resources/HomelanderAnim.bytes (los clips de
/// Universal Animation Library ya retargeteados al esqueleto de Homelander) y mueve los huesos cada frame.
/// Estados: quieto -> caminar / trotar / correr -> salto en 3 fases -> caida -> aterrizaje -> golpes.
[DefaultExecutionOrder(10)]
public class HomelanderAnimator : MonoBehaviour
{
    public PlayerController player;

    const string IDLE = "Idle_Loop";
    const string WALK = "Walk_Loop";
    const string JOG = "Jog_Fwd_Loop";
    const string SPRINT = "Sprint_Loop";
    const string JUMP_START = "Jump_Start";
    const string JUMP_LOOP = "Jump_Loop";
    const string JUMP_LAND = "Jump_Land";
    const string JAB = "Punch_Jab";
    const string CROSS = "Punch_Cross";

    // velocidad (m/s) a la que avanza cada clip de caminar/correr a velocidad 1.0
    const float WALK_REF = 1.07f;
    const float JOG_REF = 5.9f;
    const float SPRINT_REF = 9.0f;

    class Clip
    {
        public string name;
        public float fps;
        public int frames;
        public bool loop;
        public Quaternion[] q;   // frames * bones
        public Vector3[] pel;    // frames
        public float Length { get { return (frames - 1) / fps; } }   // en los loops el ultimo frame repite el primero
    }

    class Track
    {
        public Clip clip;
        public float time;
        public float speed = 1f;
    }

    readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
    Transform[] bones;
    int boneCount, pelvisIdx;
    float sx = 1f, sy = 1f, sz = 1f, det = 1f;   // conversion de ejes glTF -> Unity (se detecta sola)

    Track cur, prev;
    float fadeDur, fadeT;
    string current = "";
    int gait;   // 0 caminar, 1 trotar, 2 correr (con histeresis para que no parpadee)

    Quaternion[] poseA, poseB;
    Vector3 posA, posB;

    public bool Ready { get; private set; }
    public string Status { get; private set; }
    public string Current { get { return current; } }

    /// Devuelve null si todo salio bien, o un texto con el problema.
    public string Init(GameObject model)
    {
        TextAsset ta = Resources.Load<TextAsset>("HomelanderAnim");
        if (ta == null) return "Falta Assets/Resources/HomelanderAnim.bytes";

        string[] names;
        using (BinaryReader r = new BinaryReader(new MemoryStream(ta.bytes)))
        {
            string magic = Encoding.ASCII.GetString(r.ReadBytes(4));
            if (magic != "HLA1") return "HomelanderAnim.bytes esta danado";
            boneCount = r.ReadInt32();
            names = new string[boneCount];
            for (int i = 0; i < boneCount; i++) names[i] = ReadStr(r);
            pelvisIdx = r.ReadInt32();
            int nc = r.ReadInt32();
            for (int c = 0; c < nc; c++)
            {
                Clip cl = new Clip();
                cl.name = ReadStr(r);
                cl.fps = r.ReadSingle();
                cl.frames = r.ReadInt32();
                cl.loop = r.ReadByte() != 0;
                cl.q = new Quaternion[cl.frames * boneCount];
                for (int k = 0; k < cl.q.Length; k++)
                {
                    float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), w = r.ReadSingle();
                    cl.q[k] = new Quaternion(x, y, z, w);
                }
                cl.pel = new Vector3[cl.frames];
                for (int k = 0; k < cl.frames; k++)
                    cl.pel[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                clips[cl.name] = cl;
            }
        }

        // ---- buscar los huesos por nombre dentro del modelo ----
        Dictionary<string, Transform> map = new Dictionary<string, Transform>();
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (!map.ContainsKey(t.name)) map[t.name] = t;
        bones = new Transform[boneCount];
        int found = 0;
        for (int i = 0; i < boneCount; i++)
        {
            Transform t;
            if (map.TryGetValue(names[i], out t)) { bones[i] = t; found++; }
        }
        if (found < boneCount * 0.8f || bones[pelvisIdx] == null)
            return "Solo se encontraron " + found + " de " + boneCount + " huesos en el modelo.";

        CalibrateAxes(model.transform, map);

        poseA = new Quaternion[boneCount];
        poseB = new Quaternion[boneCount];
        Ready = clips.ContainsKey(IDLE);
        Status = "huesos " + found + "/" + boneCount + " clips " + clips.Count + " ejes " + sx + "," + sy + "," + sz;
        if (!Ready) return "No esta la animacion " + IDLE;

        player.OnPunch += OnPunch;
        player.OnJump += OnJump;
        player.OnLand += OnLand;
        Play(IDLE, 0f, 0f, 1f);
        return null;
    }

    static string ReadStr(BinaryReader r)
    {
        int n = r.ReadInt32();
        return Encoding.UTF8.GetString(r.ReadBytes(n));
    }

    /// El importador de glTF puede voltear un eje (glTF es de mano derecha, Unity de mano izquierda).
    /// Miramos donde quedaron la mano izquierda, el pie y la cabeza para saber que ejes voltear en las rotaciones.
    void CalibrateAxes(Transform root, Dictionary<string, Transform> map)
    {
        Transform hl, hr, foot, toe, head, pel;
        map.TryGetValue("bip_hand_L", out hl);
        map.TryGetValue("bip_hand_R", out hr);
        map.TryGetValue("bip_foot_L", out foot);
        map.TryGetValue("bip_toe_L", out toe);
        map.TryGetValue("bip_head", out head);
        map.TryGetValue("bip_pelvis", out pel);

        sx = sy = sz = 1f;
        if (hl != null && hr != null && root.InverseTransformVector(hl.position - hr.position).x < 0f) sx = -1f;
        if (foot != null && toe != null && root.InverseTransformVector(toe.position - foot.position).z < 0f) sz = -1f;
        if (head != null && pel != null && root.InverseTransformVector(head.position - pel.position).y < 0f) sy = -1f;
        det = sx * sy * sz;
    }

    Quaternion Conv(Quaternion q)
    {
        return new Quaternion(det * sx * q.x, det * sy * q.y, det * sz * q.z, q.w);
    }

    void OnDestroy()
    {
        if (player == null) return;
        player.OnPunch -= OnPunch;
        player.OnJump -= OnJump;
        player.OnLand -= OnLand;
    }

    // ------------------------------------------------------------ eventos del jugador
    void OnPunch(int idx)
    {
        Play(idx == 0 ? JAB : CROSS, 0.06f, 0f, PlayerController.PUNCH_SPEED);
    }

    void OnJump()
    {
        // el clip empieza con una agachada profunda: se salta ese tramo para que el despegue sea inmediato
        Play(JUMP_START, 0.05f, 0.15f, 1.4f);
    }

    void OnLand(float impact)
    {
        if (player.HSpeed < 2.5f) Play(JUMP_LAND, 0.05f, 0f, 2.0f);
    }

    // ------------------------------------------------------------ estados
    void Update()
    {
        if (!Ready || player == null) return;
        InputHub inp = InputHub.I;

        string want;
        float fade = 0.18f;
        float speed = 1f;
        float startTime = 0f;

        bool idle = player.Grounded && player.HSpeed < 0.15f && !player.Attacking
                    && player.LandTimer <= 0f && (inp == null || inp.Move.magnitude < 0.1f);

        if (player.Attacking)
        {
            want = player.AttackIndex == 0 ? JAB : CROSS;
            speed = PlayerController.PUNCH_SPEED;
            fade = 0.06f;
        }
        else if (!player.Grounded && (player.AirTime > 0.08f || player.Jumped))
        {
            if (player.Jumped && player.TimeSinceJump < 0.30f) { want = JUMP_START; speed = 1.4f; startTime = 0.15f; }
            else { want = JUMP_LOOP; startTime = 0.1f; }
            fade = 0.12f;
        }
        else if (player.LandTimer > 0f && player.HSpeed < 2.5f)
        {
            want = JUMP_LAND;
            speed = 2.0f;
            fade = 0.06f;
        }
        else if (!idle)
        {
            float s = player.HSpeed;
            // histeresis: sube de nivel un poco mas arriba de donde baja
            if (gait == 0 && s > 2.8f) gait = 1;
            else if (gait == 1 && s < 2.6f) gait = 0;
            if (gait == 1 && s > 6.8f) gait = 2;
            else if (gait == 2 && s < 6.4f) gait = 1;

            if (gait == 2) { want = SPRINT; speed = Mathf.Clamp(s / SPRINT_REF, 0.75f, 1.25f); }
            else if (gait == 1) { want = JOG; speed = Mathf.Clamp(s / JOG_REF, 0.7f, 1.25f); }
            else { want = WALK; speed = Mathf.Clamp(s / WALK_REF, 0.6f, 1.5f); }
            fade = 0.2f;
        }
        else
        {
            want = IDLE;
            fade = 0.3f;
            gait = 0;
        }

        if (!clips.ContainsKey(want)) want = IDLE;

        if (want != current) Play(want, fade, startTime, speed);
        else if (cur != null) cur.speed = speed;
    }

    void Play(string name, float fade, float startTime, float speed)
    {
        Clip c;
        if (!clips.TryGetValue(name, out c)) return;
        if (cur != null && fade > 0.001f) { prev = cur; fadeDur = fade; fadeT = 0f; }
        else prev = null;
        cur = new Track();
        cur.clip = c;
        cur.time = Mathf.Min(startTime, c.Length);
        cur.speed = speed;
        current = name;
    }

    // ------------------------------------------------------------ mover los huesos
    void LateUpdate()
    {
        if (!Ready) return;
        float dt = Time.deltaTime;

        Advance(cur, dt);
        Sample(cur, poseA, out posA);

        float w = 1f;
        if (prev != null)
        {
            Advance(prev, dt);
            fadeT += dt;
            w = Mathf.Clamp01(fadeT / Mathf.Max(0.001f, fadeDur));
            if (w >= 1f) prev = null;
            else
            {
                Sample(prev, poseB, out posB);
                for (int i = 0; i < boneCount; i++) poseA[i] = Quaternion.Slerp(poseB[i], poseA[i], w);
                posA = Vector3.Lerp(posB, posA, w);
            }
        }

        for (int i = 0; i < boneCount; i++)
            if (bones[i] != null) bones[i].localRotation = Conv(poseA[i]);
        bones[pelvisIdx].localPosition = new Vector3(sx * posA.x, sy * posA.y, sz * posA.z);
    }

    static void Advance(Track t, float dt)
    {
        t.time += dt * t.speed;
        float len = t.clip.Length;
        if (t.clip.loop) { if (t.time >= len) t.time = Mathf.Repeat(t.time, len); }
        else if (t.time > len) t.time = len;
    }

    void Sample(Track t, Quaternion[] outQ, out Vector3 outP)
    {
        Clip c = t.clip;
        float f = t.time * c.fps;
        int i0, i1;
        float k;
        if (c.loop)
        {
            int n = c.frames - 1;
            i0 = Mathf.FloorToInt(f);
            k = f - i0;
            i0 = ((i0 % n) + n) % n;
            i1 = (i0 + 1) % n;
        }
        else
        {
            f = Mathf.Clamp(f, 0f, c.frames - 1);
            i0 = Mathf.Min(Mathf.FloorToInt(f), c.frames - 2);
            k = f - i0;
            i1 = i0 + 1;
        }
        int b0 = i0 * boneCount, b1 = i1 * boneCount;
        for (int i = 0; i < boneCount; i++)
            outQ[i] = Quaternion.Slerp(c.q[b0 + i], c.q[b1 + i], k);
        outP = Vector3.Lerp(c.pel[i0], c.pel[i1], k);
    }
}
