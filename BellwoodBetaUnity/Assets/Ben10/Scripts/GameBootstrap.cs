using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AlienGenesis
{
    /// <summary>Arranca la escena Game: carga el mapa, el agua, el jugador, los nucleos y la interfaz.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        GameAssets assets;
        WaterSurface water;
        LoadingScreen loading;
        HudController hud;
        float autosave;
        int energyLevel;

        IEnumerator Start()
        {
            Game.Reset();
            GameSettings.ApplyGlobal();
            UIKit.EnsureEventSystem();
            loading = LoadingScreen.Create("Cargando el mundo...");
            yield return null;

            assets = GameAssets.Load();
            if (assets == null || assets.mapChunks == null)
            {
                loading.Set(0f, "Faltan los datos del juego. Ejecuta el menu Ben10 > Construir TODO.");
                yield break;
            }
            var meta = assets.ParseMeta();
            Game.Meta = meta; Game.Sea = meta.sea;
            AudioBank.Music("music_game");
            AudioBank.StartAmbience();

            SaveData save = SaveGame.ContinueRequested ? SaveGame.Load() : null;
            SaveGame.ContinueRequested = false;
            Vector3 spawn = meta.spawn.ToVector() + Vector3.up * 0.7f;
            if (save != null) spawn = new Vector3(save.x, save.y + 0.7f, save.z);

            // jugador
            var pgo = new GameObject("Jugador");
            var player = pgo.AddComponent<PlayerController>();
            var rig = CharacterRig.Create(GameSettings.Character, null);
            if (rig == null) rig = CharacterRig.Create("ben", null);
            player.Init(rig, assets, spawn, 0f);
            Game.Player = player;
            Game.Cam = OrbitCamera.Create(pgo.transform, 0f);
            loading.Set(0.05f, "Construyendo la ciudad...");
            yield return null;

            // mapa
            var mgo = new GameObject("Mapa");
            var map = mgo.AddComponent<MapStreamer>();
            map.Init(assets, pgo.transform);
            Game.Map = map;
            yield return map.LoadInitial(spawn, delegate (float p) { loading.Set(0.05f + p * 0.75f); });

            // agua
            loading.Set(0.85f, "Llenando el mar...");
            var wgo = new GameObject("Agua");
            water = wgo.AddComponent<WaterSurface>();
            water.Init(pgo.transform, Game.Sea, PickWaterMaterial());
            yield return null;

            // nucleos
            var cgo = new GameObject("Nucleos");
            var cores = cgo.AddComponent<CoreManager>();
            string mask = save != null ? save.mask : "";
            cores.Init(assets, meta, mask);
            Game.Cores = cores;
            if (save != null)
            {
                Game.PlayTime = save.time;
                energyLevel = save.energyLevel;
                player.SetEnergyLevel(energyLevel);
            }
            cores.Picked += OnCorePicked;

            // cielo y hora
            SkyBridge.Setup(save != null ? 12f : 10f);

            // interfaz
            loading.Set(0.95f, "Casi listo...");
            hud = HudController.Create();
            hud.OnExitToTitle = ExitToTitle;
            hud.OnQualityChanged = ApplyQualityLive;
            Game.Hud = hud;
            yield return null;

            Game.Running = true;
            loading.Hide();
            hud.Toast(save != null ? "PARTIDA CARGADA" : "RECOGE TODOS LOS NUCLEOS", UIKit.Green);
        }

        Material PickWaterMaterial()
        {
            if (GameSettings.UseWaterShader && assets.waterMaterial != null) return assets.waterMaterial;
            return assets.waterFallback != null ? assets.waterFallback : assets.waterMaterial;
        }

        void ApplyQualityLive()
        {
            if (Game.Map != null) Game.Map.Refresh();
            if (water != null) water.SetMaterial(PickWaterMaterial());
            if (Game.Cam != null && Game.Cam.Cam != null) Game.Cam.Cam.farClipPlane = GameSettings.CameraFar;
            GameSettings.ApplyGlobal();
        }

        void OnCorePicked(int n, int total, bool isWater)
        {
            if (!Game.Running) return;
            hud.Toast("NUCLEO " + n + " / " + total, isWater ? new Color(0.5f, 0.9f, 1f) : UIKit.Green);
            int level = n >= 40 ? 3 : (n >= 25 ? 2 : (n >= 10 ? 1 : 0));
            if (level > energyLevel)
            {
                energyLevel = level;
                Game.Player.SetEnergyLevel(level);
                hud.Toast("OMNITRIX MEJORADO: ENERGIA " + Mathf.RoundToInt(Game.Player.MaxEnergy), new Color(1f, 0.95f, 0.4f));
                AudioBank.Sfx("power_on", 1f);
            }
            hud.SaveNow();
            if (n >= total)
            {
                float best = SaveGame.BestTime;
                bool isBest = best <= 0f || Game.PlayTime < best;
                if (isBest) SaveGame.BestTime = Game.PlayTime;
                SaveGame.Clear();
                hud.ShowWin(Game.PlayTime, isBest);
            }
        }

        void ExitToTitle()
        {
            AudioBank.StopAmbience();
            Game.Reset();
            GameInput.ResetAll();
            SceneManager.LoadScene("Title");
        }

        void Update()
        {
            if (!Game.Running || Game.Paused) return;
            autosave += Time.deltaTime;
            if (autosave > 20f) { autosave = 0f; hud.SaveNow(); }
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || !Game.Running || hud == null) return;
            hud.SaveNow();
            if (!Game.Paused) hud.TogglePause();
        }

        void OnApplicationQuit() { if (Game.Running && hud != null) hud.SaveNow(); }
    }
}
