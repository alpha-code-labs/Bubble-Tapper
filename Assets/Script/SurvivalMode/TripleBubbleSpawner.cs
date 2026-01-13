using UnityEngine;
using System.Collections;
using TMPro;

public class TripleBubbleSpawner : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject[] bubblePrefabs; // Array of different bubble types
    public int numberOfTripleGroups = 10; // How many groups of 3 bubbles to spawn
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;
    public float spawnDelay = 2f; // Delay between each group of 3 bubbles
    public float downwardSpeed = 2f;

    [Header("Triple Spawn Configuration")]
    [Space(10)]
    public float bubbleSpacing = 1.5f; // Distance between the 3 bubbles
    public float simultaneousDelay = 0f; // Delay between each bubble in the group (0 = all at once)
    public TripleSpawnPattern spawnPattern = TripleSpawnPattern.EvenlySpaced;

    [Header("Advanced Triple Settings")]
    public bool randomizeBubbleTypes = true; // Different bubble types in each group
    public bool randomizeSpacing = false; // Randomize spacing between bubbles
    public float minSpacing = 1f; // Minimum spacing when randomized
    public float maxSpacing = 2f; // Maximum spacing when randomized

    [Header("Diamond Settings")]
    public GameObject diamondPrefab; // Single diamond prefab
    public bool spawnDiamonds = true;
    public float minDiamondSpawnTime = 2f; // Minimum time between diamonds
    public float maxDiamondSpawnTime = 5f; // Maximum time between diamonds
    public int numberOfDiamondsToSpawn = 5; // Number of diamonds to spawn in this level

    [Header("Countdown Timer")]
    public TMP_Text countdownText; // Assign your countdown UI text
    public float countdownDuration = 3f; // 3 seconds countdown
    public bool useCountdown = true; // Toggle countdown on/off

    [Header("Debug Info")]
    [Space(10)]
    [SerializeField] private int groupsSpawned = 0;
    [SerializeField] private int totalBubblesSpawned = 0;

    private int diamondsSpawned = 0;

    public enum TripleSpawnPattern
    {
        EvenlySpaced,    // Equal spacing across the spawn range
        LeftCentered,    // All 3 bubbles on the left side
        RightCentered,   // All 3 bubbles on the right side
        CenterClustered, // All 3 bubbles in the center
        Random,          // Completely random positions
        Formation        // Specific formation (triangle, line, etc.)
    }

    void Start()
    {
        groupsSpawned = 0;
        totalBubblesSpawned = 0;
        diamondsSpawned = 0;

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnTripleGroups());
        }

        // Start diamond spawning coroutine (SAME AS OTHER SPAWNERS)
        if (spawnDiamonds && diamondPrefab != null && numberOfDiamondsToSpawn > 0)
        {
            StartCoroutine(SpawnDiamondsRandomly());
        }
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
            countdownText.fontSize = 100f;

            StartCoroutine(AnimateCountdownNumber());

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

        while (IsAnyFreezeActive())
        {
            yield return new WaitForSeconds(0.1f);
        }

        // Show "GO!"
        countdownText.text = "GO!";
        countdownText.fontSize = 120f;
        StartCoroutine(AnimateCountdownNumber());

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

        // Start spawning triple groups
        StartCoroutine(SpawnTripleGroups());
    }

    IEnumerator AnimateCountdownNumber()
    {
        Vector3 originalScale = countdownText.transform.localScale;
        Vector3 bigScale = originalScale * 1.3f;

        // Scale up
        float duration = 0.2f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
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

    IEnumerator SpawnTripleGroups()
    {
        for (int group = 0; group < numberOfTripleGroups; group++)
        {
            // Check if game is over
            if (GameManager.instance != null && GameManager.instance.gameOver)
                yield break;

            // Wait while frozen before spawning group
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Spawn a group of 3 bubbles
            yield return StartCoroutine(SpawnSingleTripleGroup());

            groupsSpawned++;

            // Wait for spawn delay between groups but pause during freeze
            float delayTime = 0f;
            while (delayTime < spawnDelay)
            {
                if (!IsAnyFreezeActive())
                {
                    delayTime += Time.deltaTime;
                }
                yield return null;
            }
        }

        // Signal that spawning is finished
        if (GameManager.instance != null)
            GameManager.instance.SpawningComplete();

        Debug.Log($"🎈 Triple spawning complete! {groupsSpawned} groups, {totalBubblesSpawned} total bubbles");
    }

    IEnumerator SpawnSingleTripleGroup()
    {
        // Calculate the 3 spawn positions
        Vector2[] spawnPositions = GetTripleSpawnPositions();

        // Choose bubble types for this group
        GameObject[] bubbleTypesToSpawn = GetBubbleTypesForGroup();

        Debug.Log($"🎈🎈🎈 Spawning triple group {groupsSpawned + 1} at positions: {spawnPositions[0].x:F1}, {spawnPositions[1].x:F1}, {spawnPositions[2].x:F1}");

        // Spawn the 3 bubbles
        for (int i = 0; i < 3; i++)
        {
            if (GameManager.instance != null && GameManager.instance.gameOver)
                yield break;

            // Wait while frozen
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Spawn bubble
            GameObject bubble = Instantiate(bubbleTypesToSpawn[i], spawnPositions[i], Quaternion.identity);
            totalBubblesSpawned++;

            // Register with game manager
            if (GameManager.instance != null)
                GameManager.instance.RegisterBubbleSpawned();

            // Apply physics
            Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.down * downwardSpeed;
            }

            // Optional delay between bubbles in the group
            if (simultaneousDelay > 0f && i < 2) // Don't wait after the last bubble
            {
                float bubbleDelayTime = 0f;
                while (bubbleDelayTime < simultaneousDelay)
                {
                    if (!IsAnyFreezeActive())
                    {
                        bubbleDelayTime += Time.deltaTime;
                    }
                    yield return null;
                }
            }
        }
    }

    Vector2[] GetTripleSpawnPositions()
    {
        Vector2[] positions = new Vector2[3];
        float leftX = leftSpawnPoint.position.x;
        float rightX = rightSpawnPoint.position.x;
        float spawnY = leftSpawnPoint.position.y;

        switch (spawnPattern)
        {
            case TripleSpawnPattern.EvenlySpaced:
                // Divide the spawn range into 4 sections, use the middle 3
                float totalWidth = rightX - leftX;
                float sectionWidth = totalWidth / 4f;
                positions[0] = new Vector2(leftX + sectionWidth, spawnY);           // Left
                positions[1] = new Vector2(leftX + sectionWidth * 2f, spawnY);     // Center
                positions[2] = new Vector2(leftX + sectionWidth * 3f, spawnY);     // Right
                break;

            case TripleSpawnPattern.LeftCentered:
                // All 3 bubbles on the left side
                float leftCenter = leftX + (rightX - leftX) * 0.25f;
                positions[0] = new Vector2(leftCenter - bubbleSpacing, spawnY);
                positions[1] = new Vector2(leftCenter, spawnY);
                positions[2] = new Vector2(leftCenter + bubbleSpacing, spawnY);
                break;

            case TripleSpawnPattern.RightCentered:
                // All 3 bubbles on the right side
                float rightCenter = leftX + (rightX - leftX) * 0.75f;
                positions[0] = new Vector2(rightCenter - bubbleSpacing, spawnY);
                positions[1] = new Vector2(rightCenter, spawnY);
                positions[2] = new Vector2(rightCenter + bubbleSpacing, spawnY);
                break;

            case TripleSpawnPattern.CenterClustered:
                // All 3 bubbles in the center
                float centerX = (leftX + rightX) / 2f;
                float spacing = randomizeSpacing ? Random.Range(minSpacing, maxSpacing) : bubbleSpacing;
                positions[0] = new Vector2(centerX - spacing, spawnY);
                positions[1] = new Vector2(centerX, spawnY);
                positions[2] = new Vector2(centerX + spacing, spawnY);
                break;

            case TripleSpawnPattern.Random:
                // Completely random positions
                for (int i = 0; i < 3; i++)
                {
                    float randomX = Random.Range(leftX, rightX);
                    positions[i] = new Vector2(randomX, spawnY);
                }
                break;

            case TripleSpawnPattern.Formation:
                // Triangle formation or other specific formations
                float formationCenterX = Random.Range(leftX + bubbleSpacing, rightX - bubbleSpacing);
                positions[0] = new Vector2(formationCenterX - bubbleSpacing, spawnY);      // Left base
                positions[1] = new Vector2(formationCenterX + bubbleSpacing, spawnY);      // Right base  
                positions[2] = new Vector2(formationCenterX, spawnY + 0.5f);               // Top point (slightly higher)
                break;
        }

        // Ensure all positions are within bounds
        for (int i = 0; i < 3; i++)
        {
            positions[i].x = Mathf.Clamp(positions[i].x, leftX, rightX);
        }

        return positions;
    }

    GameObject[] GetBubbleTypesForGroup()
    {
        GameObject[] bubbleTypes = new GameObject[3];

        if (randomizeBubbleTypes && bubblePrefabs.Length > 1)
        {
            // Choose different bubble types for variety
            for (int i = 0; i < 3; i++)
            {
                int randomIndex = Random.Range(0, bubblePrefabs.Length);
                bubbleTypes[i] = bubblePrefabs[randomIndex];
            }
        }
        else
        {
            // Use the same bubble type for all 3
            int bubbleIndex = Random.Range(0, bubblePrefabs.Length);
            GameObject selectedBubble = bubblePrefabs[bubbleIndex];

            bubbleTypes[0] = selectedBubble;
            bubbleTypes[1] = selectedBubble;
            bubbleTypes[2] = selectedBubble;
        }

        return bubbleTypes;
    }

    // DIAMOND SYSTEM - EXACTLY SAME AS OTHER SPAWNERS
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

    // Diamond Spawning Method - EXACTLY SAME AS OTHER SPAWNERS
    void SpawnDiamond()
    {
        if (diamondPrefab == null) return;

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

        GameObject diamond = Instantiate(diamondPrefab, spawnPos, Quaternion.identity);

        if (GameManager.instance != null)
            GameManager.instance.RegisterDiamondSpawned();

        // Apply movement to diamonds
        Rigidbody2D rb = diamond.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.down * downwardSpeed;
        }
    }

    // Public methods for external control
    public void StartSpawning()
    {
        StopAllCoroutines();
        groupsSpawned = 0;
        totalBubblesSpawned = 0;
        diamondsSpawned = 0; // Reset diamond counter

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnTripleGroups());
        }

        // Start diamond spawning if enabled - SAME AS OTHER SPAWNERS
        if (spawnDiamonds && diamondPrefab != null && numberOfDiamondsToSpawn > 0)
        {
            StartCoroutine(SpawnDiamondsRandomly());
        }
    }

    public void StopSpawning()
    {
        StopAllCoroutines();
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
    }

    public void PauseSpawning()
    {
        // Handled automatically by freeze detection
    }

    public void ResumeSpawning()
    {
        // Handled automatically by freeze detection
    }

    // Public method to spawn a single triple group manually
    public void SpawnTripleGroupNow()
    {
        StartCoroutine(SpawnSingleTripleGroup());
    }

    // Public method to change spawn pattern during runtime
    public void SetSpawnPattern(TripleSpawnPattern newPattern)
    {
        spawnPattern = newPattern;
        Debug.Log($"🎯 Changed spawn pattern to: {newPattern}");
    }

    // Getters for other scripts
    public int GetGroupsSpawned() { return groupsSpawned; }
    public int GetTotalBubblesSpawned() { return totalBubblesSpawned; }
    public float GetCompletionPercentage() { return (float)groupsSpawned / numberOfTripleGroups * 100f; }

    // DIAMOND METHODS - EXACTLY SAME AS OTHER SPAWNERS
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