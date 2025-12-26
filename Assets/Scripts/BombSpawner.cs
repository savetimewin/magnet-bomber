using UnityEngine;

public class BombSpawner : MonoBehaviour
{
    public GameObject bombPrefab; // 拖入炸弹预制体
    public float spawnRate = 3f; // 每3秒生成一个
    public int maxBombs = 5; // 最多同时存在的炸弹数量
    [Header("Spawn Overrides")]
    [Tooltip("Multiply the bomb's moveSpeed by this value when spawned (e.g. 0.25 = quarter speed)")]
    public float bombSpeedMultiplier = 0.25f;
    [Header("Wave Patterns")]
    [Tooltip("When true, spawner will use timed wave patterns instead of continuous random spawns")]
    public bool useWavePatterns = true;
    [Tooltip("Seconds between waves when using wave patterns")]
    public float waveInterval = 20f;
    [Tooltip("Seconds to wait AFTER the previous wave began moving before activating the next pre-spawned wave")]
    public float activationDelay = 10f;
    [Tooltip("Maximum wave number to automatically increase to (useful to cap growth)")]
    public int maxWaveNumber = 10;
    
    private Camera mainCamera;
    private float timer;
    
    void Start()
    {
        mainCamera = Camera.main;
        // Detect multiple spawners to avoid duplicate wave runs
        var spawners = FindObjectsOfType<BombSpawner>();
        Debug.Log($"[BombSpawner] [{gameObject.name}] Found {spawners.Length} BombSpawner instances in scene");
        
        if (spawners.Length > 1)
        {
            // Disable all spawners except the first one
            for (int i = 0; i < spawners.Length; i++)
            {
                if (spawners[i] != this) continue;
                
                if (i != 0) // Not the first spawner
                {
                    Debug.LogWarning($"[BombSpawner] [{gameObject.name}] This is spawner #{i+1}, disabling to avoid duplicates");
                    useWavePatterns = false;
                    enabled = false; // Fully disable this component
                    return;
                }
            }
        }

        if (useWavePatterns)
        {
            Debug.Log($"[BombSpawner] [{gameObject.name}] Starting wave patterns");
            StartCoroutine(WaveRoutine());
        }
    }
    
    void Update()
    {
        timer += Time.deltaTime;
        
        // If wave patterns are enabled the routine handles spawning
        if (useWavePatterns) return;

        if (timer >= spawnRate)
        {
            // Spawn bombs without limit
            SpawnBomb();
            timer = 0f;
        }
    }
    
    void SpawnBomb()
    {
        Vector2 spawnPosition = GetRandomEdgePosition();
        SpawnBombAt(spawnPosition);
    }

    // Spawn a bomb at a specified world position (z=0) and apply overrides
    void SpawnBombAt(Vector2 spawnPosition)
    {
        // Instantiate at z = 0 to ensure visible on the camera plane
        GameObject clone = Instantiate(bombPrefab, new Vector3(spawnPosition.x, spawnPosition.y, 0f), Quaternion.identity);

    Debug.Log($"[BombSpawner] SpawnBombAt: spawning at {spawnPosition} (prefab={bombPrefab?.name})");
    // Ensure the spawned bomb's sprite(s) render above default by setting sortingOrder = 1
        SpriteRenderer[] srs = clone.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in srs)
        {
            sr.sortingOrder = 1;
        }

        // Apply speed multiplier if the bomb has a Bomb script
        var bombScript = clone.GetComponent<Bomb>();
        if (bombScript != null)
        {
            // Apply multiplier and ensure we don't set moveSpeed to zero or negative
            bombScript.moveSpeed = Mathf.Max(0.01f, bombScript.moveSpeed * bombSpeedMultiplier);
        }
    }

    System.Collections.IEnumerator WaveRoutine()
    {
        Debug.Log($"[BombSpawner] [{gameObject.name}] Starting Wave System");
        int currentWave = 0; // Start at wave 0
        
        if (mainCamera == null) mainCamera = Camera.main;
        
        while (true)
        {
            currentWave++; // Increment to next wave number
            int bombsToSpawn = currentWave; // Each wave gets bombs equal to wave number (no cap)
            
            Debug.Log($"[BombSpawner] [{gameObject.name}] Wave {currentWave}: Spawning {bombsToSpawn} bomb(s)");
            
            // Pre-spawn the bombs for this wave
            GameObject[] waveBombs = new GameObject[bombsToSpawn];
            for (int i = 0; i < bombsToSpawn; i++)
            {
                Vector2 spawnPos = GetRandomEdgePosition();
                waveBombs[i] = SpawnInactiveBombAt(spawnPos);
                Debug.Log($"[BombSpawner] [{gameObject.name}] Wave {currentWave}: Spawned bomb {i + 1}/{bombsToSpawn} at {spawnPos}");
            }
            
            // Activate all bombs in this wave
            foreach (GameObject bomb in waveBombs)
            {
                if (bomb != null)
                {
                    var bombScript = bomb.GetComponent<Bomb>();
                    if (bombScript != null)
                    {
                        bombScript.ActivateMovement();
                    }
                }
            }
            
            Debug.Log($"[BombSpawner] [{gameObject.name}] Wave {currentWave}: All {bombsToSpawn} bombs activated");
            
            // Wait before next wave
            yield return new WaitForSeconds(activationDelay);
            // This section has been replaced by the new wave system above
            yield return null; // Placeholder to keep coroutine valid during editing
        }
    }

    // Spawn a bomb prefab but keep it inactive (movement disabled) until activated
    GameObject SpawnInactiveBombAt(Vector2 spawnPosition)
    {
        GameObject clone = Instantiate(bombPrefab, new Vector3(spawnPosition.x, spawnPosition.y, 0f), Quaternion.identity);
        Debug.Log($"[BombSpawner] SpawnInactiveBombAt: instantiated at {spawnPosition} (prefab={bombPrefab?.name})");

        // Make sure renderers are visible
        SpriteRenderer[] srs = clone.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in srs)
        {
            sr.sortingOrder = 1;
        }

        // Set bomb to start inactive
        var bombScript = clone.GetComponent<Bomb>();
        if (bombScript != null)
        {
            bombScript.startActive = false;
            // apply speed multiplier even while inactive
            bombScript.moveSpeed = Mathf.Max(0.01f, bombScript.moveSpeed * bombSpeedMultiplier);
        }

        return clone;
    }

    // Spawn a wave of bombs arranged in a geometric pattern
    void SpawnWavePattern(int count)
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        // radius just outside the view
        float screenHeight = mainCamera.orthographicSize;
        float screenWidth = screenHeight * mainCamera.aspect;
        float radius = Mathf.Max(screenHeight, screenWidth) + 1f;

        // For small counts <=4 use cardinal directions (start at north)
        for (int i = 0; i < count; i++)
        {
            float angleDeg;
            if (count == 1)
            {
                angleDeg = 90f; // north
            }
            else if (count == 2)
            {
                // east and west
                float[] two = new float[] { 0f, 180f };
                angleDeg = two[i % 2];
            }
            else if (count == 3)
            {
                // north, east, west
                float[] three = new float[] { 90f, 0f, 180f };
                angleDeg = three[i % 3];
            }
            else if (count == 4)
            {
                float[] four = new float[] { 90f, 0f, 270f, 180f };
                angleDeg = four[i % 4];
            }
            else
            {
                angleDeg = 90f + (360f * i / count);
            }

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 spawnPos = new Vector2(mainCamera.transform.position.x, mainCamera.transform.position.y) + dir * radius;

            SpawnBombAt(spawnPos);
        }
    }
    
    Vector2 GetRandomEdgePosition()
    {
        // 获取屏幕边界
        float screenHeight = mainCamera.orthographicSize;
        float screenWidth = screenHeight * mainCamera.aspect;
        
        // 随机选择哪个边缘 (0=上, 1=下, 2=左, 3=右)
        int edge = Random.Range(0, 4);
        
        Vector2 position = Vector2.zero;
        
        switch (edge)
        {
            case 0: // 上边
                position = new Vector2(Random.Range(-screenWidth, screenWidth), screenHeight + 1);
                break;
            case 1: // 下边
                position = new Vector2(Random.Range(-screenWidth, screenWidth), -screenHeight - 1);
                break;
            case 2: // 左边
                position = new Vector2(-screenWidth - 1, Random.Range(-screenHeight, screenHeight));
                break;
            case 3: // 右边
                position = new Vector2(screenWidth + 1, Random.Range(-screenHeight, screenHeight));
                break;
        }
        
        return position;
    }
}