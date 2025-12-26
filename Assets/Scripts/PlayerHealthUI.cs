using UnityEngine;

public class PlayerHealthUI : MonoBehaviour
{
    private Player parentPlayer;
    private LineRenderer backgroundLine;
    private LineRenderer fillLine;
    private GameObject uiContainer;
    private float barWidth = 1.5f;
    private float barHeight = 0.2f;
    
    public void Initialize(Player player)
    {
        parentPlayer = player;
        
        // 创建UI容器作为player的子对象，这样会自动跟随移动和旋转
        uiContainer = new GameObject($"HealthUI_{player.name}");
        uiContainer.transform.SetParent(player.transform);
        uiContainer.transform.localPosition = Vector3.down * 0.8f; // 在玩家下方0.6单位
        
        // Create background line
        GameObject bgObj = new GameObject("HealthBackground");
        bgObj.transform.SetParent(uiContainer.transform);
        bgObj.transform.localPosition = Vector3.zero;
        
        backgroundLine = bgObj.AddComponent<LineRenderer>();
        backgroundLine.material = new Material(Shader.Find("Sprites/Default"));
        backgroundLine.material.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        backgroundLine.startWidth = barHeight;
        backgroundLine.endWidth = barHeight;
        backgroundLine.positionCount = 2;
        backgroundLine.useWorldSpace = false; // 使用本地空间
        backgroundLine.sortingOrder = 10;
        
        // Create fill line
        GameObject fillObj = new GameObject("HealthFill");
        fillObj.transform.SetParent(uiContainer.transform);
        fillObj.transform.localPosition = Vector3.zero;
        
        fillLine = fillObj.AddComponent<LineRenderer>();
        fillLine.material = new Material(Shader.Find("Sprites/Default"));
        fillLine.material.color = Color.green;
        fillLine.startWidth = barHeight;
        fillLine.endWidth = barHeight;
        fillLine.positionCount = 2;
        fillLine.useWorldSpace = false; // 使用本地空间
        fillLine.sortingOrder = 11;
        
        UpdateHealthBar(1.0f);
        
        Debug.Log($"PlayerHealthUI initialized for player: {player.name}");
    }
    
    void Update()
    {
        // 检查玩家是否还存在
        if (parentPlayer == null)
        {
            CleanupUI();
            return;
        }
        
        // 由于现在使用父子关系，UI会自动跟随玩家移动和旋转
        if (fillLine != null)
        {
            float healthProgress = parentPlayer.CurrentHealth / parentPlayer.maxHealth;
            UpdateHealthBar(healthProgress);
        }
    }
    
    void UpdateHealthBar(float progress)
    {
        if (backgroundLine != null && fillLine != null)
        {
            // 背景条在本地空间中的位置
            backgroundLine.SetPosition(0, Vector3.left * (barWidth / 2));
            backgroundLine.SetPosition(1, Vector3.right * (barWidth / 2));
            
            // Change color based on health percentage
            Color color = Color.Lerp(Color.red, Color.green, progress);
            fillLine.material.color = color;
            
            // 填充条在本地空间中的位置
            float fillWidth = barWidth * progress;
            fillLine.SetPosition(0, Vector3.left * (barWidth / 2));
            fillLine.SetPosition(1, Vector3.left * (barWidth / 2) + Vector3.right * fillWidth);
        }
    }
    
    // 清理UI资源
    void CleanupUI()
    {
        if (uiContainer != null)
        {
            Destroy(uiContainer);
            uiContainer = null;
        }
        
        // 销毁这个组件所在的GameObject
        Destroy(gameObject);
    }
    
    // 当这个GameObject被销毁时，确保清理UI容器
    void OnDestroy()
    {
        if (uiContainer != null)
        {
            Destroy(uiContainer);
        }
        
        // 清理材质，避免内存泄漏
        if (backgroundLine != null && backgroundLine.material != null)
        {
            Destroy(backgroundLine.material);
        }
        if (fillLine != null && fillLine.material != null)
        {
            Destroy(fillLine.material);
        }
    }
}