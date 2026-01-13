using UnityEngine;
using System.Collections;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class TimeFreezeBall : MonoBehaviour
{
    [Header("Time Freeze Settings")]
    public float freezeDuration = 3f;
    public GameObject freezeEffect;
    public AudioClip freezeSound;
    public AudioClip unfreezeSound;

    [Header("Visual Effects")]
    public ParticleSystem snowParticles;
    public Color freezeColor = Color.cyan;
    public float pulseSpeed = 4f;

    [Header("Movement")]
    public float fallSpeed = 1f;
    public bool rotateWhileFalling = true;
    public float rotationSpeed = 90f;

    private bool hasBeenUsed = false;
    private bool isDestroyed = false;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;

    // Static reference for the freeze system
    public static bool isTimeFrozen = false;
    public static float freezeTimeRemaining = 0f;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;

        // Auto-add Rigidbody2D if missing
        EnsureRigidbody2D();

        // Start visual effects
        StartCoroutine(PulseEffect());
        StartCoroutine(AutoDestroy());

        Debug.Log("❄️ Time Freeze Ball spawned!");
    }

    void EnsureRigidbody2D()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.freezeRotation = !rotateWhileFalling;
            rb.velocity = Vector2.down * fallSpeed;
        }
    }

    void Update()
    {
        if (hasBeenUsed || isDestroyed) return;

        // Rotate while falling
        if (rotateWhileFalling)
        {
            transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
        }

        // Mobile touch detection
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                Vector2 touchPos = Camera.main.ScreenToWorldPoint(touch.position);
                Collider2D hit = Physics2D.OverlapPoint(touchPos);
                if (hit != null && hit.gameObject == this.gameObject)
                {
                    ActivateTimeFreeze();
                }
            }
        }
    }

    void OnMouseDown()
    {
        if (!hasBeenUsed && !isDestroyed)
        {
            ActivateTimeFreeze();
        }
    }

    void ActivateTimeFreeze()
    {
        if (hasBeenUsed || isDestroyed) return;
        hasBeenUsed = true;
        isDestroyed = true;

        Debug.Log("🧊 TIME FREEZE ACTIVATED!");

        // Start the freeze effect
        StartCoroutine(FreezeTime());

        // Visual and audio effects
        if (freezeEffect != null)
            Instantiate(freezeEffect, transform.position, Quaternion.identity);

        if (freezeSound != null)
            AudioSource.PlayClipAtPoint(freezeSound, transform.position);

        // Screen effect
        StartCoroutine(FreezeScreenEffect());

        // Destroy this ball
        Destroy(gameObject);
    }

    IEnumerator FreezeTime()
    {
        // Set freeze state
        isTimeFrozen = true;
        freezeTimeRemaining = freezeDuration;

        // Freeze all bubbles and spawners
        FreezeAllBubbles();
        PauseAllSpawners();

        // UI notification - FIXED: Start UI coroutine properly
        StartCoroutine(ShowFreezeUI());

        // Wait for freeze duration
        while (freezeTimeRemaining > 0)
        {
            freezeTimeRemaining -= Time.unscaledDeltaTime; // Use unscaled time
            yield return null;
        }

        // Unfreeze everything
        isTimeFrozen = false;
        freezeTimeRemaining = 0f;

        UnfreezeAllBubbles();
        ResumeAllSpawners();

        if (unfreezeSound != null)
            AudioSource.PlayClipAtPoint(unfreezeSound, Camera.main.transform.position);

        Debug.Log("❄️ Time freeze ended!");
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
                // Store original velocity
                bubble.gameObject.AddComponent<FreezeData>().originalVelocity = rb.velocity;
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
                blackBubble.gameObject.AddComponent<FreezeData>().originalVelocity = rb.velocity;
                rb.velocity = Vector2.zero;
                rb.isKinematic = true;
            }
        }

        Debug.Log($"🧊 Froze {bubbles.Length + blackBubbles.Length} bubbles");
    }

    void UnfreezeAllBubbles()
    {
        // Unfreeze all bubbles with FreezeData
        FreezeData[] frozenObjects = FindObjectsOfType<FreezeData>();
        foreach (FreezeData freezeData in frozenObjects)
        {
            Rigidbody2D rb = freezeData.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.velocity = freezeData.originalVelocity;
            }
            Destroy(freezeData); // Remove the freeze data component
        }

        Debug.Log($"❄️ Unfroze {frozenObjects.Length} objects");
    }

    void PauseAllSpawners()
    {
        // You'll need to implement pause methods in your spawners
        BlackBubbleSpawner blackSpawner = FindObjectOfType<BlackBubbleSpawner>();
        if (blackSpawner != null)
        {
            // This would require adding a Pause method to BlackBubbleSpawner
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

    IEnumerator ShowFreezeUI()
    {
        // FIXED: Better Canvas finding and error handling
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("❌ No Canvas found! Cannot show freeze timer.");
            yield break;
        }

        // Create temporary UI text
        GameObject freezeUI = new GameObject("FreezeUI");
        freezeUI.transform.SetParent(canvas.transform, false);

        TMPro.TextMeshProUGUI text = freezeUI.AddComponent<TMPro.TextMeshProUGUI>();
        text.text = "❄️ TIME FROZEN! ❄️";
        text.fontSize = 64; // BIGGER TEXT
        text.color = Color.cyan;
        text.fontStyle = TMPro.FontStyles.Bold; // BOLD TEXT
        text.alignment = TMPro.TextAlignmentOptions.Center;

        // FIXED: Better positioning - center of screen
        RectTransform rect = text.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.7f);
        rect.anchorMax = new Vector2(0.5f, 0.7f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(600, 150); // BIGGER SIZE

        Debug.Log("🎯 Freeze UI created - starting timer animation");

        // FIXED: Animate the text with frequent updates
        float timer = 0;
        while (timer < freezeDuration)
        {
            timer += Time.unscaledDeltaTime;
            float remaining = freezeDuration - timer;

            // Update text every frame
            text.text = $"❄️ TIME FROZEN! ❄️\n<size=48>{remaining:F1}s</size>";

            // ENHANCED: Pulse effect
            float scale = 1f + 0.2f * Mathf.Sin(timer * 10f);
            text.transform.localScale = Vector3.one * scale;

            // ENHANCED: Color pulsing
            float colorPulse = 0.7f + 0.3f * Mathf.Sin(timer * 12f);
            text.color = Color.Lerp(Color.cyan, Color.white, colorPulse);

            yield return null; // Update every frame for smooth animation
        }

        // ENHANCED: Final flash effect
        for (int i = 0; i < 6; i++)
        {
            text.color = i % 2 == 0 ? Color.white : Color.cyan;
            yield return new WaitForSecondsRealtime(0.1f);
        }

        Debug.Log("🎯 Freeze UI animation completed");
        Destroy(freezeUI);
    }

    IEnumerator FreezeScreenEffect()
    {
        // FIXED: Better Canvas finding
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("No Canvas found for screen effect");
            yield break;
        }

        // Create screen overlay
        GameObject overlay = new GameObject("FreezeOverlay");
        overlay.transform.SetParent(canvas.transform, false);

        UnityEngine.UI.Image image = overlay.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(0, 1, 1, 0); // Transparent cyan

        RectTransform rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Fade in
        float fadeTime = 0.3f;
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float alpha = Mathf.Lerp(0, 0.15f, t / fadeTime); // Slightly more visible
            image.color = new Color(0, 1, 1, alpha);
            yield return null;
        }

        // Hold
        yield return new WaitForSecondsRealtime(freezeDuration - 0.6f);

        // Fade out
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float alpha = Mathf.Lerp(0.15f, 0, t / fadeTime);
            image.color = new Color(0, 1, 1, alpha);
            yield return null;
        }

        Destroy(overlay);
    }

    IEnumerator PulseEffect()
    {
        while (!hasBeenUsed && !isDestroyed)
        {
            float pulse = 1f + 0.3f * Mathf.Sin(Time.time * pulseSpeed);
            transform.localScale = originalScale * pulse;

            if (spriteRenderer != null)
            {
                float colorPulse = 0.7f + 0.3f * Mathf.Sin(Time.time * pulseSpeed * 2f);
                spriteRenderer.color = Color.Lerp(Color.white, freezeColor, colorPulse);
            }

            yield return null;
        }
    }

    IEnumerator AutoDestroy()
    {
        yield return new WaitForSeconds(8f); // Auto-destroy after 8 seconds

        if (!hasBeenUsed && !isDestroyed)
        {
            Debug.Log("⏰ Time Freeze Ball expired");
            isDestroyed = true;
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ground") || other.CompareTag("DestroyZone"))
        {
            if (!hasBeenUsed && !isDestroyed)
            {
                Debug.Log("❄️ Time Freeze Ball missed - destroyed");
                isDestroyed = true;
                Destroy(gameObject);
            }
        }
    }
}

// Helper component to store original velocities during freeze
public class FreezeData : MonoBehaviour
{
    public Vector2 originalVelocity;
}