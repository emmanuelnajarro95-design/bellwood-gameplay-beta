using UnityEngine;
using UnityEngine.UI;

namespace AlienGenesis
{
    /// <summary>Pantalla de carga con logo y barra de progreso (canvas propio, por encima de todo).</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        RectTransform fill;
        Text label;
        const float BarW = 900f;

        public static LoadingScreen Create(string text)
        {
            var canvas = UIKit.MakeCanvas("Carga", 1000);
            var ls = canvas.gameObject.AddComponent<LoadingScreen>();
            var bg = UIKit.FullImg(canvas.transform, "Fondo", null, new Color(0.02f, 0.06f, 0.05f, 1f), true);
            var bgFar = UIKit.Spr("bg_far");
            if (bgFar != null) { bg.sprite = bgFar; bg.color = new Color(0.55f, 0.7f, 0.6f, 1f); }
            var logo = UIKit.Img(canvas.transform, "Logo", UIKit.Spr("logo"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 372f));
            logo.preserveAspect = true;
            var back = UIKit.Img(canvas.transform, "BarraFondo", null, new Color(0f, 0f, 0f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(BarW + 8f, 34f));
            var frt = UIKit.MakeRect("BarraRelleno", back.transform);
            UIKit.Anchor(frt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(2f, 26f));
            var fi = frt.gameObject.AddComponent<Image>();
            fi.color = UIKit.Green; fi.raycastTarget = false;
            ls.fill = frt;
            ls.label = UIKit.Txt(canvas.transform, "Texto", text, 40, new Color(0.8f, 1f, 0.85f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(1200f, 60f));
            return ls;
        }

        public void Set(float p, string text = null)
        {
            if (fill != null) fill.sizeDelta = new Vector2(Mathf.Clamp01(p) * BarW, 26f);
            if (text != null && label != null) label.text = text;
        }

        public void Hide() { Destroy(gameObject); }
    }
}
