using UnityEngine;

public class GiftBoxAnimation : MonoBehaviour
{
    [Header("Gift Settings")]
    public Transform diamondCounterUI; // Your diamond UI counter
    public GameObject diamondPrefab; // Your actual diamond prefab
    public GameObject glowEffect; // Optional glow effect

    [Header("Animation Settings")]
    public float shakeIntensity = 0.2f;
    public float shakeDuration = 1f;

    private Vector3 originalPosition;
    private Vector3 originalScale;
    private bool isOpened = false;

    void Start()
    {
        originalPosition = transform.position;
        originalScale = transform.localScale;

        // Start the gift animation automatically
        StartGiftAnimation();
    }

    // Add this method to test if diamonds are being created
    [ContextMenu("Test Create One Diamond")]
    void TestCreateDiamond()
    {
        Debug.Log("Testing diamond creation...");
        CreateFlyingDiamond(0f);
    }

    // Add this method to test target position
    [ContextMenu("Test Target Position")]
    void TestTargetPosition()
    {
        if (diamondCounterUI != null)
        {
            Debug.Log($"Target UI Position: {diamondCounterUI.position}");

            // Create a test sphere at the target position
            GameObject testSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            testSphere.name = "TargetTest";
            testSphere.transform.position = diamondCounterUI.position;
            testSphere.GetComponent<Renderer>().material.color = Color.red;

            // Destroy after 3 seconds
            Destroy(testSphere, 3f);
        }
        else
        {
            Debug.LogError("Diamond Counter UI is not assigned!");
        }
    }

    public void StartGiftAnimation()
    {
        if (isOpened) return;
        StartShakeAnimation();
    }

    void StartShakeAnimation()
    {
        // Shake the gift box
        LeanTween.moveX(gameObject, originalPosition.x + shakeIntensity, 0.1f)
            .setEase(LeanTweenType.easeShake)
            .setLoopPingPong(Mathf.RoundToInt(shakeDuration / 0.2f))
            .setOnComplete(() => {
                transform.position = originalPosition;
                StartGlowAnimation();
            });

        // Add slight scale shake
        LeanTween.scale(gameObject, originalScale * 1.1f, 0.15f)
            .setEase(LeanTweenType.easeShake)
            .setLoopPingPong(Mathf.RoundToInt(shakeDuration / 0.3f));
    }

    void StartGlowAnimation()
    {
        // Show glow effect if available
        if (glowEffect != null)
        {
            glowEffect.SetActive(true);
            glowEffect.transform.localScale = Vector3.zero;
            LeanTween.scale(glowEffect, Vector3.one, 0.5f)
                .setEase(LeanTweenType.easeOutBack);
        }

        // Scale up the gift box
        LeanTween.scale(gameObject, originalScale * 1.2f, 0.5f)
            .setEase(LeanTweenType.easeOutBack)
            .setOnComplete(() => {
                AnimateDiamondsToUI();
            });
    }

    void AnimateDiamondsToUI()
    {
        if (diamondCounterUI == null) return;

        isOpened = true;

        // Create 10 flying diamonds
        for (int i = 0; i < 10; i++)
        {
            CreateFlyingDiamond(i * 0.1f);
        }
    }

    void CreateFlyingDiamond(float delay)
    {
        // Use your diamond prefab if available, otherwise create simple sprite
        GameObject flyingDiamond;

        if (diamondPrefab != null)
        {
            // Instantiate your diamond prefab
            flyingDiamond = Instantiate(diamondPrefab, transform.position, Quaternion.identity);

            // Disable any colliders/physics on the flying diamond
            Collider2D col = flyingDiamond.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            Rigidbody2D rb = flyingDiamond.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = false;
        }
        else
        {
            // Fallback: create simple sprite
            flyingDiamond = new GameObject("FlyingDiamond");
            flyingDiamond.transform.position = transform.position;
            SpriteRenderer sr = flyingDiamond.AddComponent<SpriteRenderer>();
            sr.color = Color.cyan;
        }

        // Set small scale for flying animation
        flyingDiamond.transform.localScale = Vector3.one * 0.3f;

        // Random start offset
        Vector3 randomOffset = new Vector3(
            Random.Range(-0.5f, 0.5f),
            Random.Range(-0.5f, 0.5f),
            0f
        );
        flyingDiamond.transform.position += randomOffset;

        // Animate with delay
        LeanTween.delayedCall(delay, () => {
            if (flyingDiamond != null && diamondCounterUI != null)
            {
                Vector3 targetPos = diamondCounterUI.position;

                // Convert UI position to world position
                Canvas canvas = diamondCounterUI.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, diamondCounterUI.position);
                    targetPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Camera.main.nearClipPlane));
                    targetPos.z = 0f;
                }

                // Animate movement
                LeanTween.move(flyingDiamond, targetPos, 1f)
                    .setEase(LeanTweenType.easeInOutQuad)
                    .setOnComplete(() => {
                        if (flyingDiamond != null)
                        {
                            LeanTween.scale(flyingDiamond, Vector3.zero, 0.2f)
                                .setOnComplete(() => {
                                    if (flyingDiamond != null)
                                        Destroy(flyingDiamond);
                                });
                        }
                    });

                // Add rotation
                LeanTween.rotateZ(flyingDiamond, 360f, 1f);
            }
        });
    }
}