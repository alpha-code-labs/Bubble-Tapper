using UnityEngine;
using System.Collections;
using TMPro;

public class BlackBubbleSpawner : MonoBehaviour
{
    [Header("Black Bubble Settings")]
    public GameObject blackBubblePrefab; // Your BlackBubble prefab
    public int numberOfBlackBubbles = 4; // How many black bubbles to spawn
    public Transform leftSpawnPoint;     // Left boundary for spawn
    public Transform rightSpawnPoint;    // Right boundary for spawn
    public float spawnDelay = 2f;        // Delay between each black bubble spawn
    public float downwardSpeed = 2f;     // Speed of falling

    [Header("Spawn Timing")]
    public float delayBeforeStart = 5f;  // Wait X seconds before spawning first black bubble
    public bool spawnRandomly = true;    // If true, spawns at random intervals
    public float minRandomDelay = 1f;    // Minimum random delay
    public float maxRandomDelay = 4f;    // Maximum random delay

    [Header("Audio")]
    public AudioClip spawnSound;         // Sound to play when spawning black bubble

    [Header("Debug")]
    public bool showDebugMessages = true;

    private int blackBubblesSpawned = 0;
    private bool spawningActive = false;
    private bool isPaused = false; // NEW: For time freeze support
    private Coroutine spawnCoroutine;

    void Start()
    {
        // Start spawning black bubbles after initial delay
        StartSpawning();
    }

    public void StartSpawning()
    {
        if (spawnCoroutine == null)
        {
            spawnCoroutine = StartCoroutine(StartBlackBubbleSpawning());
        }
    }

    IEnumerator StartBlackBubbleSpawning()
    {
        // Wait for the initial delay
        if (showDebugMessages)
            Debug.Log($"BlackBubbleSpawner: Waiting {delayBeforeStart} seconds before starting...");

        yield return new WaitForSeconds(delayBeforeStart);

        spawningActive = true;
        if (showDebugMessages)
            Debug.Log("BlackBubbleSpawner: Starting to spawn black bubbles!");

        // Start spawning process
        yield return StartCoroutine(SpawnBlackBubbles());
    }

    IEnumerator SpawnBlackBubbles()
    {
        while (blackBubblesSpawned < numberOfBlackBubbles && spawningActive)
        {
            // Check if game is over
            if (GameManager.instance != null && GameManager.instance.gameOver)
            {
                if (showDebugMessages)
                    Debug.Log("BlackBubbleSpawner: Game over, stopping spawn!");
                yield break;
            }

            // NEW: Wait while paused (for time freeze)
            while (isPaused || TimeFreezeBall.isTimeFrozen)
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Calculate spawn delay
            float currentSpawnDelay = spawnDelay;
            if (spawnRandomly)
            {
                currentSpawnDelay = Random.Range(minRandomDelay, maxRandomDelay);
            }

            // Wait for spawn delay (but check for pause during wait)
            float waitTime = 0f;
            while (waitTime < currentSpawnDelay)
            {
                if (!isPaused && !TimeFreezeBall.isTimeFrozen)
                {
                    waitTime += Time.deltaTime;
                }
                yield return null;
            }

            // Final check before spawning
            if (!isPaused && !TimeFreezeBall.isTimeFrozen && spawningActive)
            {
                Vector2 spawnPos = GetRandomSpawnPosition();
                SpawnSingleBlackBubble(spawnPos);
            }
        }

        if (showDebugMessages)
            Debug.Log($"BlackBubbleSpawner: Finished spawning all {numberOfBlackBubbles} black bubbles!");
    }

    void SpawnSingleBlackBubble(Vector2 spawnPosition)
    {
        if (blackBubblePrefab == null)
        {
            Debug.LogError("BlackBubbleSpawner: No black bubble prefab assigned!");
            return;
        }

        if (showDebugMessages)
            Debug.Log($"BlackBubbleSpawner: Spawning black bubble #{blackBubblesSpawned + 1} at {spawnPosition}");

        // Create the black bubble
        GameObject blackBubble = Instantiate(blackBubblePrefab, spawnPosition, Quaternion.identity);

        // Register with GameManager
        if (GameManager.instance != null)
            GameManager.instance.RegisterBubbleSpawned();

        // Add physics movement
        Rigidbody2D rb = blackBubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * downwardSpeed;
        }

        // Increment counter
        blackBubblesSpawned++;

        // Play spawn sound for this black bubble
        if (spawnSound != null)
        {
            AudioSource.PlayClipAtPoint(spawnSound, spawnPosition);
        }
    }

    Vector2 GetRandomSpawnPosition()
    {
        if (leftSpawnPoint == null || rightSpawnPoint == null)
        {
            return new Vector2(Random.Range(-3f, 3f), 6f);
        }

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        return new Vector2(randomX, leftSpawnPoint.position.y);
    }

    // NEW: Pause/Resume methods for time freeze
    public void PauseSpawning()
    {
        isPaused = true;
        if (showDebugMessages)
            Debug.Log("BlackBubbleSpawner: Spawning paused");
    }

    public void ResumeSpawning()
    {
        isPaused = false;
        if (showDebugMessages)
            Debug.Log("BlackBubbleSpawner: Spawning resumed");
    }

    public void StopSpawning()
    {
        spawningActive = false;
        isPaused = false;
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
        if (showDebugMessages)
            Debug.Log("BlackBubbleSpawner: Spawning stopped manually!");
    }

    public void SetBlackBubbleCount(int count)
    {
        numberOfBlackBubbles = Mathf.Max(0, count);
        if (showDebugMessages)
            Debug.Log($"BlackBubbleSpawner: Black bubble count set to {numberOfBlackBubbles}");
    }

    public void SpawnBlackBubbleNow()
    {
        if (blackBubblesSpawned < numberOfBlackBubbles && !isPaused && !TimeFreezeBall.isTimeFrozen)
        {
            Vector2 spawnPos = GetRandomSpawnPosition();
            SpawnSingleBlackBubble(spawnPos);
        }
    }

    // Reset for new level
    public void ResetSpawner()
    {
        StopSpawning();
        blackBubblesSpawned = 0;
        spawningActive = false;
        isPaused = false;

        if (showDebugMessages)
            Debug.Log("BlackBubbleSpawner: Reset for new level!");
    }

    // Show current status in inspector
   
}