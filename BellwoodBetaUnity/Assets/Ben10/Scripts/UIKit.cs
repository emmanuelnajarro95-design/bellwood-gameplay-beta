using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AlienGenesis
{
    /// <summary>Utilidades para construir interfaz (uGUI) desde codigo.</summary>
    public static class UIKit
    {
        static Font anton, fira;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static Font Anton { get { if (anton == null) anton = Resources.Load<Font>("Ben10/Fonts/Anton-Regular"); return anton; } }
        public static Font Fira { get { if (fira == null) fira = Resources.Load<Font>("Ben10/Fonts/FiraSans-Bold"); return fira; } }

        public static readonly Color Green = new Color(0.35f, 1f, 0.45f, 1f);
        public static readonly Color Pink = new Color(1f, 0.35f, 0.8f, 1f);
        public static readonly Color Blue = new Color(0.4f, 0.75f, 1f, 1f);

        public static Sprite Spr(string name)
        {
            Sprite s;
            if (sprites.TryGetValue(name, out s) && s != null) return s;
            string path = "Ben10/UI/" + name;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            sprites[name] = s;
            return s;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        /// <summary>Imagen con ancla fija (anchor = esquina/centro, x e y en 0..1).</summary>
        public static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool raycast = false)
        {
            var rt = MakeRect(name, parent);
            Anchor(rt, anchor, anchor, anchor, pos, size);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = sprite; im.color = color; im.raycastTarget = raycast;
            im.preserveAspect = false;
            return im;
        }

        public static Image FullImg(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = MakeRect(name, parent);
            Stretch(rt);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = sprite; im.color = color; im.raycastTarget = raycast;
            return im;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size2, bool anton = true)
        {
            var rt = MakeRect(name, parent);
            Anchor(rt, anchor, anchor, anchor, pos, size2);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = anton ? Anton : Fira;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text TxtIn(RectTransform rt, string text, int size, Color color, TextAnchor align, bool anton = true)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = anton ? Anton : Fira;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static UIButton Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, int fontSize = 52)
        {
            var rt = MakeRect("Boton_" + label, parent);
            Anchor(rt, anchor, anchor, anchor, pos, size);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = Spr("btn_normal"); im.raycastTarget = true; im.color = Color.white;
            var b = rt.gameObject.AddComponent<UIButton>();
            b.image = im;
            b.onClick = onClick;
            var lrt = MakeRect("Texto", rt);
            Stretch(lrt);
            lrt.offsetMin = new Vector2(size.x * 0.14f, 0f);
            b.label = TxtIn(lrt, label, fontSize, new Color(0.75f, 0.95f, 0.8f), TextAnchor.MiddleLeft);
            b.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }
    }

    /// <summary>Boton con sprites normal / hover / presionado y sonidos.</summary>
    public sealed class UIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Image image;
        public Text label;
        public Action onClick;
        public Action onHover;
        public Action onExit;
        bool hover, down;

        public void SetLabel(string s) { if (label != null) label.text = s; }

        void Refresh()
        {
            string n = down ? "btn_pressed" : (hover ? "btn_hover" : "btn_normal");
            if (image != null) image.sprite = UIKit.Spr(n);
            if (label != null) label.color = down ? new Color(0.05f, 0.15f, 0.08f) : (hover ? Color.white : new Color(0.75f, 0.95f, 0.8f));
        }

        void OnDisable() { hover = false; down = false; Refresh(); }
        public void OnPointerEnter(PointerEventData e) { hover = true; Refresh(); AudioBank.Sfx("ui_hover", 0.6f); if (onHover != null) onHover(); }
        public void OnPointerExit(PointerEventData e) { hover = false; down = false; Refresh(); if (onExit != null) onExit(); }
        public void OnPointerDown(PointerEventData e) { down = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { down = false; Refresh(); }
        public void OnPointerClick(PointerEventData e) { AudioBank.Sfx("ui_click", 0.9f); if (onClick != null) onClick(); }
    }

    /// <summary>Joystick flotante: aparece donde se toca dentro de su area.</summary>
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform area;
        public RectTransform baseRect, knob;
        public float radius = 120f;
        int pointer = -100;

        void Start() { SetVisible(false); }
        void SetVisible(bool v) { if (baseRect != null) baseRect.gameObject.SetActive(v); }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != -100) return;
            pointer = e.pointerId;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out local);
            baseRect.anchoredPosition = local;
            knob.anchoredPosition = Vector2.zero;
            SetVisible(true);
            Apply(e);
        }

        public void OnDrag(PointerEventData e) { if (e.pointerId == pointer) Apply(e); }

        void Apply(PointerEventData e)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out local);
            Vector2 v = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = v;
            GameInput.TouchMove = v / radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -100;
            GameInput.TouchMove = Vector2.zero;
            SetVisible(false);
        }

        void OnDisable() { pointer = -100; GameInput.TouchMove = Vector2.zero; }
    }

    /// <summary>Area para girar la camara arrastrando el dedo.</summary>
    public sealed class TouchLook : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        int pointer = -100;
        public void OnPointerDown(PointerEventData e) { if (pointer == -100) pointer = e.pointerId; }
        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            float k = 150f / Mathf.Max(400f, Screen.height);
            GameInput.TouchLook += e.delta * k;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) pointer = -100; }
        void OnDisable() { pointer = -100; }
    }

    /// <summary>Boton tactil que avisa al pulsar y soltar.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onDown, onUp;
        public Image tint;
        public Color idle = new Color(1, 1, 1, 0.75f), active = Color.white;
        public void OnPointerDown(PointerEventData e) { if (tint != null) tint.color = active; if (onDown != null) onDown(); }
        public void OnPointerUp(PointerEventData e) { if (tint != null) tint.color = idle; if (onUp != null) onUp(); }
        public void OnPointerExit(PointerEventData e) { }
    }
}
