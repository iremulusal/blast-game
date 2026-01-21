using UnityEngine;
using System.Runtime.CompilerServices;

public class DebugManager : MonoBehaviour
{
    [Header("Debug Ayarları")]
    public bool enableDebug = true;
    public bool showDebugPanel = true;
    
    [Header("Power-Up Yerleştirme")]
    public PowerUpType selectedPowerUpType = PowerUpType.RocketH;
    public int selectedColorIndex = 0;
    
    [Header("Referanslar")]
    public BoardManager boardManager;
    public GameConfig gameConfig;
    
    // Cached
    private Camera mainCamera;
    private float cellSize;
    private float startX;
    private float startY;
    
    // GUI
    private GUIStyle boxStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private bool stylesInitialized = false;
    
    private readonly string[] powerUpNames = { "None", "RocketH", "RocketV", "Bomb", "Disco" };
    private readonly string[] colorNames = { "Blue", "Green", "Pink", "Purple", "Red", "Yellow" };
    
    private void Start()
    {
        mainCamera = Camera.main;
        
        if (gameConfig == null)
            gameConfig = GameConfig.Instance;
        
        if (gameConfig != null)
        {
            cellSize = gameConfig.blockSize + gameConfig.blockSpacing;
            float totalWidth = gameConfig.columns * cellSize - gameConfig.blockSpacing;
            float totalHeight = gameConfig.rows * cellSize - gameConfig.blockSpacing;
            startX = -totalWidth / 2f + gameConfig.blockSize / 2f;
            startY = -totalHeight / 2f + gameConfig.blockSize / 2f;
        }
        
        if (boardManager == null)
            boardManager = FindObjectOfType<BoardManager>();
    }
    
    private void Update()
    {
        if (!enableDebug) return;
        
        HandleKeyboardInput();
        HandleMouseInput();
    }
    
    private void HandleKeyboardInput()
    {
        // F1: Panel toggle
        if (Input.GetKeyDown(KeyCode.F1))
            showDebugPanel = !showDebugPanel;
        
        // 1-4: Power-up seçimi
        if (Input.GetKeyDown(KeyCode.Alpha1))
            selectedPowerUpType = PowerUpType.RocketH;
        if (Input.GetKeyDown(KeyCode.Alpha2))
            selectedPowerUpType = PowerUpType.RocketV;
        if (Input.GetKeyDown(KeyCode.Alpha3))
            selectedPowerUpType = PowerUpType.Bomb;
        if (Input.GetKeyDown(KeyCode.Alpha4))
            selectedPowerUpType = PowerUpType.Disco;
        
        if (Input.GetKeyDown(KeyCode.R))
            selectedColorIndex = Random.Range(0, 6);
        
        if (Input.GetKeyDown(KeyCode.C))
            selectedColorIndex = (selectedColorIndex + 1) % 6;
    }
    
    private void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(1))
        {
            Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            int col = Mathf.RoundToInt((mousePos.x - startX) / cellSize);
            int row = Mathf.RoundToInt((mousePos.y - startY) / cellSize);
            
            if (row >= 0 && row < gameConfig.rows && col >= 0 && col < gameConfig.columns)
            {
                PlacePowerUp(row, col, selectedPowerUpType, selectedColorIndex);
            }
        }
    }

    public void PlacePowerUp(int row, int col, PowerUpType type, int colorIndex)
    {
        if (boardManager == null) return;
        
        var gridField = typeof(BoardManager).GetField("grid", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (gridField == null)
        {
            Debug.LogError("DebugManager: grid field bulunamadı!");
            return;
        }
        
        Block[,] grid = (Block[,])gridField.GetValue(boardManager);
        
        if (grid == null)
        {
            Debug.LogError("DebugManager: grid null!");
            return;
        }
        
        Block existingBlock = grid[row, col];
        
        if (existingBlock != null)
        {
            existingBlock.InitializeAsPowerUp(type, row, col, colorIndex);
            
            Sprite sprite = SpriteManager.Instance.GetPowerUpSprite(type, colorIndex);
            existingBlock.UpdateVisual(sprite);
            
            SpriteRenderer sr = existingBlock.spriteRenderer;
            if (sr != null && sr.sprite != null)
            {
                float scaleX = gameConfig.blockSize / sr.sprite.bounds.size.x;
                float scaleY = gameConfig.blockSize / sr.sprite.bounds.size.y;
                existingBlock.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            }
            
            Debug.Log($"Power-up yerleştirildi: {type} @ ({row}, {col}) renk={colorIndex}");
        }
    }
    
   
    public void SetupTestScenario(int scenarioIndex)
    {
        switch (scenarioIndex)
        {
            case 0: // Rocket + Rocket yan yana
                PlacePowerUp(4, 3, PowerUpType.RocketH, 0);
                PlacePowerUp(4, 4, PowerUpType.RocketV, 1);
                break;
                
            case 1: // Bomb + Bomb yan yana
                PlacePowerUp(4, 3, PowerUpType.Bomb, 0);
                PlacePowerUp(4, 4, PowerUpType.Bomb, 1);
                break;
                
            case 2: // Disco + Disco yan yana
                PlacePowerUp(4, 3, PowerUpType.Disco, 2);
                PlacePowerUp(4, 4, PowerUpType.Disco, 3);
                break;
                
            case 3: // Disco + Rocket
                PlacePowerUp(4, 3, PowerUpType.Disco, 0);
                PlacePowerUp(4, 4, PowerUpType.RocketH, 0);
                break;
                
            case 4: // Disco + Bomb
                PlacePowerUp(4, 3, PowerUpType.Disco, 1);
                PlacePowerUp(4, 4, PowerUpType.Bomb, 1);
                break;
                
            case 5: // Rocket + Bomb
                PlacePowerUp(4, 3, PowerUpType.RocketH, 0);
                PlacePowerUp(4, 4, PowerUpType.Bomb, 0);
                break;
        }
    }
    
    private void InitStyles()
    {
        if (stylesInitialized) return;
        
        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakeTexture(2, 2, new Color(0, 0, 0, 0.8f));
        
        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.normal.textColor = Color.white;
        labelStyle.fontSize = 14;
        
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 12;
        
        stylesInitialized = true;
    }
    
    private Texture2D MakeTexture(int width, int height, Color color)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
            pix[i] = color;
        
        Texture2D tex = new Texture2D(width, height);
        tex.SetPixels(pix);
        tex.Apply();
        return tex;
    }
    
    private void OnGUI()
    {
        if (!enableDebug || !showDebugPanel) return;
        
        InitStyles();
        
        float panelWidth = 250;
        float panelHeight = 380;
        float x = 10;
        float y = 10;
        
        GUI.Box(new Rect(x, y, panelWidth, panelHeight), "", boxStyle);
        
        float padding = 10;
        float lineHeight = 25;
        float currentY = y + padding;
        
        // Başlık
        GUI.Label(new Rect(x + padding, currentY, panelWidth - padding * 2, lineHeight), 
            "🎮 DEBUG PANEL (F1 ile gizle)", labelStyle);
        currentY += lineHeight + 5;
        
        // Ayırıcı
        GUI.Box(new Rect(x + padding, currentY, panelWidth - padding * 2, 2), "");
        currentY += 10;
        
        // Power-Up Seçimi
        GUI.Label(new Rect(x + padding, currentY, panelWidth - padding * 2, lineHeight), 
            $"Power-Up: {powerUpNames[(int)selectedPowerUpType]}", labelStyle);
        currentY += lineHeight;
        
        // Power-up butonları
        float btnWidth = 55;
        if (GUI.Button(new Rect(x + padding, currentY, btnWidth, 25), "1:RktH"))
            selectedPowerUpType = PowerUpType.RocketH;
        if (GUI.Button(new Rect(x + padding + btnWidth + 5, currentY, btnWidth, 25), "2:RktV"))
            selectedPowerUpType = PowerUpType.RocketV;
        if (GUI.Button(new Rect(x + padding + (btnWidth + 5) * 2, currentY, btnWidth, 25), "3:Bomb"))
            selectedPowerUpType = PowerUpType.Bomb;
        if (GUI.Button(new Rect(x + padding + (btnWidth + 5) * 3, currentY, btnWidth, 25), "4:Disco"))
            selectedPowerUpType = PowerUpType.Disco;
        currentY += 35;
        
        // Renk Seçimi
        string colorName = selectedColorIndex < colorNames.Length ? colorNames[selectedColorIndex] : "?";
        GUI.Label(new Rect(x + padding, currentY, panelWidth - padding * 2, lineHeight), 
            $"Renk (C): {colorName} ({selectedColorIndex})", labelStyle);
        currentY += lineHeight + 5;
        
        // Ayırıcı
        GUI.Box(new Rect(x + padding, currentY, panelWidth - padding * 2, 2), "");
        currentY += 10;
        
        // Kullanım
        GUI.Label(new Rect(x + padding, currentY, panelWidth - padding * 2, lineHeight), 
            "Sağ Tık: Power-up yerleştir", labelStyle);
        currentY += lineHeight;
        
        // Ayırıcı
        GUI.Box(new Rect(x + padding, currentY, panelWidth - padding * 2, 2), "");
        currentY += 10;
        
        // Test Senaryoları
        GUI.Label(new Rect(x + padding, currentY, panelWidth - padding * 2, lineHeight), 
            "Hızlı Test Senaryoları:", labelStyle);
        currentY += lineHeight;
        
        float btnWidth2 = 110;
        if (GUI.Button(new Rect(x + padding, currentY, btnWidth2, 25), "Rocket+Rocket"))
            SetupTestScenario(0);
        if (GUI.Button(new Rect(x + padding + btnWidth2 + 5, currentY, btnWidth2, 25), "Bomb+Bomb"))
            SetupTestScenario(1);
        currentY += 30;
        
        if (GUI.Button(new Rect(x + padding, currentY, btnWidth2, 25), "Disco+Disco"))
            SetupTestScenario(2);
        if (GUI.Button(new Rect(x + padding + btnWidth2 + 5, currentY, btnWidth2, 25), "Disco+Rocket"))
            SetupTestScenario(3);
        currentY += 30;
        
        if (GUI.Button(new Rect(x + padding, currentY, btnWidth2, 25), "Disco+Bomb"))
            SetupTestScenario(4);
        if (GUI.Button(new Rect(x + padding + btnWidth2 + 5, currentY, btnWidth2, 25), "Rocket+Bomb"))
            SetupTestScenario(5);
    }
}