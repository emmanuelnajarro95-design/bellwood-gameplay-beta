using UnityEngine;

/// <summary>
/// Lightweight title, options and pause overlay for the first Android gameplay slice.
/// Uses IMGUI so the menu can be generated without hand-authored scene assets.
/// </summary>
public sealed class MainMenuOverlay : MonoBehaviour
{
    public static bool IsMenuOpen { get; private set; }

    private bool hasStarted;
    private bool optionsOpen;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle footerStyle;

    private void Awake()
    {
        OpenMenu();
    }

    private void Update()
    {
        if (!IsMenuOpen && (Input.GetKeyDown(KeyCode.Escape) || MobileControls.MenuPressed))
            OpenMenu();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        IsMenuOpen = false;
    }

    private void OpenMenu()
    {
        IsMenuOpen = true;
        optionsOpen = false;
        Time.timeScale = 0f;

        ThirdPersonCamera gameCamera = FindObjectOfType<ThirdPersonCamera>();
        if (gameCamera != null)
            gameCamera.SetCursorLocked(false);
    }

    private void StartGame()
    {
        hasStarted = true;
        IsMenuOpen = false;
        optionsOpen = false;
        Time.timeScale = 1f;

        ThirdPersonCamera gameCamera = FindObjectOfType<ThirdPersonCamera>();
        if (gameCamera != null)
            gameCamera.SetCursorLocked(!Application.isMobilePlatform);
    }

    private void OnGUI()
    {
        if (!IsMenuOpen)
            return;

        EnsureStyles();

        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        Color previousBackground = GUI.backgroundColor;

        float scale = Mathf.Min(Screen.width / 900f, Screen.height / 540f);
        scale = Mathf.Clamp(scale, 0.55f, 1.2f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

        float width = Screen.width / scale;
        float height = Screen.height / scale;

        GUI.color = new Color(0.015f, 0.025f, 0.035f, 0.86f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float panelWidth = Mathf.Min(610f, width - 36f);
        float panelHeight = optionsOpen ? 390f : 350f;
        Rect panel = new Rect((width - panelWidth) * 0.5f, (height - panelHeight) * 0.5f, panelWidth, panelHeight);

        GUI.color = new Color(0.035f, 0.075f, 0.085f, 0.98f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = Color.white;

        GUI.Label(new Rect(panel.x + 30f, panel.y + 24f, panelWidth - 60f, 62f), "GALVAN", titleStyle);
        GUI.Label(new Rect(panel.x + 32f, panel.y + 82f, panelWidth - 64f, 26f),
            "RECONSTRUCCIÓN FAN-MADE  ·  PROTOTIPO ANDROID", subtitleStyle);

        if (optionsOpen)
        {
            GUI.Label(new Rect(panel.x + 34f, panel.y + 128f, panelWidth - 68f, 30f),
                "CALIDAD GRÁFICA", subtitleStyle);

            float buttonWidth = (panelWidth - 88f) / 3f;
            string[] qualityNames = { "BAJA", "MEDIA", "ALTA" };
            int availableLevels = Mathf.Max(1, QualitySettings.names.Length);
            for (int i = 0; i < qualityNames.Length; i++)
            {
                Rect qualityRect = new Rect(panel.x + 34f + i * (buttonWidth + 10f), panel.y + 166f, buttonWidth, 54f);
                GUI.backgroundColor = new Color(0.12f, 0.48f, 0.25f, 1f);
                if (GUI.Button(qualityRect, qualityNames[i], buttonStyle))
                    QualitySettings.SetQualityLevel(Mathf.Clamp(i, 0, availableLevels - 1), true);
            }

            GUI.Label(new Rect(panel.x + 34f, panel.y + 232f, panelWidth - 68f, 52f),
                "Los ajustes finales se calibrarán después de medir el rendimiento en Android.", footerStyle);
            GUI.backgroundColor = new Color(0.12f, 0.24f, 0.30f, 1f);
            if (GUI.Button(new Rect(panel.x + 34f, panel.y + 304f, panelWidth - 68f, 54f), "VOLVER", buttonStyle))
                optionsOpen = false;
        }
        else
        {
            float buttonWidth = Mathf.Min(390f, panelWidth - 68f);
            float buttonX = panel.x + (panelWidth - buttonWidth) * 0.5f;

            GUI.backgroundColor = new Color(0.10f, 0.55f, 0.25f, 1f);
            if (GUI.Button(new Rect(buttonX, panel.y + 132f, buttonWidth, 58f), hasStarted ? "REANUDAR" : "JUGAR", buttonStyle))
                StartGame();

            GUI.backgroundColor = new Color(0.10f, 0.25f, 0.34f, 1f);
            if (GUI.Button(new Rect(buttonX, panel.y + 202f, buttonWidth, 58f), "OPCIONES", buttonStyle))
                optionsOpen = true;

            GUI.backgroundColor = new Color(0.28f, 0.13f, 0.15f, 1f);
            if (GUI.Button(new Rect(buttonX, panel.y + 272f, buttonWidth, 50f), "SALIR", buttonStyle))
                Application.Quit();
        }

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        GUI.backgroundColor = previousBackground;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 46,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.88f, 1f, 0.90f) }
        };

        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.62f, 0.83f, 0.75f) }
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white },
            hover = { textColor = Color.white },
            active = { textColor = Color.white }
        };

        footerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.72f, 0.80f, 0.82f) }
        };
    }
}
