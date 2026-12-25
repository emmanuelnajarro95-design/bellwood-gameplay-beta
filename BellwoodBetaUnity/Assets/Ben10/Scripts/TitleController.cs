using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlienGenesis
{
    /// <summary>Pantalla de titulo "BEN 10: ALIEN GENESIS". Todo se construye desde codigo al iniciar la escena.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class TitleController : MonoBehaviour
    {
        /// <summary>Aqui se puede arrastrar el prefab de Kevin cuando exista el modelo. Tambien vale un prefab llamado "kevin" en Resources/Ben10/Characters.</summary>
        public GameObject kevinPrefab;

        static readonly Vector3 BenSlot = new Vector3(-0.05f, 0f, 0.70f);
        static readonly Vector3 GwenSlot = new Vector3(1.0f, 0f, -0.35f);
        static readonly Vector3 KevinSlot = new Vector3(-1.18f, 0f, -0.35f);
        static readonly Color Green = new Color(0.3f, 1f, 0.45f);
        static readonly Color Pink = new Color(1f, 0.3f, 0.8f);
        static readonly Color Blue = new Color(0.35f, 0.7f, 1f);

        Camera cam;
        CharacterRig ben, gwen;
        Transform omniBone, handBone;
        GameObject omniGlow, omniRing, omniFlare, manaGlow, manaRing;
        Light omniLight, manaLight;
        ParticleSystem omniSparks, manaSparks;
        RectTransform dialRt;
        Text kevinLabel, kevinSub, toast;
        Canvas bgCanvas, uiCanvas;
        GameObject optionsPanel, aliensPanel, flash;
        Image flashImg;
        float t, toastTimer;
        bool starting, hero;
        Material glowMat, ringMat, flareMat, padMat;
        GameObject kevinInstance;
        UIButton continueBtn;

        void Start()
        {
            Game.Reset();
            GameInput.ResetAll();
            GameSettings.ApplyGlobal();
            UIKit.EnsureEventSystem();
            glowMat = Resources.Load<Material>("Ben10/Mats/fx_glow");
            ringMat = Resources.Load<Material>("Ben10/Mats/fx_ring");
            flareMat = Resources.Load<Material>("Ben10/Mats/fx_flare");
            padMat = Resources.Load<Material>("Ben10/Mats/fx_pad");
            BuildCamera();
            BuildLights();
            BuildBackground();
            BuildCharacters();
            BuildFx();
            BuildUI();
            AudioBank.StopAmbience();
            AudioBank.Music("music_title");
        }

        // ------------------------------------------------------------------ escena
        void BuildCamera()
        {
            var go = new GameObject("Camara titulo");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.03f, 0.03f, 1f);
            go.AddComponent<AudioListener>();
            PlaceCamera(0f);
        }

        void PlaceCamera(float time)
        {
            Vector3 eye = new Vector3(0.6f - 0.12f * Mathf.Sin(0.45f * time), 1.30f + 0.025f * Mathf.Sin(0.33f * time), 4.9f);
            cam.transform.position = eye;
            cam.transform.LookAt(new Vector3(0.74f, 1.0f, 0f), Vector3.up);
        }

        void BuildLights()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.36f, 0.34f);
            RenderSettings.fog = false;
            MakeDirLight("Luz principal", new Vector3(-0.35f, -0.55f, -0.75f), new Color(1f, 0.96f, 0.9f), 1.1f);
            MakeDirLight("Contraluz A", new Vector3(0.8f, -0.3f, 0.6f), new Color(0.55f, 1f, 0.75f), 1.3f);
            MakeDirLight("Contraluz B", new Vector3(-0.8f, -0.3f, 0.6f), new Color(1f, 0.6f, 0.9f), 1.1f);
        }

        void MakeDirLight(string name, Vector3 forward, Color color, float intensity)
        {
            var go = new GameObject(name);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.color = color; l.intensity = intensity; l.shadows = LightShadows.None;
            go.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        void BuildBackground()
        {
            var go = new GameObject("Fondo");
            bgCanvas = go.AddComponent<Canvas>();
            bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            bgCanvas.worldCamera = cam;
            bgCanvas.planeDistance = 30f;
            bgCanvas.sortingOrder = -10;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0.5f;
            UIKit.FullImg(go.transform, "Cielo", UIKit.Spr("bg_far"), Color.white);
            var dial = UIKit.Img(go.transform, "Dial", UIKit.Spr("bg_dial"), new Color(1, 1, 1, 0.9f), new Vector2(0.62f, 0.5f), Vector2.zero, new Vector2(1500f, 1500f));
            dialRt = dial.rectTransform;
            UIKit.FullImg(go.transform, "Hexagonos", UIKit.Spr("bg_hex"), new Color(1, 1, 1, 0.8f));
        }

        void BuildCharacters()
        {
            ben = CharacterRig.Create("ben", null);
            if (ben != null) { ben.transform.position = BenSlot; ben.Play("titleA", 0f); omniBone = ben.FindBone("Anim_clock_Button"); }
            gwen = CharacterRig.Create("gwen", null);
            if (gwen != null) { gwen.transform.position = GwenSlot; gwen.Play("titleA", 0f); handBone = gwen.FindBone("middle_01_r"); }

            // plataformas
            MakePad("PlataformaBen", BenSlot, Green, 2.7f);
            MakePad("PlataformaGwen", GwenSlot, Pink, 2.7f);

            // Kevin: lugar vacio (o su modelo si existe)
            var kp = kevinPrefab != null ? kevinPrefab : Resources.Load<GameObject>("Ben10/Characters/kevin");
            MakePad("PlataformaKevin", KevinSlot, Blue, 2.7f);
            if (kp != null)
            {
                kevinInstance = Instantiate(kp, KevinSlot, Quaternion.identity);
            }
            else
            {
                var m = Fx.Make("PolvoKevin", null, glowMat, Blue, 0.1f, 2.2f, 0.7f, 0.55f, 16f);
                m.transform.position = KevinSlot + Vector3.up * 0.2f;
            }
        }

        void MakePad(string name, Vector3 pos, Color color, float size)
        {
            if (padMat == null) return;
            var q = Fx.GlowQuad(name, null, padMat, new Color(color.r, color.g, color.b, 0.9f), size);
            q.transform.position = pos + Vector3.up * 0.015f;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // el quad mira hacia arriba
        }

        void BuildFx()
        {
            // Omnitrix de Ben: brillo, anillo, destello, chispas y luz verde
            if (omniBone != null)
            {
                omniGlow = Fx.GlowQuad("OmnitrixBrillo", null, glowMat, new Color(0.4f, 1f, 0.5f, 0.7f), 0.55f);
                omniRing = Fx.GlowQuad("OmnitrixAnillo", null, ringMat, new Color(0.5f, 1f, 0.6f, 0.9f), 0.5f);
                omniFlare = Fx.GlowQuad("OmnitrixDestello", null, flareMat, new Color(0.7f, 1f, 0.75f, 0.45f), 1.1f);
                omniSparks = Fx.Make("OmnitrixChispas", null, glowMat, new Color(0.6f, 1f, 0.7f), 0.045f, 1.0f, 0.45f, 0.1f, 16f);
                var lg = new GameObject("OmnitrixLuz");
                omniLight = lg.AddComponent<Light>();
                omniLight.type = LightType.Point; omniLight.color = new Color(0.3f, 1f, 0.45f); omniLight.range = 3.2f; omniLight.intensity = 2.4f;
            }
            // Mana de Gwen
            if (handBone != null)
            {
                manaGlow = Fx.GlowQuad("ManaBrillo", null, glowMat, new Color(1f, 0.4f, 0.85f, 0.85f), 0.75f);
                manaRing = Fx.GlowQuad("ManaAnillo", null, ringMat, new Color(1f, 0.5f, 0.9f, 0.6f), 0.55f);
                manaSparks = Fx.Make("ManaChispas", null, glowMat, new Color(1f, 0.55f, 0.9f), 0.05f, 1.2f, 0.4f, 0.14f, 20f);
                var lg = new GameObject("ManaLuz");
                manaLight = lg.AddComponent<Light>();
                manaLight.type = LightType.Point; manaLight.color = new Color(1f, 0.35f, 0.8f); manaLight.range = 3.4f; manaLight.intensity = 2.6f;
            }
            // particulas ambientales
            var motes = Fx.Make("Motas", null, glowMat, new Color(0.5f, 1f, 0.7f, 0.8f), 0.07f, 8f, 0.18f, 6f, 9f);
            motes.transform.position = new Vector3(0.2f, 2f, 0.5f);
            var pm = motes.main; pm.maxParticles = 120;
        }

        // ------------------------------------------------------------------ interfaz
        void BuildUI()
        {
            uiCanvas = UIKit.MakeCanvas("Titulo UI", 5);
            Transform root = uiCanvas.transform;
            var logo = UIKit.Img(root, "Logo", UIKit.Spr("logo"), Color.white, new Vector2(0f, 1f), new Vector2(40f, -22f), new Vector2(780f, 322f));
            logo.rectTransform.pivot = new Vector2(0f, 1f);
            logo.preserveAspect = true;

            string[] labels = { "JUGAR", "CONTINUAR", "ALIENIGENAS", "OPCIONES", "SALIR" };
            labels[2] = "ALIEN\u00cdGENAS";
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var b = UIKit.Button(root, labels[i], new Vector2(0f, 1f), new Vector2(60f, -432f - i * 122f), new Vector2(620f, 129f), delegate { OnButton(idx); }, 58);
                b.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
                b.onHover = delegate { hero = true; };
                b.onExit = delegate { hero = false; };
                if (i == 1) continueBtn = b;
            }
            if (!SaveGame.Has && continueBtn != null) continueBtn.label.color = new Color(0.5f, 0.6f, 0.55f);

            UIKit.Txt(root, "Pie", "PROYECTO DE FANS   v0.1", 24, new Color(0.6f, 0.8f, 0.7f, 0.8f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(70f, 40f), new Vector2(700f, 36f), false);
            kevinLabel = UIKit.Txt(root, "KevinTitulo", "KEVIN", 54, new Color(0.55f, 0.8f, 1f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0f, 0f), Vector2.zero, new Vector2(500f, 70f));
            kevinSub = UIKit.Txt(root, "KevinSub", "(modelo pendiente)", 26, new Color(0.55f, 0.8f, 1f, 0.7f), TextAnchor.MiddleCenter, new Vector2(0f, 0f), Vector2.zero, new Vector2(500f, 40f), false);
            kevinLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            kevinSub.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            if (kevinInstance != null) { kevinLabel.gameObject.SetActive(false); kevinSub.gameObject.SetActive(false); }
            toast = UIKit.Txt(root, "Aviso", "", 48, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(1200f, 70f));
            toast.color = new Color(1, 1, 1, 0);

            optionsPanel = MenuKit.Options(root, delegate { optionsPanel.SetActive(false); });
            optionsPanel.SetActive(false);
            BuildAliens(root);

            var fl = UIKit.FullImg(root, "Destello", null, new Color(0.6f, 1f, 0.7f, 0f), false);
            flashImg = fl; flash = fl.gameObject;
        }

        void BuildAliens(Transform root)
        {
            aliensPanel = new GameObject("PanelAlienigenas", typeof(RectTransform));
            var rt = (RectTransform)aliensPanel.transform;
            rt.SetParent(root, false);
            UIKit.Stretch(rt);
            UIKit.FullImg(rt, "Oscuro", null, new Color(0.01f, 0.05f, 0.04f, 0.92f), true);
            UIKit.Txt(rt, "Titulo", "OMNITRIX", 100, UIKit.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 120f));
            var trt = UIKit.MakeRect("Texto", rt);
            UIKit.Anchor(trt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1400f, 600f));
            var tx = UIKit.TxtIn(trt,
                "Toca el Omnitrix en el juego para cambiar de poder:\n\n" +
                "VELOCIDAD  -  corres y nadas al doble de rapido.\n" +
                "SALTO  -  saltos gigantes para llegar a los techos.\n" +
                "PLANEO  -  mantén SALTAR en el aire para planear.\n\n" +
                "Cada poder gasta energia. Recoge nucleos para mejorar el Omnitrix.\n\n" +
                "KEVIN  -  proximamente (falta su modelo).",
                38, new Color(0.88f, 1f, 0.92f), TextAnchor.UpperLeft, false);
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Button(rt, "VOLVER", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(520f, 120f), delegate { aliensPanel.SetActive(false); });
            aliensPanel.SetActive(false);
        }

        void OnButton(int i)
        {
            if (starting) return;
            switch (i)
            {
                case 0: SaveGame.Clear(); StartGame(false); break;
                case 1:
                    if (SaveGame.Has) StartGame(true);
                    else ShowToast("NO HAY PARTIDA GUARDADA");
                    break;
                case 2: aliensPanel.SetActive(true); break;
                case 3: optionsPanel.SetActive(true); break;
                case 4:
                    Application.Quit();
                    ShowToast("EN EL TELEFONO SALES CON EL BOTON DE INICIO");
                    break;
            }
        }

        void ShowToast(string s) { toast.text = s; toastTimer = 2.2f; }

        void StartGame(bool cont)
        {
            starting = true;
            SaveGame.ContinueRequested = cont;
            AudioBank.Sfx("omnitrix", 1f);
            StartCoroutine(LoadRoutine());
        }

        IEnumerator LoadRoutine()
        {
            float f = 0f;
            while (f < 1f)
            {
                f += Time.unscaledDeltaTime / 0.8f;
                var c = flashImg.color; c.a = Mathf.Clamp01(f); flashImg.color = c;
                yield return null;
            }
            var ls = LoadingScreen.Create("Cargando...");
            AsyncOperation op = SceneManager.LoadSceneAsync("Game");
            while (!op.isDone)
            {
                ls.Set(op.progress / 0.9f * 0.2f);
                yield return null;
            }
        }

        // ------------------------------------------------------------------ animacion
        void Update()
        {
            t += Time.deltaTime;
            PlaceCamera(t);
            if (dialRt != null) dialRt.Rotate(0f, 0f, -2.2f * Time.deltaTime);
            string pose = hero ? "titleB" : "titleA";
            if (ben != null) ben.Play(pose, 0.45f);
            if (gwen != null) gwen.Play(pose, 0.45f);
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                var c = toast.color; c.a = Mathf.Clamp01(toastTimer / 0.5f); toast.color = c;
            }
            PlaceKevinLabel();
        }

        void PlaceKevinLabel()
        {
            if (kevinLabel == null || !kevinLabel.gameObject.activeSelf) return;
            Vector3 sp = cam.WorldToScreenPoint(KevinSlot + Vector3.up * 1.95f);
            var canvasRt = (RectTransform)uiCanvas.transform;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out local);
            // el ancla es abajo-izquierda: convertir desde el centro del canvas
            Vector2 half = canvasRt.rect.size * 0.5f;
            Vector2 pos = local + half;
            float a = 0.55f + 0.25f * Mathf.Sin(t * 2f);
            var c1 = kevinLabel.color; c1.a = a; kevinLabel.color = c1;
            var c2 = kevinSub.color; c2.a = a * 0.8f; kevinSub.color = c2;
            kevinLabel.rectTransform.anchoredPosition = pos;
            kevinSub.rectTransform.anchoredPosition = pos + new Vector2(0f, -48f);
        }

        void LateUpdate()
        {
            Vector3 toCam = -cam.transform.forward;
            Quaternion face = cam.transform.rotation;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            if (omniBone != null)
            {
                Vector3 p = omniBone.position + toCam * 0.05f;
                omniGlow.transform.SetPositionAndRotation(p, face);
                omniGlow.transform.localScale = Vector3.one * (0.5f + 0.18f * pulse);
                omniRing.transform.SetPositionAndRotation(p + toCam * 0.01f, face * Quaternion.Euler(0f, 0f, t * 40f));
                omniRing.transform.localScale = Vector3.one * (0.42f + 0.16f * pulse);
                omniFlare.transform.SetPositionAndRotation(p, face * Quaternion.Euler(0f, 0f, -t * 25f));
                omniFlare.transform.localScale = Vector3.one * (0.9f + 0.4f * pulse);
                omniSparks.transform.position = omniBone.position;
                omniLight.transform.position = omniBone.position + toCam * 0.35f;
                omniLight.intensity = 2.0f + 1.0f * pulse;
            }
            if (handBone != null)
            {
                Vector3 p = handBone.position + Vector3.up * 0.12f + toCam * 0.03f;
                manaGlow.transform.SetPositionAndRotation(p, face);
                manaGlow.transform.localScale = Vector3.one * (0.65f + 0.14f * pulse);
                manaRing.transform.SetPositionAndRotation(p + toCam * 0.01f, face * Quaternion.Euler(0f, 0f, -t * 55f));
                manaRing.transform.localScale = Vector3.one * (0.5f + 0.1f * (1f - pulse));
                manaSparks.transform.position = p;
                manaLight.transform.position = p + toCam * 0.3f;
                manaLight.intensity = 2.2f + 0.8f * pulse;
            }
        }
    }
}
