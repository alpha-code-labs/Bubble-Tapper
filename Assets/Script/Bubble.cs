using UnityEngine;
using UnityEngine.UI;

public class Bubble : MonoBehaviour
{
    public float shrinkSpeed = 0.2f;
    public float minScale = 0.1f;
    public GameObject burstEffectPrefab;
    public float edgeBuffer = 0.5f; // Buffer distance from screen edges

    [Header("Mobile Touch Settings")]
    public float touchRadius = 1f; // How close touch needs to be to pop bubble

    private AudioSource audioSource;
    private Camera mainCamera;
    private float bubbleRadius;
    private bool isPopped = false; // Prevent multiple pops

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        mainCamera = Camera.main;

        // Get bubble radius for better boundary calculation
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            bubbleRadius = spriteRenderer.bounds.size.x / 2f;
        }
        else
        {
            bubbleRadius = 0.5f; // Default radius if no sprite renderer
        }
    }

    void Update()
    {
        // Handle mobile touch input
        HandleMobileTouch();

        // NEW: Only shrink if not frozen
        if (!IsAnyFreezeActive())
        {
            // Existing shrinking code...
            transform.localScale -= Vector3.one * shrinkSpeed * Time.deltaTime;
        }

        // Get the main camera's bounds in world space
        Vector3 screenBottomLeft = mainCamera.ScreenToWorldPoint(new Vector3(0, 0, mainCamera.nearClipPlane));
        Vector3 screenTopRight = mainCamera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, mainCamera.nearClipPlane));

        // Calculate bounds with buffer and bubble radius
        float leftBound = screenBottomLeft.x + edgeBuffer + bubbleRadius;
        float rightBound = screenTopRight.x - edgeBuffer - bubbleRadius;

        // Clamp only the bubble's x-position (left/right boundaries)
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, leftBound, rightBound);
        transform.position = pos;

        // NEW: Only check destruction conditions if not frozen
        if (!IsAnyFreezeActive())
        {
            // Check for shrink-to-min condition
            if (transform.localScale.x <= minScale)
            {
                if (!GameManager.instance.gameOver && !isPopped)
                {
                    GameManager.instance.BubbleMissed();
                }
                GameManager.instance.RegisterBubbleEnded();
                Destroy(gameObject);
            }

            // Optional: Destroy if bubble goes too far below screen
            if (transform.position.y < screenBottomLeft.y - 2f)
            {
                if (!GameManager.instance.gameOver && !isPopped)
                {
                    GameManager.instance.BubbleMissed();
                }
                GameManager.instance.RegisterBubbleEnded();
                Destroy(gameObject);
            }
        }
    }

    // NEW: Handle mobile touch input
    void HandleMobileTouch()
    {
        if (isPopped) return;

        // Handle touch input for mobile
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);

                // Only respond to touch began (when finger first touches screen)
                if (touch.phase == TouchPhase.Began)
                {
                    CheckTouchPop(touch.position);
                }
            }
        }

        // Handle mouse click for testing in editor
#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            CheckTouchPop(Input.mousePosition);
        }
#endif
    }

    // NEW: Check if touch/click should pop this bubble
    void CheckTouchPop(Vector2 screenPosition)
    {
        if (isPopped) return;

        // Convert screen position to world position
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f; // Set Z to 0 for 2D

        // Check if touch is close enough to bubble
        float distance = Vector2.Distance(transform.position, worldPosition);

        if (distance <= touchRadius)
        {
            PopBubble();
        }
    }

    // NEW: Separate pop bubble method
    void PopBubble()
    {
        if (isPopped) return;
        isPopped = true;

        if (audioSource != null)
        {
            audioSource.Play();
        }

        if (burstEffectPrefab != null)
        {
            Instantiate(burstEffectPrefab, transform.position, Quaternion.identity);
        }

        // Disable visuals and collider immediately
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
        {
            collider.enabled = false;
        }

        // Register as popped
        GameManager.instance.BubblePopped();

        // Register this bubble as ended
        GameManager.instance.RegisterBubbleEnded();

        // Destroy after sound finishes playing
        if (audioSource != null && audioSource.clip != null)
        {
            Destroy(gameObject, audioSource.clip.length);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // NEW: Check if any freeze is currently active
    bool IsAnyFreezeActive()
    {
        // Check for TimeFreezeBall freeze
        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;

        // Check for manual freeze button
        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;

        return timeFreezeActive || manualFreezeActive;
    }

    // Keep the old OnMouseDown for backward compatibility (but it won't be used much)
    private void OnMouseDown()
    {
        if (!isPopped)
        {
            PopBubble();
        }
    }

    // Visual helper in Scene view to see touch radius
    //void OnDrawGizmosSelected()
    //{
    //    Gizmos.color = Color.red;
    //    Gizmos.DrawWireCircle(transform.position, touchRadius);
    //}
}