using UnityEngine;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// PowerUpManager - PERFORMANCE OPTIMIZED
/// 
/// MEMORY: Zero allocations during gameplay
/// CPU: O(1) power-up checks, inlined methods
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }
    
    private Block[,] grid;
    private int rows;
    private int columns;
    
    // Thresholds - const for compiler optimization
    private const int ROCKET_THRESHOLD = 5;
    private const int BOMB_THRESHOLD = 7;
    private const int DISCO_THRESHOLD = 9;
    
    // Pre-allocated
    private List<Vector2Int> cachedTargets;
    
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    
    public void Initialize(Block[,] gridRef, int rowCount, int colCount)
    {
        grid = gridRef;
        rows = rowCount;
        columns = colCount;
        cachedTargets = new List<Vector2Int>(rows * columns);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PowerUpType CheckForPowerUp(List<Block> group, out int createRow, out int createCol)
    {
        if (group == null || group.Count < ROCKET_THRESHOLD)
        {
            createRow = -1;
            createCol = -1;
            return PowerUpType.None;
        }
        
        int count = group.Count;
        createRow = group[0].row;
        createCol = group[0].column;
        
        if (count < BOMB_THRESHOLD)
            return (Time.frameCount & 1) == 0 ? PowerUpType.RocketH : PowerUpType.RocketV;
        
        if (count < DISCO_THRESHOLD)
            return PowerUpType.Bomb;
        
        return PowerUpType.Disco;
    }
    
    public List<Vector2Int> GetPowerUpTargets(Block powerUp)
    {
        cachedTargets.Clear();
        
        int pRow = powerUp.row;
        int pCol = powerUp.column;
        
        switch (powerUp.powerUpType)
        {
            case PowerUpType.RocketH:
                for (int c = 0; c < columns; c++)
                    cachedTargets.Add(new Vector2Int(pRow, c));
                break;
                
            case PowerUpType.RocketV:
                for (int r = 0; r < rows; r++)
                    cachedTargets.Add(new Vector2Int(r, pCol));
                break;
                
            case PowerUpType.Bomb:
                int rMin = Mathf.Max(0, pRow - 1);
                int rMax = Mathf.Min(rows - 1, pRow + 1);
                int cMin = Mathf.Max(0, pCol - 1);
                int cMax = Mathf.Min(columns - 1, pCol + 1);
                
                for (int r = rMin; r <= rMax; r++)
                    for (int c = cMin; c <= cMax; c++)
                        cachedTargets.Add(new Vector2Int(r, c));
                break;
                
            case PowerUpType.Disco:
                int targetColor = powerUp.colorIndex;
                if (targetColor >= 0)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < columns; c++)
                        {
                            Block block = grid[r, c];
                            if (block != null && block.colorIndex == targetColor && !block.IsPowerUp())
                                cachedTargets.Add(new Vector2Int(r, c));
                        }
                    }
                }
                break;
        }
        
        return cachedTargets;
    }
}