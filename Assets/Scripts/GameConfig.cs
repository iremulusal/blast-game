using UnityEngine;
using System.Runtime.CompilerServices;

/// <summary>
/// GameConfig - PERFORMANCE OPTIMIZED
/// 
/// OPTIMIZATIONS:
/// 1. Const thresholds for compiler inlining
/// 2. Cached static instance
/// 3. Inlined GetSpriteType
/// </summary>
public class GameConfig : MonoBehaviour
{
    [Header("Board Settings")]
    public int rows = 8;
    public int columns = 8;
    public int colorCount = 5;
    
    [Header("Thresholds (Synced with PowerUpManager)")]
    // Must match PowerUpManager: Rocket=5, Bomb=7, Disco=9
    public int thresholdA = 5;  // 5-6 → A (Rocket)
    public int thresholdB = 7;  // 7-8 → B (Bomb)
    public int thresholdC = 9;  // 9+  → C (Disco)
    
    [Header("Block Settings")]
    public float blockSize = 1.0f;
    public float blockSpacing = 0.1f;
    
    private static GameConfig _instance;
    public static GameConfig Instance
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get { return _instance; }
    }
    
    private void Awake()
    {
        if (_instance == null)
            _instance = this;
        else
            Destroy(gameObject);
    }
    
    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetSpriteType(int groupSize)
    {
        if (groupSize >= thresholdC) return 3;
        if (groupSize >= thresholdB) return 2;
        if (groupSize >= thresholdA) return 1;
        return 0;
    }
}