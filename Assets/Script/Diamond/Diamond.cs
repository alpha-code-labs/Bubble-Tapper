using UnityEngine;

public class Diamond : MonoBehaviour
{
    [Header("Collection Settings")]
    public int diamondValue = 10;
    public Transform targetUI; // Assign your diamond UI counter in Canvas
    public float animationDuration = 1f;

    [Header("Physics Settings")]
    public float fallGravityScale = 0.5f; // Adjust this to control fall speed
    public float fallLinearDrag = 2f; // Add air resistance

    [Header("Effects")]
    public GameObject collectEffect; // Particle effect on collection
    public AudioClip collectSound;

    [Header("Mobile Touch Settings")]
    public float touchRadius = 1f; // How close touch needs to be to collect

    private bool isCollected = false;
    private Camera mainCamera;
    private Rigidbody2D rb;

    void Start()
    {
        // Get components
        mainCamera = Camera.main;
        rb = GetComponent<Rigidbody2D>();

        // Remove any ZigZagMovement component from diamond
        ZigZagMovement zigZagComponent = GetComponent<ZigZagMovement>();
        if (zigZagComponent != null)
        {
            Destroy(zigZagComponent);
        }

        // Apply slower falling physics
        if (rb != null)
        {
            rb.isKinematic = false; // Ensure rigidbody physics work
            rb.gravityScale = fallGravityScale;
            rb.drag = fallLinearDrag;
        }

        // Find diamond UI target if not assigned
        if (targetUI == null)
        {
            GameObject diamondUI = GameObject.FindWithTag("DiamondUI"); // Tag your diamond counter UI
            if (diamondUI != null)
                targetUI = diamondUI.transform;
        }
    }

    void Update()
    {
        // Handle mobile touches
        HandleMobileTouch();
    }

    void HandleMobileTouch()
    {
        if (isCollected) return;

        // Handle touch input for mobile
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            // Only respond to touch began (when finger first touches screen)
            if (touch.phase == TouchPhase.Began)
            {
                CheckTouchCollection(touch.position);
            }
        }

        // Handle mouse click for testing in editor
#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            CheckTouchCollection(Input.mousePosition);
        }
#endif
    }

    void CheckTouchCollection(Vector2 screenPosition)
    {
        // Convert screen position to world position
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f; // Set Z to 0 for 2D

        // Check if touch is close enough to diamond
        float distance = Vector2.Distance(transform.position, worldPosition);

        if (distance <= touchRadius)
        {
            CollectDiamond();
        }
    }

    void CollectDiamond()
    {
        if (isCollected) return;

        isCollected = true;

        // Play sound effect
        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        // Spawn collection effect
        if (collectEffect != null)
        {
            GameObject effect = Instantiate(collectEffect, transform.position, Quaternion.identity);

            // Auto-destroy the effect after a certain time
            Destroy(effect, 2f); // Destroys after 2 seconds

            // Alternative: If it's a particle system, destroy when particles finish
            ParticleSystem particles = effect.GetComponent<ParticleSystem>();
            if (particles != null)
            {
                // Destroy when particle system finishes playing
                Destroy(effect, particles.main.duration + particles.main.startLifetime.constantMax);
            }
        }

        // Update game manager/score
        if (GameManager.instance != null)
            GameManager.instance.AddDiamonds(diamondValue);

        // Animate to UI using LeanTween
        AnimateToUI();
    }

    void AnimateToUI()
    {
        if (targetUI != null)
        {
            // Disable physics
            if (rb != null)
                rb.simulated = false;

            // Convert UI position from Canvas space to world space
            Vector3 targetWorldPos = targetUI.position;

            // If UI is in Canvas (Screen Space - Overlay), convert to world position
            Canvas canvas = targetUI.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                // Convert screen space to world space
                targetWorldPos = mainCamera.ScreenToWorldPoint(targetUI.position);
                targetWorldPos.z = 0f;
            }

            // Animate position to UI
            LeanTween.move(gameObject, targetWorldPos, animationDuration)
                .setEase(LeanTweenType.easeInOutQuad)
                .setOnComplete(() => {
                    // Scale down and destroy
                    LeanTween.scale(gameObject, Vector3.zero, 0.2f)
                        .setOnComplete(() => Destroy(gameObject));
                });

            // Add some rotation for effect
            LeanTween.rotateZ(gameObject, 360f, animationDuration);

            // Scale animation - make it bigger then smaller
            LeanTween.scale(gameObject, transform.localScale * 1.2f, animationDuration * 0.3f)
                .setLoopPingPong(1);
        }
        else
        {
            // No UI target, just destroy with scale animation
            LeanTween.scale(gameObject, Vector3.zero, 0.3f)
                .setOnComplete(() => Destroy(gameObject));
        }
    }

    // Alternative: Simpler animation without LeanTween (using Unity's built-in animation)
    void SimpleAnimateToUI()
    {
        if (targetUI != null)
        {
            // Disable physics
            if (rb != null)
                rb.simulated = false;

            // Start coroutine for simple movement
            StartCoroutine(MoveToUICoroutine());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    System.Collections.IEnumerator MoveToUICoroutine()
    {
        Vector3 startPos = transform.position;
        Vector3 targetPos = targetUI.position;

        // Convert UI position if needed
        Canvas canvas = targetUI.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            targetPos = mainCamera.ScreenToWorldPoint(targetUI.position);
            targetPos.z = 0f;
        }

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / animationDuration;

            // Smooth movement
            transform.position = Vector3.Lerp(startPos, targetPos, t);

            // Scale down over time
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t);

            yield return null;
        }

        Destroy(gameObject);
    }
}