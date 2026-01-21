using UnityEngine;
using System.Collections.Generic;
using System.Runtime.CompilerServices;


public class PowerUpCombiner : MonoBehaviour
{
    public static PowerUpCombiner Instance { get; private set; }
    
    private Block[,] grid;
    private int rows;
    private int columns;
    
    private List<Vector2Int> cachedTargets;
    private List<Block> cachedTransformBlocks;
    
    private List<Block> lastTransformedBlocks;
    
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
        
        int maxCells = rows * columns;
        cachedTargets = new List<Vector2Int>(maxCells);
        cachedTransformBlocks = new List<Block>(maxCells);
        lastTransformedBlocks = new List<Block>(maxCells);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Block FindAdjacentPowerUp(Block powerUp)
    {
        if (powerUp == null) return null;
        
        int r = powerUp.row;
        int c = powerUp.column;
        
        // Unrolled loop - better branch prediction
        if (c + 1 < columns)
        {
            Block neighbor = grid[r, c + 1];
            if (neighbor != null && neighbor.IsPowerUp()) return neighbor;
        }
        if (c > 0)
        {
            Block neighbor = grid[r, c - 1];
            if (neighbor != null && neighbor.IsPowerUp()) return neighbor;
        }
        if (r + 1 < rows)
        {
            Block neighbor = grid[r + 1, c];
            if (neighbor != null && neighbor.IsPowerUp()) return neighbor;
        }
        if (r > 0)
        {
            Block neighbor = grid[r - 1, c];
            if (neighbor != null && neighbor.IsPowerUp()) return neighbor;
        }
        
        return null;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CombinationType GetCombinationType(PowerUpType typeA, PowerUpType typeB)
    {
        int flagA = GetTypeFlag(typeA);
        int flagB = GetTypeFlag(typeB);
        int combined = flagA | flagB;
        
        if (flagA == flagB)
        {
            if (flagA == 1) return CombinationType.RocketRocket;
            if (flagA == 2) return CombinationType.BombBomb;
            if (flagA == 4) return CombinationType.DiscoDisco;
        }
        
        if (combined == 3) return CombinationType.RocketBomb;
        if (combined == 5) return CombinationType.DiscoRocket;
        if (combined == 6) return CombinationType.DiscoBomb;
        
        return CombinationType.None;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetTypeFlag(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.RocketH:
            case PowerUpType.RocketV: return 1;
            case PowerUpType.Bomb: return 2;
            case PowerUpType.Disco: return 4;
            default: return 0;
        }
    }
    
    public List<Vector2Int> GetCombinationTargets(Block powerUpA, Block powerUpB, CombinationType comboType)
    {
        cachedTargets.Clear();
        
        int centerRow = powerUpA.row;
        int centerCol = powerUpA.column;
        
        switch (comboType)
        {
            case CombinationType.RocketRocket:
                AddRowTargets(centerRow);
                AddColumnTargets(centerCol);
                break;
                
            case CombinationType.BombBomb:
                AddAreaTargets(centerRow, centerCol, 2);
                break;
                
            case CombinationType.DiscoDisco:
                AddAllBoardTargets();
                break;
                
            case CombinationType.RocketBomb:
                AddRowTargets(centerRow - 1);
                AddRowTargets(centerRow);
                AddRowTargets(centerRow + 1);
                AddColumnTargets(centerCol - 1);
                AddColumnTargets(centerCol);
                AddColumnTargets(centerCol + 1);
                break;
                
            case CombinationType.DiscoRocket:
            case CombinationType.DiscoBomb:
    
                break;
        }
        
        AddTargetNoDuplicate(powerUpA.row, powerUpA.column);
        AddTargetNoDuplicate(powerUpB.row, powerUpB.column);
        
        return cachedTargets;
    }
    

    public List<Block> GetBlocksToTransform(Block disco, Block other)
    {
        cachedTransformBlocks.Clear();
        lastTransformedBlocks.Clear();
        
        int targetColor = disco.colorIndex;
        if (targetColor < 0) return cachedTransformBlocks;
        
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                Block block = grid[r, c];
                if (block != null && !block.IsPowerUp() && block.colorIndex == targetColor)
                {
                    cachedTransformBlocks.Add(block);
                    lastTransformedBlocks.Add(block); // Ayrıca sakla
                }
            }
        }
        
        return cachedTransformBlocks;
    }
    
    
    public List<Block> GetLastTransformedBlocks()
    {
        return lastTransformedBlocks;
    }

    public void ClearTransformedBlocks()
    {
        lastTransformedBlocks.Clear();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTransformCombination(CombinationType comboType)
    {
        return comboType == CombinationType.DiscoRocket || comboType == CombinationType.DiscoBomb;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PowerUpType GetTransformType(CombinationType comboType)
    {
        if (comboType == CombinationType.DiscoRocket)
            return (Time.frameCount & 1) == 0 ? PowerUpType.RocketH : PowerUpType.RocketV;
        if (comboType == CombinationType.DiscoBomb)
            return PowerUpType.Bomb;
        return PowerUpType.None;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddRowTargets(int row)
    {
        if ((uint)row >= (uint)rows) return;
        for (int c = 0; c < columns; c++)
            cachedTargets.Add(new Vector2Int(row, c));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddColumnTargets(int col)
    {
        if ((uint)col >= (uint)columns) return;
        for (int r = 0; r < rows; r++)
            cachedTargets.Add(new Vector2Int(r, col));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddAreaTargets(int centerRow, int centerCol, int radius)
    {
        int rMin = Mathf.Max(0, centerRow - radius);
        int rMax = Mathf.Min(rows - 1, centerRow + radius);
        int cMin = Mathf.Max(0, centerCol - radius);
        int cMax = Mathf.Min(columns - 1, centerCol + radius);
        
        for (int r = rMin; r <= rMax; r++)
            for (int c = cMin; c <= cMax; c++)
                cachedTargets.Add(new Vector2Int(r, c));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddAllBoardTargets()
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                cachedTargets.Add(new Vector2Int(r, c));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddColorTargets(int colorIndex)
    {
        if (colorIndex < 0) return;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                Block block = grid[r, c];
                if (block != null && !block.IsPowerUp() && block.colorIndex == colorIndex)
                    cachedTargets.Add(new Vector2Int(r, c));
            }
        }
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddTargetNoDuplicate(int row, int col)
    {
        for (int i = 0; i < cachedTargets.Count; i++)
        {
            if (cachedTargets[i].x == row && cachedTargets[i].y == col)
                return;
        }
        cachedTargets.Add(new Vector2Int(row, col));
    }
}

public enum CombinationType
{
    None = 0,
    RocketRocket = 1,
    BombBomb = 2,
    DiscoDisco = 3,
    RocketBomb = 4,
    DiscoRocket = 5,
    DiscoBomb = 6
}