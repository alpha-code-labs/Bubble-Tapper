using UnityEngine;
using System.Collections;

public class TimeFreezeSpawner : MonoBehaviour
{
    [Header("Freeze Ball Settings")]
    public GameObject freezeBallPrefab;
    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;

    [Header("Spawn Conditions")]
    public int bubbleThreshold = 8; // Spawn when this many bubbles are on screen
    public float checkInterval = 1f; // How often to check bubble count
    public float cooldownTime = 15f; // Minimum time between freeze balls

    [Header("Spawn Settings")]
    public float spawnChance = 0.7f; // 70% chance to spawn when conditions are met
    public AudioClip spawnWarningSound;

    [Header("Debug")]
    public bool showDebugMessages = true;
    public bool showDebugUI = true;

    private float lastSpawnTime = 0f;
    private bool canSpawn = true;
    private int currentBubbleCount = 0;

    void Start()
    {
        // Start checking for spawn conditions
        StartCoroutine(MonitorBubbleCount());

        if (showDebugMessages)
            Debug.Log($"TimeFreezeSpawner: Monitoring started. Threshold: {bubbleThreshold} bubbles");
    }

    IEnumerator MonitorBubbleCount()
    {
        while (true)
        {
            // Check if game is still active
            if (GameManager.instance != null && !GameManager.instance.gameOver)
            {
                CheckAndSpawnFreezeBall();
            }

            yield return new WaitForSeconds(checkInterval);
        }
    }

    void CheckAndSpawnFreezeBall()
    {
        // Count current bubbles on screen
        currentBubbleCount = CountBubblesOnScreen();

        // Check spawn conditions
        bool shouldSpawn = ShouldSpawnFreezeBall();

        if (showDebugMessages && currentBubbleCount >= bubbleThreshold)
        {
            Debug.Log($"🔍 Bubble count: {currentBubbleCount}/{bubbleThreshold}, Should spawn: {shouldSpawn}");
        }

        if (shouldSpawn)
        {
            SpawnFreezeBall();
        }
    }

    int CountBubblesOnScreen()
    {
        int count = 0;

        // Count regular bubbles
        Bubble[] bubbles = FindObjectsOfType<Bubble>();
        count += bubbles.Length;

        // Count black bubbles
        BlackBubble[] blackBubbles = FindObjectsOfType<BlackBubble>();
        count += blackBubbles.Length;

        return count;
    }

    bool ShouldSpawnFreezeBall()
    {
        // Check all spawn conditions
        return currentBubbleCount >= bubbleThreshold && // Enough bubbles on screen
               canSpawn && // Not in cooldown
               Time.time >= lastSpawnTime + cooldownTime && // Cooldown passed
               Random.value <= spawnChance && // Random chance
               freezeBallPrefab != null && // Prefab assigned
               !TimeFreezeBall.isTimeFrozen; // Not already frozen
    }

    void SpawnFreezeBall()
    {
        if (freezeBallPrefab == null)
        {
            Debug.LogError("TimeFreezeSpawner: No freeze ball prefab assigned!");
            return;
        }

        // Calculate spawn position
        Vector2 spawnPos = GetRandomSpawnPosition();

        // Create the freeze ball
        GameObject freezeBall = Instantiate(freezeBallPrefab, spawnPos, Quaternion.identity);

        // Play warning sound
        if (spawnWarningSound != null)
        {
            AudioSource.PlayClipAtPoint(spawnWarningSound, spawnPos);
        }

        // Update spawn tracking
        lastSpawnTime = Time.time;

        // Start cooldown
        StartCoroutine(SpawnCooldown());

        if (showDebugMessages)
        {
            Debug.Log($"❄️ Time Freeze Ball spawned! Bubbles on screen: {currentBubbleCount}");
        }
    }

    Vector2 GetRandomSpawnPosition()
    {
        if (leftSpawnPoint == null || rightSpawnPoint == null)
        {
            // Default spawn position if no spawn points assigned
            return new Vector2(Random.Range(-3f, 3f), 6f);
        }

        float randomX = Random.Range(leftSpawnPoint.position.x, rightSpawnPoint.position.x);
        return new Vector2(randomX, leftSpawnPoint.position.y);
    }

    IEnumerator SpawnCooldown()
    {
        canSpawn = false;

        if (showDebugMessages)
            Debug.Log($"⏰ Freeze ball cooldown started: {cooldownTime} seconds");

        yield return new WaitForSeconds(cooldownTime);

        canSpawn = true;

        if (showDebugMessages)
            Debug.Log("✅ Freeze ball cooldown ended - ready to spawn again");
    }

    // Public methods for external control
    public void ForceSpawnFreezeBall()
    {
        if (canSpawn)
        {
            SpawnFreezeBall();
        }
        else
        {
            Debug.Log("TimeFreezeSpawner: Cannot force spawn - in cooldown");
        }
    }

    public void SetBubbleThreshold(int newThreshold)
    {
        bubbleThreshold = Mathf.Max(1, newThreshold);
        if (showDebugMessages)
            Debug.Log($"TimeFreezeSpawner: Bubble threshold set to {bubbleThreshold}");
    }

    public void ResetCooldown()
    {
        canSpawn = true;
        lastSpawnTime = 0f;
        if (showDebugMessages)
            Debug.Log("TimeFreezeSpawner: Cooldown reset");
    }

    // Debug UI
    void OnGUI()
    {
        if (showDebugUI && Application.isPlaying)
        {
            GUILayout.BeginArea(new Rect(10, 200, 300, 150));
            GUILayout.Label($"=== TIME FREEZE SPAWNER ===");
            GUILayout.Label($"Bubbles: {currentBubbleCount}/{bubbleThreshold}");
            GUILayout.Label($"Can Spawn: {canSpawn}");
            GUILayout.Label($"Cooldown: {Mathf.Max(0, cooldownTime - (Time.time - lastSpawnTime)):F1}s");
            GUILayout.Label($"Time Frozen: {TimeFreezeBall.isTimeFrozen}");

            if (GUILayout.Button("Force Spawn Freeze Ball"))
            {
                ForceSpawnFreezeBall();
            }

            if (GUILayout.Button("Reset Cooldown"))
            {
                ResetCooldown();
            }

            GUILayout.EndArea();
        }
    }
}