using System;
using UnityEngine;

/// Movimiento de Homelander: caminar / trotar / correr segun cuanto empujes el joystick,
/// salto con coyote time + buffer + altura variable, aterrizaje, y combo de golpes (Jab -> Cross)
/// con auto-apuntado al muñeco mas cercano.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform visual;
    public ThirdPersonCamera cam;

    [Header("Movimiento (m/s)")]
    public float walkSpeed = 1.3f;
    public float jogSpeed = 5.0f;
    public float sprintSpeed = 8.5f;
    public float accelGround = 30f;
    public float decelGround = 40f;
    public float accelAir = 10f;
    public float turnSpeed = 900f;

    [Header("Salto")]
    public float gravity = 28f;
    public float jumpHeight = 1.6f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.14f;

    // ---- golpes: tiempos medidos en los clips (segundos) ----
    public const float PUNCH_SPEED = 1.5f;                       // los clips de golpe se reproducen 1.5x mas rapido
    static readonly float[] STRIKE = { 0.20f, 0.30f };           // instante del impacto en Punch_Jab / Punch_Cross
    static readonly float[] CLIPLEN = { 0.87f, 1.00f };          // duracion de cada clip
    static readonly float[] POWER = { 1.0f, 1.5f };              // fuerza del golpe

    // ---- estado que lee la animacion ----
    [NonSerialized] public bool Grounded;
    [NonSerialized] public float HSpeed;
    [NonSerialized] public float VY;
    [NonSerialized] public float AirTime;
    [NonSerialized] public float TimeSinceJump = 99f;
    [NonSerialized] public bool Jumped;
    [NonSerialized] public float LandTimer;
    [NonSerialized] public bool Attacking;
    [NonSerialized] public int AttackIndex;      // 0 = Jab, 1 = Cross
    [NonSerialized] public float AttackTime;

    public event Action<int> OnPunch;
    public event Action OnJump;
    public event Action<float> OnLand;

    CharacterController cc;
    Vector3 hv;
    float vy;
    float coyoteT, jumpBufT, attackBuf, comboReset;
    bool hitDone, chain;
    int nextIndex;
    Vector3 spawn;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.32f;
        cc.center = new Vector3(0f, 0.925f, 0f);
        cc.stepOffset = 0.4f;
        cc.slopeLimit = 52f;
        cc.skinWidth = 0.03f;
        spawn = transform.position;
        gameObject.layer = 2;   // "Ignore Raycast": la camara no choca con el jugador
    }

    float TargetSpeed(float mag)
    {
        if (mag < 0.1f) return 0f;
        if (mag < 0.45f) return walkSpeed;
        if (mag < 0.92f) return jogSpeed;
        return sprintSpeed;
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

        float targetSpeed = TargetSpeed(mag);
        if (Attacking) targetSpeed *= 0.15f;
        if (LandTimer > 0f) targetSpeed *= 0.6f;
        Vector3 targetV = mag > 0.01f ? wish.normalized * targetSpeed : Vector3.zero;

        float rate;
        if (!Grounded) rate = accelAir;
        else rate = targetV.sqrMagnitude > hv.sqrMagnitude ? accelGround : decelGround;
        hv = Vector3.MoveTowards(hv, targetV, rate * dt);
        HSpeed = hv.magnitude;

        // ---------- salto ----------
        if (Grounded) coyoteT = coyoteTime; else coyoteT -= dt;
        if (inp.JumpPressed) jumpBufT = jumpBuffer; else jumpBufT -= dt;
        if (Grounded && vy < 0f) vy = -4f;

        if (jumpBufT > 0f && coyoteT > 0f && !Attacking)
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
        if (inp.AttackPressed) attackBuf = 0.3f; else attackBuf -= dt;
        if (comboReset > 0f) { comboReset -= dt; if (comboReset <= 0f) nextIndex = 0; }

        if (Attacking)
        {
            AttackTime += dt;
            float strikeT = STRIKE[AttackIndex] / PUNCH_SPEED;
            float endT = CLIPLEN[AttackIndex] / PUNCH_SPEED * 0.8f;
            if (inp.AttackPressed && AttackTime > strikeT * 0.5f) chain = true;
            if (!hitDone && AttackTime >= strikeT) { hitDone = true; DoHit(); }
            if (AttackTime >= endT)
            {
                Attacking = false;
                comboReset = 0.9f;
                if (chain) StartAttack();
            }
        }
        else if (attackBuf > 0f && Grounded && LandTimer < 0.2f)
        {
            StartAttack();
        }

        // ---------- mover ----------
        Vector3 vel = hv + Vector3.up * vy;
        if (Attacking && visual != null)
        {
            float st = STRIKE[AttackIndex] / PUNCH_SPEED;
            if (AttackTime < st + 0.1f) vel += visual.forward * 2.6f;   // pequeño impulso al golpear
        }

        float vyBefore = vy;
        CollisionFlags fl = cc.Move(vel * dt);
        bool wasGrounded = Grounded;
        Grounded = (fl & CollisionFlags.Below) != 0;
        if (!Grounded && vy <= 0.5f && ProbeGround()) Grounded = true;   // el CharacterController a veces parpadea; esto lo estabiliza
        if ((fl & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

        if (Grounded && !wasGrounded)
        {
            float impact = -vyBefore;
            if (AirTime > 0.2f && impact > 6f)
            {
                LandTimer = impact > 13f ? 0.55f : 0.35f;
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

        if (transform.position.y < -15f) Respawn();
    }

    /// Mira unos centimetros debajo de los pies para saber si hay suelo.
    bool ProbeGround()
    {
        RaycastHit h;
        Vector3 o = transform.position + Vector3.up * 0.35f;
        return Physics.SphereCast(o, 0.22f, Vector3.down, out h, 0.43f, ~(1 << 2), QueryTriggerInteraction.Ignore);
    }

    void StartAttack()
    {
        AttackIndex = nextIndex;
        nextIndex = 1 - nextIndex;
        Attacking = true;
        AttackTime = 0f;
        hitDone = false;
        chain = false;
        attackBuf = 0f;
        AutoAim();
        if (OnPunch != null) OnPunch(AttackIndex);
    }

    /// Gira a Homelander hacia el muñeco mas cercano (si hay uno cerca) o hacia donde apunta el joystick.
    void AutoAim()
    {
        if (visual == null) return;
        Dummy best = null; float bestD = 3.5f;
        foreach (Dummy d in Dummy.All)
        {
            Vector3 to = d.transform.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist < bestD && Vector3.Angle(visual.forward, to) < 120f) { best = d; bestD = dist; }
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
        if (visual == null) return;
        Vector3 center = visual.position + visual.forward * 1.0f + Vector3.up * 1.25f;
        Collider[] cols = Physics.OverlapSphere(center, 0.9f, ~0, QueryTriggerInteraction.Ignore);
        int count = 0;
        Vector3 hitPos = center;
        for (int i = 0; i < cols.Length; i++)
        {
            Dummy d = cols[i].GetComponentInParent<Dummy>();
            if (d != null && d.Hit(visual.forward, POWER[AttackIndex])) { count++; hitPos = d.transform.position + Vector3.up * 1.4f; }
        }
        if (count > 0)
        {
            if (cam != null) cam.Shake(0.45f + 0.35f * AttackIndex);
            if (GameRoot.I != null) GameRoot.I.RegisterHit(hitPos, count, AttackIndex);
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // empujar muñecos al chocar corriendo
        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic || HSpeed < 1f) return;
        Vector3 d = hit.moveDirection; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        rb.AddForce(d.normalized * Mathf.Clamp(HSpeed, 0f, 9f) * 4f, ForceMode.Force);
    }

    public void Respawn()
    {
        cc.enabled = false;
        transform.position = spawn;
        cc.enabled = true;
        hv = Vector3.zero; vy = 0f;
    }
}
