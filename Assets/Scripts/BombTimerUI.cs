using UnityEngine;

public class BombTimerUI : MonoBehaviour
{
    private Bomb parentBomb;
    private LineRenderer backgroundLine;
    private LineRenderer fillLine;
    private GameObject uiContainer; // 保存UI容器的引用
    private float barWidth = 1.2f;
    private float barHeight = 0.15f;
    
    public void Initialize(Bomb bomb)
    {
        parentBomb = bomb;
        
        // 设置这个GameObject的位置为bomb上方
        transform.position = bomb.transform.position + Vector3.up * 0.8f;
        
        // 创建一个单独的UI容器，不作为bomb的子对象，避免物理影响
        uiContainer = new GameObject($"TimerUI_{bomb.name}");
        uiContainer.transform.position = transform.position;
        
        // Create background line
        GameObject bgObj = new GameObject("TimerBackground");
        bgObj.transform.SetParent(uiContainer.transform);
        bgObj.transform.localPosition = Vector3.zero;
        
        backgroundLine = bgObj.AddComponent<LineRenderer>();
        backgroundLine.material = new Material(Shader.Find("Sprites/Default"));
        backgroundLine.material.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        backgroundLine.startWidth = barHeight;
        backgroundLine.endWidth = barHeight;
        backgroundLine.positionCount = 2;
        backgroundLine.useWorldSpace = true; // 使用世界坐标
        backgroundLine.sortingOrder = 10;
        
        // Create fill line
        GameObject fillObj = new GameObject("TimerFill");
        fillObj.transform.SetParent(uiContainer.transform);
        fillObj.transform.localPosition = Vector3.zero;
        
        fillLine = fillObj.AddComponent<LineRenderer>();
        fillLine.material = new Material(Shader.Find("Sprites/Default"));
        fillLine.material.color = Color.green;
        fillLine.startWidth = barHeight;
        fillLine.endWidth = barHeight;
        fillLine.positionCount = 2;
        fillLine.useWorldSpace = true; // 使用世界坐标
        fillLine.sortingOrder = 11;
        
        UpdateTimerBar(1.0f);
        
        Debug.Log($"BombTimerUI initialized for bomb: {bomb.name}");
    }
    
    void Update()
    {
        // 检查炸弹是否还存在
        if (parentBomb == null)
        {
            // 炸弹已经被销毁，清理UI
            CleanupUI();
            return;
        }
        
        if (fillLine != null)
        {
            float progress = parentBomb.GetTimerProgress();
            UpdateTimerBar(progress);
            
            // 更新UI位置跟随bomb
            Vector3 bombPos = parentBomb.transform.position;
            Vector3 uiPos = bombPos + Vector3.up * 0.8f;
            
            // 更新背景和填充条的世界坐标位置
            backgroundLine.SetPosition(0, uiPos + Vector3.left * barWidth/2);
            backgroundLine.SetPosition(1, uiPos + Vector3.right * barWidth/2);
            
            // Change color based on remaining time
            Color color = Color.Lerp(Color.red, Color.green, progress);
            fillLine.material.color = color;
            
            // 更新填充条位置
            float fillWidth = barWidth * progress;
            fillLine.SetPosition(0, uiPos + Vector3.left * barWidth/2);
            fillLine.SetPosition(1, uiPos + Vector3.left * barWidth/2 + Vector3.right * fillWidth);
        }
    }
    
    void UpdateTimerBar(float progress)
    {
        // 这个方法现在在Update中处理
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