using System.Collections.Generic;
using UnityEngine;

/// Maquina de estados de animacion (Animation "legacy" + CrossFade).
/// Estados: quieto (con gestos), caminar, correr, salto en 3 fases, caida, aterrizaje, golpes.
/// Gestos al estar quieto: mirar alrededor (3.5 s) -> manos en la cintura y zapatea + revisa la hora (8 s)
/// -> juega con el Omnitrix y saca el nucleo (15 s) -> se estira (24 s) -> vuelve a empezar.
[DefaultExecutionOrder(10)]
public class BenAnimator : MonoBehaviour
{
    public PlayerController player;
    public AliveLayer alive;
    public OmnitrixController omni;

    Animation anim;
    readonly Dictionary<string, string> names = new Dictionary<string, string>();   // nombre canonico -> nombre en Animation
    string current = "";

    static readonly string[] LOOPS = { "idle_loop", "walk_loop", "run_loop", "fall_loop", "jump_air" };
    static readonly string[] ALL = {
        "idle_loop", "walk_loop", "run_loop", "fall_loop", "jump_start", "jump_air", "jump_land",
        "punch_right", "punch_left", "idle_tap", "idle_look", "idle_stretch", "idle_omnitrix" };

    struct Ev { public string clip; public float at; public Ev(string c, float a) { clip = c; at = a; } }
    static readonly Ev[] SCHED = {
        new Ev("idle_look", 3.5f), new Ev("idle_tap", 8f), new Ev("idle_omnitrix", 15f), new Ev("idle_stretch", 24f) };

    float idleClock;
    int evIdx;
    string evPlaying;
    float evEnd;
    bool runState;
    int forcedEvent = -1;
    public bool Ready { get; private set; }

    public void Init(Animation a, AnimationClip[] clips)
    {
        anim = a;
        anim.playAutomatically = false;
        anim.cullingType = AnimationCullingType.AlwaysAnimate;
        anim.Stop();

        foreach (string key in ALL)
        {
            AnimationClip found = null;
            foreach (AnimationClip c in clips)
                if (c != null && (c.name == key || c.name.EndsWith(key) || c.name.Contains(key))) { found = c; break; }
            if (found == null)
            {
                AnimationClip existing = anim.GetClip(key);
                if (existing != null) found = existing;
            }
            if (found == null) { Debug.LogWarning("[Ben10] Falta la animacion: " + key); continue; }
            found.legacy = true;
            bool loop = System.Array.IndexOf(LOOPS, key) >= 0;
            found.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            anim.AddClip(found, key);
            names[key] = key;
            anim[key].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
        }

        player.OnPunch += OnPunch;
        player.OnJump += OnJump;
        player.OnLand += OnLand;
        player.OnHit += OnHit;
        Ready = names.ContainsKey("idle_loop");
        if (Ready) Play("idle_loop", 0f, true);
    }

    void OnDestroy()
    {
        if (player == null) return;
        player.OnPunch -= OnPunch;
        player.OnJump -= OnJump;
        player.OnLand -= OnLand;
        player.OnHit -= OnHit;
    }

    // ------------------------------------------------------------ eventos del jugador
    void OnPunch(int idx)
    {
        Play(idx == 0 ? "punch_right" : "punch_left", 0.05f, true);
        if (alive != null) alive.SetMood(AliveLayer.Mood.Effort, 0.7f);
    }

    void OnJump()
    {
        Play("jump_start", 0.05f, true);
        if (alive != null) alive.SetMood(AliveLayer.Mood.Surprised, 0.5f);
    }

    void OnLand(float impact)
    {
        if (player.HSpeed < 2.5f) Play("jump_land", 0.05f, true);
        if (alive != null && impact > 12f) alive.SetMood(AliveLayer.Mood.Effort, 0.6f);
    }

    void OnHit()
    {
        if (alive != null) alive.SetMood(AliveLayer.Mood.Angry, 0.6f);
    }

    /// Boton RELOJ: salta directo al gesto del Omnitrix (para verlo sin esperar).
    public void ForceWatch()
    {
        if (!Ready) return;
        forcedEvent = 2;
    }

    // ------------------------------------------------------------ bucle
    void Update()
    {
        if (!Ready || player == null) return;
        float dt = Time.deltaTime;
        InputHub inp = InputHub.I;

        if (inp != null && inp.WatchPressed) ForceWatch();

        string want;
        float fade = 0.18f;
        bool restart = false;

        bool idle = player.Grounded && player.HSpeed < 0.15f && !player.Attacking
                    && player.LandTimer <= 0f && (inp == null || inp.Move.magnitude < 0.1f);

        if (!idle) forcedEvent = -1;

        if (player.Attacking)
        {
            want = current.StartsWith("punch") ? current : (player.AttackIndex == 0 ? "punch_right" : "punch_left");
            idleClock = 0f; evPlaying = null; evIdx = 0;
        }
        else if (!player.Grounded && player.AirTime > 0.08f)
        {
            idleClock = 0f; evPlaying = null; evIdx = 0;
            if (player.Jumped && player.TimeSinceJump < 0.30f) want = "jump_start";
            else if (player.Jumped && player.VY > -3f) want = "jump_air";
            else want = "fall_loop";
            fade = 0.12f;
        }
        else if (player.LandTimer > 0f && player.HSpeed < 2.5f)
        {
            want = "jump_land";
            idleClock = 0f; evPlaying = null; evIdx = 0;
            fade = 0.06f;
        }
        else if (!idle)
        {
            idleClock = 0f; evPlaying = null; evIdx = 0;
            float s = player.HSpeed;
            if (runState) runState = s > 2.6f; else runState = s > 3.0f;
            if (runState)
            {
                want = "run_loop";
                anim["run_loop"].speed = Mathf.Clamp(s / 3.8f, 0.75f, 1.35f);
            }
            else
            {
                want = "walk_loop";
                anim["walk_loop"].speed = Mathf.Clamp(s / 1.5f, 0.6f, 1.5f);
            }
            fade = 0.2f;
        }
        else
        {
            // ----- quieto: respiracion + gestos -----
            idleClock += dt;
            if (forcedEvent >= 0)
            {
                evIdx = forcedEvent; forcedEvent = -1;
                StartEvent(SCHED[evIdx].clip);
                restart = true; fade = 0.3f;
            }
            else if (evPlaying != null)
            {
                if (idleClock >= evEnd)
                {
                    evPlaying = null;
                    evIdx++;
                    if (evIdx >= SCHED.Length) { evIdx = 0; idleClock = 0f; }
                }
            }
            else if (idleClock >= SCHED[evIdx].at)
            {
                StartEvent(SCHED[evIdx].clip);
                restart = true; fade = 0.3f;
            }

            if (evPlaying != null) want = evPlaying; else { want = "idle_loop"; fade = 0.35f; }
        }

        if (!names.ContainsKey(want)) want = "idle_loop";
        if (want != current || restart) Play(want, fade, restart);

        // nucleo del Omnitrix sincronizado con el clip
        if (omni != null)
        {
            if (current == "idle_omnitrix" && anim.IsPlaying("idle_omnitrix")) omni.SetClipTime(anim["idle_omnitrix"].time);
            else omni.SetClipTime(-1f);
        }

        if (alive != null)
        {
            bool gesture = current.StartsWith("idle_") && current != "idle_loop";
            alive.Weight = Mathf.MoveTowards(alive.Weight, gesture ? 0.2f : 1f, 3f * dt);
            alive.EyesDown = (current == "idle_omnitrix" && anim["idle_omnitrix"].time > 1.8f && anim["idle_omnitrix"].time < 7.2f) ? 0.8f : 0f;
            if (current == "idle_tap")
            {
                float t = anim["idle_tap"].time;
                alive.EyesDown = (t > 3.6f && t < 5.2f) ? 0.8f : 0.1f;
            }
        }
    }

    void StartEvent(string clip)
    {
        evPlaying = clip;
        float len = anim[clip].length;
        evEnd = idleClock + len;
    }

    void Play(string name, float fade, bool restart)
    {
        if (!names.ContainsKey(name)) return;
        if (restart) anim.Rewind(name);
        if (fade <= 0.001f) anim.Play(name); else anim.CrossFade(name, fade);
        current = name;
    }
}
