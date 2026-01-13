using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RandomBubbleSpawner : MonoBehaviour
{
    [Header("Bubble Prefabs")]
    public GameObject[] bubblePrefabs = new GameObject[5]; // Drag your 5 bubble prefabs here

    [Header("Burst Effects")]
    public GameObject[] burstEffects = new GameObject[5]; // Drag your 5 burst effects here

    [Header("Spawn Settings")]
    public int totalBubblesToSpawn = 20;
    public float minSpawnDelay = 0.5f; // Minimum time between spawns
    public float maxSpawnDelay = 2.0f; // Maximum time between spawns
    public float bubbleSpeed = 2f;

    [Header("Spawn Area")]
    public float spawnHeight = 6f; // Height above screen where bubbles spawn
    public float edgeBuffer = 1f; // Distance from screen edges

    private Camera mainCamera;
    private int bubblesSpawned = 0;
    private bool isSpawning = false;

    void Start()
    {
        mainCamera = Camera.main;

        // Assign burst effects to bubbles if they don't have them
        AssignBurstEffectsToBubbles();

        // Start spawning automatically (remove this if you want manual control)
        StartSpawning();
    }

    void AssignBurstEffectsToBubbles()
    {
        for (int i = 0; i < bubblePrefabs.Length && i < burstEffects.Length; i++)
        {
            if (bubblePrefabs[i] != null && burstEffects[i] != null)
            {
                Bubble bubbleScript = bubblePrefabs[i].GetComponent<Bubble>();
                if (bubbleScript != null)
                {
                    bubbleScript.burstEffectPrefab = burstEffects[i];
                }
            }
        }
    }

    public void StartSpawning()
    {
        if (!isSpawning)
        {
            isSpawning = true;
            bubblesSpawned = 0;
            StartCoroutine(SpawnBubblesRandomly());
        }
    }

    public void StopSpawning()
    {
        isSpawning = false;
        StopAllCoroutines();
    }

    IEnumerator SpawnBubblesRandomly()
    {
        while (bubblesSpawned < totalBubblesToSpawn && isSpawning)
        {
            // Wait for random delay
            float delay = Random.Range(minSpawnDelay, maxSpawnDelay);
            yield return new WaitForSeconds(delay);

            // Check if game is still running
            if (GameManager.instance != null && GameManager.instance.gameOver)
            {
                break;
            }

            SpawnRandomBubble();
            bubblesSpawned++;
        }

        // Notify GameManager that spawning is complete
        if (GameManager.instance != null)
        {
            GameManager.instance.SpawningComplete();
        }

        isSpawning = false;
    }

    void SpawnRandomBubble()
    {
        // Choose random bubble type
        int randomBubbleIndex = Random.Range(0, bubblePrefabs.Length);
        GameObject selectedBubble = bubblePrefabs[randomBubbleIndex];

        if (selectedBubble == null)
        {
            Debug.LogWarning($"Bubble prefab at index {randomBubbleIndex} is null!");
            return;
        }

        // Calculate spawn position
        Vector3 spawnPosition = GetRandomSpawnPosition();

        // Spawn the bubble
        GameObject newBubble = Instantiate(selectedBubble, spawnPosition, Quaternion.identity);

        // Apply downward movement
        Rigidbody2D rb = newBubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * bubbleSpeed;
        }

        // Register with GameManager
        if (GameManager.instance != null)
        {
            GameManager.instance.RegisterBubbleSpawned();
        }

        Debug.Log($"Spawned {selectedBubble.name} at {spawnPosition}");
    }

    Vector3 GetRandomSpawnPosition()
    {
        // Get screen bounds in world coordinates
        Vector3 screenBottomLeft = mainCamera.ScreenToWorldPoint(new Vector3(0, 0, mainCamera.nearClipPlane));
        Vector3 screenTopRight = mainCamera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, mainCamera.nearClipPlane));

        // Calculate spawn boundaries with buffer
        float leftBound = screenBottomLeft.x + edgeBuffer;
        float rightBound = screenTopRight.x - edgeBuffer;
        float spawnY = screenTopRight.y + spawnHeight;

        // Random X position across screen width
        float randomX = Random.Range(leftBound, rightBound);

        return new Vector3(randomX, spawnY, 0);
    }

    // Method to manually spawn a specific bubble type
    public void SpawnSpecificBubble(int bubbleIndex)
    {
        if (bubbleIndex >= 0 && bubbleIndex < bubblePrefabs.Length && bubblePrefabs[bubbleIndex] != null)
        {
            Vector3 spawnPosition = GetRandomSpawnPosition();
            GameObject newBubble = Instantiate(bubblePrefabs[bubbleIndex], spawnPosition, Quaternion.identity);

            Rigidbody2D rb = newBubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.down * bubbleSpeed;
            }

            if (GameManager.instance != null)
            {
                GameManager.instance.RegisterBubbleSpawned();
            }
        }
    }

    // Method to reset spawner
    public void ResetSpawner()
    {
        StopSpawning();
        bubblesSpawned = 0;
    }

    // Method for level system integration
    public void StartLevel()
    {
        ResetSpawner();
        StartSpawning();
    }

    // Update spawn settings (useful for level progression)
    public void UpdateSpawnSettings(int bubbleCount, float minDelay, float maxDelay, float speed)
    {
        totalBubblesToSpawn = bubbleCount;
        minSpawnDelay = minDelay;
        maxSpawnDelay = maxDelay;
        bubbleSpeed = speed;
    }
}