using UnityEngine;
using System.Collections;

public class SimplifiedBubbleSpawner : MonoBehaviour
{
    [Header("Spawn Points")]
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;

    [Header("Black Bubble Settings")]
    public GameObject blackBubblePrefab; // Only keep black bubble here since it's not level-specific

    private SingleSceneLevelManager levelManager;

    void Start()
    {
        levelManager = SingleSceneLevelManager.instance;
        if (levelManager == null)
        {
            Debug.LogError("SingleSceneLevelManager instance not found!");
        }
    }

    // Check if any freeze is currently active
    bool IsAnyFreezeActive()
    {
        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;
        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;
        return timeFreezeActive || manualFreezeActive;
    }

    // Method to spawn a random bubble from a specific array (for level-specific bubbles)
    public GameObject SpawnRandomBubbleFromArray(GameObject[] bubbleArray, float downwardSpeed)
    {
        if (bubbleArray == null || bubbleArray.Length == 0)
        {
            Debug.LogError("No bubble prefabs in provided array!");
            return null;
        }

        // Choose random bubble type from provided array
        int randomBubbleIndex = Random.Range(0, bubbleArray.Length);
        GameObject selectedBubblePrefab = bubbleArray[randomBubbleIndex];

        return SpawnBubble(selectedBubblePrefab, downwardSpeed);
    }

    // Method to spawn a specific bubble (called by the level manager)
    public GameObject SpawnBubble(GameObject bubblePrefab, float downwardSpeed)
    {
        if (leftSpawnPoint == null || rightSpawnPoint == null)
        {
            Debug.LogError("Spawn points not assigned!");
            return null;
        }

        if (bubblePrefab == null)
        {
            Debug.LogError("Bubble prefab is null!");
            return null;
        }

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

        GameObject bubble = Instantiate(bubblePrefab, spawnPos, Quaternion.identity);

        Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * downwardSpeed;
        }

        return bubble;
    }

    // Method to spawn black bubble
    public GameObject SpawnBlackBubble(float downwardSpeed)
    {
        if (blackBubblePrefab == null)
        {
            Debug.LogError("Black bubble prefab not assigned!");
            return null;
        }

        return SpawnBubble(blackBubblePrefab, downwardSpeed);
    }

    // Method to spawn bubble at specific position
    public GameObject SpawnBubbleAtPosition(GameObject bubblePrefab, Vector2 position, float downwardSpeed)
    {
        if (bubblePrefab == null)
        {
            Debug.LogError("Bubble prefab is null!");
            return null;
        }

        GameObject bubble = Instantiate(bubblePrefab, position, Quaternion.identity);

        Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * downwardSpeed;
        }

        return bubble;
    }

    // Method to spawn specific bubble type by index from provided array
    public GameObject SpawnBubbleByIndex(GameObject[] bubbleArray, int bubbleIndex, float downwardSpeed)
    {
        if (bubbleArray == null || bubbleIndex < 0 || bubbleIndex >= bubbleArray.Length)
        {
            Debug.LogError($"Invalid bubble index: {bubbleIndex} for array length: {(bubbleArray?.Length ?? 0)}");
            return null;
        }

        return SpawnBubble(bubbleArray[bubbleIndex], downwardSpeed);
    }

    // Get random spawn position X coordinate
    public float GetRandomSpawnX()
    {
        if (leftSpawnPoint != null && rightSpawnPoint != null)
        {
            return Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        }
        return 0f;
    }

    // Get spawn Y position
    public float GetSpawnY()
    {
        if (leftSpawnPoint != null)
        {
            return leftSpawnPoint.position.y;
        }
        return 0f;
    }

    // Get spawn position as Vector2
    public Vector2 GetRandomSpawnPosition()
    {
        return new Vector2(GetRandomSpawnX(), GetSpawnY());
    }

    // Validate if spawn points are set
    public bool HasValidSpawnPoints()
    {
        return leftSpawnPoint != null && rightSpawnPoint != null;
    }
}