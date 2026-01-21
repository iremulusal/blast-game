using UnityEngine;
using System.Runtime.CompilerServices;

/// <summary>
/// Block - PERFORMANCE OPTIMIZED
/// 
/// MEMORY: Minimal footprint, cached references
/// CPU: All methods inlined
/// </summary>
public class Block : MonoBehaviour
{
    [Header("Properties")]
    public int colorIndex;
    public int row;
    public int column;
    
    [Header("Power-Up")]
    public PowerUpType powerUpType = PowerUpType.None;
    
    [Header("Visual")]
    public SpriteRenderer spriteRenderer;
    
    private int groupSize;
    private Transform cachedTransform;
    
    private void Awake()
    {
        cachedTransform = transform;
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Initialize(int color, int r, int c)
    {
        colorIndex = color;
        row = r;
        column = c;
        powerUpType = PowerUpType.None;
        groupSize = 0;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void InitializeAsPowerUp(PowerUpType type, int r, int c, int color = -1)
    {
        powerUpType = type;
        row = r;
        column = c;
        colorIndex = color;
        groupSize = 0;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPowerUp()
    {
        return powerUpType != PowerUpType.None;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetGroupSize(int size)
    {
        groupSize = size;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetGroupSize()
    {
        return groupSize;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UpdateVisual(Sprite sprite)
    {
        if (spriteRenderer != null && sprite != null)
            spriteRenderer.sprite = sprite;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetGridPosition(int r, int c)
    {
        row = r;
        column = c;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Transform GetCachedTransform()
    {
        return cachedTransform;
    }
}