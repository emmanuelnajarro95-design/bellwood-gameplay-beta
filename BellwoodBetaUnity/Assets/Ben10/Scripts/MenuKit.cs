using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlienGenesis
{
    /// <summary>Paneles compartidos entre el titulo y la pausa.</summary>
    public static class MenuKit
    {
        public const string CreditsText =
            "BEN 10: ALIEN GENESIS  -  proyecto de fans, prototipo sin fines de lucro.\n\n" +
            "MAPA: \"GtaLC_2001_FULL-MAP (3D/Model)\" por Father Of The Poor (sketchfab.com/FatherOfThepPoor), licencia CC-BY-4.0. " +
            "Se modifico: conversion a trozos, texturas nuevas y nivel del mar.\n\n" +
            "AGUA: Water system by LazySakana - https://lazysakana.co.in\n" +
            "CIELO Y CLIMA: Sky and Weather por Deritu (licencia MIT).\n" +
            "FUENTES: Anton y Fira Sans (licencia SIL OFL).\n" +
            "MUSICA Y SONIDOS: generados para este proyecto.\n\n" +
            "Ben 10, Ben, Gwen, Kevin y el Omnitrix pertenecen a Cartoon Network / Warner Bros. Discovery. " +
            "Los modelos de Ben y Gwen provienen de sus versiones de Fortnite (Epic Games / Cartoon Network). " +
            "El mapa esta basado en una obra de Rockstar Games. Este proyecto no esta afiliado ni respaldado por sus propietarios.";

        /// <summary>Panel de creditos a pantalla completa con boton VOLVER.</summary>
        public static GameObject Credits(Transform parent, Action onClose)
        {
            var go = new GameObject("PanelCreditos", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIKit.Stretch(rt);
            UIKit.FullImg(rt, "Oscuro", null, new Color(0.01f, 0.05f, 0.04f, 0.96f), true);
            UIKit.Txt(rt, "Titulo", "CREDITOS", 90, UIKit.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 110f));
            var trt = UIKit.MakeRect("Texto", rt);
            UIKit.Anchor(trt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1560f, 640f));
            var t = UIKit.TxtIn(trt, CreditsText, 31, new Color(0.88f, 1f, 0.92f), TextAnchor.UpperLeft, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Button(rt, "VOLVER", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(520f, 120f), onClose);
            return go;
        }

        static float NextVol(float v)
        {
            if (v < 0.05f) return 0.35f;
            if (v < 0.5f) return 0.7f;
            if (v < 0.8f) return 1f;
            return 0f;
        }

        /// <summary>Panel de opciones del titulo (musica, efectos, calidad, creditos).</summary>
        public static GameObject Options(Transform parent, Action onClose)
        {
            var go = new GameObject("PanelOpciones", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIKit.Stretch(rt);
            UIKit.FullImg(rt, "Oscuro", null, new Color(0.01f, 0.05f, 0.04f, 0.9f), true);
            UIKit.Txt(rt, "Titulo", "OPCIONES", 90, UIKit.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 110f));
            Vector2 c = new Vector2(0.5f, 0.5f), sz = new Vector2(760f, 128f);
            UIButton bm = null, bs = null, bq = null;
            Action refresh = delegate
            {
                bm.SetLabel("MUSICA: " + Mathf.RoundToInt(GameSettings.MusicVol * 100f) + "%");
                bs.SetLabel("EFECTOS: " + Mathf.RoundToInt(GameSettings.SfxVol * 100f) + "%");
                bq.SetLabel("CALIDAD: " + GameSettings.QualityNames[GameSettings.Quality]);
            };
            bm = UIKit.Button(rt, "MUSICA", c, new Vector2(0f, 220f), sz, delegate { GameSettings.MusicVol = NextVol(GameSettings.MusicVol); refresh(); }, 48);
            bs = UIKit.Button(rt, "EFECTOS", c, new Vector2(0f, 80f), sz, delegate { GameSettings.SfxVol = NextVol(GameSettings.SfxVol); refresh(); }, 48);
            bq = UIKit.Button(rt, "CALIDAD", c, new Vector2(0f, -60f), sz, delegate { GameSettings.Quality = (GameSettings.Quality + 1) % 3; refresh(); }, 48);
            GameObject credits = Credits(rt, null);
            credits.GetComponentInChildren<UIButton>().onClick = delegate { credits.SetActive(false); };
            credits.SetActive(false);
            UIKit.Button(rt, "CREDITOS", c, new Vector2(0f, -200f), sz, delegate { credits.SetActive(true); }, 48);
            UIKit.Button(rt, "VOLVER", c, new Vector2(0f, -340f), sz, onClose, 48);
            refresh();
            return go;
        }
    }
}
