using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class FreezeButtonUI : MonoBehaviour
{
    [Header("UI References")]
    public Button freezeButton;
    public Image freezeButtonIcon; // Optional icon
    public TMP_Text creditCountText; // Shows remaining credits

    [Header("Freeze Settings")]
    public float freezeDuration = 3f;
    public AudioClip freezeActivateSound;

    [Header("Visual Effects")]
    public Color normalColor = Color.white;
    public Color disabledColor = Color.gray;
    public Color freezeColor = Color.cyan;
    public Color noCreditsColor = Color.red;

    [Header("Button States")]
    public string normalText = "❄️ FREEZE";
    public string noCreditsText = "NO CREDITS";
    public string freezingText = "FROZEN";

    private bool isCurrentlyFrozen = false;

    // 🔊 NEW: Audio source for controlling freeze sound
    private AudioSource freezeAudioSource;

    // Static reference for freeze state
    public static bool isManualFreeze = false;

    void Start()
    {
        SetupButton();
        SetupAudioSource(); // 🔊 NEW: Setup audio source
        ResetButton();
    }

    void Update()
    {
        UpdateButtonState();
    }

    // 🔊 NEW: Setup dedicated audio source for freeze sound
    void SetupAudioSource()
    {
        // Create or find audio source
        freezeAudioSource = GetComponent<AudioSource>();
        if (freezeAudioSource == null)
        {
            freezeAudioSource = gameObject.AddComponent<AudioSource>();
        }

        // Configure audio source
        freezeAudioSource.playOnAwake = false;
        freezeAudioSource.loop = false; // Don't loop by default
        freezeAudioSource.volume = 1f;

        Debug.Log("🔊 Freeze audio source setup complete");
    }

    void SetupButton()
    {
        if (freezeButton == null)
            freezeButton = GetComponent<Button>();

        if (freezeButton != null)
        {
            freezeButton.onClick.AddListener(ActivateFreeze);
        }
    }

    public void ActivateFreeze()
    {
        if (isCurrentlyFrozen)
        {
            Debug.Log("❌ Freeze is already active!");
            FirebaseAnalyticsManager.LogEvent("freeze_button_failed", new Dictionary<string, object> {
                { "failure_reason", "already_frozen" },
                { "current_level", GameManager.instance?.currentLevelBuildIndex ?? 0 },
                { "timer_credits", GameManager.instance?.GetTimerCredits() ?? 0 }
            });
            return;
        }

        if (GameManager.instance != null && GameManager.instance.gameOver)
        {
            Debug.Log("❌ Cannot use freeze - game is over!");
            return;
        }

        if (GameManager.instance == null || !GameManager.instance.UseTimerCredit())
        {
            Debug.Log("❌ No timer credits available!");
            return;
        }

        Debug.Log("🧊 MANUAL FREEZE ACTIVATED!");

        FirebaseAnalyticsManager.LogEvent("freeze_button_used", new Dictionary<string, object> {
            { "current_level", GameManager.instance?.currentLevelBuildIndex ?? 0 },
            { "timer_credits_before", (GameManager.instance?.GetTimerCredits() ?? 0) + 1 }, // +1 because we just used one
            { "timer_credits_after", GameManager.instance?.GetTimerCredits() ?? 0 },
            { "freeze_duration", freezeDuration },
            { "usage_time", Time.time },
         
        });

        isCurrentlyFrozen = true;
        isManualFreeze = true;

        UpdateButtonState();
        StartCoroutine(ManualFreezeSequence());
    }

    IEnumerator ManualFreezeSequence()
    {
        // 🔊 FIXED: Play freeze sound with controlled audio source
        if (freezeActivateSound != null && freezeAudioSource != null)
        {
            freezeAudioSource.clip = freezeActivateSound;
            freezeAudioSource.loop = true; // 🔊 Loop the sound during freeze
            freezeAudioSource.Play();
            Debug.Log("🔊 Started freeze sound (looping)");
        }

        // Freeze all bubbles
        FreezeAllBubbles();

        // Pause spawners
        PauseAllSpawners();

        // Show freeze UI
        StartCoroutine(ShowManualFreezeUI());

        // Start screen effect
        StartCoroutine(FreezeScreenEffect());

        // Wait for freeze duration
        float timeRemaining = freezeDuration;
        while (timeRemaining > 0)
        {
            timeRemaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        // 🔊 FIXED: Stop the freeze sound when timer finishes
        if (freezeAudioSource != null && freezeAudioSource.isPlaying)
        {
            freezeAudioSource.Stop();
            Debug.Log("🔊 Stopped freeze sound - timer finished!");
        }

        // End freeze
        isCurrentlyFrozen = false;
        isManualFreeze = false;

        // Unfreeze everything
        UnfreezeAllBubbles();
        ResumeAllSpawners();

        // Final button state
        UpdateButtonState();

        Debug.Log("❄️ Manual freeze ended!");
    }

    void FreezeAllBubbles()
    {
        // Freeze regular bubbles
        Bubble[] bubbles = FindObjectsOfType<Bubble>();
        foreach (Bubble bubble in bubbles)
        {
            Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                FreezeData freezeData = bubble.gameObject.GetComponent<FreezeData>();
                if (freezeData == null)
                    freezeData = bubble.gameObject.AddComponent<FreezeData>();
                freezeData.originalVelocity = rb.velocity;

                rb.velocity = Vector2.zero;
                rb.isKinematic = true;
            }
        }

        // Freeze black bubbles
        BlackBubble[] blackBubbles = FindObjectsOfType<BlackBubble>();
        foreach (BlackBubble blackBubble in blackBubbles)
        {
            Rigidbody2D rb = blackBubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                FreezeData freezeData = blackBubble.gameObject.GetComponent<FreezeData>();
                if (freezeData == null)
                    freezeData = blackBubble.gameObject.AddComponent<FreezeData>();
                freezeData.originalVelocity = rb.velocity;

                rb.velocity = Vector2.zero;
                rb.isKinematic = true;
            }
        }

        Debug.Log($"🧊 Manually froze {bubbles.Length + blackBubbles.Length} bubbles");
    }

    void UnfreezeAllBubbles()
    {
        FreezeData[] frozenObjects = FindObjectsOfType<FreezeData>();
        foreach (FreezeData freezeData in frozenObjects)
        {
            Rigidbody2D rb = freezeData.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.velocity = freezeData.originalVelocity;
            }
            Destroy(freezeData);
        }

        Debug.Log($"❄️ Unfroze {frozenObjects.Length} objects");
    }

    void PauseAllSpawners()
    {
        BlackBubbleSpawner blackSpawner = FindObjectOfType<BlackBubbleSpawner>();
        if (blackSpawner != null)
        {
            blackSpawner.SendMessage("PauseSpawning", SendMessageOptions.DontRequireReceiver);
        }
    }

    void ResumeAllSpawners()
    {
        BlackBubbleSpawner blackSpawner = FindObjectOfType<BlackBubbleSpawner>();
        if (blackSpawner != null)
        {
            blackSpawner.SendMessage("ResumeSpawning", SendMessageOptions.DontRequireReceiver);
        }
    }

    void UpdateButtonState()
    {
        if (freezeButton == null) return;

        int availableCredits = 0;
        if (GameManager.instance != null)
        {
            availableCredits = GameManager.instance.GetTimerCredits();
        }

        if (creditCountText != null)
        {
            creditCountText.text = availableCredits.ToString();
        }

        if (isCurrentlyFrozen)
        {
            freezeButton.interactable = false;
            if (freezeButtonIcon != null)
                freezeButtonIcon.color = freezeColor;
        }
        else if (availableCredits <= 0)
        {
            freezeButton.interactable = false;
            if (freezeButtonIcon != null)
                freezeButtonIcon.color = noCreditsColor;
        }
        else
        {
            freezeButton.interactable = true;
            if (freezeButtonIcon != null)
                freezeButtonIcon.color = normalColor;
        }
    }

    IEnumerator ShowManualFreezeUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) yield break;

        GameObject freezeUI = new GameObject("ManualFreezeUI");
        freezeUI.transform.SetParent(canvas.transform, false);

        TextMeshProUGUI text = freezeUI.AddComponent<TextMeshProUGUI>();
        text.text = "❄️ MANUAL FREEZE! ❄️";
        text.fontSize = 64;
        text.color = Color.cyan;
        text.fontStyle = TMPro.FontStyles.Bold;
        text.alignment = TMPro.TextAlignmentOptions.Center;

        RectTransform rect = text.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.7f);
        rect.anchorMax = new Vector2(0.5f, 0.7f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(700, 150);

        float timer = 0;
        while (timer < freezeDuration && isCurrentlyFrozen)
        {
            timer += Time.unscaledDeltaTime;
            float remaining = freezeDuration - timer;

            text.text = $"MANUAL FREEZE! ❄️\n<size=48>Pop bubbles now! {remaining:F1}s</size>";

            float scale = 1f + 0.15f * Mathf.Sin(timer * 10f);
            text.transform.localScale = Vector3.one * scale;

            float colorPulse = 0.7f + 0.3f * Mathf.Sin(timer * 12f);
            text.color = Color.Lerp(Color.cyan, Color.white, colorPulse);

            yield return null;
        }

        for (int i = 0; i < 6; i++)
        {
            text.color = i % 2 == 0 ? Color.white : Color.cyan;
            yield return new WaitForSecondsRealtime(0.1f);
        }

        Destroy(freezeUI);
    }

    IEnumerator FreezeScreenEffect()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) yield break;

        GameObject overlay = new GameObject("ManualFreezeOverlay");
        overlay.transform.SetParent(canvas.transform, false);

        Image image = overlay.AddComponent<Image>();
        image.color = new Color(0.5f, 1f, 1f, 0);

        RectTransform rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        float fadeTime = 0.3f;
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float alpha = Mathf.Lerp(0, 0.1f, t / fadeTime);
            image.color = new Color(0.5f, 1f, 1f, alpha);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(freezeDuration - 0.6f);

        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float alpha = Mathf.Lerp(0.1f, 0, t / fadeTime);
            image.color = new Color(0.5f, 1f, 1f, alpha);
            yield return null;
        }

        Destroy(overlay);
    }

    // 🔊 NEW: Method to stop freeze sound manually (if needed)
    public void StopFreezeSound()
    {
        if (freezeAudioSource != null && freezeAudioSource.isPlaying)
        {
            freezeAudioSource.Stop();
            Debug.Log("🔊 Manually stopped freeze sound");
        }
    }

    public void ResetButton()
    {
        isCurrentlyFrozen = false;
        isManualFreeze = false;

        // 🔊 NEW: Stop any playing freeze sound when resetting
        StopFreezeSound();

        UpdateButtonState();
        Debug.Log("🔄 Freeze button reset for new level");
    }

    public bool IsUsed()
    {
        return GameManager.instance == null || GameManager.instance.GetTimerCredits() <= 0;
    }

    public bool IsFrozen()
    {
        return isCurrentlyFrozen;
    }

    public void EnableButton()
    {
        ResetButton();
    }

    public void DisableButton()
    {
        if (freezeButton != null)
            freezeButton.interactable = false;

        // 🔊 NEW: Stop sound when disabling button
        StopFreezeSound();
    }

    // 🔊 NEW: Called when GameObject is destroyed (safety cleanup)
    void OnDestroy()
    {
        StopFreezeSound();
    }
}