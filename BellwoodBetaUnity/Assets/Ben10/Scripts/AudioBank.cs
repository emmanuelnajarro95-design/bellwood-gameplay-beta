using System.Collections.Generic;
using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Musica y efectos. Se crea sola y sobrevive entre escenas.</summary>
    public sealed class AudioBank : MonoBehaviour
    {
        static AudioBank inst;
        AudioSource music, sfx, wind, water;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        string musicName = "";
        float windTarget, waterTarget;

        public static AudioBank Instance
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("AudioBank");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<AudioBank>();
                    inst.Init();
                }
                return inst;
            }
        }

        void Init()
        {
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false; music.spatialBlend = 0f;
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0f;
            wind = gameObject.AddComponent<AudioSource>(); wind.loop = true; wind.playOnAwake = false; wind.spatialBlend = 0f; wind.volume = 0f;
            water = gameObject.AddComponent<AudioSource>(); water.loop = true; water.playOnAwake = false; water.spatialBlend = 0f; water.volume = 0f;
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy() { GameSettings.Changed -= ApplyVolumes; if (inst == this) inst = null; }

        AudioClip Clip(string name)
        {
            AudioClip c;
            if (cache.TryGetValue(name, out c)) return c;
            c = Resources.Load<AudioClip>("Ben10/Audio/" + name);
            cache[name] = c;
            return c;
        }

        void ApplyVolumes() { music.volume = GameSettings.MusicVol * 0.55f; }

        public static void Music(string name)
        {
            var a = Instance;
            if (a.musicName == name && a.music.isPlaying) return;
            a.musicName = name;
            a.music.clip = a.Clip(name);
            a.music.volume = GameSettings.MusicVol * 0.55f;
            if (a.music.clip != null) a.music.Play();
        }

        public static void Sfx(string name, float volume = 1f, float pitch = 1f)
        {
            var a = Instance;
            var c = a.Clip(name);
            if (c == null) return;
            a.sfx.pitch = pitch;
            a.sfx.PlayOneShot(c, volume * GameSettings.SfxVol);
        }

        /// <summary>Activa los bucles ambientales de viento y agua (solo en el juego).</summary>
        public static void StartAmbience()
        {
            var a = Instance;
            if (a.wind.clip == null) { a.wind.clip = a.Clip("wind_loop"); }
            if (a.water.clip == null) { a.water.clip = a.Clip("water_loop"); }
            if (a.wind.clip != null && !a.wind.isPlaying) a.wind.Play();
            if (a.water.clip != null && !a.water.isPlaying) a.water.Play();
        }

        public static void StopAmbience()
        {
            if (inst == null) return;
            inst.windTarget = 0f; inst.waterTarget = 0f;
            inst.wind.Stop(); inst.water.Stop();
            inst.wind.volume = 0f; inst.water.volume = 0f;
        }

        public static void SetAmbience(float windVol, float waterVol)
        {
            var a = Instance;
            a.windTarget = Mathf.Clamp01(windVol); a.waterTarget = Mathf.Clamp01(waterVol);
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime);
            if (wind.isPlaying) wind.volume = Mathf.Lerp(wind.volume, windTarget * 0.5f * GameSettings.SfxVol, k);
            if (water.isPlaying) water.volume = Mathf.Lerp(water.volume, waterTarget * 0.6f * GameSettings.SfxVol, k);
        }
    }
}
