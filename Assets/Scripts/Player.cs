using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f; // Units per second
    public float rotationSpeed = 180f; // degrees per second for A/D rotation
    
    [Header("Bounds")]
    public float boundaryPadding = 1f; // How far from screen edges to clamp position
    
    [Header("Cursor")]
    public bool hideCursor = true;
    public CursorLockMode cursorLockMode = CursorLockMode.Confined;
    
    [Header("Health")]
    public float maxHealth = 100f;
    
    [Header("Aim Line")]
    public Color aimLineColor = Color.red;
    public float aimLineWidth = 0.005f; // Very thin line
    public float aimLineBrightness = 0.1f; // Subtle visibility
    private LineRenderer aimLine;
    private LineRenderer chamberIndicator; // Visual indicator for bomb chamber
    private LayerMask raycastMask;
    
    // Internal state
    private Vector2 screenBounds;
    private bool previousCursorVisible;
    private CursorLockMode previousLockState;
    private float currentHealth;
    private UIManager uiManager;
    private PlayerHealthUI healthUI; // 添加跟随血量条UI
    private Camera mainCam;
    private Bomb currentTargetBomb;
    private bool hasBombInChamber = false;
    
    public float CurrentHealth => currentHealth;
    
    void SetupComponents()
    {
        // Setup aim line
        aimLine = gameObject.AddComponent<LineRenderer>();
        Material lineMaterial = new Material(Shader.Find("Sprites/Default"));
        aimLine.material = lineMaterial;
        
        // Initial settings
        aimLine.startWidth = aimLineWidth;
        aimLine.endWidth = aimLineWidth;
        Color lineColor = aimLineColor;
        lineColor.a = aimLineBrightness;
        aimLine.startColor = lineColor;
        aimLine.endColor = lineColor;
        
        aimLine.positionCount = 2;
        aimLine.useWorldSpace = true;
        aimLine.sortingOrder = 2;

        // Setup chamber indicator
        GameObject chamberObj = new GameObject("ChamberIndicator");
        chamberObj.transform.SetParent(transform);
        chamberIndicator = chamberObj.AddComponent<LineRenderer>();
        chamberIndicator.material = lineMaterial;
        
        // Make chamber indicator a small horizontal line
        chamberIndicator.startWidth = aimLineWidth * 2;
        chamberIndicator.endWidth = aimLineWidth * 2;
        Color chamberColor = Color.yellow;
        chamberColor.a = 0.3f;
        chamberIndicator.startColor = chamberColor;
        chamberIndicator.endColor = chamberColor;
        
        chamberIndicator.positionCount = 2;
        chamberIndicator.useWorldSpace = true;
        chamberIndicator.sortingOrder = 1;

        // Set initial chamber indicator position
        Vector3 chamberPos = transform.position + Vector3.up * 0.75f;
        chamberIndicator.SetPosition(0, chamberPos + Vector3.left * 0.2f);
        chamberIndicator.SetPosition(1, chamberPos + Vector3.right * 0.2f);
        
        // Set up raycast mask for layer 6 (1 << 6 creates a mask for layer 6)
        raycastMask = 1 << 6; // Use layer 6 specifically for bombs
        
        // Find UI Manager
        uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            Debug.Log("Player找到UIManager");
        }
        else
        {
            Debug.LogError("Player没有找到UIManager!");
        }
    }

    void Start()
    {
        // Initialize health
        currentHealth = maxHealth;
        Debug.Log($"Player初始化 - 血量: {currentHealth}/{maxHealth}");

        SetupComponents();
        SetupCamera();
        SetupCursor();
        
        // Set initial position to mouse position
        Vector2 mousePos = GetMouseWorldPosition();
        transform.position = new Vector3(mousePos.x, mousePos.y, transform.position.z);
        
        // Create health UI
        CreateHealthUI();
    }
    
    void CreateHealthUI()
    {
        GameObject healthUIObj = new GameObject("PlayerHealthUI");
        healthUIObj.transform.SetParent(transform);
        healthUI = healthUIObj.AddComponent<PlayerHealthUI>();
        healthUI.Initialize(this);
    }

    void OnDisable()
    {
        RestoreCursor();
    }

    void OnApplicationQuit()
    {
        RestoreCursor();
    }

    void RestoreCursor()
    {
        if (hideCursor)
        {
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousLockState;
        }
    }

    void SetupCamera()
    {
        mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogError("No main camera found!");
            return;
        }

        // Calculate screen bounds in world space
        screenBounds = new Vector2(
            mainCam.orthographicSize * mainCam.aspect,
            mainCam.orthographicSize
        );
    }

    void SetupCursor()
    {
        if (hideCursor)
        {
            previousCursorVisible = Cursor.visible;
            previousLockState = Cursor.lockState;
            Cursor.visible = false;
            Cursor.lockState = cursorLockMode;
        }
    }

    Vector2 GetMouseWorldPosition()
    {
        if (mainCam == null) return Vector2.zero;
        
        Vector3 mousePos = Input.mousePosition;
        float zDistance = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, zDistance));
        return ClampToBounds(worldPos);
    }

    Vector2 ClampToBounds(Vector3 position)
    {
        return new Vector2(
            Mathf.Clamp(position.x, -screenBounds.x + boundaryPadding, screenBounds.x - boundaryPadding),
            Mathf.Clamp(position.y, -screenBounds.y + boundaryPadding, screenBounds.y - boundaryPadding)
        );
    }

    void Update()
    {
        if (mainCam == null) return;

        // Check for launch input (W key or left click)
        if (Input.GetKey(KeyCode.W) || Input.GetMouseButton(0))
        {
            LaunchStuckBombs();
        }

        UpdateAimLine();
        
        // Move player towards mouse position at a fixed speed
        Vector2 targetPos = GetMouseWorldPosition();
        Vector2 currentPos = transform.position;
        
        // Calculate direction and distance to target
        Vector2 moveDirection = targetPos - currentPos;
        float distanceToTarget = moveDirection.magnitude;
        
        if (distanceToTarget > 0.01f) // Only move if we're not already very close
        {
            // Calculate how far we can move this frame
            float moveAmount = moveSpeed * Time.deltaTime;
            
            // If we're closer than our move amount, just move to the target
            if (distanceToTarget <= moveAmount)
            {
                transform.position = new Vector3(targetPos.x, targetPos.y, transform.position.z);
            }
            else
            {
                // Move in the direction of the mouse at our fixed speed
                moveDirection.Normalize();
                Vector2 newPos = currentPos + (moveDirection * moveAmount);
                transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);
            }
        }

        // Rotate with A/D keys
        float rotation = 0f;
        if (Input.GetKey(KeyCode.A)) rotation = rotationSpeed;
        if (Input.GetKey(KeyCode.D)) rotation = -rotationSpeed;
        
        if (rotation != 0f)
        {
            transform.Rotate(0f, 0f, rotation * Time.deltaTime);
        }

        // Update chamber indicator position
        if (chamberIndicator != null)
        {
            // Calculate chamber position using player's up direction
            Vector3 chamberPos = transform.position + transform.up * 0.75f;
            
            // Calculate the left and right points using player's rotation
            Vector3 right = transform.right * 0.2f;
            chamberIndicator.SetPosition(0, chamberPos - right); // Left point
            chamberIndicator.SetPosition(1, chamberPos + right); // Right point
        }
    }

    public void SetHasBombInChamber(bool value)
    {
        hasBombInChamber = value;
        Debug.Log($"Chamber state changed: {(value ? "Bomb loaded" : "Chamber empty")}");
    }

    public void TakeDamage(float damage)
    {
        float previousHealth = currentHealth;
        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);
        
        Debug.Log($"=== 玩家受到伤害 ===");
        Debug.Log($"伤害值: {damage}");
        Debug.Log($"之前血量: {previousHealth}");
        Debug.Log($"当前血量: {currentHealth}");
        Debug.Log($"最大血量: {maxHealth}");
        Debug.Log($"血量百分比: {currentHealth/maxHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    void Die()
    {
        Debug.Log("Player died!");
        if (uiManager != null)
        {
            uiManager.ShowGameOver();
        }
        
        // 在死亡时清理血量条UI
        if (healthUI != null)
        {
            Destroy(healthUI.gameObject);
        }
        
        // Disable player movement
        enabled = false;
    }

    void LaunchStuckBombs()
    {
        if (!hasBombInChamber) return;
        
        // Launch the single bomb in the chamber
        Bomb[] stuckBombs = GetComponentsInChildren<Bomb>();
        if (stuckBombs.Length > 0)
        {
            stuckBombs[0].LaunchFromPlayer();
            hasBombInChamber = false;
        }
    }

    void UpdateAimLine()
    {
        if (aimLine == null) return;

        // Update line properties only if they've changed
        if (aimLine.startWidth != aimLineWidth)
        {
            aimLine.startWidth = aimLineWidth;
            aimLine.endWidth = aimLineWidth;
        }
        
        Color targetColor = aimLineColor;
        targetColor.a = aimLineBrightness;
        if (aimLine.startColor != targetColor)
        {
            aimLine.startColor = targetColor;
            aimLine.endColor = targetColor;
        }

        // Calculate forward direction based on player's rotation
        Vector2 direction = transform.up; // Since player's up is forward in 2D
        
        // Calculate start point (player position)
        Vector3 startPoint = transform.position;
        
        // Calculate max distance to check
        float maxDistance = Mathf.Max(screenBounds.x, screenBounds.y) * 2;
        
        // Cast a ray to detect bombs
        RaycastHit2D hit = Physics2D.Raycast(startPoint, direction, maxDistance, raycastMask);
        
        // Draw debug ray in Scene view to help visualize the raycast
        Debug.DrawRay(startPoint, direction * maxDistance, Color.yellow);
        
        Vector3 endPoint;
        bool foundBomb = false;

        if (hit.collider != null)
        {
            // If we hit something, verify it's a bomb
            if (hit.collider.CompareTag("Bomb"))
            {
                foundBomb = true;
                // If we hit a bomb, end the line exactly at the hit point
                endPoint = hit.point;
                
                Bomb detectedBomb = hit.collider.GetComponent<Bomb>();
                
                // Only update current target if we hit a different bomb
                if (currentTargetBomb != detectedBomb)
                {
                    currentTargetBomb = detectedBomb;
                }
                
                // Only allow pulling if we don't already have a bomb in the chamber
                if (!hasBombInChamber && (Input.GetKeyDown(KeyCode.S) || Input.GetMouseButtonDown(1)) && 
                    currentTargetBomb != null)
                {
                    currentTargetBomb.PullTowardsPlayer(transform.position);
                }
            }
            else
            {
                // Hit something that's not a bomb
                endPoint = startPoint + (Vector3)(direction * maxDistance);
            }
        }
        else
        {
            // If we didn't hit anything, extend to max distance
            endPoint = startPoint + (Vector3)(direction * maxDistance);
        }

        // Only reset current target if we didn't hit any bomb
        if (!foundBomb)
        {
            currentTargetBomb = null;
        }
        
        // Set line points
        aimLine.positionCount = 2;
        aimLine.SetPosition(0, startPoint);
        aimLine.SetPosition(1, endPoint);
    }
    
    // 当Player被销毁时，确保清理血量条UI
    void OnDestroy()
    {
        if (healthUI != null)
        {
            Destroy(healthUI.gameObject);
        }
    }
}