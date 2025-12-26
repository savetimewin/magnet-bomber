using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Start Menu UI")]
    [SerializeField] private GameObject startPanel;     // StartPanel (在Canvas下的Panel)
    [SerializeField] private Button playButton;         // Play Button
    
    [Header("Game UI")]
    [SerializeField] private GameObject gameUIPanel;    // GameUIPanel (可选，或直接用TimerText)
    [SerializeField] private TextMeshProUGUI timerText; // TimerText object
    
    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public Button restartButton;
    
    [Header("Cursor")]
    [SerializeField] private Texture2D cursorTexture;   // Player PNG (32x32 or 64x64)
    [SerializeField] private Vector2 cursorHotspot = Vector2.zero;

    [Header("Enable on Play")]
    [SerializeField] private MonoBehaviour[] systemsToEnable; // Player, MagnetAbility, BombSpawner, etc.
    
    private Player player;
    private bool gameRunning;
    private float timer;
    
    void Start()
    {
        // Find player reference
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.GetComponent<Player>();
            Debug.Log($"UIManager找到Player: {player.name}");
        }
        else
        {
            Debug.LogError("UIManager: 没有找到标签为'Player'的GameObject!");
        }
        
        // Setup UI buttons
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayPressed);
            Debug.Log("Play Button事件已绑定");
        }
        
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartGame);
            Debug.Log("Restart Button事件已绑定");
        }
        
        // Initialize game state - 确保游戏开始前所有系统都是禁用的
        ResetGameState();
        
        // 暂停游戏时间，直到按下Play
        Time.timeScale = 1f; // 保持时间正常，但禁用游戏逻辑
        
        Debug.Log("UIManager初始化完成");
    }
    
    void Update()
    {
        if (!gameRunning) return;

        timer += Time.deltaTime;
        if (timerText)
        {
            int m = Mathf.FloorToInt(timer / 60f);
            float s = timer % 60f;
            timerText.text = $"{m:00}:{s:00.0}";
        }
    }
    
    // Call this from Play Button → OnClick
    public void OnPlayPressed()
    {
        Debug.Log("OnPlayPressed被调用");
        
        gameRunning = true;
        timer = 0f;

        // 隐藏开始菜单
        if (startPanel) startPanel.SetActive(false);
        
        // 显示游戏UI
        if (gameUIPanel) gameUIPanel.SetActive(true);
        if (timerText) timerText.gameObject.SetActive(true);

        // 启用所有游戏系统
        foreach (var s in systemsToEnable)
        {
            if (s != null) 
            {
                s.enabled = true;
                Debug.Log($"启用系统: {s.GetType().Name}");
            }
        }

        // 设置自定义鼠标光标
        if (cursorTexture)
        {
            if (cursorHotspot == Vector2.zero)
                cursorHotspot = new Vector2(cursorTexture.width / 2f, cursorTexture.height / 2f);

            Cursor.SetCursor(cursorTexture, cursorHotspot, CursorMode.Auto);
        }
        
        Debug.Log("游戏开始");
    }
    
    public void ShowGameOver()
    {
        Debug.Log("显示Game Over界面");
        gameRunning = false;
        
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            Time.timeScale = 0f; // Pause the game
        }
        
        // Hide game UI
        if (gameUIPanel) gameUIPanel.SetActive(false);
        if (timerText) timerText.gameObject.SetActive(false);
    }
    
    void RestartGame()
    {
        Debug.Log("重启游戏");
        Time.timeScale = 1f; // Resume time
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    private void ResetGameState()
    {
        // 显示开始菜单
        if (startPanel) startPanel.SetActive(true);
        
        // 隐藏游戏UI
        if (gameUIPanel) gameUIPanel.SetActive(false);
        if (timerText) timerText.gameObject.SetActive(false);
        if (gameOverPanel) gameOverPanel.SetActive(false);

        // 禁用所有游戏系统
        foreach (var s in systemsToEnable)
        {
            if (s != null) 
            {
                s.enabled = false;
                Debug.Log($"禁用系统: {s.GetType().Name}");
            }
        }

        gameRunning = false;
        timer = 0f;

        if (timerText)
            timerText.text = "00:00.0";
            
        // Reset cursor to default
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}