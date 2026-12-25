using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Movimiento en tercera persona: caminar, correr, saltar, planear, nadar, trepar a la orilla y poderes del Omnitrix.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public enum Mode { Ground, Air, Swim, Mantle }

        public static readonly string[] PowerNames = { "NORMAL", "VELOCIDAD", "SALTO", "PLANEO" };
        public static readonly Color[] PowerColors = { new Color(0.5f, 1f, 0.6f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.9f, 0.3f), new Color(0.4f, 0.9f, 1f) };

        public Mode State { get; private set; }
        public CharacterRig Rig { get; private set; }
        public int Power { get; private set; }
        public float Energy = 100f;
        public float MaxEnergy = 100f;
        public bool Gliding { get; private set; }
        public Vector3 LastSafe;
        public float HorizontalSpeed { get { return new Vector2(hv.x, hv.z).magnitude; } }

        CharacterController cc;
        Material additive;
        ParticleSystem aura, splash;
        Vector3 hv;
        float vy, coyote, jumpBuf, landTimer, dialTimer, safeTimer, stepTimer, swimVy, airTime, ledgeTimer, rigOff, drain;
        bool grounded;
        Vector3 mStart, mEnd;
        float mT;
        const float Gravity = -22f;

        void Awake() { cc = GetComponent<CharacterController>(); }

        public void Init(CharacterRig rig, GameAssets assets, Vector3 pos, float yaw)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            gameObject.layer = Game.IgnoreLayer;
            cc.stepOffset = 0.4f; cc.slopeLimit = 58f; cc.skinWidth = 0.04f; cc.minMoveDistance = 0f;
            StandCapsule();
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cc.enabled = true;
            additive = assets != null ? assets.additive : null;
            AttachRig(rig);
            aura = Fx.Make("Aura", transform, additive, PowerColors[1], 0.35f, 0.7f, 0.6f, 0.45f, 0f);
            aura.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            splash = Fx.Make("Chapoteo", null, additive, new Color(0.8f, 0.95f, 1f), 0.5f, 0.9f, 3.2f, 0.5f, 0f);
            LastSafe = pos;
            State = Mode.Air; vy = 0f;
        }

        void AttachRig(CharacterRig rig)
        {
            Rig = rig;
            rig.transform.SetParent(transform, false);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            rig.Play("idle", 0f);
        }

        public void SwitchCharacter(string who)
        {
            if (Rig != null && Rig.Who == who) return;
            string cur = Rig != null ? Rig.Current : "idle";
            if (Rig != null) Destroy(Rig.gameObject);
            var r = CharacterRig.Create(who, null);
            if (r == null) return;
            AttachRig(r);
            r.Play(string.IsNullOrEmpty(cur) ? "idle" : cur, 0f);
            GameSettings.Character = who;
        }

        void StandCapsule() { cc.height = 1.75f; cc.center = new Vector3(0f, 0.875f, 0f); cc.radius = 0.3f; }
        void SwimCapsule() { cc.height = 1.0f; cc.center = new Vector3(0f, 0.5f, 0f); cc.radius = 0.35f; }

        public void SetEnergyLevel(int level) { MaxEnergy = 100f + 25f * level; Energy = MaxEnergy; }

        public void CyclePower()
        {
            Power = (Power + 1) % PowerNames.Length;
            dialTimer = 0.95f;
            AudioBank.Sfx(Power == 0 ? "power_off" : "omnitrix", 0.9f);
            if (Game.Hud != null) Game.Hud.Toast("OMNITRIX: " + PowerNames[Power], PowerColors[Power]);
            Fx.SetColor(aura, PowerColors[Power]);
        }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            hv = Vector3.zero; vy = 0f; swimVy = 0f;
            if (State == Mode.Swim || State == Mode.Mantle) StandCapsule();
            State = Mode.Air; grounded = false; Gliding = false;
        }

        public void Respawn(string message)
        {
            Teleport(LastSafe + Vector3.up * 0.3f);
            if (Game.Hud != null && !string.IsNullOrEmpty(message)) Game.Hud.Toast(message, Color.white);
        }

        Vector3 Wish(out float mag)
        {
            Vector2 m = GameInput.Move;
            mag = Mathf.Min(1f, m.magnitude);
            Vector3 f = Game.Cam != null ? Game.Cam.PlanarForward : Vector3.forward;
            Vector3 r = Game.Cam != null ? Game.Cam.PlanarRight : Vector3.right;
            Vector3 w = f * m.y + r * m.x;
            return w.sqrMagnitude > 1e-4f ? w.normalized : Vector3.zero;
        }

        bool GroundBelow(out float gy)
        {
            RaycastHit h;
            Vector3 o = transform.position + Vector3.up * (State == Mode.Swim ? 1.0f : 0.5f);
            if (Physics.Raycast(o, Vector3.down, out h, 80f, Game.CastMask, QueryTriggerInteraction.Ignore)) { gy = h.point.y; return true; }
            gy = -1000f;
            return false;
        }

        bool FindLedge(Vector3 dir, out Vector3 top)
        {
            top = Vector3.zero;
            if (dir.sqrMagnitude < 0.01f) return false;
            Vector3 o = transform.position + Vector3.up * 0.45f;
            RaycastHit h;
            if (!Physics.SphereCast(o, 0.25f, dir, out h, 1.1f, Game.CastMask, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(h.normal.y) > 0.5f) return false;
            Vector3 probe = h.point - h.normal * 0.5f + Vector3.up * 4.4f;
            RaycastHit t;
            if (!Physics.Raycast(probe, Vector3.down, out t, 4.8f, Game.CastMask, QueryTriggerInteraction.Ignore)) return false;
            if (t.normal.y < 0.6f) return false;
            if (t.point.y < Game.Sea + 0.15f || t.point.y > Game.Sea + 3.9f) return false;
            top = t.point;
            return true;
        }

        void Update()
        {
            GameInput.Tick();
            if (!Game.Running) return;
            if (GameInput.PausePressed && Game.Hud != null) Game.Hud.TogglePause();
            if (Game.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            Game.PlayTime += dt;
            if (GameInput.PowerPressed) CyclePower();
            if (dialTimer > 0f) dialTimer -= dt;
            if (landTimer > 0f) landTimer -= dt;
            drain = 0f;

            if (Game.Map != null && !Game.Map.GroundReady(transform.position)) { AudioBank.SetAmbience(0.1f, 0.2f); return; }

            switch (State)
            {
                case Mode.Ground:
                case Mode.Air: UpdateLand(dt); break;
                case Mode.Swim: UpdateSwim(dt); break;
                case Mode.Mantle: UpdateMantle(dt); break;
            }

            // energia
            if (drain > 0f) Energy = Mathf.Max(0f, Energy - drain * dt);
            else if (Energy < MaxEnergy) Energy = Mathf.Min(MaxEnergy, Energy + 14f * dt);
            if (Energy <= 0.01f && Power != 0)
            {
                Power = 0; Fx.SetRate(aura, 0f);
                AudioBank.Sfx("power_off", 0.8f);
                if (Game.Hud != null) Game.Hud.Toast("SIN ENERGIA", new Color(1f, 0.6f, 0.4f));
            }
            bool active = drain > 0f && Power != 0;
            Fx.SetRate(aura, active ? 40f : 0f);
            if (Game.Cam != null) Game.Cam.FovBoost = (Power == 1 && active) ? 14f : (Gliding ? 8f : 0f);

            // posicion segura / caidas
            safeTimer -= dt;
            if (safeTimer <= 0f)
            {
                safeTimer = 0.5f;
                if (State == Mode.Ground && grounded && transform.position.y > Game.Sea + 0.6f) LastSafe = transform.position;
            }
            if (transform.position.y < Game.Sea - 45f) Respawn("Te caiste del mapa");
            else if (Game.Meta != null && Game.Meta.bounds != null)
            {
                var b = Game.Meta.bounds; Vector3 p = transform.position; float m = 260f;
                if (p.x < b.minX - m || p.x > b.maxX + m || p.z < b.minZ - m || p.z > b.maxZ + m) Respawn("Te alejaste demasiado");
            }

            // ambiente sonoro
            float hs = HorizontalSpeed;
            float wind = Mathf.Clamp01(hs / 14f + (Gliding ? 0.5f : 0f));
            float waterVol = State == Mode.Swim ? 1f : Mathf.Clamp01(1f - (transform.position.y - Game.Sea) / 14f) * 0.7f;
            AudioBank.SetAmbience(wind, waterVol);
        }

        void UpdateLand(float dt)
        {
            float mag; Vector3 wish = Wish(out mag);

            // entrar al agua profunda
            float depth = Game.Sea - transform.position.y;
            if (depth > 1.05f) { EnterSwim(); return; }

            float spd = 0f;
            if (mag > 0.1f) spd = mag < 0.62f ? Mathf.Lerp(0.9f, 2.4f, mag / 0.62f) : 4.8f;
            if (spd > 4f && Power == 1 && Energy > 1f) { spd *= 2.1f; drain += 12f; }

            if (GameInput.JumpPressed) jumpBuf = 0.15f;
            jumpBuf -= dt; coyote -= dt;
            if (grounded) { coyote = 0.12f; airTime = 0f; } else airTime += dt;

            // planeo
            bool wantGlide = Power == 3 && GameInput.JumpHeld && !grounded && vy < 0.5f && Energy > 1f && airTime > 0.3f;
            Gliding = wantGlide;

            if (Gliding)
            {
                Vector3 f = hv.sqrMagnitude > 1f ? hv.normalized : transform.forward;
                Vector3 target = (wish.sqrMagnitude > 0.01f ? wish : f) * 10.5f;
                hv = Vector3.MoveTowards(hv, target, 12f * dt);
                vy = Mathf.MoveTowards(vy, -2.0f, 40f * dt);
                drain += 9f;
            }
            else
            {
                float accel = grounded ? 30f : 9f;
                hv = Vector3.MoveTowards(hv, wish * spd, accel * dt);
                if (jumpBuf > 0f && coyote > 0f) Jump();
                if (grounded && vy < 0f) vy = -2.5f;
                vy += Gravity * dt;
                if (vy < -45f) vy = -45f;
            }

            float prevVy = vy;
            cc.Move((hv + Vector3.up * vy) * dt);
            bool wasGrounded = grounded;
            grounded = cc.isGrounded;
            if (grounded && !wasGrounded)
            {
                if (prevVy < -7f) { landTimer = 0.25f; AudioBank.Sfx("land", Mathf.Clamp01(-prevVy / 18f)); }
                Gliding = false;
            }
            if (grounded && vy < 0f) vy = -2.5f;
            if (!grounded && (cc.collisionFlags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
            State = grounded ? Mode.Ground : Mode.Air;

            FaceMove(dt, 700f);
            AnimateLand(dt);
            SetRigOffset(dt, 0f);
        }

        void Jump()
        {
            float v = 7.4f;
            if (Power == 2 && Energy > 12f) { v = 14f; Energy -= 12f; AudioBank.Sfx("power_on", 0.5f, 1.5f); Fx.SetRate(aura, 60f); }
            vy = v; grounded = false; coyote = 0f; jumpBuf = 0f; airTime = 0f; State = Mode.Air;
            Rig.Play("jump", 0.05f, true);
            AudioBank.Sfx("jump", 0.8f);
        }

        void AnimateLand(float dt)
        {
            float hs = HorizontalSpeed;
            if (dialTimer > 0f && grounded && hs < 0.4f) { Rig.Speed = 1f; Rig.Play("dial", 0.1f); return; }
            if (landTimer > 0f && grounded && hs < 2f) { Rig.Speed = 1f; Rig.Play("land", 0.05f); return; }
            if (!grounded)
            {
                Rig.Speed = 1f;
                if (Gliding) Rig.Play("glide", 0.2f);
                else if (vy > 0.5f) Rig.Play("jump", 0.08f);
                else Rig.Play("fall", 0.2f);
                return;
            }
            if (hs < 0.25f) { Rig.Speed = 1f; Rig.Play("idle", 0.2f); stepTimer = 0f; return; }
            stepTimer -= dt;
            if (hs < 3.3f)
            {
                Rig.Play("walk", 0.15f);
                Rig.Speed = Mathf.Clamp(hs / Mathf.Max(0.1f, Rig.ClipSpeed("walk")), 0.6f, 1.8f);
                if (stepTimer <= 0f) { stepTimer = 0.5f; AudioBank.Sfx("step", 0.25f, Random.Range(0.9f, 1.1f)); }
            }
            else
            {
                Rig.Play("run", 0.15f);
                Rig.Speed = Mathf.Clamp(hs / Mathf.Max(0.1f, Rig.ClipSpeed("run")), 0.8f, 2.2f);
                if (stepTimer <= 0f) { stepTimer = 0.3f; AudioBank.Sfx("step", 0.3f, Random.Range(0.95f, 1.15f)); }
            }
        }

        void FaceMove(float dt, float degPerSec)
        {
            Vector3 f = new Vector3(hv.x, 0f, hv.z);
            if (f.magnitude < 0.3f) return;
            Quaternion t = Quaternion.LookRotation(f.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, t, degPerSec * dt);
        }

        void SetRigOffset(float dt, float pelvisLocal)
        {
            float target = Rig.PelvisBlend * pelvisLocal;
            rigOff = Mathf.Lerp(rigOff, target, 1f - Mathf.Exp(-10f * dt));
            Rig.transform.localPosition = new Vector3(0f, rigOff, 0f);
        }

        // ----------------------------------------------------------------- agua
        void EnterSwim()
        {
            State = Mode.Swim;
            SwimCapsule();
            Gliding = false;
            vy = 0f; swimVy = Mathf.Min(0f, vy);
            AudioBank.Sfx("splash", 1f);
            splash.transform.position = new Vector3(transform.position.x, Game.Sea + 0.1f, transform.position.z);
            splash.Emit(28);
            if (Game.Hud != null) Game.Hud.Toast("A NADAR", new Color(0.6f, 0.9f, 1f));
        }

        void UpdateSwim(float dt)
        {
            float mag; Vector3 wish = Wish(out mag);
            float spd = mag > 0.1f ? 3.0f * Mathf.Max(0.5f, mag) : 0f;
            if (Power == 1 && Energy > 1f && mag > 0.1f) { spd *= 1.9f; drain += 10f; }
            hv = Vector3.MoveTowards(hv, wish * spd, 9f * dt);

            float ty = Game.Sea - 0.55f;
            float y = Mathf.SmoothDamp(transform.position.y, ty, ref swimVy, 0.3f);
            cc.Move(hv * dt + Vector3.up * (y - transform.position.y));
            grounded = false;

            float gy;
            if (GroundBelow(out gy) && gy > Game.Sea - 0.8f) { ExitSwim(gy); return; }

            Vector3 top;
            Vector3 dir = hv.sqrMagnitude > 0.1f ? hv.normalized : transform.forward;
            if (GameInput.JumpPressed)
            {
                if (FindLedge(dir, out top)) { StartMantle(top); return; }
                WaterJump();
                return;
            }
            if (mag > 0.4f && FindLedge(wish, out top))
            {
                ledgeTimer += dt;
                if (ledgeTimer > 0.35f) { StartMantle(top); return; }
            }
            else ledgeTimer = 0f;

            FaceMove(dt, 360f);
            bool moving = HorizontalSpeed > 0.4f;
            if (moving)
            {
                Rig.Play("swim", 0.2f);
                Rig.Speed = Mathf.Clamp(HorizontalSpeed / Mathf.Max(0.1f, Rig.ClipSpeed("swim")), 0.7f, 2.2f);
                stepTimer -= dt;
                if (stepTimer <= 0f) { stepTimer = 0.7f; AudioBank.Sfx("stroke", 0.35f, Random.Range(0.9f, 1.1f)); }
            }
            else { Rig.Play("tread", 0.25f); Rig.Speed = 1f; }
            SetRigOffset(dt, moving ? 0.45f : 0f);
        }

        void ExitSwim(float groundY)
        {
            StandCapsule();
            cc.enabled = false;
            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, groundY + 0.05f, p.z);
            cc.enabled = true;
            State = Mode.Ground; vy = -2.5f; grounded = true; rigOff = 0f;
        }

        void WaterJump()
        {
            StandCapsule();
            vy = Power == 2 && Energy > 12f ? 14f : 9.5f;
            if (Power == 2 && Energy > 12f) Energy -= 12f;
            State = Mode.Air; grounded = false; airTime = 0f;
            Rig.Play("jump", 0.05f, true);
            AudioBank.Sfx("jump", 0.8f, 0.9f);
        }

        void StartMantle(Vector3 top)
        {
            State = Mode.Mantle; mT = 0f; mStart = transform.position; mEnd = top + Vector3.up * 0.05f;
            cc.enabled = false; hv = Vector3.zero;
            StandCapsule();
            Rig.Play("jump", 0.05f, true);
            AudioBank.Sfx("jump", 0.7f, 0.8f);
            ledgeTimer = 0f;
        }

        void UpdateMantle(float dt)
        {
            mT += dt / 0.6f;
            float t = Mathf.Clamp01(mT);
            Vector3 p = Vector3.Lerp(mStart, mEnd, Mathf.SmoothStep(0f, 1f, t));
            p.y += Mathf.Sin(t * Mathf.PI) * 0.9f;
            transform.position = p;
            SetRigOffset(dt, 0f);
            if (t >= 1f) { cc.enabled = true; State = Mode.Air; vy = 0f; grounded = false; }
        }
    }
}
