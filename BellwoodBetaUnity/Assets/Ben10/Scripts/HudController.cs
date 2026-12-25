using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlienGenesis
{
    /// <summary>Interfaz del juego: controles tactiles, contadores, Omnitrix, pausa y victoria.</summary>
    public sealed class HudController : MonoBehaviour
    {
        Canvas canvas;
        Text coresText, timeText, clockText, toast, powerName, arrowText, bestText;
        RectTransform energyFill, arrow, powerBadge;
        Image badgeImg, badgeIcon, jumpImg;
        GameObject pausePanel, winPanel, creditsPanel;
        UIButton btnChar, btnWeather, btnQuality, btnMusic, btnSfx;
        Text winText;
        float toastTimer, clockTimer;
        const float EnergyW = 190f;
        public Action OnExitToTitle;
        public Action OnQualityChanged;

        public static HudController Create()
        {
            UIKit.EnsureEventSystem();
            var canvas = UIKit.MakeCanvas("HUD", 10);
            var h = canvas.gameObject.AddComponent<HudController>();
            h.canvas = canvas;
            h.Build();
            return h;
        }

        void Build()
        {
            Transform root = canvas.transform;
            // --- area de camara (toda la pantalla)
            var look = UIKit.FullImg(root, "AreaCamara", null, new Color(0, 0, 0, 0), true);
            look.gameObject.AddComponent<TouchLook>();

            // --- joystick flotante (esquina inferior izquierda)
            var areaImg = UIKit.Img(root, "AreaJoystick", null, new Color(0, 0, 0, 0), new Vector2(0f, 0f), new Vector2(480f, 380f), new Vector2(960f, 760f), true);
            var area = areaImg.rectTransform;
            area.pivot = new Vector2(0.5f, 0.5f);
            var baseImg = UIKit.Img(area, "JoyBase", UIKit.Spr("ui_ring"), new Color(1, 1, 1, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 270f));
            var knobImg = UIKit.Img(baseImg.transform, "JoyKnob", UIKit.Spr("ui_circle"), new Color(0.5f, 1f, 0.6f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            var stick = areaImg.gameObject.AddComponent<TouchStick>();
            stick.area = area; stick.baseRect = baseImg.rectTransform; stick.knob = knobImg.rectTransform; stick.radius = 105f;

            // --- boton de salto
            jumpImg = UIKit.Img(root, "Saltar", UIKit.Spr("ui_circle"), new Color(0.3f, 0.9f, 0.5f, 0.55f), new Vector2(1f, 0f), new Vector2(-120f, 150f), new Vector2(230f, 230f), true);
            jumpImg.rectTransform.pivot = new Vector2(1f, 0f);
            var jr = UIKit.Img(jumpImg.transform, "Anillo", UIKit.Spr("ui_ring"), new Color(1, 1, 1, 0.8f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 230f));
            UIKit.Txt(jumpImg.transform, "Texto", "SALTAR", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 60f));
            var jh = jumpImg.gameObject.AddComponent<HoldButton>();
            jh.tint = jumpImg; jh.idle = new Color(0.3f, 0.9f, 0.5f, 0.55f); jh.active = new Color(0.6f, 1f, 0.7f, 0.95f);
            jh.onDown = GameInput.TouchJumpDown; jh.onUp = GameInput.TouchJumpUp;

            // --- Omnitrix: insignia hexagonal + energia
            var pb = UIKit.Img(root, "Omnitrix", UIKit.Spr("ui_hex"), new Color(0.15f, 0.8f, 0.35f, 0.85f), new Vector2(1f, 0f), new Vector2(-380f, 150f), new Vector2(190f, 190f), true);
            pb.rectTransform.pivot = new Vector2(1f, 0f);
            badgeImg = pb; powerBadge = pb.rectTransform;
            badgeIcon = UIKit.Img(pb.transform, "Icono", UIKit.Spr("ui_bolt"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            var ph = pb.gameObject.AddComponent<HoldButton>();
            ph.onDown = GameInput.TouchPower;
            powerName = UIKit.Txt(root, "PoderNombre", "NORMAL", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(1f, 0f), new Vector2(-475f, 112f), new Vector2(300f, 44f));
            var eb = UIKit.Img(root, "EnergiaFondo", null, new Color(0, 0, 0, 0.55f), new Vector2(1f, 0f), new Vector2(-380f, 80f), new Vector2(EnergyW + 8f, 22f));
            eb.rectTransform.pivot = new Vector2(1f, 0f);
            eb.rectTransform.anchoredPosition = new Vector2(-380f + 4f, 80f);
            var ert = UIKit.MakeRect("EnergiaRelleno", eb.transform);
            UIKit.Anchor(ert, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(EnergyW, 14f));
            var ei = ert.gameObject.AddComponent<Image>(); ei.color = UIKit.Green; ei.raycastTarget = false;
            energyFill = ert;

            // --- arriba izquierda: nucleos, tiempo, reloj
            UIKit.Img(root, "IconoNucleo", UIKit.Spr("ui_core"), UIKit.Green, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(64f, 64f)).rectTransform.pivot = new Vector2(0f, 1f);
            coresText = UIKit.Txt(root, "Nucleos", "0 / 0", 58, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(118f, -37f), new Vector2(400f, 70f));
            timeText = UIKit.Txt(root, "Tiempo", "00:00", 44, new Color(0.8f, 1f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(46f, -112f), new Vector2(300f, 50f));
            clockText = UIKit.Txt(root, "Reloj", "", 32, new Color(0.75f, 0.9f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(46f, -164f), new Vector2(500f, 40f), false);

            // --- flecha al nucleo mas cercano (arriba al centro)
            var arrowImg = UIKit.Img(root, "Flecha", UIKit.Spr("ui_arrow"), UIKit.Green, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(70f, 70f));
            arrow = arrowImg.rectTransform;
            arrowText = UIKit.Txt(root, "FlechaTexto", "", 34, new Color(0.8f, 1f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(500f, 40f), false);

            // --- boton de pausa (arriba derecha)
            var pz = UIKit.Img(root, "Pausa", UIKit.Spr("ui_hex"), new Color(0.05f, 0.2f, 0.12f, 0.8f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(110f, 110f), true);
            pz.rectTransform.pivot = new Vector2(1f, 1f);
            UIKit.Img(pz.transform, "B1", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(11f, 44f));
            UIKit.Img(pz.transform, "B2", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(11f, 44f));
            pz.gameObject.AddComponent<HoldButton>().onDown = delegate { TogglePause(); };

            // --- aviso central
            toast = UIKit.Txt(root, "Aviso", "", 64, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 280f), new Vector2(1400f, 90f));
            toast.color = new Color(1, 1, 1, 0);

            BuildPause(root);
            BuildWin(root);
        }

        // ------------------------------------------------------------------ pausa
        void BuildPause(Transform root)
        {
            pausePanel = new GameObject("PanelPausa", typeof(RectTransform));
            var prt = (RectTransform)pausePanel.transform;
            prt.SetParent(root, false);
            UIKit.Stretch(prt);
            UIKit.FullImg(prt, "Oscuro", null, new Color(0.01f, 0.05f, 0.04f, 0.86f), true);
            UIKit.Txt(prt, "Titulo", "PAUSA", 100, UIKit.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 440f), new Vector2(800f, 120f));
            Vector2 c = new Vector2(0.5f, 0.5f);
            Vector2 sz = new Vector2(640f, 128f);
            float x1 = -350f, x2 = 350f;
            UIKit.Button(prt, "CONTINUAR", c, new Vector2(x1, 270f), sz, delegate { TogglePause(); });
            UIKit.Button(prt, "REAPARECER", c, new Vector2(x1, 130f), sz, delegate
            {
                if (Game.Player != null) Game.Player.Respawn("Reaparecer");
                TogglePause();
            });
            btnChar = UIKit.Button(prt, "PERSONAJE: BEN", c, new Vector2(x1, -10f), sz, delegate
            {
                string next = GameSettings.Character == "ben" ? "gwen" : "ben";
                if (Game.Player != null) Game.Player.SwitchCharacter(next);
                RefreshPauseLabels();
            }, 44);
            btnWeather = UIKit.Button(prt, "CLIMA", c, new Vector2(x1, -150f), sz, delegate { SkyBridge.CycleWeather(); RefreshPauseLabels(); }, 44);
            UIKit.Button(prt, "CAMBIAR HORA", c, new Vector2(x1, -290f), sz, delegate { SkyBridge.CycleTime(); }, 44);
            btnQuality = UIKit.Button(prt, "CALIDAD", c, new Vector2(x2, 270f), sz, delegate
            {
                GameSettings.Quality = (GameSettings.Quality + 1) % 3;
                if (OnQualityChanged != null) OnQualityChanged();
                RefreshPauseLabels();
            }, 44);
            btnMusic = UIKit.Button(prt, "MUSICA", c, new Vector2(x2, 130f), sz, delegate { GameSettings.MusicVol = NextVol(GameSettings.MusicVol); RefreshPauseLabels(); }, 44);
            btnSfx = UIKit.Button(prt, "EFECTOS", c, new Vector2(x2, -10f), sz, delegate { GameSettings.SfxVol = NextVol(GameSettings.SfxVol); RefreshPauseLabels(); }, 44);
            UIKit.Button(prt, "CREDITOS", c, new Vector2(x2, -150f), sz, delegate { if (creditsPanel != null) creditsPanel.SetActive(true); }, 44);
            UIKit.Button(prt, "SALIR AL TITULO", c, new Vector2(x2, -290f), sz, delegate
            {
                SaveNow();
                if (OnExitToTitle != null) OnExitToTitle();
            }, 44);
            creditsPanel = MenuKit.Credits(prt, delegate { creditsPanel.SetActive(false); });
            creditsPanel.SetActive(false);
            pausePanel.SetActive(false);
        }

        static float NextVol(float v)
        {
            if (v < 0.05f) return 0.35f;
            if (v < 0.5f) return 0.7f;
            if (v < 0.8f) return 1f;
            return 0f;
        }

        void RefreshPauseLabels()
        {
            if (btnChar != null) btnChar.SetLabel("PERSONAJE: " + (GameSettings.Character == "gwen" ? "GWEN" : "BEN"));
            if (btnWeather != null) btnWeather.SetLabel("CLIMA: " + SkyBridge.WeatherLabels[SkyBridge.WeatherIndex]);
            if (btnQuality != null) btnQuality.SetLabel("CALIDAD: " + GameSettings.QualityNames[GameSettings.Quality]);
            if (btnMusic != null) btnMusic.SetLabel("MUSICA: " + Mathf.RoundToInt(GameSettings.MusicVol * 100f) + "%");
            if (btnSfx != null) btnSfx.SetLabel("EFECTOS: " + Mathf.RoundToInt(GameSettings.SfxVol * 100f) + "%");
        }

        public void TogglePause()
        {
            bool p = !Game.Paused;
            Game.SetPaused(p);
            pausePanel.SetActive(p);
            if (p) { RefreshPauseLabels(); SaveNow(); }
            else if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void SaveNow()
        {
            if (Game.Cores == null || Game.Player == null) return;
            var d = new SaveData();
            d.mask = Game.Cores.Mask(); d.time = Game.PlayTime;
            Vector3 p = Game.Player.LastSafe;
            d.x = p.x; d.y = p.y; d.z = p.z;
            d.energyLevel = Mathf.RoundToInt((Game.Player.MaxEnergy - 100f) / 25f);
            SaveGame.Store(d);
        }

        // ------------------------------------------------------------------ victoria
        void BuildWin(Transform root)
        {
            winPanel = new GameObject("PanelVictoria", typeof(RectTransform));
            var wrt = (RectTransform)winPanel.transform;
            wrt.SetParent(root, false);
            UIKit.Stretch(wrt);
            UIKit.FullImg(wrt, "Oscuro", null, new Color(0.01f, 0.08f, 0.05f, 0.9f), true);
            UIKit.Txt(wrt, "Titulo", "MISION CUMPLIDA", 110, UIKit.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1600f, 140f));
            winText = UIKit.Txt(wrt, "Texto", "", 54, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 200f), false);
            UIKit.Button(wrt, "SEGUIR EXPLORANDO", new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(760f, 128f), delegate
            {
                winPanel.SetActive(false); Game.SetPaused(false);
            }, 44);
            UIKit.Button(wrt, "VOLVER AL TITULO", new Vector2(0.5f, 0.5f), new Vector2(0f, -270f), new Vector2(760f, 128f), delegate
            {
                if (OnExitToTitle != null) OnExitToTitle();
            }, 44);
            winPanel.SetActive(false);
        }

        public void ShowWin(float time, bool newBest)
        {
            Game.SetPaused(true);
            winPanel.SetActive(true);
            winText.text = "Recogiste todos los nucleos\nTiempo: " + Format(time) + (newBest ? "   (NUEVO RECORD)" : "   Mejor: " + Format(SaveGame.BestTime));
            AudioBank.Sfx("win", 1f);
        }

        static string Format(float t)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(t));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        // ------------------------------------------------------------------ avisos
        public void Toast(string text, Color color)
        {
            toast.text = text;
            toast.color = color;
            toastTimer = 2.3f;
        }

        void Update()
        {
            // aviso
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                var c = toast.color; c.a = Mathf.Clamp01(toastTimer / 0.6f); toast.color = c;
            }
            if (!Game.Running) return;
            var pl = Game.Player;
            if (Game.Cores != null) coresText.text = Game.Cores.Collected + " / " + Game.Cores.Total;
            timeText.text = Format(Game.PlayTime);
            clockTimer -= Time.unscaledDeltaTime;
            if (clockTimer <= 0f)
            {
                clockTimer = 0.5f;
                if (SkyBridge.Available) clockText.text = SkyBridge.Clock() + "  " + SkyBridge.WeatherNow();
            }
            if (pl != null)
            {
                float e = Mathf.Clamp01(pl.Energy / Mathf.Max(1f, pl.MaxEnergy));
                energyFill.sizeDelta = new Vector2(EnergyW * e, 14f);
                Color pc = PlayerController.PowerColors[pl.Power];
                badgeImg.color = new Color(pc.r * 0.6f, pc.g * 0.6f, pc.b * 0.6f, 0.9f);
                badgeIcon.color = pc;
                powerName.text = PlayerController.PowerNames[pl.Power];
                powerName.color = pc;

                Vector3 np;
                if (Game.Cores != null && Game.Cores.Nearest(pl.transform.position, out np) && Game.Cam != null)
                {
                    Vector3 to = np - pl.transform.position;
                    float dist = new Vector2(to.x, to.z).magnitude;
                    Vector3 flat = new Vector3(to.x, 0f, to.z);
                    float ang = Vector3.SignedAngle(Game.Cam.PlanarForward, flat, Vector3.up);
                    arrow.localRotation = Quaternion.Euler(0f, 0f, -ang);
                    arrowText.text = Mathf.RoundToInt(dist) + " m";
                    arrow.gameObject.SetActive(true);
                }
                else { arrow.gameObject.SetActive(false); arrowText.text = ""; }
            }
        }
    }
}
