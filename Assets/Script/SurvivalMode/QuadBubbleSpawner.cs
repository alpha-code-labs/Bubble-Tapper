using UnityEngine;
using System.Collections;
using TMPro;

public class QuadBubbleSpawner : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject[] bubblePrefabs; // Array of different bubble types
    public int numberOfQuadGroups = 10; // How many groups of 4 bubbles to spawn
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;
    public float spawnDelay = 2.5f; // Delay between each group of 4 bubbles
    public float downwardSpeed = 2f;

    [Header("Quad Spawn Configuration")]
    [Space(10)]
    public float bubbleSpacing = 1.2f; // Distance between the 4 bubbles
    public float simultaneousDelay = 0f; // Delay between each bubble in the group (0 = all at once)
    public QuadSpawnPattern spawnPattern = QuadSpawnPattern.EvenlySpaced;

    [Header("Advanced Quad Settings")]
    public bool randomizeBubbleTypes = true; // Different bubble types in each group
    public bool randomizeSpacing = false; // Randomize spacing between bubbles
    public float minSpacing = 0.8f; // Minimum spacing when randomized
    public float maxSpacing = 1.8f; // Maximum spacing when randomized
    public bool use2DFormations = false; // Enable formations that use Y-axis positioning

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

    public enum QuadSpawnPattern
    {
        EvenlySpaced,    // Equal spacing across the spawn range
        LeftPair,        // 2 pairs on the left side
        RightPair,       // 2 pairs on the right side
        CenterClustered, // All 4 bubbles in the center
        Corners,         // 4 corners of the spawn area
        Random,          // Completely random positions
        Square,          // Square formation
        Diamond,         // Diamond formation
        Line,            // Straight line formation
        Cross,           // Cross/Plus formation
        Wave             // Wave-like formation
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
            StartCoroutine(SpawnQuadGroups());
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

        // Start spawning quad groups
        StartCoroutine(SpawnQuadGroups());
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

    IEnumerator SpawnQuadGroups()
    {
        for (int group = 0; group < numberOfQuadGroups; group++)
        {
            // Check if game is over
            if (GameManager.instance != null && GameManager.instance.gameOver)
                yield break;

            // Wait while frozen before spawning group
            while (IsAnyFreezeActive())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Spawn a group of 4 bubbles
            yield return StartCoroutine(SpawnSingleQuadGroup());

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

        Debug.Log($"🎈 Quad spawning complete! {groupsSpawned} groups, {totalBubblesSpawned} total bubbles");
    }

    IEnumerator SpawnSingleQuadGroup()
    {
        // Calculate the 4 spawn positions
        Vector2[] spawnPositions = GetQuadSpawnPositions();

        // Choose bubble types for this group
        GameObject[] bubbleTypesToSpawn = GetBubbleTypesForGroup();

        Debug.Log($"🎈🎈🎈🎈 Spawning quad group {groupsSpawned + 1} at positions: {spawnPositions[0].x:F1}, {spawnPositions[1].x:F1}, {spawnPositions[2].x:F1}, {spawnPositions[3].x:F1}");

        // Spawn the 4 bubbles
        for (int i = 0; i < 4; i++)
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
            if (simultaneousDelay > 0f && i < 3) // Don't wait after the last bubble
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

    Vector2[] GetQuadSpawnPositions()
    {
        Vector2[] positions = new Vector2[4];
        float leftX = leftSpawnPoint.position.x;
        float rightX = rightSpawnPoint.position.x;
        float spawnY = leftSpawnPoint.position.y;
        float spacing = randomizeSpacing ? Random.Range(minSpacing, maxSpacing) : bubbleSpacing;

        switch (spawnPattern)
        {
            case QuadSpawnPattern.EvenlySpaced:
                // Divide the spawn range into 5 sections, use the middle 4
                float totalWidth = rightX - leftX;
                float sectionWidth = totalWidth / 5f;
                positions[0] = new Vector2(leftX + sectionWidth, spawnY);           // Far left
                positions[1] = new Vector2(leftX + sectionWidth * 2f, spawnY);     // Center left
                positions[2] = new Vector2(leftX + sectionWidth * 3f, spawnY);     // Center right
                positions[3] = new Vector2(leftX + sectionWidth * 4f, spawnY);     // Far right
                break;

            case QuadSpawnPattern.LeftPair:
                // 2 pairs on the left side
                float leftCenter = leftX + (rightX - leftX) * 0.3f;
                positions[0] = new Vector2(leftCenter - spacing * 1.5f, spawnY);
                positions[1] = new Vector2(leftCenter - spacing * 0.5f, spawnY);
                positions[2] = new Vector2(leftCenter + spacing * 0.5f, spawnY);
                positions[3] = new Vector2(leftCenter + spacing * 1.5f, spawnY);
                break;

            case QuadSpawnPattern.RightPair:
                // 2 pairs on the right side
                float rightCenter = leftX + (rightX - leftX) * 0.7f;
                positions[0] = new Vector2(rightCenter - spacing * 1.5f, spawnY);
                positions[1] = new Vector2(rightCenter - spacing * 0.5f, spawnY);
                positions[2] = new Vector2(rightCenter + spacing * 0.5f, spawnY);
                positions[3] = new Vector2(rightCenter + spacing * 1.5f, spawnY);
                break;

            case QuadSpawnPattern.CenterClustered:
                // All 4 bubbles clustered in the center
                float centerX = (leftX + rightX) / 2f;
                positions[0] = new Vector2(centerX - spacing * 1.5f, spawnY);
                positions[1] = new Vector2(centerX - spacing * 0.5f, spawnY);
                positions[2] = new Vector2(centerX + spacing * 0.5f, spawnY);
                positions[3] = new Vector2(centerX + spacing * 1.5f, spawnY);
                break;

            case QuadSpawnPattern.Corners:
                // 4 corners of the spawn area
                float quarterWidth = (rightX - leftX) / 4f;
                positions[0] = new Vector2(leftX + quarterWidth * 0.5f, spawnY);
                positions[1] = new Vector2(leftX + quarterWidth * 1.5f, spawnY);
                positions[2] = new Vector2(leftX + quarterWidth * 2.5f, spawnY);
                positions[3] = new Vector2(leftX + quarterWidth * 3.5f, spawnY);
                break;

            case QuadSpawnPattern.Random:
                // Completely random positions
                for (int i = 0; i < 4; i++)
                {
                    float randomX = Random.Range(leftX, rightX);
                    positions[i] = new Vector2(randomX, spawnY);
                }
                break;

            case QuadSpawnPattern.Square:
                // Square formation (requires 2D formations enabled)
                float squareCenterX = Random.Range(leftX + spacing, rightX - spacing);
                float yOffset = use2DFormations ? spacing * 0.5f : 0f;
                positions[0] = new Vector2(squareCenterX - spacing * 0.5f, spawnY + yOffset);     // Top left
                positions[1] = new Vector2(squareCenterX + spacing * 0.5f, spawnY + yOffset);     // Top right
                positions[2] = new Vector2(squareCenterX - spacing * 0.5f, spawnY - yOffset);     // Bottom left
                positions[3] = new Vector2(squareCenterX + spacing * 0.5f, spawnY - yOffset);     // Bottom right
                break;

            case QuadSpawnPattern.Diamond:
                // Diamond formation
                float diamondCenterX = Random.Range(leftX + spacing, rightX - spacing);
                float diamondYOffset = use2DFormations ? spacing * 0.7f : 0f;
                positions[0] = new Vector2(diamondCenterX, spawnY + diamondYOffset);                // Top
                positions[1] = new Vector2(diamondCenterX - spacing, spawnY);                       // Left
                positions[2] = new Vector2(diamondCenterX + spacing, spawnY);                       // Right
                positions[3] = new Vector2(diamondCenterX, spawnY - diamondYOffset);                // Bottom
                break;

            case QuadSpawnPattern.Line:
                // Straight line formation
                float lineCenterX = (leftX + rightX) / 2f;
                positions[0] = new Vector2(lineCenterX - spacing * 1.5f, spawnY);
                positions[1] = new Vector2(lineCenterX - spacing * 0.5f, spawnY);
                positions[2] = new Vector2(lineCenterX + spacing * 0.5f, spawnY);
                positions[3] = new Vector2(lineCenterX + spacing * 1.5f, spawnY);
                break;

            case QuadSpawnPattern.Cross:
                // Cross/Plus formation
                float crossCenterX = Random.Range(leftX + spacing, rightX - spacing);
                float crossYOffset = use2DFormations ? spacing : 0f;
                positions[0] = new Vector2(crossCenterX, spawnY + crossYOffset);                    // Top
                positions[1] = new Vector2(crossCenterX, spawnY - crossYOffset);                    // Bottom
                positions[2] = new Vector2(crossCenterX - spacing, spawnY);                         // Left
                positions[3] = new Vector2(crossCenterX + spacing, spawnY);                         // Right
                break;

            case QuadSpawnPattern.Wave:
                // Wave-like formation
                float waveCenterX = (leftX + rightX) / 2f;
                float waveYOffset = use2DFormations ? spacing * 0.3f : 0f;
                positions[0] = new Vector2(waveCenterX - spacing * 1.5f, spawnY + waveYOffset);
                positions[1] = new Vector2(waveCenterX - spacing * 0.5f, spawnY - waveYOffset);
                positions[2] = new Vector2(waveCenterX + spacing * 0.5f, spawnY + waveYOffset);
                positions[3] = new Vector2(waveCenterX + spacing * 1.5f, spawnY - waveYOffset);
                break;
        }

        // Ensure all positions are within bounds
        for (int i = 0; i < 4; i++)
        {
            positions[i].x = Mathf.Clamp(positions[i].x, leftX, rightX);
        }

        return positions;
    }

    GameObject[] GetBubbleTypesForGroup()
    {
        GameObject[] bubbleTypes = new GameObject[4];

        if (randomizeBubbleTypes && bubblePrefabs.Length > 1)
        {
            // Choose different bubble types for variety
            for (int i = 0; i < 4; i++)
            {
                int randomIndex = Random.Range(0, bubblePrefabs.Length);
                bubbleTypes[i] = bubblePrefabs[randomIndex];
            }
        }
        else
        {
            // Use the same bubble type for all 4
            int bubbleIndex = Random.Range(0, bubblePrefabs.Length);
            GameObject selectedBubble = bubblePrefabs[bubbleIndex];

            for (int i = 0; i < 4; i++)
            {
                bubbleTypes[i] = selectedBubble;
            }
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
            StartCoroutine(SpawnQuadGroups());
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

    // Public method to spawn a single quad group manually
    public void SpawnQuadGroupNow()
    {
        StartCoroutine(SpawnSingleQuadGroup());
    }

    // Public method to change spawn pattern during runtime
    public void SetSpawnPattern(QuadSpawnPattern newPattern)
    {
        spawnPattern = newPattern;
        Debug.Log($"🎯 Changed spawn pattern to: {newPattern}");
    }

    // Public method to toggle 2D formations
    public void SetUse2DFormations(bool enable)
    {
        use2DFormations = enable;
        Debug.Log($"🎯 2D Formations: {(enable ? "Enabled" : "Disabled")}");
    }

    // Getters for other scripts
    public int GetGroupsSpawned() { return groupsSpawned; }
    public int GetTotalBubblesSpawned() { return totalBubblesSpawned; }
    public float GetCompletionPercentage() { return (float)groupsSpawned / numberOfQuadGroups * 100f; }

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