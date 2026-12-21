using UnityEngine;
using UnityEngine.SceneManagement;

public class StorybookScene : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "GameScene";
    [SerializeField] private AudioClip pageTurnSound;
    [SerializeField] private StorybookData book;

    private StorybookData currentBook;
    private AudioSource audioSource;
    private Texture2D pixel;
    private Texture2D leftMouseControlTexture;
    private Texture2D rightMouseControlTexture;
    private int currentPage;
    private bool isFlipping;
    private bool showProceedConfirmation;
    private bool hasValidBook;
    private int flipFromPage;
    private int flipToPage;
    private int flipDirection;
    private float flipElapsed;
    private float pageVisibleElapsed;
    private string bookErrorMessage = "Storybook data is not assigned.";
    private GUIStyle instructionStyle;
    private GUIStyle captionStyle;
    private GUIStyle captionShadowStyle;
    private GUIStyle exitControlStyle;
    private GUIStyle dialogStyle;
    private GUIStyle buttonStyle;

    private const float PageFlipDuration = 0.68f;
    private const float PageDescriptionDelay = 1f;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        if (pageTurnSound == null)
            pageTurnSound = CreatePageTurnSound();
        pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        leftMouseControlTexture = CreateMouseControlTexture(true);
        rightMouseControlTexture = CreateMouseControlTexture(false);

        currentBook = book;
        if (currentBook == null)
        {
            Debug.LogError($"No StorybookData asset is assigned to scene '{SceneManager.GetActiveScene().name}'.");
            return;
        }

        if (currentBook.Pages == null || currentBook.Pages.Count == 0)
        {
            bookErrorMessage = $"Storybook '{currentBook.Title}' has no pages yet.";
            Debug.LogWarning(bookErrorMessage);
            return;
        }

        for (int i = 0; i < currentBook.Pages.Count; i++)
        {
            if (currentBook.Pages[i] == null || currentBook.Pages[i].Image == null)
            {
                bookErrorMessage = $"Storybook '{currentBook.Title}' is missing an image on page {i + 1}.";
                Debug.LogError(bookErrorMessage);
                return;
            }
        }

        hasValidBook = true;
    }

    private void OnDestroy()
    {
        Destroy(leftMouseControlTexture);
        Destroy(rightMouseControlTexture);
    }

    private void Update()
    {
        if (isFlipping)
        {
            flipElapsed += Time.unscaledDeltaTime;
            if (flipElapsed >= PageFlipDuration)
            {
                currentPage = flipToPage;
                isFlipping = false;
                pageVisibleElapsed = 0f;
            }

            return;
        }

        if (showProceedConfirmation || !hasValidBook)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            showProceedConfirmation = true;
            return;
        }

        pageVisibleElapsed += Time.unscaledDeltaTime;
        if (pageVisibleElapsed < PageDescriptionDelay)
            return;

        if (Input.GetMouseButtonDown(1))
            TurnPage(1);
        else if (Input.GetMouseButtonDown(0))
            TurnPage(-1);
    }

    private void TurnPage(int direction)
    {
        if (!hasValidBook || isFlipping || showProceedConfirmation)
            return;

        int nextPage = currentPage + direction;
        if (nextPage < 0)
            return;

        if (nextPage >= currentBook.Pages.Count)
        {
            if (direction > 0)
                showProceedConfirmation = true;
            return;
        }

        flipFromPage = currentPage;
        flipToPage = nextPage;
        flipDirection = direction;
        flipElapsed = 0f;
        isFlipping = true;
        audioSource.PlayOneShot(pageTurnSound);
    }

    private void OnGUI()
    {
        EnsureStyles();

        Rect pageRect = new Rect(0, 0, Screen.width, Screen.height);

        if (hasValidBook)
            DrawCurrentPage(pageRect);
        else
        {
            DrawRect(pageRect, Color.black);
            GUI.Label(pageRect, bookErrorMessage, instructionStyle);
        }

        if (hasValidBook && !isFlipping && pageVisibleElapsed >= PageDescriptionDelay)
        {
            string caption = currentBook.Pages[currentPage].Description;
            DrawRect(pageRect, new Color(0f, 0f, 0f, 0.48f));
            Rect captionRect = new Rect(Screen.width * 0.14f, Screen.height * 0.36f, Screen.width * 0.72f, Screen.height * 0.28f);
            GUI.Label(new Rect(captionRect.x + 2f, captionRect.y + 3f, captionRect.width, captionRect.height), caption, captionShadowStyle);
            GUI.Label(captionRect, caption, captionStyle);
        }

        if (showProceedConfirmation)
            DrawProceedConfirmation();
        else if (hasValidBook)
            DrawPageControls();
    }

    private void DrawCurrentPage(Rect pageRect)
    {
        if (!isFlipping)
        {
            GUI.DrawTexture(pageRect, currentBook.Pages[currentPage].Image, ScaleMode.ScaleAndCrop);
            return;
        }

        float progress = Mathf.Clamp01(flipElapsed / PageFlipDuration);
        GUI.DrawTexture(pageRect, currentBook.Pages[flipToPage].Image, ScaleMode.ScaleAndCrop);

        int segments = Mathf.Clamp(Mathf.CeilToInt(pageRect.height / 14f), 48, 112);

        for (int i = 0; i < segments; i++)
        {
            float sliceY = pageRect.height * i / segments;
            float sliceHeight = pageRect.height * (i + 1) / segments - sliceY;
            float verticalPosition = (sliceY + sliceHeight * 0.5f) / pageRect.height;
            float cornerDelay = Mathf.Pow(1f - verticalPosition, 1.5f) * 0.42f;
            float segmentProgress = Mathf.Clamp01((progress - cornerDelay) / (1f - cornerDelay));
            float easedProgress = Mathf.SmoothStep(0f, 1f, segmentProgress);
            float segmentCurl = Mathf.Sin(segmentProgress * Mathf.PI);
            float foldX = flipDirection > 0
                ? Mathf.Lerp(pageRect.xMax, pageRect.x, easedProgress)
                : Mathf.Lerp(pageRect.x, pageRect.xMax, easedProgress);
            float edgeCurve = pageRect.width * 0.045f * segmentCurl;
            float sliceFoldX = Mathf.Clamp(
                foldX + Mathf.Sin(verticalPosition * Mathf.PI) * edgeCurve * flipDirection,
                pageRect.x,
                pageRect.xMax);
            Rect visiblePage = flipDirection > 0
                ? new Rect(pageRect.x, pageRect.y + sliceY, sliceFoldX - pageRect.x, sliceHeight)
                : new Rect(sliceFoldX, pageRect.y + sliceY, pageRect.xMax - sliceFoldX, sliceHeight);

            if (visiblePage.width > 1f)
            {
                GUI.BeginGroup(visiblePage);
                GUI.DrawTexture(
                    new Rect(0f, pageRect.y - visiblePage.y, visiblePage.width, pageRect.height),
                    currentBook.Pages[flipFromPage].Image,
                    ScaleMode.StretchToFill);
                GUI.EndGroup();
            }

            if (segmentCurl <= 0.001f)
                continue;

            float y = pageRect.y + sliceY;
            float sliceCurl = segmentCurl * (0.72f + 0.28f * Mathf.Sin(verticalPosition * Mathf.PI));
            float shadowWidth = Mathf.Clamp(pageRect.width * 0.014f * sliceCurl, 2f, 28f);
            float curlWidth = pageRect.width * 0.035f * sliceCurl;
            float shadowX = flipDirection > 0 ? sliceFoldX : sliceFoldX - shadowWidth;
            DrawRect(new Rect(shadowX, y, shadowWidth, sliceHeight),
                new Color(0.025f, 0.018f, 0.012f, 0.38f * sliceCurl));

            float ribbonX = sliceFoldX - curlWidth * 0.5f;
            DrawRect(new Rect(ribbonX, y, curlWidth, sliceHeight),
                new Color(0.78f, 0.66f, 0.47f, 0.22f * sliceCurl));

            float highlightX = flipDirection > 0 ? sliceFoldX - 2f : sliceFoldX;
            DrawRect(new Rect(highlightX, y, 2f, sliceHeight),
                new Color(1f, 0.9f, 0.72f, 0.5f * sliceCurl));
        }
    }

    private void DrawProceedConfirmation()
    {
        DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.015f, 0.01f, 0.68f));

        float panelWidth = Mathf.Min(Screen.width * 0.76f, 620f);
        float panelHeight = Mathf.Min(Screen.height * 0.42f, 270f);
        Rect panel = new Rect((Screen.width - panelWidth) * 0.5f, (Screen.height - panelHeight) * 0.5f, panelWidth, panelHeight);
        DrawRect(panel, new Color(0.04f, 0.035f, 0.02f, 0.92f));

        GUI.Label(new Rect(panel.x + 24, panel.y + 28, panel.width - 48, 62), "Proceed to the gameplay?", dialogStyle);

        float buttonWidth = Mathf.Min(180f, (panel.width - 60f) / 2f);
        float buttonGap = 16f;
        float buttonsWidth = buttonWidth * 2f + buttonGap;
        float buttonY = panel.y + panel.height - 76f;
        float firstButtonX = panel.center.x - buttonsWidth * 0.5f;
        Rect stayButton = new Rect(firstButtonX, buttonY, buttonWidth, 48f);
        Rect proceedButton = new Rect(firstButtonX + buttonWidth + buttonGap, buttonY, buttonWidth, 48f);

        if (GUI.Button(stayButton, "Stay", buttonStyle))
            showProceedConfirmation = false;
        if (GUI.Button(proceedButton, "Proceed", buttonStyle))
            SceneManager.LoadScene(nextSceneName);
    }

    private void DrawPageControls()
    {
        GUI.Label(new Rect(24f, 20f, 200f, 44f), "ESC: EXIT", exitControlStyle);
        float controlWidth = Mathf.Clamp(Screen.height * 0.055f, 40f, 64f);
        float controlHeight = controlWidth * 1.5f;
        float controlY = Screen.height * 0.5f - controlHeight * 0.5f;
        GUI.DrawTexture(new Rect(32f, controlY, controlWidth, controlHeight), leftMouseControlTexture, ScaleMode.StretchToFill);
        GUI.DrawTexture(new Rect(Screen.width - 32f - controlWidth, controlY, controlWidth, controlHeight), rightMouseControlTexture, ScaleMode.StretchToFill);
    }

    private static Texture2D CreateMouseControlTexture(bool highlightLeftButton)
    {
        const int width = 72;
        const int height = 112;
        const float radius = 30f;
        const float topCenterY = 31f;
        const float bottomCenterY = 81f;
        const float innerRadius = 27f;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            float imageY = height - 1 - y;
            float centerY = Mathf.Clamp(imageY, topCenterY, bottomCenterY);
            for (int x = 0; x < width; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, imageY + 0.5f), new Vector2(width * 0.5f, centerY));
                bool selectedButton = imageY < 58 && (highlightLeftButton ? x < width * 0.5f : x >= width * 0.5f);

                if (distance > radius)
                {
                    if (distance <= radius + 7f && selectedButton)
                    {
                        byte alpha = (byte)(Mathf.Clamp01(1f - (distance - radius) / 7f) * 110f);
                        pixels[y * width + x] = new Color32(255, 190, 65, alpha);
                    }
                    continue;
                }

                if (distance > innerRadius)
                {
                    pixels[y * width + x] = new Color32(220, 174, 100, 255);
                    continue;
                }

                if (selectedButton)
                    pixels[y * width + x] = new Color32(255, 190, 65, 255);
                else if (imageY < 58)
                    pixels[y * width + x] = new Color32(76, 67, 55, 255);
                else
                    pixels[y * width + x] = new Color32(42, 37, 31, 255);

                if (x >= width * 0.5f - 1f && x < width * 0.5f + 1f && imageY < 60)
                    pixels[y * width + x] = new Color32(22, 19, 16, 255);

                if (x >= width * 0.5f - 3f && x < width * 0.5f + 3f && imageY >= 21 && imageY < 34)
                    pixels[y * width + x] = new Color32(220, 205, 180, 255);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, pixel);
        GUI.color = previous;
    }

    private void EnsureStyles()
    {
        if (instructionStyle != null)
            return;

        instructionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 48, 14, 20),
            wordWrap = true
        };
        SetTextColorForAllStates(instructionStyle, new Color(0.28f, 0.2f, 0.15f));

        captionStyle = new GUIStyle(instructionStyle)
        {
            fontSize = Mathf.Clamp(Screen.height / 26, 22, 42),
            fontStyle = FontStyle.Bold
        };
        SetTextColorForAllStates(captionStyle, new Color(1f, 0.82f, 0.16f));

        captionShadowStyle = new GUIStyle(captionStyle);
        SetTextColorForAllStates(captionShadowStyle, new Color(0.02f, 0.015f, 0f, 0.95f));

        exitControlStyle = new GUIStyle(instructionStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = Mathf.Clamp(Screen.height / 60, 12, 16)
        };
        SetTextColorForAllStates(exitControlStyle, Color.white);

        dialogStyle = new GUIStyle(instructionStyle)
        {
            fontSize = Mathf.Clamp(Screen.height / 42, 18, 28),
            fontStyle = FontStyle.Bold
        };
        SetTextColorForAllStates(dialogStyle, new Color(1f, 0.82f, 0.16f));

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 42, 16, 22),
            fontStyle = FontStyle.Bold
        };
        SetTextColorForAllStates(buttonStyle, new Color(1f, 0.82f, 0.16f));
    }

    private static void SetTextColorForAllStates(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
    }

    private static AudioClip CreatePageTurnSound()
    {
        const int sampleRate = 22050;
        const int sampleCount = 6615;
        float[] samples = new float[sampleCount];
        uint noiseState = 0x6d2b79f5;

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float progress = (float)i / samples.Length;
            float envelope = Mathf.Sin(progress * Mathf.PI) * Mathf.Exp(-progress * 2.2f);
            noiseState ^= noiseState << 13;
            noiseState ^= noiseState >> 17;
            noiseState ^= noiseState << 5;
            float noise = ((noiseState & 0xffff) / 32767.5f) - 1f;
            float tone = Mathf.Sin(2f * Mathf.PI * (190f - 80f * progress) * time);
            samples[i] = envelope * (noise * 0.22f + tone * 0.045f);
        }

        AudioClip clip = AudioClip.Create("Storybook Page Turn", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
