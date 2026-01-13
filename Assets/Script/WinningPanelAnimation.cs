using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class WinningPanelAnimation : MonoBehaviour
{
    [Header("Animation Elements")]
    public GameObject levelCompletedText; // Drag your "LEVEL COMPLETED" text here
    public GameObject nextButton; // Drag your arrow button here
    public GameObject timerIcon; // Drag your timer icon here (optional)

    [Header("Confetti System")]
    public GameObject confettiPrefab; // Create a small square/circle image prefab
    public int confettiCount = 50;
    public float confettiDuration = 3f;
    public Color[] confettiColors = { Color.red, Color.blue, Color.yellow, Color.green, Color.magenta, Color.cyan };

    [Header("Animation Settings")]
    public float textAnimationDelay = 0.5f;
    public float buttonAnimationDelay = 1.5f;
    public float iconAnimationDelay = 1f;
    public float confettiDelay = 0.2f;

    [Header("Sound Effects")]
    public AudioClip textPopSound;
    public AudioClip buttonPopSound;
    public AudioClip confettiSound; // 🎉 NEW: Confetti celebration sound

    private AudioSource audioSource;
    private Canvas parentCanvas;
    private List<GameObject> confettiPieces = new List<GameObject>();

    void Awake()
    {
        // Get or add AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        // Find parent canvas for confetti spawning
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null)
            parentCanvas = FindObjectOfType<Canvas>();
    }

    void OnEnable()
    {
        // Start the animation sequence when panel becomes active
        StartCoroutine(AnimateWinPanel());
    }

    IEnumerator AnimateWinPanel()
    {
        // Hide all elements initially
        SetupInitialState();

        // 🎉 START CONFETTI IMMEDIATELY for maximum celebration impact!
        StartCoroutine(CreateConfettiExplosion());

        // Wait a bit before starting animations
        yield return new WaitForSeconds(0.3f);

        // Animate "LEVEL COMPLETED" text
        yield return StartCoroutine(AnimateLevelCompletedText());

        // Animate timer icon (if available)
        if (timerIcon != null)
        {
            yield return new WaitForSeconds(iconAnimationDelay - textAnimationDelay);
            yield return StartCoroutine(AnimateTimerIcon());
        }

        // Animate button
        yield return new WaitForSeconds(buttonAnimationDelay - iconAnimationDelay);
        yield return StartCoroutine(AnimateButton());
    }

    void SetupInitialState()
    {
        // Hide level completed text
        if (levelCompletedText != null)
        {
            levelCompletedText.transform.localScale = Vector3.zero;
            levelCompletedText.SetActive(true);
        }

        // Hide button
        if (nextButton != null)
        {
            nextButton.transform.localScale = Vector3.zero;
            nextButton.SetActive(true);

            // Disable button interaction initially
            Button btn = nextButton.GetComponent<Button>();
            if (btn != null) btn.interactable = false;
        }

        // Hide timer icon
        if (timerIcon != null)
        {
            timerIcon.transform.localScale = Vector3.zero;
            timerIcon.SetActive(true);
        }
    }

    // 🎉 CONFETTI EXPLOSION ANIMATION
    IEnumerator CreateConfettiExplosion()
    {
        if (parentCanvas == null || confettiPrefab == null)
        {
            Debug.LogWarning("Canvas or Confetti Prefab not found! Creating simple confetti instead.");
            yield return StartCoroutine(CreateSimpleConfetti());
            yield break;
        }

        // Play confetti sound
        if (confettiSound != null && audioSource != null)
            audioSource.PlayOneShot(confettiSound);

        // Clear any existing confetti
        ClearConfetti();

        // Create confetti pieces
        for (int i = 0; i < confettiCount; i++)
        {
            CreateSingleConfettiPiece();

            // Stagger creation slightly for more natural effect
            if (i % 5 == 0) yield return new WaitForSeconds(0.02f);
        }

        // Clean up confetti after duration
        yield return new WaitForSeconds(confettiDuration);
        ClearConfetti();
    }

    void CreateSingleConfettiPiece()
    {
        GameObject confetti;

        if (confettiPrefab != null)
        {
            // Use provided prefab
            confetti = Instantiate(confettiPrefab, parentCanvas.transform);
        }
        else
        {
            // Create simple confetti piece
            confetti = CreateSimpleConfettiPiece();
        }

        confettiPieces.Add(confetti);

        // Get components
        RectTransform confettiRect = confetti.GetComponent<RectTransform>();
        Image confettiImage = confetti.GetComponent<Image>();

        if (confettiImage == null)
            confettiImage = confetti.AddComponent<Image>();

        // Set random color
        if (confettiColors.Length > 0)
            confettiImage.color = confettiColors[Random.Range(0, confettiColors.Length)];

        // Set random size
        float size = Random.Range(8f, 20f);
        confettiRect.sizeDelta = new Vector2(size, size);

        // Random starting position (top of screen)
        float startX = Random.Range(-Screen.width * 0.6f, Screen.width * 0.6f);
        float startY = Screen.height * 0.6f;
        confettiRect.anchoredPosition = new Vector2(startX, startY);

        // Random rotation
        confettiRect.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

        // Animate confetti falling
        AnimateConfettiPiece(confettiRect);
    }

    GameObject CreateSimpleConfettiPiece()
    {
        GameObject confetti = new GameObject("Confetti");
        confetti.transform.SetParent(parentCanvas.transform, false);

        Image img = confetti.AddComponent<Image>();

        // Create a simple colored square
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        img.sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);

        return confetti;
    }

    void AnimateConfettiPiece(RectTransform confettiRect)
    {
        // Random fall parameters
        float fallDistance = Random.Range(Screen.height * 0.8f, Screen.height * 1.2f);
        float fallDuration = Random.Range(confettiDuration * 0.8f, confettiDuration * 1.2f);
        float horizontalDrift = Random.Range(-100f, 100f);

        Vector2 startPos = confettiRect.anchoredPosition;
        Vector2 endPos = new Vector2(startPos.x + horizontalDrift, startPos.y - fallDistance);

        // Falling animation
        LeanTween.move(confettiRect, endPos, fallDuration)
            .setEase(LeanTweenType.easeInQuad);

        // Rotation animation
        float rotationSpeed = Random.Range(180f, 720f);
        LeanTween.rotateZ(confettiRect.gameObject, rotationSpeed, fallDuration);

        // Fade out near the end
        LeanTween.alpha(confettiRect, 0f, fallDuration * 0.3f)
            .setDelay(fallDuration * 0.7f);

        // Scale animation for extra pizzazz
        LeanTween.scale(confettiRect, Vector3.one * Random.Range(0.5f, 1.5f), fallDuration * 0.5f)
            .setEase(LeanTweenType.easeOutQuad);
    }

    // 🎉 SIMPLE CONFETTI (if no prefab provided)
    IEnumerator CreateSimpleConfetti()
    {
        // Play confetti sound
        if (confettiSound != null && audioSource != null)
            audioSource.PlayOneShot(confettiSound);

        // Create confetti using UI elements
        for (int i = 0; i < confettiCount / 2; i++) // Fewer pieces for simple version
        {
            CreateSimpleConfettiPiece();
            yield return new WaitForSeconds(0.05f);
        }

        yield return new WaitForSeconds(confettiDuration);
        ClearConfetti();
    }

    void ClearConfetti()
    {
        foreach (GameObject confetti in confettiPieces)
        {
            if (confetti != null)
                Destroy(confetti);
        }
        confettiPieces.Clear();
    }

    IEnumerator AnimateLevelCompletedText()
    {
        if (levelCompletedText == null) yield break;

        // Play sound effect
        if (textPopSound != null && audioSource != null)
            audioSource.PlayOneShot(textPopSound);

        // Bounce in animation with extra oomph for celebration
        LeanTween.scale(levelCompletedText, Vector3.one, 0.8f)
            .setEase(LeanTweenType.easeOutBack)
            .setOvershoot(1.5f); // 🎉 More dramatic bounce for celebration!

        yield return new WaitForSeconds(0.8f);

        // Add a celebration pulse effect
        LeanTween.scale(levelCompletedText, Vector3.one * 1.1f, 0.6f)
            .setEase(LeanTweenType.easeInOutSine)
            .setLoopPingPong();

        // 🎉 Add color cycling for extra celebration
        StartCoroutine(CelebrationColorCycle(levelCompletedText));
    }

    // 🎉 CELEBRATION COLOR CYCLING
    IEnumerator CelebrationColorCycle(GameObject textObject)
    {
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (text == null) yield break;

        Color originalColor = text.color;

        for (int i = 0; i < 3; i++) // Cycle 3 times
        {
            foreach (Color celebrationColor in confettiColors)
            {
                text.color = celebrationColor;
                yield return new WaitForSeconds(0.2f);
            }
        }

        text.color = originalColor; // Return to original color
    }

    IEnumerator AnimateTimerIcon()
    {
        if (timerIcon == null) yield break;

        // Scale up with multiple rotations for celebration
        LeanTween.scale(timerIcon, Vector3.one, 0.6f)
            .setEase(LeanTweenType.easeOutBack);

        // 🎉 Multiple spins for celebration!
        LeanTween.rotateZ(timerIcon, 720f, 0.8f) // 2 full rotations
            .setEase(LeanTweenType.easeOutQuad);

        yield return new WaitForSeconds(0.6f);

        // Add floating animation
        LeanTween.moveY(timerIcon, timerIcon.transform.position.y + 5f, 1f)
            .setEase(LeanTweenType.easeInOutSine)
            .setLoopPingPong();
    }

    IEnumerator AnimateButton()
    {
        if (nextButton == null) yield break;

        // Play button sound
        if (buttonPopSound != null && audioSource != null)
            audioSource.PlayOneShot(buttonPopSound);

        // 🎉 Extra bouncy button entrance for celebration!
        LeanTween.scale(nextButton, Vector3.one, 0.8f)
            .setEase(LeanTweenType.easeOutBack)
            .setOvershoot(1.5f)
            .setOnComplete(() => {
                // Enable button interaction after animation
                Button btn = nextButton.GetComponent<Button>();
                if (btn != null) btn.interactable = true;
            });

        yield return new WaitForSeconds(0.8f);

        // Add attention-grabbing pulse
        StartCoroutine(ButtonPulseEffect());
    }

    IEnumerator ButtonPulseEffect()
    {
        if (nextButton == null) yield break;

        yield return new WaitForSeconds(1f);

        // Continuous pulse effect to draw attention
        LeanTween.scale(nextButton, Vector3.one * 1.15f, 0.8f)
            .setEase(LeanTweenType.easeInOutSine)
            .setLoopPingPong();
    }

    // 🎉 PUBLIC METHOD: Trigger confetti manually
    public void TriggerConfettiExplosion()
    {
        StartCoroutine(CreateConfettiExplosion());
    }

    // Alternative: More dramatic entrance for the whole panel
    public void AlternativeFullPanelAnimation()
    {
        transform.localScale = Vector3.zero;

        LeanTween.scale(gameObject, Vector3.one, 1f)
            .setEase(LeanTweenType.easeOutBack)
            .setOnComplete(() => {
                StartCoroutine(AnimateWinPanel());
            });
    }

    [ContextMenu("Reset Animation")]
    public void ResetAnimation()
    {
        // Cancel all tweens
        LeanTween.cancel(gameObject);
        if (levelCompletedText != null) LeanTween.cancel(levelCompletedText);
        if (nextButton != null) LeanTween.cancel(nextButton);
        if (timerIcon != null) LeanTween.cancel(timerIcon);

        // Clear confetti
        ClearConfetti();

        // Reset to initial state
        SetupInitialState();
    }

    [ContextMenu("Preview Animation")]
    public void PreviewAnimation()
    {
        StartCoroutine(AnimateWinPanel());
    }

    [ContextMenu("Test Confetti Only")]
    public void TestConfettiOnly()
    {
        StartCoroutine(CreateConfettiExplosion());
    }

    void OnDisable()
    {
        // Clean up tweens and confetti when panel is disabled
        LeanTween.cancel(gameObject);
        if (levelCompletedText != null) LeanTween.cancel(levelCompletedText);
        if (nextButton != null) LeanTween.cancel(nextButton);
        if (timerIcon != null) LeanTween.cancel(timerIcon);

        ClearConfetti();
    }
}