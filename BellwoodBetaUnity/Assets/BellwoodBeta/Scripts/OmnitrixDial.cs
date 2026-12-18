using System;
using UnityEngine;

/// <summary>
/// Omnitrix selection and model-loading layer.
/// Alien prefabs are loaded from Resources/AlienForms/{resourceKey}.
/// The gameplay project can run without those prefabs; the dial reports which forms still need assets.
/// </summary>
[DisallowMultipleComponent]
public sealed class OmnitrixDial : MonoBehaviour
{
    [Serializable]
    private sealed class AlienSlot
    {
        public string displayName = "FORMA";
        public string resourceKey = "Form";
        public Color accent = Color.green;
    }

    [Header("Visual references")]
    [SerializeField] private Transform humanVisualRoot;
    [SerializeField] private HeroAnimationController humanAnimation;
    [SerializeField] private string resourcesFolder = "AlienForms";

    [Header("Available forms")]
    [SerializeField] private AlienSlot[] slots =
    {
        new AlienSlot { displayName = "FORMA 01", resourceKey = "Form01", accent = new Color(0.95f, 0.34f, 0.16f) },
        new AlienSlot { displayName = "FORMA 02", resourceKey = "Form02", accent = new Color(0.20f, 0.72f, 0.92f) },
        new AlienSlot { displayName = "FORMA 03", resourceKey = "Form03", accent = new Color(0.25f, 0.85f, 0.42f) },
        new AlienSlot { displayName = "FORMA 04", resourceKey = "Form04", accent = new Color(0.90f, 0.74f, 0.20f) },
        new AlienSlot { displayName = "FORMA 05", resourceKey = "Form05", accent = new Color(0.64f, 0.38f, 0.88f) },
        new AlienSlot { displayName = "FORMA 06", resourceKey = "Form06", accent = new Color(0.20f, 0.82f, 0.78f) }
    };

    private bool dialOpen;
    private OmnitrixCorePop coreVisual;
    private GameObject activeAlien;
    private int selectedIndex = -1;
    private string statusMessage = "Selecciona una forma.";
    private GUIStyle titleStyle;
    private GUIStyle statusStyle;
    private GUIStyle buttonStyle;

    public bool IsDialOpen => dialOpen;
    public bool IsTransformed => activeAlien != null;
    public int SelectedIndex => selectedIndex;

    public void Configure(Transform humanRoot, HeroAnimationController animationController)
    {
        humanVisualRoot = humanRoot;
        humanAnimation = animationController;
    }

    private void Awake()
    {
        coreVisual = GetComponentInChildren<OmnitrixCorePop>(true);
    }

    private void Update()
    {
        bool activated = Input.GetKeyDown(KeyCode.Q) || MobileControls.OmnitrixPressed;
        if (activated)
        {
            if (IsTransformed)
                RevertToHuman();
            else
                dialOpen = !dialOpen;

            if (humanAnimation != null)
                humanAnimation.PlayOmnitrixActivation();
            if (coreVisual == null)
                coreVisual = GetComponentInChildren<OmnitrixCorePop>(true);
            if (coreVisual != null)
                coreVisual.PlayActivation();
        }

        if (!dialOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            dialOpen = false;

        int count = Mathf.Min(slots == null ? 0 : slots.Length, 9);
        for (int i = 0; i < count; i++)
        {
            KeyCode key = (KeyCode)((int)KeyCode.Alpha1 + i);
            if (Input.GetKeyDown(key))
                SelectForm(i);
        }
    }

    public void SelectForm(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length)
            return;

        AlienSlot slot = slots[index];
        selectedIndex = index;
        if (coreVisual != null) coreVisual.PlayActivation();

        string resourcePath = string.IsNullOrEmpty(resourcesFolder)
            ? slot.resourceKey
            : resourcesFolder.TrimEnd('/') + "/" + slot.resourceKey;

        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
        {
            statusMessage = slot.displayName + ": falta agregar el modelo en Assets/Resources/" + resourcePath + ".";
            return;
        }

        if (activeAlien != null)
            Destroy(activeAlien);

        activeAlien = Instantiate(prefab, transform);
        activeAlien.name = slot.displayName;
        activeAlien.transform.localPosition = Vector3.zero;
        activeAlien.transform.localRotation = Quaternion.identity;
        activeAlien.transform.localScale = Vector3.one;

        if (humanVisualRoot != null)
            humanVisualRoot.gameObject.SetActive(false);

        dialOpen = false;
        statusMessage = "Transformación: " + slot.displayName;
    }

    public void RevertToHuman()
    {
        if (activeAlien != null)
            Destroy(activeAlien);

        activeAlien = null;
        if (humanVisualRoot != null)
            humanVisualRoot.gameObject.SetActive(true);

        dialOpen = false;
        statusMessage = "Forma humana restaurada.";
    }

    private void OnGUI()
    {
        if (!dialOpen)
            return;

        EnsureStyles();

        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;

        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 480f);
        scale = Mathf.Clamp(scale, 0.55f, 1.25f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

        float logicalWidth = Screen.width / scale;
        float logicalHeight = Screen.height / scale;
        float panelWidth = Mathf.Min(690f, logicalWidth - 28f);
        float panelHeight = 292f;
        Rect panel = new Rect((logicalWidth - panelWidth) * 0.5f, (logicalHeight - panelHeight) * 0.5f, panelWidth, panelHeight);

        GUI.color = new Color(0.025f, 0.055f, 0.065f, 0.96f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = Color.white;

        GUI.Label(new Rect(panel.x + 22f, panel.y + 16f, panelWidth - 44f, 34f), "OMNITRIX  /  SELECTOR DE FORMAS", titleStyle);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 51f, panelWidth - 44f, 24f), "Elige una ranura. Los modelos se incorporan como prefabs.", statusStyle);

        float gap = 10f;
        float buttonWidth = (panelWidth - 44f - gap * 2f) / 3f;
        float buttonHeight = 66f;
        for (int i = 0; i < slots.Length; i++)
        {
            int column = i % 3;
            int row = i / 3;
            Rect buttonRect = new Rect(
                panel.x + 22f + column * (buttonWidth + gap),
                panel.y + 87f + row * (buttonHeight + 10f),
                buttonWidth,
                buttonHeight);

            GUI.color = slots[i].accent;
            if (GUI.Button(buttonRect, (i + 1) + "  ·  " + slots[i].displayName, buttonStyle))
                SelectForm(i);
            GUI.color = Color.white;
        }

        GUI.Label(new Rect(panel.x + 22f, panel.y + 247f, panelWidth - 44f, 26f), statusMessage, statusStyle);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 270f, panelWidth - 44f, 18f), "Q / OMNI: cerrar   ·   ESC: cancelar   ·   1–6: seleccionar", statusStyle);

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = Color.white }
        };

        statusStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            normal = { textColor = new Color(0.82f, 0.90f, 0.90f) }
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            normal = { textColor = Color.white },
            hover = { textColor = Color.white },
            active = { textColor = Color.white }
        };
    }
}
