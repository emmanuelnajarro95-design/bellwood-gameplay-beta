using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AlienGenesis
{
    /// <summary>Ajustes guardados en PlayerPrefs y utilidades globales.</summary>
    public static class GameSettings
    {
        public static event Action Changed;
        public static readonly string[] QualityNames = { "BAJA", "MEDIA", "ALTA" };

        static int DefaultQuality()
        {
            if (!Application.isMobilePlatform) return 2;
            return SystemInfo.systemMemorySize >= 5500 ? 1 : 0;
        }

        public static float MusicVol
        {
            get { return PlayerPrefs.GetFloat("ag_music", 0.7f); }
            set { PlayerPrefs.SetFloat("ag_music", Mathf.Clamp01(value)); if (Changed != null) Changed(); }
        }
        public static float SfxVol
        {
            get { return PlayerPrefs.GetFloat("ag_sfx", 0.9f); }
            set { PlayerPrefs.SetFloat("ag_sfx", Mathf.Clamp01(value)); if (Changed != null) Changed(); }
        }
        public static int Quality
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("ag_quality", DefaultQuality()), 0, 2); }
            set { PlayerPrefs.SetInt("ag_quality", Mathf.Clamp(value, 0, 2)); ApplyGlobal(); if (Changed != null) Changed(); }
        }
        /// <summary>"ben" o "gwen".</summary>
        public static string Character
        {
            get { return PlayerPrefs.GetString("ag_char", "ben"); }
            set { PlayerPrefs.SetString("ag_char", value); if (Changed != null) Changed(); }
        }

        public static float MapRadius { get { return Quality == 0 ? 170f : (Quality == 1 ? 280f : 430f); } }
        public static float ColliderRadius { get { return Quality == 0 ? 90f : (Quality == 1 ? 120f : 150f); } }
        public static bool UseWaterShader { get { return Quality >= 1; } }
        public static float CameraFar { get { return MapRadius + 120f; } }

        public static void ApplyGlobal()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // En el editor no se toca el asset de URP (los cambios se quedarian guardados).
            if (Application.isEditor) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            int q = Quality;
            urp.renderScale = q == 0 ? 0.7f : (q == 1 ? 0.85f : 1f);
            urp.shadowDistance = q == 0 ? 25f : (q == 1 ? 45f : 80f);
        }
    }

    /// <summary>Partida guardada (nucleos recogidos, tiempo, posicion).</summary>
    [Serializable]
    public class SaveData
    {
        public string mask = "";
        public float time;
        public float x, y, z;
        public int energyLevel;
    }

    public static class SaveGame
    {
        const string Key = "ag_save";
        public static bool Has { get { return PlayerPrefs.HasKey(Key); } }
        public static SaveData Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return null;
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)); }
            catch (Exception) { return null; }
        }
        public static void Store(SaveData d) { PlayerPrefs.SetString(Key, JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
        public static void Clear() { PlayerPrefs.DeleteKey(Key); }
        public static float BestTime { get { return PlayerPrefs.GetFloat("ag_best", 0f); } set { PlayerPrefs.SetFloat("ag_best", value); } }
        /// <summary>Si es true, la escena Game carga la partida guardada; si no, empieza de cero.</summary>
        public static bool ContinueRequested;
    }
}
