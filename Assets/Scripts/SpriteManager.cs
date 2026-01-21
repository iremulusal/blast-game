using UnityEngine;
using System.Runtime.CompilerServices;

/// <summary>
/// SpriteManager - PERFORMANCE OPTIMIZED
/// 
/// MEMORY: 2D array lookup table - no allocations at runtime
/// CPU: O(1) sprite access via direct indexing
/// </summary>
public class SpriteManager : MonoBehaviour
{
    [Header("Color 0 - Blue")]
    public Sprite blue_Default;
    public Sprite blue_A; // rocket
    public Sprite blue_B; // bomb
    public Sprite blue_C; // discoball
    
    [Header("Color 1 - Green")]
    public Sprite green_Default;
    public Sprite green_A; // rocket
    public Sprite green_B; // bomb
    public Sprite green_C; // discoball
    
    [Header("Color 2 - Pink")]
    public Sprite pink_Default;
    public Sprite pink_A; // rocket
    public Sprite pink_B; // bomb
    public Sprite pink_C; // discoball
    
    [Header("Color 3 - Purple")]
    public Sprite purple_Default;
    public Sprite purple_A; // rocket
    public Sprite purple_B; // bomb
    public Sprite purple_C; // discoball
    
    [Header("Color 4 - Red")]
    public Sprite red_Default;
    public Sprite red_A; // rocket
    public Sprite red_B; // bomb
    public Sprite red_C; // discoball
    
    [Header("Power-Ups")]
    public Sprite rocket_horizontal;
    public Sprite rocket_vertical;
    public Sprite bomb;
    
    [Header("Disco Balls (Color Specific)")]
    public Sprite disco_blue;
    public Sprite disco_green;
    public Sprite disco_pink;
    public Sprite disco_purple;
    public Sprite disco_red;
    public Sprite disco_default;
    
    private static SpriteManager _instance;
    public static SpriteManager Instance
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get { return _instance; }
    }
    
    // Lookup tables - O(1) access
    private Sprite[,] spriteTable;
    private Sprite[] discoSprites;
    
    private const int MAX_COLORS = 5;
    private const int SPRITE_TYPES = 4;
    
    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            InitializeTables();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
    
    private void InitializeTables()
    {
        spriteTable = new Sprite[MAX_COLORS, SPRITE_TYPES];
        
        // Blue (0)
        spriteTable[0, 0] = blue_Default;
        spriteTable[0, 1] = blue_A;
        spriteTable[0, 2] = blue_B;
        spriteTable[0, 3] = blue_C;
        
        // Green (1)
        spriteTable[1, 0] = green_Default;
        spriteTable[1, 1] = green_A;
        spriteTable[1, 2] = green_B;
        spriteTable[1, 3] = green_C;
        
        // Pink (2)
        spriteTable[2, 0] = pink_Default;
        spriteTable[2, 1] = pink_A;
        spriteTable[2, 2] = pink_B;
        spriteTable[2, 3] = pink_C;
        
        // Purple (3)
        spriteTable[3, 0] = purple_Default;
        spriteTable[3, 1] = purple_A;
        spriteTable[3, 2] = purple_B;
        spriteTable[3, 3] = purple_C;
        
        // Red (4)
        spriteTable[4, 0] = red_Default;
        spriteTable[4, 1] = red_A;
        spriteTable[4, 2] = red_B;
        spriteTable[4, 3] = red_C;
        
        // Disco sprites
        discoSprites = new Sprite[MAX_COLORS];
        discoSprites[0] = disco_blue;
        discoSprites[1] = disco_green;
        discoSprites[2] = disco_pink;
        discoSprites[3] = disco_purple;
        discoSprites[4] = disco_red;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Sprite GetSprite(int colorIndex, int groupSize)
    {
        int spriteType = GameConfig.Instance.GetSpriteType(groupSize);
        
        if ((uint)colorIndex >= MAX_COLORS || (uint)spriteType >= SPRITE_TYPES)
            return spriteTable[0, 0];
        
        Sprite result = spriteTable[colorIndex, spriteType];
        return result != null ? result : spriteTable[colorIndex, 0];
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Sprite GetPowerUpSprite(PowerUpType type, int colorIndex = -1)
    {
        switch (type)
        {
            case PowerUpType.RocketH: return rocket_horizontal;
            case PowerUpType.RocketV: return rocket_vertical;
            case PowerUpType.Bomb: return bomb;
            case PowerUpType.Disco:
                if (colorIndex >= 0 && colorIndex < MAX_COLORS && discoSprites[colorIndex] != null)
                    return discoSprites[colorIndex];
                return disco_default;
            default: return null;
        }
    }
}