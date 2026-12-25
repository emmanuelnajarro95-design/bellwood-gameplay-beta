using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Referencias globales de la partida en curso.</summary>
    public static class Game
    {
        public static float Sea = -9f;
        public static MapMetaData Meta;
        public static PlayerController Player;
        public static OrbitCamera Cam;
        public static HudController Hud;
        public static CoreManager Cores;
        public static MapStreamer Map;
        public static bool Running;      // el juego ya cargo
        public static bool Paused;
        public static float PlayTime;
        public const int IgnoreLayer = 2;                       // "Ignore Raycast": capa del jugador
        public static int CastMask { get { return ~(1 << IgnoreLayer); } }

        public static void SetPaused(bool p)
        {
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
            GameInput.ResetAll();
        }

        public static void Reset()
        {
            Player = null; Cam = null; Hud = null; Cores = null; Map = null;
            Running = false; Paused = false; PlayTime = 0f;
            Time.timeScale = 1f;
        }
    }
}
