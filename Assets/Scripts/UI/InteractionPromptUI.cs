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
    private Image marker;
    private RectTransform markerRect;
    private Transform target;
    private Camera cachedCamera;
    private float nextCameraSearchTime;
    private Texture2D arrowTexture;
    private Sprite arrowSprite;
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

        if (arrowSprite != null)
            Destroy(arrowSprite);

        if (arrowTexture != null)
            Destroy(arrowTexture);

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

        if (label != null)
        {
            string text = FormatLabel(itemName, itemAction);

            if (label.text != text)
                label.text = text;
        }

        if (panel != null && !panel.activeSelf)
            panel.SetActive(true);

        if (marker != null)
        {
            bool showMarker = target != null;

            if (marker.gameObject.activeSelf != showMarker)
                marker.gameObject.SetActive(showMarker);

            if (showMarker)
                UpdateMarkerPosition();
        }
    }

    public void Hide()
    {
        target = null;

        if (panel != null && panel.activeSelf)
            panel.SetActive(false);

        if (marker != null && marker.gameObject.activeSelf)
            marker.gameObject.SetActive(false);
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
        marker = CreateMarker();

        if (panel != null)
            panel.SetActive(false);

        if (marker != null)
            marker.gameObject.SetActive(false);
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
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 48f);
        rect.sizeDelta = new Vector2(920f, 72f);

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
        textRect.offsetMin = new Vector2(24f, 8f);
        textRect.offsetMax = new Vector2(-24f, -8f);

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

    private Image CreateMarker()
    {
        GameObject root = new GameObject(
            "Marker",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        root.transform.SetParent(canvasRect, false);

        markerRect = root.GetComponent<RectTransform>();
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = new Vector2(30f, 30f);

        Image image = root.GetComponent<Image>();
        arrowSprite = CreateArrowSprite();
        image.sprite = arrowSprite;
        image.color = new Color(1f, 0.82f, 0.18f, 0.95f);
        image.preserveAspect = true;
        image.raycastTarget = false;

        root.SetActive(false);
        return image;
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

    private Sprite CreateArrowSprite()
    {
        const int size = 32;

        arrowTexture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        arrowTexture.filterMode = FilterMode.Bilinear;
        arrowTexture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        Color32 solid = new Color32(255, 255, 255, 255);
        Color32 clear = new Color32(255, 255, 255, 0);

        for (int y = 0; y < size; y++)
        {
            float t = y / (float)(size - 1);
            float halfWidth = Mathf.Lerp(1f, 13f, t);

            for (int x = 0; x < size; x++)
            {
                bool inside = Mathf.Abs(x - 15.5f) <= halfWidth;
                pixels[y * size + x] = inside ? solid : clear;
            }
        }

        arrowTexture.SetPixels32(pixels);
        arrowTexture.Apply();

        arrowSprite = Sprite.Create(
            arrowTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );

        return arrowSprite;
    }

    private void LateUpdate()
    {
        if (marker == null || !marker.gameObject.activeSelf)
            return;

        if (target == null)
        {
            marker.gameObject.SetActive(false);
            return;
        }

        UpdateMarkerPosition();
    }

    private void UpdateMarkerPosition()
    {
        if (marker == null || target == null || canvasRect == null)
            return;

        Camera camera = cachedCamera;

        if (camera == null)
        {
            if (Time.unscaledTime < nextCameraSearchTime)
            {
                marker.enabled = false;
                return;
            }

            nextCameraSearchTime = Time.unscaledTime + 1f;
            camera = ResolveCamera();

            if (camera == null)
            {
                marker.enabled = false;
                return;
            }
        }

        Vector3 worldPoint = target.position;
        worldPoint.y = GetTargetTopY(target);

        Vector3 screenPoint = camera.WorldToScreenPoint(worldPoint);

        if (screenPoint.z < 0f)
        {
            marker.enabled = false;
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
            marker.enabled = true;
        }
        else
        {
            marker.enabled = false;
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
        bool hasName = !string.IsNullOrEmpty(itemName);
        bool hasAction = !string.IsNullOrEmpty(itemAction);

        if (hasName && hasAction)
            return "[E] " + itemAction + " \u00B7 " + itemName;

        if (hasAction)
            return "[E] " + itemAction;

        if (hasName)
            return "[E] " + itemName;

        return "[E]";
    }
}
