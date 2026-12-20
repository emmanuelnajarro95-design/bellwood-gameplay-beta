using System;
using UnityEngine;

/// Movimiento de Ben: inercia, correr, salto con coyote time + buffer + altura variable,
/// aterrizaje, golpes encadenados con auto-apuntado. Todo relativo a la camara.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform visual;
    public ThirdPersonCamera cam;

    [Header("Movimiento")]
    public float walkSpeed = 1.6f;
    public float runSpeed = 4.3f;
    public float accelGround = 24f;
    public float decelGround = 30f;
    public float accelAir = 9f;
    public float turnSpeed = 840f;

    [Header("Salto")]
    public float gravity = 28f;
    public float jumpHeight = 1.45f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.14f;

    // ---- estado que lee la animacion ----
    [NonSerialized] public bool Grounded;
    [NonSerialized] public float HSpeed;
    [NonSerialized] public float VY;
    [NonSerialized] public float AirTime;
    [NonSerialized] public float TimeSinceJump = 99f;
    [NonSerialized] public bool Jumped;
    [NonSerialized] public float LandTimer;
    [NonSerialized] public bool Attacking;
    [NonSerialized] public int AttackIndex = 1;
    [NonSerialized] public float AttackTime;
    [NonSerialized] public float IdleTime;
    [NonSerialized] public Vector3 Accel;
    [NonSerialized] public Vector3 HVel;

    public event Action<int> OnPunch;
    public event Action OnJump;
    public event Action<float> OnLand;
    public event Action OnHit;

    CharacterController cc;
    Vector3 hv;
    float vy;
    float coyoteT, jumpBufT, attackBuf;
    bool hitDone, chain;
    Vector3 spawn;

    const float HIT_TIME = 0.24f;
    const float ATTACK_LEN = 0.52f;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        cc.height = 1.7f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.85f, 0f);
        cc.stepOffset = 0.4f;
        cc.slopeLimit = 52f;
        cc.skinWidth = 0.03f;
        spawn = transform.position;
        gameObject.layer = 2;   // "Ignore Raycast": la camara no choca con Ben
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        InputHub inp = InputHub.I;
        if (inp == null || cam == null) return;

        // ---------- direccion segun la camara ----------
        Quaternion yawRot = Quaternion.Euler(0f, cam.Yaw, 0f);
        Vector3 wish = yawRot * new Vector3(inp.Move.x, 0f, inp.Move.y);
        float mag = Mathf.Min(1f, wish.magnitude);
        bool wantRun = inp.Run && mag > 0.1f;

        float targetSpeed = wantRun ? runSpeed : walkSpeed * Mathf.Clamp01(mag * 1.2f);
        if (Attacking) targetSpeed *= 0.2f;
        if (LandTimer > 0f) targetSpeed *= 0.55f;
        Vector3 targetV = mag > 0.01f ? wish.normalized * targetSpeed : Vector3.zero;

        float rate;
        if (!Grounded) rate = accelAir;
        else rate = targetV.sqrMagnitude > hv.sqrMagnitude ? accelGround : decelGround;
        Vector3 prev = hv;
        hv = Vector3.MoveTowards(hv, targetV, rate * dt);
        Accel = Vector3.Lerp(Accel, (hv - prev) / Mathf.Max(dt, 0.0001f), 1f - Mathf.Exp(-10f * dt));
        HSpeed = hv.magnitude;
        HVel = hv;

        // ---------- salto ----------
        if (Grounded) coyoteT = coyoteTime; else coyoteT -= dt;
        if (inp.JumpPressed) jumpBufT = jumpBuffer; else jumpBufT -= dt;
        if (Grounded && vy < 0f) vy = -2f;

        if (jumpBufT > 0f && coyoteT > 0f && !Attacking && LandTimer < 0.25f)
        {
            vy = Mathf.Sqrt(2f * gravity * jumpHeight);
            jumpBufT = 0f; coyoteT = 0f;
            Grounded = false;
            Jumped = true;
            TimeSinceJump = 0f;
            if (OnJump != null) OnJump();
        }

        if (!Grounded)
        {
            float g = gravity * (vy < 0f ? 1.15f : 1f);
            if (vy > 0f && !inp.JumpHeld) g *= 2.4f;        // salto corto si sueltas el boton
            vy = Mathf.Max(vy - g * dt, -38f);
            AirTime += dt;
        }
        TimeSinceJump += dt;
        if (LandTimer > 0f) LandTimer -= dt;

        // ---------- golpes ----------
        if (inp.AttackPressed) attackBuf = 0.25f; else attackBuf -= dt;
        if (Attacking)
        {
            AttackTime += dt;
            if (inp.AttackPressed && AttackTime > 0.2f) chain = true;
            if (!hitDone && AttackTime >= HIT_TIME) { hitDone = true; DoHit(); }
            if (AttackTime >= ATTACK_LEN)
            {
                Attacking = false;
                if (chain) StartAttack();
            }
        }
        else if (attackBuf > 0f && Grounded && LandTimer < 0.15f)
        {
            StartAttack();
        }

        // ---------- mover ----------
        Vector3 vel = hv + Vector3.up * vy;
        if (Attacking && AttackTime > 0.12f && AttackTime < 0.36f)
            vel += visual.forward * 3.0f;                   // pequeño impulso al golpear

        float vyBefore = vy;
        CollisionFlags fl = cc.Move(vel * dt);
        bool wasGrounded = Grounded;
        Grounded = (fl & CollisionFlags.Below) != 0;
        if ((fl & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

        if (Grounded && !wasGrounded)
        {
            float impact = -vyBefore;
            if (AirTime > 0.2f && impact > 6f)
            {
                LandTimer = impact > 13f ? 0.55f : 0.32f;
                if (OnLand != null) OnLand(impact);
            }
            AirTime = 0f; Jumped = false;
        }
        if (Grounded) AirTime = 0f;
        VY = vy;

        // ---------- girar hacia donde corre ----------
        Vector3 flat = new Vector3(hv.x, 0f, hv.z);
        if (flat.magnitude > 0.25f && !Attacking && visual != null)
        {
            Quaternion want = Quaternion.LookRotation(flat.normalized, Vector3.up);
            float ts = Grounded ? turnSpeed : turnSpeed * 0.4f;
            visual.rotation = Quaternion.RotateTowards(visual.rotation, want, ts * dt);
        }

        // ---------- tiempo quieto (para los gestos) ----------
        bool still = Grounded && HSpeed < 0.12f && !Attacking && inp.Move.magnitude < 0.1f && LandTimer <= 0f;
        IdleTime = still ? IdleTime + dt : 0f;

        // ---------- caerse del mapa ----------
        if (transform.position.y < -15f) Respawn();
    }

    void StartAttack()
    {
        AttackIndex = 1 - AttackIndex;
        Attacking = true;
        AttackTime = 0f;
        hitDone = false;
        chain = false;
        attackBuf = 0f;
        AutoAim();
        if (OnPunch != null) OnPunch(AttackIndex);
    }

    /// Gira a Ben hacia el muñeco mas cercano (si hay uno cerca) o hacia donde apunta el stick.
    void AutoAim()
    {
        if (visual == null) return;
        Dummy best = null; float bestD = 3.2f;
        foreach (Dummy d in Dummy.All)
        {
            Vector3 to = d.transform.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist < bestD && Vector3.Angle(visual.forward, to) < 110f) { best = d; bestD = dist; }
        }
        if (best != null)
        {
            Vector3 to = best.transform.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) visual.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }
        else if (hv.magnitude > 0.5f)
        {
            visual.rotation = Quaternion.LookRotation(new Vector3(hv.x, 0f, hv.z).normalized, Vector3.up);
        }
    }

    void DoHit()
    {
        Vector3 center = visual.position + visual.forward * 0.95f + Vector3.up * 1.15f;
        Collider[] cols = Physics.OverlapSphere(center, 0.75f, ~0, QueryTriggerInteraction.Ignore);
        int count = 0;
        for (int i = 0; i < cols.Length; i++)
        {
            Dummy d = cols[i].GetComponentInParent<Dummy>();
            if (d != null) { d.Hit(visual.forward, 1f); count++; }
        }
        if (count > 0)
        {
            if (cam != null) cam.Shake(0.5f);
            if (StyleManager.I != null) StyleManager.I.Flash(0.28f);
            if (OnHit != null) OnHit();
        }
    }

    public void Respawn()
    {
        cc.enabled = false;
        transform.position = spawn;
        cc.enabled = true;
        hv = Vector3.zero; vy = 0f;
    }
}
