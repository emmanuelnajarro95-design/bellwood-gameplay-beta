using UnityEngine;

public class BetaHUD : MonoBehaviour
{
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle panelStyle;

    private void OnGUI()
    {
        if (MainMenuOverlay.IsMenuOpen)
            return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            panelStyle = new GUIStyle(GUI.skin.box);
        }

        GUI.Box(new Rect(18, 18, 350, 132), GUIContent.none, panelStyle);
        GUI.Label(new Rect(32, 28, 320, 32), "GALVAN — REBUILD", titleStyle);
        if (Application.isMobilePlatform || Input.touchSupported)
        {
            GUI.Label(new Rect(32, 68, 320, 22), "Joystick: mover     Arrastra a la derecha: cámara", bodyStyle);
            GUI.Label(new Rect(32, 90, 320, 22), "Botones: correr, saltar, golpe y Omnitrix", bodyStyle);
            GUI.Label(new Rect(32, 112, 320, 22), "Prototipo de reconstrucción — contenido provisional", bodyStyle);
        }
        else
        {
            GUI.Label(new Rect(32, 68, 320, 22), "WASD  Mover     SHIFT  Correr", bodyStyle);
            GUI.Label(new Rect(32, 90, 320, 22), "SPACE  Saltar     Q  Omnitrix", bodyStyle);
            GUI.Label(new Rect(32, 112, 320, 22), "Mouse  Cámara     ESC  Pausa", bodyStyle);
        }
    }
}
