using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class InteractionPromptUI : MonoBehaviour
{
    private const float RootMarkerOffset = 0.6f;
    private const float MarkerGap = 6f;
    private const float MarkerScreenPadding = 8f;

    private static InteractionPromptUI instance;

    private Canvas canvas;
    private RectTransform canvasRect;
    private GameObject panel;
    private TextMeshProUGUI label;
    private RectTransform markerRect;
    private Transform target;
    private Camera cachedCamera;
    private float nextCameraSearchTime;
    private Texture2D backgroundTexture;
    private Sprite backgroundSprite;

    public static InteractionPromptUI Instance
    {
        get { return instance; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public static InteractionPromptUI Ensure()
    {
        if (instance != null)
        {
            if (!instance.gameObject.activeSelf)
                instance.gameObject.SetActive(true);

            return instance;
        }

        InteractionPromptUI existing =
            Object.FindObjectOfType<InteractionPromptUI>(true);

        if (existing != null)
        {
            if (!existing.gameObject.activeSelf)
                existing.gameObject.SetActive(true);

            instance = existing;
            return existing;
        }

        GameObject root = new GameObject(
            "InteractionPromptUI",
            typeof(RectTransform)
        );

        Canvas rootCanvas = root.AddComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 1000;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return root.AddComponent<InteractionPromptUI>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning(
                "[Interaction] duplicate prompt UI disabled on " + name
            );

            enabled = false;
            return;
        }

        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (backgroundSprite != null)
            Destroy(backgroundSprite);

        if (backgroundTexture != null)
            Destroy(backgroundTexture);
    }

    public void Show(Transform targetTransform, string itemName, string itemAction)
    {
        Build();

        target = targetTransform;

        if (cachedCamera == null)
            ResolveCamera();

        string text = FormatLabel(itemName, itemAction);
        if (label.text != text)
        {
            label.text = text;
            markerRect.sizeDelta = new Vector2(label.GetPreferredValues(text).x + 40f, 54f);
            Debug.Log("[Interaction] Prompt " + text);
        }
        UpdateMarkerPosition();
    }

    public void Hide()
    {
        target = null;

        if (panel != null && panel.activeSelf)
            panel.SetActive(false);

    }

    private void Build()
    {
        if (panel != null)
            return;

        EnsureCanvas();

        TMP_FontAsset font = ResolveFont();

        if (font == null)
        {
            Debug.LogWarning(
                "[Interaction] Chinese TMP font not found; prompt text may not render."
            );
        }
        else
        {
            Debug.Log("[Interaction] prompt UI using font " + font.name);
        }

        panel = CreatePanel(font);

        if (panel != null)
            panel.SetActive(false);

    }

    private void EnsureCanvas()
    {
        canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            GameObject canvasObject = new GameObject(
                "InteractionCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler)
            );

            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        canvasRect = canvas.GetComponent<RectTransform>();
    }

    private GameObject CreatePanel(TMP_FontAsset font)
    {
        GameObject root = new GameObject(
            "PromptPanel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        root.transform.SetParent(canvasRect, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        markerRect = rect;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

        Image background = root.GetComponent<Image>();
        backgroundSprite = CreateSolidSprite();
        background.sprite = backgroundSprite;
        background.type = Image.Type.Simple;
        background.color = new Color(0f, 0f, 0f, 0.82f);
        background.raycastTarget = false;

        GameObject textObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(root.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 6f);
        textRect.offsetMax = new Vector2(-12f, -6f);

        label = textObject.GetComponent<TextMeshProUGUI>();

        if (font != null)
        {
            label.font = font;

            if (font.material != null)
                label.fontSharedMaterial = font.material;
        }

        label.text = string.Empty;
        label.fontSize = 30f;
        label.color = new Color(1f, 0.96f, 0.86f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;

        return root;
    }

    private Sprite CreateSolidSprite()
    {
        backgroundTexture = new Texture2D(
            2,
            2,
            TextureFormat.RGBA32,
            false
        );

        Color32 white = new Color32(255, 255, 255, 255);
        backgroundTexture.SetPixels32(
            new Color32[] { white, white, white, white }
        );
        backgroundTexture.Apply();

        backgroundSprite = Sprite.Create(
            backgroundTexture,
            new Rect(0f, 0f, 2f, 2f),
            new Vector2(0.5f, 0.5f),
            100f
        );

        return backgroundSprite;
    }

    private void LateUpdate()
    {
        if (target != null) UpdateMarkerPosition();
        else if (panel != null && panel.activeSelf) Hide();
    }

    private void UpdateMarkerPosition()
    {
        if (panel == null || target == null || canvasRect == null)
            return;

        Camera camera = cachedCamera;

        if (camera == null)
        {
            if (Time.unscaledTime < nextCameraSearchTime)
            {
                panel.SetActive(false);
                return;
            }

            nextCameraSearchTime = Time.unscaledTime + 1f;
            camera = ResolveCamera();

            if (camera == null)
            {
                panel.SetActive(false);
                return;
            }
        }

        Vector3 worldPoint = target.position;
        worldPoint.y = GetTargetTopY(target);

        Vector3 screenPoint = camera.WorldToScreenPoint(worldPoint);

        if (screenPoint.z < 0f)
        {
            panel.SetActive(false);
            return;
        }

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        float halfWidth = markerRect.rect.width * 0.5f * scale;
        float halfHeight = markerRect.rect.height * 0.5f * scale;

        screenPoint.y += halfHeight + MarkerGap;
        screenPoint.x = Mathf.Clamp(
            screenPoint.x,
            halfWidth + MarkerScreenPadding,
            Screen.width - halfWidth - MarkerScreenPadding
        );
        screenPoint.y = Mathf.Clamp(
            screenPoint.y,
            halfHeight + MarkerScreenPadding,
            Screen.height - halfHeight - MarkerScreenPadding
        );

        Vector2 localPoint;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPoint,
            null,
            out localPoint))
        {
            markerRect.anchoredPosition = localPoint;
            if (!panel.activeSelf) panel.SetActive(true);
        }
        else
        {
            panel.SetActive(false);
        }
    }

    private static float GetTargetTopY(Transform targetTransform)
    {
        float top = targetTransform.position.y;
        bool found = false;

        SpriteRenderer[] spriteRenderers =
            targetTransform.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer spriteRenderer = spriteRenderers[i];

            if (spriteRenderer == null ||
                !spriteRenderer.enabled ||
                !spriteRenderer.gameObject.activeInHierarchy ||
                spriteRenderer.sprite == null)
            {
                continue;
            }

            float candidate = spriteRenderer.bounds.max.y;

            if (!found || candidate > top)
            {
                top = candidate;
                found = true;
            }
        }

        if (found)
            return top;

        Collider[] colliders =
            targetTransform.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider collider = colliders[i];

            if (collider == null ||
                !collider.enabled ||
                !collider.gameObject.activeInHierarchy)
            {
                continue;
            }

            float candidate = collider.bounds.max.y;

            if (!found || candidate > top)
            {
                top = candidate;
                found = true;
            }
        }

        if (found)
            return top;

        Collider2D[] colliders2D =
            targetTransform.GetComponentsInChildren<Collider2D>(true);

        for (int i = 0; i < colliders2D.Length; i++)
        {
            Collider2D collider = colliders2D[i];

            if (collider == null ||
                !collider.enabled ||
                !collider.gameObject.activeInHierarchy)
            {
                continue;
            }

            float candidate = collider.bounds.max.y;

            if (!found || candidate > top)
            {
                top = candidate;
                found = true;
            }
        }

        if (found)
            return top;

        return targetTransform.position.y + RootMarkerOffset;
    }

    private Camera ResolveCamera()
    {
        if (cachedCamera != null)
            return cachedCamera;

        cachedCamera = Camera.main;

        if (cachedCamera != null)
            return cachedCamera;

        Camera[] cameras = Object.FindObjectsOfType<Camera>(true);

        for (int i = 0; i < cameras.Length; i++)
        {
            Camera candidate = cameras[i];

            if (candidate != null && candidate.isActiveAndEnabled)
            {
                cachedCamera = candidate;
                break;
            }
        }

        return cachedCamera;
    }

    private static TMP_FontAsset ResolveFont()
    {
        GasRoom[] rooms = Object.FindObjectsOfType<GasRoom>(true);

        for (int i = 0; i < rooms.Length; i++)
        {
            GasRoom room = rooms[i];

            if (room != null &&
                room.gasLevelText != null &&
                room.gasLevelText.font != null)
            {
                return room.gasLevelText.font;
            }
        }

        TMP_Text[] texts = Object.FindObjectsOfType<TMP_Text>(true);
        TMP_FontAsset fallback = null;

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_FontAsset font = texts[i] != null ? texts[i].font : null;

            if (font == null)
                continue;

            string fontName = font.name;

            if (fontName.IndexOf(
                    "Noto",
                    System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                fontName.IndexOf(
                    "CJK",
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return font;
            }

            if (fallback == null)
                fallback = font;
        }

        if (fallback != null)
            return fallback;

        return TMP_Settings.defaultFontAsset;
    }

    private static string FormatLabel(string itemName, string itemAction)
    {
        string action = itemAction == "躲藏" ? "隐藏" : itemAction;
        string hint = action == "S+E 下行" || action == "按住 S 下行"
            ? "按 S + E 键下行"
            : "按 E 键" + action;
        if (string.IsNullOrEmpty(itemName)) return hint;
        if (action == "隐藏" || action == "离开")
        {
            int index = itemName.LastIndexOf(" (", System.StringComparison.Ordinal);
            return index < 0 ? hint : hint + itemName.Substring(index);
        }
        return hint + " " + itemName;
    }
}
