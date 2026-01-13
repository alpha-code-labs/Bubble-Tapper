using UnityEngine;

public class ZigZagMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float downwardSpeed = 2f;
    public float amplitude = 2f; // How wide the zig-zag is
    public float frequency = 1f; // How fast the zig-zag oscillates
    public AnimationCurve movementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Movement Types")]
    public ZigZagType zigZagType = ZigZagType.Sine;

    [Header("Pattern Control")]
    public bool useDistanceBasedPattern = true; // Use distance instead of time for consistent pattern
    public float patternScale = 1f; // Scale factor for pattern density

    public enum ZigZagType
    {
        Sine,        // Smooth sine wave
        Triangle,    // Sharp triangle wave
        Random,      // Random zig-zag
        Bouncy       // Bouncy movement
    }

    private Vector3 startPosition;
    private float timeElapsed = 0f;
    private float distanceTraveled = 0f;
    private float randomOffset;
    private bool movingRight = true;
    private float lastRandomChange = 0f;

    void Start()
    {
        startPosition = transform.position;
        randomOffset = Random.Range(0f, Mathf.PI * 2f); // Random starting phase
    }

    void Update()
    {
        // Check if freeze is active
        if (IsAnyFreezeActive())
            return;

        timeElapsed += Time.deltaTime;
        distanceTraveled += downwardSpeed * Time.deltaTime;

        // Calculate downward movement
        float newY = startPosition.y - distanceTraveled;

        // Calculate horizontal zig-zag movement based on type
        float newX = CalculateZigZagX();

        // Apply movement
        transform.position = new Vector3(newX, newY, transform.position.z);

        // Optional: Add rotation for more dynamic effect
        transform.Rotate(0, 0, 50f * Time.deltaTime);

        // Destroy if goes too far down (adjust -10f as needed)
        if (transform.position.y < -10f)
        {
            Destroy(gameObject);
        }
    }

    float CalculateZigZagX()
    {
        float horizontalOffset = 0f;

        // Use distance-based calculation for consistent pattern regardless of speed
        float patternInput;
        if (useDistanceBasedPattern)
        {
            // Base pattern on distance traveled, not time
            // This ensures consistent zig-zag shape regardless of speed
            patternInput = (distanceTraveled * frequency * patternScale) + randomOffset;
        }
        else
        {
            // Traditional time-based (gets stretched at high speeds)
            patternInput = (timeElapsed * frequency) + randomOffset;
        }

        switch (zigZagType)
        {
            case ZigZagType.Sine:
                // Smooth sine wave movement
                horizontalOffset = Mathf.Sin(patternInput) * amplitude;
                break;

            case ZigZagType.Triangle:
                // Sharp triangle wave movement
                float triangleTime = patternInput % (Mathf.PI * 2f);
                if (triangleTime < Mathf.PI)
                    horizontalOffset = Mathf.Lerp(-amplitude, amplitude, triangleTime / Mathf.PI);
                else
                    horizontalOffset = Mathf.Lerp(amplitude, -amplitude, (triangleTime - Mathf.PI) / Mathf.PI);
                break;

            case ZigZagType.Random:
                // Random zig-zag with direction changes based on distance
                float randomInterval = 2f / (frequency * patternScale); // Distance between direction changes
                if (distanceTraveled - lastRandomChange >= randomInterval)
                {
                    movingRight = !movingRight;
                    lastRandomChange = distanceTraveled;
                }

                // Smooth transition between directions
                float transitionProgress = (distanceTraveled - lastRandomChange) / randomInterval;
                float targetOffset = (movingRight ? amplitude : -amplitude);
                float currentOffset = transform.position.x - startPosition.x;
                horizontalOffset = Mathf.Lerp(currentOffset, targetOffset, transitionProgress);
                break;

            case ZigZagType.Bouncy:
                // Bouncy movement using animation curve
                float bounceInput = (patternInput / (Mathf.PI * 2f)) % 1f;
                float curveValue = movementCurve.Evaluate(bounceInput);
                horizontalOffset = Mathf.Lerp(-amplitude, amplitude, curveValue);
                break;
        }

        return startPosition.x + horizontalOffset;
    }

    // Check if any freeze is currently active
    bool IsAnyFreezeActive()
    {
        // Check for TimeFreezeBall freeze
        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;

        // Check for manual freeze button
        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;

        return timeFreezeActive || manualFreezeActive;
    }

    // Public method to adjust pattern density
    public void SetPatternScale(float scale)
    {
        patternScale = scale;
    }

    // Optional: Visualize the zig-zag path in Scene view
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying) return;

        Gizmos.color = Color.yellow;
        Vector3 currentPos = transform.position;

        // Draw preview of zig-zag path
        for (int i = 0; i < 50; i++)
        {
            float distance = i * 0.2f;
            float y = currentPos.y - distance;

            // Use distance-based calculation for preview
            float patternInput = distance * frequency * patternScale;
            float x = currentPos.x + Mathf.Sin(patternInput) * amplitude;

            Vector3 point = new Vector3(x, y, currentPos.z);
            Gizmos.DrawWireSphere(point, 0.1f);

            if (i > 0)
            {
                float prevDistance = (i - 1) * 0.2f;
                float prevY = currentPos.y - prevDistance;
                float prevPatternInput = prevDistance * frequency * patternScale;
                float prevX = currentPos.x + Mathf.Sin(prevPatternInput) * amplitude;
                Vector3 prevPoint = new Vector3(prevX, prevY, currentPos.z);

                Gizmos.DrawLine(prevPoint, point);
            }
        }
    }
}