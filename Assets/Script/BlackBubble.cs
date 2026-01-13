using UnityEngine;
using TMPro;
using System.Collections;

public class BlackBubble : MonoBehaviour
{
    [Header("Black Bubble Settings")]
    public GameObject deathEffect;
    public AudioClip warningSound;

    [Header("Auto Destroy Settings")]
    public float autoDestroyY = -6f; // Y position where bubble gets destroyed
    public bool enableAutoDestroy = true;

    private bool hasBeenTouched = false;
    private bool hasBeenDestroyed = false;

    void Start()
    {
        // Auto-add Rigidbody2D if missing
        EnsureRigidbody2D();

        // Show clear warning when spawned
        ShowWarning();
        StartCoroutine(DangerEffects());

        // Start checking for auto-destroy
        if (enableAutoDestroy)
            StartCoroutine(CheckAutoDestroy());
    }

    void EnsureRigidbody2D()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; // Disable gravity, use spawner speed instead
            rb.freezeRotation = true; // Prevent spinning
            Debug.Log("BlackBubble: Auto-added Rigidbody2D component");
        }
    }

    void ShowWarning()
    {
        // Play warning sound
        if (warningSound != null)
        {
            AudioSource.PlayClipAtPoint(warningSound, transform.position);
        }
    }

    void OnMouseDown()
    {
        if (hasBeenTouched || hasBeenDestroyed) return;
        TouchBlackBubble();
    }

    void Update()
    {
        // Mobile touch detection
        if (Input.touchCount > 0 && !hasBeenTouched && !hasBeenDestroyed)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                Vector2 touchPos = Camera.main.ScreenToWorldPoint(touch.position);
                Collider2D hit = Physics2D.OverlapPoint(touchPos);
                if (hit != null && hit.gameObject == this.gameObject)
                {
                    TouchBlackBubble();
                }
            }
        }
    }

    void TouchBlackBubble()
    {
        if (hasBeenTouched || hasBeenDestroyed) return;
        hasBeenTouched = true;
        hasBeenDestroyed = true;

        Debug.Log("💀 BLACK BUBBLE TOUCHED! LIFE LOST!");

        // Dramatic death effect
        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }

        // FIXED: Use GameManager instead of LevelGameManager
        if (GameManager.instance != null)
        {
            GameManager.instance.BubbleMissed(); // This removes a life
            GameManager.instance.RegisterBubbleEnded();
        }

        // Dramatic screen shake - handled by GameManager now

        // Destroy the bubble
        DestroyBubble();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasBeenDestroyed) return;

        if (other.CompareTag("Ground") || other.CompareTag("DestroyZone"))
        {
            Debug.Log("✅ Black bubble avoided! Good job!");
            BubbleAvoidedSuccessfully();
        }
    }

    // Called when bubble goes off screen successfully
    void BubbleAvoidedSuccessfully()
    {
        if (hasBeenDestroyed) return;
        hasBeenDestroyed = true;

        // FIXED: Use GameManager instead of LevelGameManager
        if (GameManager.instance != null)
        {
            GameManager.instance.RegisterBubbleEnded(); // Don't lose life, just register as ended
        }

        // Destroy the bubble
        DestroyBubble();
    }

    // Auto-destroy when going off screen for performance
    IEnumerator CheckAutoDestroy()
    {
        while (!hasBeenDestroyed)
        {
            // Check if bubble has gone below the destroy line
            if (transform.position.y <= autoDestroyY)
            {
                Debug.Log("🗑️ Black bubble auto-destroyed for performance");
                BubbleAvoidedSuccessfully(); // Treat as successfully avoided
                yield break;
            }

            yield return new WaitForSeconds(0.1f); // Check every 0.1 seconds
        }
    }

    void DestroyBubble()
    {
        if (this != null && gameObject != null)
        {
            Destroy(gameObject);
        }
    }

    IEnumerator DangerEffects()
    {
        Vector3 originalScale = transform.localScale;
        while (!hasBeenTouched && !hasBeenDestroyed && gameObject != null)
        {
            // Urgent red pulsing
            float pulse = 1f + 0.4f * Mathf.Sin(Time.time * 8f);
            transform.localScale = originalScale * pulse;

            // Change color to flash red (if you have a SpriteRenderer)
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                float redFlash = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                sr.color = new Color(1f, 1f - redFlash, 1f - redFlash, 1f);
            }

            yield return null;
        }
    }
}