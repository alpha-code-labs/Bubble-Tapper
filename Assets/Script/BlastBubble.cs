using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BlastBubble : MonoBehaviour
{
    [Header("Blast Settings")]
    public float blastRadius = 3f;
    public float blastForce = 500f;
    public LayerMask bubbleLayerMask = -1; // Which layers to affect

    [Header("Visual Effects")]
    public GameObject blastEffectPrefab; // Main explosion effect
    public GameObject shockwaveEffectPrefab; // Expanding shockwave
    public float shockwaveSpeed = 10f;
    public float shockwaveDuration = 1f;

    [Header("Audio")]
    public AudioClip blastSound;
    public float blastVolume = 1f;

    [Header("Bubble Behavior")]
    public float shrinkSpeed = 0.2f;
    public float minScale = 0.1f;
    public float edgeBuffer = 0.5f;

    [Header("Visual Feedback")]
    public Color blastBubbleColor = Color.red;
    public bool pulseEffect = true;
    public float pulseSpeed = 2f;
    public float pulseIntensity = 0.2f;

    private AudioSource audioSource;
    private Camera mainCamera;
    private float bubbleRadius;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private bool hasExploded = false;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        mainCamera = Camera.main;
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Store original color and set blast color
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            spriteRenderer.color = blastBubbleColor;
            bubbleRadius = spriteRenderer.bounds.size.x / 2f;
        }
        else
        {
            bubbleRadius = 0.5f;
        }

        // Setup audio
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        Debug.Log($"💥 Blast Bubble created with radius: {blastRadius}");
    }

    void Update()
    {
        if (hasExploded) return;

        // Pulse effect for visual feedback
        if (pulseEffect && spriteRenderer != null)
        {
            float pulse = 1f + pulseIntensity * Mathf.Sin(Time.time * pulseSpeed);
            transform.localScale = Vector3.one * pulse * GetComponent<Transform>().localScale.x;
        }

        // Check if any freeze is active - pause shrinking during freeze
        if (!IsAnyFreezeActive())
        {
            // Shrink over time like normal bubbles
            transform.localScale -= Vector3.one * shrinkSpeed * Time.deltaTime;
        }

        // Handle movement and boundaries
        HandleMovementAndBoundaries();

        // Check destruction conditions (only if not frozen)
        if (!IsAnyFreezeActive())
        {
            CheckDestructionConditions();
        }
    }

    bool IsAnyFreezeActive()
    {
        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;
        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;
        return timeFreezeActive || manualFreezeActive;
    }

    void HandleMovementAndBoundaries()
    {
        Vector3 screenBottomLeft = mainCamera.ScreenToWorldPoint(new Vector3(0, 0, mainCamera.nearClipPlane));
        Vector3 screenTopRight = mainCamera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, mainCamera.nearClipPlane));

        float leftBound = screenBottomLeft.x + edgeBuffer + bubbleRadius;
        float rightBound = screenTopRight.x - edgeBuffer - bubbleRadius;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, leftBound, rightBound);
        transform.position = pos;
    }

    void CheckDestructionConditions()
    {
        Vector3 screenBottomLeft = mainCamera.ScreenToWorldPoint(new Vector3(0, 0, mainCamera.nearClipPlane));

        if (transform.localScale.x <= minScale)
        {
            Debug.Log("💥 Blast bubble missed due to shrinking");
            MissedBubble();
            return;
        }

        if (transform.position.y < screenBottomLeft.y - 2f)
        {
            Debug.Log("💥 Blast bubble missed due to falling off screen");
            MissedBubble();
        }
    }

    void MissedBubble()
    {
        if (!GameManager.instance.gameOver)
        {
            GameManager.instance.BubbleMissed();
        }
        GameManager.instance.RegisterBubbleEnded();
        Destroy(gameObject);
    }

    private void OnMouseDown()
    {
        if (hasExploded) return;

        // Don't allow interaction during time freeze (but allow during manual freeze)
        if (TimeFreezeBall.isTimeFrozen && !FreezeButtonUI.isManualFreeze)
        {
            Debug.Log("Cannot explode blast bubble - time is frozen");
            return;
        }

        ExplodeBubble();
    }

    void ExplodeBubble()
    {
        if (hasExploded) return;
        hasExploded = true;

        Debug.Log($"💥 BLAST BUBBLE EXPLODED! Radius: {blastRadius}");

        // Find all bubbles within blast radius
        List<GameObject> bubblesInRange = FindBubblesInRange();

        // Create blast effects
        CreateBlastEffects();

        // Play blast sound
        PlayBlastSound();

        // Destroy or affect bubbles in range
        StartCoroutine(DestroyBubblesWithDelay(bubblesInRange));

        // Register this bubble as popped
        GameManager.instance.BubblePopped();
        GameManager.instance.RegisterBubbleEnded();

        // Hide this bubble immediately
        HideBubble();

        // Destroy this bubble after effects
        Destroy(gameObject, 2f);
    }

    List<GameObject> FindBubblesInRange()
    {
        List<GameObject> bubblesInRange = new List<GameObject>();

        // Find all regular bubbles
        Bubble[] regularBubbles = FindObjectsOfType<Bubble>();
        foreach (Bubble bubble in regularBubbles)
        {
            if (bubble.gameObject != this.gameObject) // Don't include self
            {
                float distance = Vector2.Distance(transform.position, bubble.transform.position);
                if (distance <= blastRadius)
                {
                    bubblesInRange.Add(bubble.gameObject);
                }
            }
        }

        // Find all black bubbles
        BlackBubble[] blackBubbles = FindObjectsOfType<BlackBubble>();
        foreach (BlackBubble blackBubble in blackBubbles)
        {
            float distance = Vector2.Distance(transform.position, blackBubble.transform.position);
            if (distance <= blastRadius)
            {
                bubblesInRange.Add(blackBubble.gameObject);
            }
        }

        // NOTE: Removed other blast bubbles from the search
        // This makes blast bubbles immune to chain explosions

        Debug.Log($"💥 Found {bubblesInRange.Count} bubbles in blast range");
        return bubblesInRange;
    }

    void CreateBlastEffects()
    {
        // Main explosion effect
        if (blastEffectPrefab != null)
        {
            GameObject explosion = Instantiate(blastEffectPrefab, transform.position, Quaternion.identity);

            // Scale the effect based on blast radius
            float effectScale = blastRadius / 3f; // Normalize to default radius of 3
            explosion.transform.localScale = Vector3.one * effectScale;

            Destroy(explosion, 3f);
        }

        // Shockwave effect
        if (shockwaveEffectPrefab != null)
        {
            StartCoroutine(CreateShockwave());
        }
        else
        {
            // Create simple expanding circle if no prefab
            StartCoroutine(CreateSimpleShockwave());
        }
    }

    IEnumerator CreateShockwave()
    {
        GameObject shockwave = Instantiate(shockwaveEffectPrefab, transform.position, Quaternion.identity);

        float elapsed = 0f;
        Vector3 startScale = Vector3.zero;
        Vector3 endScale = Vector3.one * (blastRadius * 2f);

        while (elapsed < shockwaveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / shockwaveDuration;

            shockwave.transform.localScale = Vector3.Lerp(startScale, endScale, t);

            // Fade out
            SpriteRenderer sr = shockwave.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color color = sr.color;
                color.a = 1f - t;
                sr.color = color;
            }

            yield return null;
        }

        Destroy(shockwave);
    }

    IEnumerator CreateSimpleShockwave()
    {
        // Create a simple expanding circle using LineRenderer or basic sprite
        GameObject circle = new GameObject("BlastShockwave");
        circle.transform.position = transform.position;

        // Add a simple sprite for the shockwave
        SpriteRenderer sr = circle.AddComponent<SpriteRenderer>();

        // Create a simple circle texture (you can replace this with a proper sprite)
        Texture2D circleTexture = CreateCircleTexture(64);
        Sprite circleSprite = Sprite.Create(circleTexture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        sr.sprite = circleSprite;
        sr.color = new Color(1f, 0.5f, 0f, 0.5f); // Orange with transparency

        float elapsed = 0f;
        while (elapsed < shockwaveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / shockwaveDuration;

            // Expand
            float scale = t * blastRadius * 2f;
            circle.transform.localScale = Vector3.one * scale;

            // Fade out
            Color color = sr.color;
            color.a = 0.5f * (1f - t);
            sr.color = color;

            yield return null;
        }

        Destroy(circle);
    }

    Texture2D CreateCircleTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance <= radius && distance >= radius - 4f)
                {
                    pixels[y * size + x] = Color.white;
                }
                else
                {
                    pixels[y * size + x] = Color.clear;
                }
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    IEnumerator DestroyBubblesWithDelay(List<GameObject> bubbles)
    {
        float delay = 0.1f; // Small delay between destructions for effect

        foreach (GameObject bubbleObj in bubbles)
        {
            if (bubbleObj != null)
            {
                // Trigger pop effect on each bubble
                TriggerBubblePop(bubbleObj);

                yield return new WaitForSeconds(delay);
            }
        }
    }

    void TriggerBubblePop(GameObject bubbleObj)
    {
        // Check what type of bubble it is and trigger appropriate pop
        Bubble regularBubble = bubbleObj.GetComponent<Bubble>();
        BlackBubble blackBubble = bubbleObj.GetComponent<BlackBubble>();
        BlastBubble blastBubble = bubbleObj.GetComponent<BlastBubble>();

        if (regularBubble != null)
        {
            // Trigger regular bubble pop
            regularBubble.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
        }
        else if (blackBubble != null)
        {
            // For black bubbles, just destroy them without game over
            GameManager.instance.BubblePopped(); // Count as popped, not missed
            GameManager.instance.RegisterBubbleEnded();

            // Let the black bubble handle its own destruction effects
            // by calling its pop method if it exists
            if (blackBubble.GetComponent<Collider2D>() != null)
            {
                // Simulate a click/pop on the black bubble
                blackBubble.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                // If no click method, just destroy it
                Destroy(bubbleObj);
            }
        }
        // REMOVED: Chain explosion code for other blast bubbles
        // This makes blast bubbles immune to chain reactions
    }

    void PlayBlastSound()
    {
        if (blastSound != null)
        {
            if (audioSource != null)
            {
                audioSource.clip = blastSound;
                audioSource.volume = blastVolume;
                audioSource.Play();
            }
            else
            {
                AudioSource.PlayClipAtPoint(blastSound, transform.position, blastVolume);
            }
        }
    }

    void HideBubble()
    {
        // Hide visual components
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;
    }

    // Debug visualization
    //void OnDrawGizmosSelected()
    //{
    //    // Draw blast radius in scene view
    //    Gizmos.color = Color.red;
    //    Gizmos.DrawWireCircle(transform.position, blastRadius);

    //    Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
    //    Gizmos.DrawSphere(transform.position, blastRadius);
    //}

    // Public methods for external access
    public bool HasExploded()
    {
        return hasExploded;
    }

    public void SetBlastRadius(float newRadius)
    {
        blastRadius = newRadius;
    }
}