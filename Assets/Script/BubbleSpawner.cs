//using UnityEngine;
//using System.Collections;
//using TMPro;

//public class BubbleSpawner : MonoBehaviour
//{
//    [Header("Bubble Settings")]
//    public GameObject[] bubblePrefabs; // Array of different bubble types
//    public int numberOfBubbles = 10;
//    public Transform leftSpawnPoint;
//    public Transform rightSpawnPoint;
//    public float spawnDelay = 1f;
//    public float downwardSpeed = 2f;

//    [Header("Countdown Timer")]
//    public TMP_Text countdownText; // Assign your countdown UI text
//    public float countdownDuration = 3f; // 3 seconds countdown
//    public bool useCountdown = true; // Toggle countdown on/off



//    void Start()
//    {
//        if (useCountdown && countdownText != null)
//        {
//            StartCoroutine(CountdownAndSpawn());
//        }
//        else
//        {
//            StartCoroutine(SpawnBubbles());
//        }
//    }

//    // NEW: Check if any freeze is currently active
//    bool IsAnyFreezeActive()
//    {
//        // Check for TimeFreezeBall freeze
//        bool timeFreezeActive = TimeFreezeBall.isTimeFrozen;

//        // Check for manual freeze button
//        bool manualFreezeActive = FreezeButtonUI.isManualFreeze;

//        return timeFreezeActive || manualFreezeActive;
//    }

//    IEnumerator CountdownAndSpawn()
//    {
//        // Show countdown text
//        countdownText.gameObject.SetActive(true);

//        // Countdown from 3 to 1
//        for (int i = (int)countdownDuration; i > 0; i--)
//        {
//            // NEW: Wait while frozen during countdown
//            while (IsAnyFreezeActive())
//            {
//                yield return new WaitForSeconds(0.1f);
//            }

//            countdownText.text = i.ToString();
//            countdownText.fontSize = 100f; // Make it big and visible

//            // Optional: Add scale animation for each number
//            StartCoroutine(AnimateCountdownNumber());

//            // NEW: Wait 1 second but pause during freeze
//            float waitTime = 0f;
//            while (waitTime < 1f)
//            {
//                if (!IsAnyFreezeActive())
//                {
//                    waitTime += Time.deltaTime;
//                }
//                yield return null;
//            }
//        }

//        // NEW: Wait while frozen before showing "GO!"
//        while (IsAnyFreezeActive())
//        {
//            yield return new WaitForSeconds(0.1f);
//        }

//        // Show "GO!" or "START!"
//        countdownText.text = "GO!";
//        countdownText.fontSize = 120f;
//        StartCoroutine(AnimateCountdownNumber());

//        // NEW: Wait 0.5 seconds but pause during freeze
//        float goWaitTime = 0f;
//        while (goWaitTime < 0.5f)
//        {
//            if (!IsAnyFreezeActive())
//            {
//                goWaitTime += Time.deltaTime;
//            }
//            yield return null;
//        }

//        // Hide countdown text
//        countdownText.gameObject.SetActive(false);

//        // Start spawning bubbles
//        StartCoroutine(SpawnBubbles());
//    }

//    IEnumerator AnimateCountdownNumber()
//    {
//        // Simple scale animation for countdown numbers
//        Vector3 originalScale = countdownText.transform.localScale;
//        Vector3 bigScale = originalScale * 1.3f;

//        // Scale up
//        float duration = 0.2f;
//        float elapsed = 0f;
//        while (elapsed < duration)
//        {
//            // NEW: Only animate if not frozen
//            if (!IsAnyFreezeActive())
//            {
//                elapsed += Time.deltaTime;
//            }
//            float t = elapsed / duration;
//            countdownText.transform.localScale = Vector3.Lerp(originalScale, bigScale, t);
//            yield return null;
//        }

//        // Scale back down
//        elapsed = 0f;
//        while (elapsed < duration)
//        {
//            // NEW: Only animate if not frozen
//            if (!IsAnyFreezeActive())
//            {
//                elapsed += Time.deltaTime;
//            }
//            float t = elapsed / duration;
//            countdownText.transform.localScale = Vector3.Lerp(bigScale, originalScale, t);
//            yield return null;
//        }

//        countdownText.transform.localScale = originalScale;
//    }

//    IEnumerator SpawnBubbles()
//    {
//        for (int i = 0; i < numberOfBubbles; i++)
//        {
//            // Check if game is over
//            if (GameManager.instance != null && GameManager.instance.gameOver)
//                yield break; // Stop spawning if the game is over

//            // NEW: Wait while frozen before spawning
//            while (IsAnyFreezeActive())
//            {
//                yield return new WaitForSeconds(0.1f);
//            }

//            float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
//            Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

//            // Choose random bubble type
//            int randomBubbleIndex = Random.Range(0, bubblePrefabs.Length);
//            GameObject selectedBubblePrefab = bubblePrefabs[randomBubbleIndex];
//            GameObject bubble = Instantiate(selectedBubblePrefab, spawnPos, Quaternion.identity);

//            if (GameManager.instance != null)
//                GameManager.instance.RegisterBubbleSpawned();

//            Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
//            if (rb != null)
//            {
//                rb.velocity = Vector2.down * downwardSpeed;
//            }

//            // NEW: Wait for spawn delay but pause during freeze
//            float delayTime = 0f;
//            while (delayTime < spawnDelay)
//            {
//                if (!IsAnyFreezeActive())
//                {
//                    delayTime += Time.deltaTime;
//                }
//                yield return null;
//            }
//        }

//        // Signal that spawning is finished
//        if (GameManager.instance != null)
//            GameManager.instance.SpawningComplete();
//    }

//    // Public method to start spawning manually (if needed)
//    public void StartSpawning()
//    {
//        StopAllCoroutines();
//        if (useCountdown && countdownText != null)
//        {
//            StartCoroutine(CountdownAndSpawn());
//        }
//        else
//        {
//            StartCoroutine(SpawnBubbles());
//        }
//    }

//    // Public method to stop spawning
//    public void StopSpawning()
//    {
//        StopAllCoroutines();
//        if (countdownText != null)
//            countdownText.gameObject.SetActive(false);
//    }

//    // NEW: Public methods for external pause control (optional)
//    public void PauseSpawning()
//    {
//        // This is now handled automatically by freeze detection
//        // but kept for compatibility if needed elsewhere
//    }

//    public void ResumeSpawning()
//    {
//        // This is now handled automatically by freeze detection
//        // but kept for compatibility if needed elsewhere
//    }
//}





using UnityEngine;
using System.Collections;
using TMPro;

public class BubbleSpawner : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject[] bubblePrefabs; // Array of different bubble types
    public int numberOfBubbles = 10;
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;
    public float spawnDelay = 1f;
    public float downwardSpeed = 2f;

    [Header("Zig-Zag Movement")]
    public bool useZigZagMovement = true; // Toggle zig-zag movement
    public float zigZagAmplitude = 2f; // How wide the zig-zag is
    public float zigZagFrequency = 1f; // How fast the zig-zag oscillates
    public AnimationCurve zigZagCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve for smooth movement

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

    private int diamondsSpawned = 0;

    void Start()
    {
        // Reset counters
        diamondsSpawned = 0;

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnBubbles());
        }

        // Start diamond spawning coroutine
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
            countdownText.fontSize = 100f; // Make it big and visible

            // Optional: Add scale animation for each number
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

        // Start spawning bubbles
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

            float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
            Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

            // Choose random bubble type
            int randomBubbleIndex = Random.Range(0, bubblePrefabs.Length);
            GameObject selectedBubblePrefab = bubblePrefabs[randomBubbleIndex];
            GameObject bubble = Instantiate(selectedBubblePrefab, spawnPos, Quaternion.identity);

            if (GameManager.instance != null)
                GameManager.instance.RegisterBubbleSpawned();

            // NEW: Apply zig-zag movement or regular downward movement
            ApplyMovementToBubble(bubble);

            // Wait for spawn delay but pause during freeze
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
    }

    // NEW: Apply movement to bubble (zig-zag or regular)
    void ApplyMovementToBubble(GameObject bubble)
    {
        if (useZigZagMovement)
        {
            // Add zig-zag movement component
            ZigZagMovement zigZagComponent = bubble.AddComponent<ZigZagMovement>();
            zigZagComponent.downwardSpeed = downwardSpeed;
            zigZagComponent.amplitude = zigZagAmplitude;
            zigZagComponent.frequency = zigZagFrequency;
            zigZagComponent.movementCurve = zigZagCurve;

            // Disable rigidbody physics for zig-zag movement
            Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.isKinematic = true; // Let the ZigZagMovement script handle movement
            }
        }
        else
        {
            // Use regular rigidbody movement
            Rigidbody2D rb = bubble.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.down * downwardSpeed;
            }
        }
    }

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

    // Diamond Spawning Method
    void SpawnDiamond()
    {
        if (diamondPrefab == null) return;

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        Vector2 spawnPos = new Vector2(randomX, leftSpawnPoint.position.y);

        GameObject diamond = Instantiate(diamondPrefab, spawnPos, Quaternion.identity);

        if (GameManager.instance != null)
            GameManager.instance.RegisterDiamondSpawned();

        // NEW: Apply movement to diamonds too
        ApplyMovementToBubble(diamond);
    }

    // Public method to start spawning manually (if needed)
    public void StartSpawning()
    {
        StopAllCoroutines();
        diamondsSpawned = 0; // Reset diamond counter

        if (useCountdown && countdownText != null)
        {
            StartCoroutine(CountdownAndSpawn());
        }
        else
        {
            StartCoroutine(SpawnBubbles());
        }

        // Start diamond spawning if enabled
        if (spawnDiamonds && diamondPrefab != null && numberOfDiamondsToSpawn > 0)
        {
            StartCoroutine(SpawnDiamondsRandomly());
        }
    }

    // Public method to stop spawning
    public void StopSpawning()
    {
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