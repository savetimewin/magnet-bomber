using UnityEngine;
using System.Collections;

public class Bomb : MonoBehaviour
{
    [Header("移动设置")]
    // Target max speed (units per second). Lower default for slower bombs.
    public float moveSpeed = 0.2f;
    [Tooltip("How quickly the bomb accelerates to its target speed (units/sec^2)")]
    public float acceleration = 1f;
    public float maxBounceForce = 5f;
    public float launchSpeed = 50f; // Speed at which the bomb is launched when shot
    private bool isStuckToPlayer = false;
    private Vector3 offsetFromPlayer;
    // If false the bomb will be spawned but won't start moving until activated
    [HideInInspector]
    public bool startActive = true;
    private bool isBeingPulled = false;
    
    public bool IsBeingPulled() => isBeingPulled;
    
    [Header("爆炸设置")]
    public float lifetime = 10f;
    public float explosionRadius = 2f;
    public float explosionDuration = 0.5f;
    public float explosionDamage = 25f; // 添加爆炸伤害属性
        
    private Transform player;
    private float timer;
    private float initialLifetime;
    private bool hasExploded = false;
    private Rigidbody2D rb;
    private bool isMovingToPlayer = true;
    private BombTimerUI timerUI;
    
    public float GetTimerProgress()
    {
        return timer / initialLifetime;
    }
    
    void Awake()
    {
        // Ensure required physics components exist immediately on spawn
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }

        rb.gravityScale = 0f;
        rb.drag = 0.5f; // Reduced default drag
        rb.angularDrag = 0.5f;

        CircleCollider2D collider = GetComponent<CircleCollider2D>();
        if (collider == null)
        {
            collider = gameObject.AddComponent<CircleCollider2D>();
        }
        collider.isTrigger = false;
        collider.radius = 0.5f; // Ensure the collider matches the visual size
        
        gameObject.tag = "Bomb";
        gameObject.layer = 6; // Set to layer 6 (which we'll use specifically for bombs)

        // ensure movement initial state follows startActive
        isMovingToPlayer = startActive;
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        timer = lifetime;
        initialLifetime = lifetime;
        
        // Create timer UI
        GameObject timerUIObj = new GameObject("BombTimerUI");
        timerUIObj.transform.SetParent(transform);
        timerUI = timerUIObj.AddComponent<BombTimerUI>();
        timerUI.Initialize(this);
    }

    // Public control for movement activation
    public void ActivateMovement()
    {
        isMovingToPlayer = true;
    }

    public void DeactivateMovement()
    {
        isMovingToPlayer = false;
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }
    }
    
    public void LaunchFromPlayer()
    {
        if (!isStuckToPlayer || hasExploded || player == null) return;
        
        Debug.Log("Launching bomb from player...");

        // Get the player script to update its state
        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
        {
            playerScript.SetHasBombInChamber(false);
            Debug.Log("Notified player that chamber is now empty");
        }
        else
        {
            Debug.LogError("Could not find Player script!");
        }
        
        // Detach from player
        transform.SetParent(null);
        isStuckToPlayer = false;
        
        // Re-enable physics
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.simulated = true;
            rb.drag = 0.1f; // Temporarily reduce drag for launch
            
            // Launch in the direction the player is facing
            Vector2 launchDirection = player.up;
            rb.AddForce(launchDirection * launchSpeed, ForceMode2D.Impulse);
        }
        
        // Don't immediately start tracking the player
        isMovingToPlayer = false;
        isBeingPulled = false;
        
        Debug.Log($"Bomb launched with velocity: {rb.velocity}");
    }

    public void PullTowardsPlayer(Vector3 playerPosition)
    {
        if (hasExploded || isStuckToPlayer) return;
        
        // Instead of pulling, just stick immediately
        StickToPlayer();
    }

    private void StickToPlayer()
    {
        if (isStuckToPlayer || player == null) return;
        
        Debug.Log("Attempting to stick bomb to player...");

        // Get the player script to update its state
        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
        {
            // Call the public method instead of using reflection
            playerScript.SetHasBombInChamber(true);
            Debug.Log("Notified player that bomb is in chamber");
        }
        else
        {
            Debug.LogError("Could not find Player script!");
            return; // Don't proceed if we can't find the player script
        }
        
        // Disable physics before changing parent
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.isKinematic = true;
            rb.simulated = false;
        }
        
        // Move the bomb to the chamber position using player's rotation
        transform.position = player.position + player.up * 0.75f;
        transform.rotation = player.rotation;
        
        // Make the bomb a child of the player
        transform.SetParent(player);
        
        // Update states after successful attachment
        isStuckToPlayer = true;
        isBeingPulled = false;
        isMovingToPlayer = false;
        
        Debug.Log($"Bomb stuck to player at position: {transform.position}");
    }

    void Update()
    {
        if (hasExploded) return;

        if (isStuckToPlayer && player != null)
        {
            // No need to manually update position/rotation since the bomb is now a child of the player
            if (!transform.IsChildOf(player))
            {
                Debug.LogWarning("Bomb is marked as stuck but not a child of player - re-sticking");
                StickToPlayer();
            }
        }
        else if (!isBeingPulled && player != null && isMovingToPlayer)
        {
            Vector2 direction = (player.position - transform.position).normalized;

            // Smoothly move toward the target velocity (direction * moveSpeed).
            // Using MoveTowards ensures a predictable max speed and controllable acceleration.
            Vector2 targetVel = direction * moveSpeed;
            rb.velocity = Vector2.MoveTowards(rb.velocity, targetVel, acceleration * Time.deltaTime);
        }
        
        if (rb.velocity.magnitude < 0.5f && !isStuckToPlayer)
        {
            isMovingToPlayer = true;
        }
        
        // Reset isBeingPulled when no longer being pulled (if not stuck)
        if (!Input.GetKey(KeyCode.S) && !Input.GetMouseButton(1) && !isStuckToPlayer)
        {
            isBeingPulled = false;
        }
        
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            Explode();
        }
    }
    
    void OnCollisionEnter2D(Collision2D collision)
    {
        // Check if we collided with another bomb
        if (collision.gameObject.CompareTag("Bomb"))
        {
            Bomb otherBomb = collision.gameObject.GetComponent<Bomb>();
            if (otherBomb != null && !otherBomb.HasExploded() && !hasExploded)
            {
                Debug.Log($"Bomb {gameObject.name} collided with bomb {collision.gameObject.name} - triggering explosion!");
                // Trigger explosion on this bomb (which will create chain reaction through explosion effect)
                TriggerExplosion();
                return; // Exit early since we're exploding
            }
        }
        
        if (collision.relativeVelocity.magnitude > 2f)
        {
            isMovingToPlayer = false;
            
            Vector2 bounceDirection = collision.contacts[0].normal * -1;
            rb.AddForce(bounceDirection * maxBounceForce, ForceMode2D.Impulse);
            
            Debug.Log($"炸弹碰撞反弹！碰撞对象: {collision.gameObject.name}");
        }
        
        Invoke("ResumeTracking", 0.5f);
    }
    
    void ResumeTracking()
    {
        isMovingToPlayer = true;
    }
    
    public void TriggerExplosion()
    {
        if (!hasExploded)
        {
            Explode();
        }
    }

    public bool HasExploded()
    {
        return hasExploded;
    }
    
    void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        
        Debug.Log($"炸弹 {gameObject.name} 爆炸！位置: {transform.position}");
        
        // If this bomb was stuck to the player, notify the player that the chamber is now empty
        if (isStuckToPlayer && player != null)
        {
            Player playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                playerScript.SetHasBombInChamber(false);
                Debug.Log("Bomb exploded while in chamber - notified player that chamber is now empty");
            }
        }
        
        rb.velocity = Vector2.zero;
        
        CheckPlayerDamage();
        CreateExplosionEffect();
        
        // 在销毁Bomb之前，先清理TimerUI
        if (timerUI != null)
        {
            Destroy(timerUI.gameObject);
        }
        Destroy(gameObject);
    }
    
    void CreateExplosionEffect()
    {
        GameObject explosion = new GameObject($"Explosion_{gameObject.name}");
        explosion.transform.position = transform.position;
        explosion.transform.localScale = Vector3.one * explosionRadius;
        
        SpriteRenderer sr = explosion.AddComponent<SpriteRenderer>();
        sr.sprite = GetComponent<SpriteRenderer>().sprite;
        sr.color = new Color(1f, 0.5f, 0f, 0.8f);
        sr.sortingOrder = 10;
        
        ExplosionEffect explosionScript = explosion.AddComponent<ExplosionEffect>();
        explosionScript.Initialize(explosionRadius, explosionDuration);
        
        Debug.Log($"创建爆炸效果 {explosion.name}，半径: {explosionRadius}，持续时间: {explosionDuration}");
    }
    
    void CheckPlayerDamage()
    {
        // 先检查爆炸位置和半径
        Vector2 explosionCenter = transform.position;
        Debug.Log($"检查爆炸伤害 - 中心位置: {explosionCenter}, 半径: {explosionRadius}");
        
        Collider2D[] colliders = Physics2D.OverlapCircleAll(explosionCenter, explosionRadius);
        Debug.Log($"爆炸范围内找到 {colliders.Length} 个碰撞体");
        
        foreach (Collider2D col in colliders)
        {
            Debug.Log($"检测到碰撞体: {col.name}, Tag: {col.tag}");
            
            if (col.CompareTag("Player"))
            {
                // 计算玩家到爆炸中心的距离
                float distance = Vector2.Distance(col.transform.position, explosionCenter);
                Debug.Log($"玩家位置: {col.transform.position}, 距离爆炸中心: {distance}");
                
                Player playerScript = col.GetComponent<Player>();
                if (playerScript != null)
                {
                    // 使用Bomb定义的爆炸伤害值
                    playerScript.TakeDamage(explosionDamage);
                    Debug.Log($"玩家在爆炸范围内受到 {explosionDamage} 点伤害！");
                }
                else
                {
                    Debug.LogError("找到Player GameObject但没有Player脚本组件！");
                }
            }
        }
    }
}