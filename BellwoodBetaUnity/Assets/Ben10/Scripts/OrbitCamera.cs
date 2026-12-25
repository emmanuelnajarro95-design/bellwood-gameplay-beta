using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Camara en tercera persona con colision y limite sobre el agua.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 4.8f;
        public float FocusHeight = 1.45f;
        public float Yaw, Pitch = 14f;
        public float FovBoost;               // lo escribe el jugador (poder de velocidad)
        Camera cam;
        Vector3 smoothFocus;
        float curDist;
        bool init;

        public Camera Cam { get { return cam; } }
        public Vector3 PlanarForward { get { return Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward; } }
        public Vector3 PlanarRight { get { return Quaternion.Euler(0f, Yaw, 0f) * Vector3.right; } }

        public static OrbitCamera Create(Transform target, float yaw)
        {
            var go = new GameObject("Camara principal");
            go.tag = "MainCamera";
            var c = go.AddComponent<Camera>();
            c.fieldOfView = 62f;
            c.nearClipPlane = 0.12f;
            c.farClipPlane = GameSettings.CameraFar;
            c.clearFlags = CameraClearFlags.Skybox;
            go.AddComponent<AudioListener>();
            var o = go.AddComponent<OrbitCamera>();
            o.cam = c; o.Target = target; o.Yaw = yaw;
            return o;
        }

        void LateUpdate()
        {
            if (Target == null) return;
            if (!Game.Paused)
            {
                Vector2 l = GameInput.ConsumeLook();
                Yaw += l.x;
                Pitch = Mathf.Clamp(Pitch - l.y, -30f, 72f);
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector3 focus = Target.position + Vector3.up * FocusHeight;
            if (Game.Player != null && Game.Player.State == PlayerController.Mode.Swim)
                focus = Target.position + Vector3.up * 0.9f;
            if (!init) { smoothFocus = focus; curDist = Distance; init = true; }
            smoothFocus = Vector3.Lerp(smoothFocus, focus, 1f - Mathf.Exp(-18f * dt));

            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 dir = rot * Vector3.back;
            float want = Distance;
            RaycastHit hit;
            if (Physics.SphereCast(smoothFocus, 0.25f, dir, out hit, Distance, Game.CastMask, QueryTriggerInteraction.Ignore))
                want = Mathf.Max(0.9f, hit.distance - 0.05f);
            curDist = want < curDist ? want : Mathf.Lerp(curDist, want, 1f - Mathf.Exp(-5f * dt));
            Vector3 pos = smoothFocus + dir * curDist;

            // no bajar de la superficie del agua mientras el jugador esta cerca de ella
            float minY = Game.Sea + 0.4f;
            if (pos.y < minY && Target.position.y > Game.Sea - 2.5f) pos.y = minY;

            transform.position = pos;
            Vector3 look = smoothFocus - pos;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 62f + FovBoost, 1f - Mathf.Exp(-6f * dt));
        }
    }
}
