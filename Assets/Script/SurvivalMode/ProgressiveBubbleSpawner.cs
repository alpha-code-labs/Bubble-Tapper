using UnityEngine;
using System.Collections;
using TMPro;

public class ProgressiveBubbleSpawner : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject[] bubblePrefabs; // Array of different bubble types
    public int numberOfBubbles = 30; // More bubbles for progression
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;

    [Header("Progressive Difficulty Settings")]
    [Space(10)]
    public float initialSpawnDelay = 3f; // Start very slow
    public float minimumSpawnDelay = 0.3f; // Fastest possible spawn
    public float initialBubbleSpeed = 1f; // Start slow
    public float maximumBubbleSpeed = 4f; // Maximum speed

    [Header("Progression Rate")]
    public float difficultyIncreaseInterval = 3f; // Increase difficulty every 3 seconds
    public float spawnDelayDecrease = 0.2f; // Reduce delay by this much each interval
    public float speedIncrease = 0.3f; // Increase speed by this much each interval
    public bool useExponentialProgression = false; // More aggressive scaling

    [Header("Diamond Settings")]
    public GameObject diamondPrefab; // Single diamond prefab
    public bool spawnDiamonds = true;
    public float minDiamondSpawnTime = 2f; // Minimum time between diamonds
    public float maxDiamondSpawnTime = 5f; // Maximum time between diamonds
    public int numberOfDiamondsToSpawn = 5; // Number of diamonds to spawn in this level

    [Header("Current Values (Read Only)")]
    [Space(10)]
    [SerializeField] private float currentSpawnDelay;
    [SerializeField] private float currentBubbleSpeed;
    [SerializeField] private int difficultyLevel = 1;

    [Header("Countdown Timer")]
    public TMP_Text countdownText; // Assign your countdown UI text
    public float countdownDuration = 3f; // 3 seconds countdown
    public bool useCountdown = true; // Toggle countdown on/off

    private bool spawningActive = false;
    private Coroutine difficultyCoroutine;
    private int diamondsSpawned = 0;

    void Start()
    {
        InitializeProgression();

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnBubbles());
        }

        // Start diamond spawning coroutine (SAME AS BUBBLESPAWNER)
        if (spawnDiamonds && diamondPrefab != null && numberOfDiamondsToSpawn > 0)
        {
            StartCoroutine(SpawnDiamondsRandomly());
        }
    }

    void InitializeProgression()
    {
        // Set initial values
        currentSpawnDelay = initialSpawnDelay;
        currentBubbleSpeed = initialBubbleSpeed;
        difficultyLevel = 1;
        diamondsSpawned = 0; // Reset diamond counter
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

    IEnumerator CountdownAndSpawn()
    {
        // Show countdown text
        countdownText.gameObject.SetActive(true);

        // Countdown from 3 to 1
        for (int i = (int)countdownDuration; i > 0; i--)
        {
            // Wait while frozen during countdown
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            countdownText.text = i.ToString();
            countdownText.fontSize = 100f; // Make it big and visible

            // Add scale animation for each number
            StartCoroutine(AnimateCountdownNumber());

            // Wait 1 second but pause during freeze
            float waitTime = 0f;
            while (waitTime < 1f)
            {
                if (!IsAnyFreezeActive())
                {
                    waitTime += Time.deltaTime;
                }
                yield return null;
            }
        }

        // Wait while frozen before showing "GO!"
        while (IsAnyFreezeActive())
        {
            yield return new WaitForSeconds(0.1f);
        }

        // Show "GO!" or "START!"
        countdownText.text = "GO!";
        countdownText.fontSize = 120f;
        StartCoroutine(AnimateCountdownNumber());

        // Wait 0.5 seconds but pause during freeze
        float goWaitTime = 0f;
        while (goWaitTime < 0.5f)
        {
            if (!IsAnyFreezeActive())
            {
                goWaitTime += Time.deltaTime;
            }
            yield return null;
        }

        // Hide countdown text
        countdownText.gameObject.SetActive(false);

        // Start spawning bubbles with progression
        StartCoroutine(SpawnBubbles());
    }

    IEnumerator AnimateCountdownNumber()
    {
        // Simple scale animation for countdown numbers
        Vector3 originalScale = countdownText.transform.localScale;
        Vector3 bigScale = originalScale * 1.3f;

        // Scale up
        float duration = 0.2f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            // Only animate if not frozen
            if (!IsAnyFreezeActive())
            {
                elapsed += Time.deltaTime;
            }
            float t = elapsed / duration;
            countdownText.transform.localScale = Vector3.Lerp(originalScale, bigScale, t);
            yield return null;
        }

        // Scale back down
        elapsed = 0f;
        while (elapsed < duration)
        {
            // Only animate if not frozen
            if (!IsAnyFreezeActive())
            {
                elapsed += Time.deltaTime;
            }
            float t = elapsed / duration;
            countdownText.transform.localScale = Vector3.Lerp(bigScale, originalScale, t);
            yield return null;
        }

        countdownText.transform.localScale = originalScale;
    }

    IEnumerator SpawnBubbles()
    {
        spawningActive = true;

        // Start difficulty progression
        difficultyCoroutine = StartCoroutine(DifficultyProgression());

        for (int i = 0; i < numberOfBubbles; i++)
        {
            // Check if game is over
            if (GameManager.instance != null && GameManager.instance.gameOver)
                yield break; // Stop spawning if the game is over

            // Wait while frozen before spawning
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            SpawnSingleBubble();

            // Wait for current spawn delay but pause during freeze
            float delayTime = 0f;
            while (delayTime < currentSpawnDelay)
            {
                if (!IsAnyFreezeActive())
                {
                    delayTime += Time.deltaTime;
                }
                yield return null;
            }
        }

        spawningActive = false;

        // Signal that spawning is finished
        if (GameManager.instance != null)
            GameManager.instance.SpawningComplete();
    }

    void SpawnSingleBubble()
    {
        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

        // Choose random bubble type
        int randomBubbleIndex = Random.Range(0, bubblePrefabs.Length);
        GameObject selectedBubblePrefab = bubblePrefabs[randomBubbleIndex];
        GameObject bubble = Instantiate(selectedBubblePrefab, spawnPos, Quaternion.identity);

        if (GameManager.instance != null)
            GameManager.instance.RegisterBubbleSpawned();

        // Apply current speed
        Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * currentBubbleSpeed;
        }

        // Optional: Apply current shrink speed to bubble
        Bubble bubbleScript = bubble.GetComponent<Bubble>();
        if (bubbleScript != null)
        {
            // Make bubbles shrink faster as difficulty increases
            float shrinkMultiplier = 1f + (difficultyLevel - 1) * 0.1f;
            bubbleScript.shrinkSpeed *= shrinkMultiplier;
        }
    }

    IEnumerator DifficultyProgression()
    {
        while (spawningActive)
        {
            // Wait for the difficulty increase interval
            float intervalTime = 0f;
            while (intervalTime < difficultyIncreaseInterval && spawningActive)
            {
                if (!IsAnyFreezeActive())
                {
                    intervalTime += Time.deltaTime;
                }
                yield return null;
            }

            if (!spawningActive) break;

            // Increase difficulty
            IncreaseDifficulty();
        }
    }

    void IncreaseDifficulty()
    {
        difficultyLevel++;

        if (useExponentialProgression)
        {
            // Exponential progression (more aggressive)
            float progressionFactor = Mathf.Pow(1.2f, difficultyLevel - 1);
            currentSpawnDelay = Mathf.Max(initialSpawnDelay / progressionFactor, minimumSpawnDelay);
            currentBubbleSpeed = Mathf.Min(initialBubbleSpeed * progressionFactor, maximumBubbleSpeed);
        }
        else
        {
            // Linear progression (smoother)
            currentSpawnDelay = Mathf.Max(currentSpawnDelay - spawnDelayDecrease, minimumSpawnDelay);
            currentBubbleSpeed = Mathf.Min(currentBubbleSpeed + speedIncrease, maximumBubbleSpeed);
        }

        Debug.Log($"📈 Difficulty increased to level {difficultyLevel}! Spawn delay: {currentSpawnDelay:F2}s, Speed: {currentBubbleSpeed:F1}");
    }

    // DIAMOND SYSTEM - EXACTLY SAME AS BUBBLESPAWNER
    // Random Diamond Spawning Coroutine
    IEnumerator SpawnDiamondsRandomly()
    {
        while (diamondsSpawned < numberOfDiamondsToSpawn)
        {
            // Check if game is over
            if (GameManager.instance != null && GameManager.instance.gameOver)
                yield break;

            // Random wait time between min and max
            float randomWaitTime = Random.Range(minDiamondSpawnTime, maxDiamondSpawnTime);

            // Wait for the random time
            float waitTime = 0f;
            while (waitTime < randomWaitTime)
            {
                if (!IsAnyFreezeActive())
                {
                    waitTime += Time.deltaTime;
                }
                yield return null;
            }

            // Spawn diamond
            SpawnDiamond();
            diamondsSpawned++;
        }
    }

    // Diamond Spawning Method - EXACTLY SAME AS BUBBLESPAWNER
    void SpawnDiamond()
    {
        if (diamondPrefab == null) return;

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

        GameObject diamond = Instantiate(diamondPrefab, spawnPos, Quaternion.identity);

        if (GameManager.instance != null)
            GameManager.instance.RegisterDiamondSpawned();

        // Apply current progressive speed to diamonds too
        Rigidbody2D rb = diamond.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * currentBubbleSpeed; // Diamonds also get progressive speed
        }
    }

    // Public method to start spawning manually (if needed)
    public void StartSpawning()
    {
        StopAllCoroutines();
        InitializeProgression();

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnBubbles());
        }

        // Start diamond spawning if enabled - SAME AS BUBBLESPAWNER
        if (spawnDiamonds && diamondPrefab != null && numberOfDiamondsToSpawn > 0)
        {
            StartCoroutine(SpawnDiamondsRandomly());
        }
    }

    // Public method to stop spawning
    public void StopSpawning()
    {
        spawningActive = false;
        StopAllCoroutines();
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
    }

    // Public methods for external pause control (optional)
    public void PauseSpawning()
    {
        // This is now handled automatically by freeze detection
        // but kept for compatibility if needed elsewhere
    }

    public void ResumeSpawning()
    {
        // This is now handled automatically by freeze detection
        // but kept for compatibility if needed elsewhere
    }

    // Public getters for other scripts
    public float GetCurrentDifficulty()
    {
        return difficultyLevel;
    }

    public float GetProgressPercentage()
    {
        return ((currentBubbleSpeed - initialBubbleSpeed) / (maximumBubbleSpeed - initialBubbleSpeed)) * 100f;
    }

    public bool IsAtMaxDifficulty()
    {
        return currentSpawnDelay <= minimumSpawnDelay && currentBubbleSpeed >= maximumBubbleSpeed;
    }

    // Manual difficulty control (for testing or special events)
    public void SetDifficultyLevel(int level)
    {
        difficultyLevel = level;

        if (useExponentialProgression)
        {
            float progressionFactor = Mathf.Pow(1.2f, difficultyLevel - 1);
            currentSpawnDelay = Mathf.Max(initialSpawnDelay / progressionFactor, minimumSpawnDelay);
            currentBubbleSpeed = Mathf.Min(initialBubbleSpeed * progressionFactor, maximumBubbleSpeed);
        }
        else
        {
            currentSpawnDelay = Mathf.Max(initialSpawnDelay - (spawnDelayDecrease * (level - 1)), minimumSpawnDelay);
            currentBubbleSpeed = Mathf.Min(initialBubbleSpeed + (speedIncrease * (level - 1)), maximumBubbleSpeed);
        }
    }

    // DIAMOND METHODS - EXACTLY SAME AS BUBBLESPAWNER
    // Public method to get diamond spawn progress
    public float GetDiamondSpawnProgress()
    {
        return numberOfDiamondsToSpawn > 0 ? (float)diamondsSpawned / numberOfDiamondsToSpawn : 0f;
    }

    // Public method to check if all diamonds have been spawned
    public bool AllDiamondsSpawned()
    {
        return diamondsSpawned >= numberOfDiamondsToSpawn;
    }
}