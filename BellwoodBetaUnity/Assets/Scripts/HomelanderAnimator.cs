using System.Collections.Generic;
using UnityEngine;

/// Maquina de estados de animacion (componente Animation "legacy" + CrossFade).
/// Quieto -> caminar / trotar / correr (segun la velocidad real) -> salto en 3 fases -> caida -> aterrizaje -> golpes.
/// Los clips vienen de Universal Animation Library (Quaternius), ya retargeteados al esqueleto de Homelander.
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

    static readonly string[] ALL = { IDLE, WALK, JOG, SPRINT, JUMP_START, JUMP_LOOP, JUMP_LAND, JAB, CROSS };

    // velocidad (m/s) a la que avanza cada clip de caminar/correr a velocidad 1.0
    const float WALK_REF = 1.07f;
    const float JOG_REF = 5.9f;
    const float SPRINT_REF = 9.0f;

    Animation anim;
    readonly HashSet<string> have = new HashSet<string>();
    string current = "";
    int gait;   // 0 caminar, 1 trotar, 2 correr (con histeresis para que no parpadee)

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
            if (clips != null)
            {
                foreach (AnimationClip c in clips)
                    if (c != null && c.name == key) { found = c; break; }
                if (found == null)
                    foreach (AnimationClip c in clips)
                        if (c != null && (c.name.EndsWith(key) || c.name.Contains(key))) { found = c; break; }
            }
            if (found == null)
            {
                AnimationClip existing = anim.GetClip(key);
                if (existing != null) found = existing;
            }
            if (found == null) { Debug.LogWarning("[Homelander] Falta la animacion: " + key); continue; }

            found.legacy = true;
            bool loop = key.EndsWith("_Loop");
            found.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            anim.AddClip(found, key);
            anim[key].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            have.Add(key);
        }

        player.OnPunch += OnPunch;
        player.OnJump += OnJump;
        player.OnLand += OnLand;
        Ready = have.Contains(IDLE);
        if (Ready) Play(IDLE, 0f, true, 0f, 1f);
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
        Play(idx == 0 ? JAB : CROSS, 0.06f, true, 0f, PlayerController.PUNCH_SPEED);
    }

    void OnJump()
    {
        // el clip empieza con una agachada profunda: se salta ese tramo para que el despegue sea inmediato
        Play(JUMP_START, 0.05f, true, 0.15f, 1.4f);
    }

    void OnLand(float impact)
    {
        if (player.HSpeed < 2.5f) Play(JUMP_LAND, 0.05f, true, 0f, 2.0f);
    }

    // ------------------------------------------------------------ bucle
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

        if (!have.Contains(want)) want = IDLE;

        if (want != current) Play(want, fade, true, startTime, speed);
        else if (anim[want] != null) anim[want].speed = speed;
    }

    void Play(string name, float fade, bool restart, float startTime, float speed)
    {
        if (!have.Contains(name)) return;
        AnimationState st = anim[name];
        if (restart) anim.Rewind(name);
        st.speed = speed;
        if (fade <= 0.001f) anim.Play(name); else anim.CrossFade(name, fade);
        if (startTime > 0f) st.time = startTime;
        current = name;
    }
}
