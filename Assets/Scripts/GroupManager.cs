using UnityEngine;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// GroupManager - PERFORMANCE OPTIMIZED
/// 
/// MEMORY: Zero allocations during UpdateAllGroups
/// CPU: Cache-friendly iteration, inlined methods
/// </summary>
public class GroupManager : MonoBehaviour
{
    public static GroupManager Instance { get; private set; }
    
    private Block[,] grid;
    private int rows;
    private int columns;
    
    // Pre-allocated
    private bool[,] visited;
    private List<Block> currentGroup;
    private List<List<Block>> allGroups;
    private Queue<int> bfsQueue; // Encoded positions
    
    private static readonly int[] DR = { 0, 0, -1, 1 };
    private static readonly int[] DC = { 1, -1, 0, 0 };
    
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
        visited = new bool[rows, columns];
        currentGroup = new List<Block>(maxCells);
        allGroups = new List<List<Block>>(maxCells / 2);
        bfsQueue = new Queue<int>(maxCells);
        
        // Pre-allocate group lists
        for (int i = 0; i < maxCells / 2; i++)
            allGroups.Add(new List<Block>(16));
    }
    
    public void UpdateAllGroups()
    {
        // Reset all group lists instead of clearing allGroups
        for (int i = 0; i < allGroups.Count; i++)
            allGroups[i].Clear();
        
        System.Array.Clear(visited, 0, visited.Length);
        
        int groupIndex = 0;
        
        // Row-major for cache efficiency
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (!visited[r, c] && grid[r, c] != null)
                {
                    FindGroupFast(r, c);
                    
                    if (currentGroup.Count >= 1)
                    {
                        // Reuse existing list
                        if (groupIndex >= allGroups.Count)
                            allGroups.Add(new List<Block>(16));
                        
                        List<Block> groupList = allGroups[groupIndex];
                        groupList.Clear();
                        
                        for (int i = 0; i < currentGroup.Count; i++)
                            groupList.Add(currentGroup[i]);
                        
                        groupIndex++;
                    }
                }
            }
        }
        
        UpdateGroupIcons(groupIndex);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void FindGroupFast(int startRow, int startCol)
    {
        currentGroup.Clear();
        bfsQueue.Clear();
        
        Block startBlock = grid[startRow, startCol];
        if (startBlock == null) return;
        
        if (startBlock.IsPowerUp())
        {
            currentGroup.Add(startBlock);
            visited[startRow, startCol] = true;
            return;
        }
        
        int targetColor = startBlock.colorIndex;
        
        // Encode: row * columns + col
        bfsQueue.Enqueue(startRow * columns + startCol);
        visited[startRow, startCol] = true;
        
        while (bfsQueue.Count > 0)
        {
            int encoded = bfsQueue.Dequeue();
            int row = encoded / columns;
            int col = encoded % columns;
            
            Block block = grid[row, col];
            if (block != null && !block.IsPowerUp())
                currentGroup.Add(block);
            
            // Check 4 neighbors
            for (int i = 0; i < 4; i++)
            {
                int newRow = row + DR[i];
                int newCol = col + DC[i];
                
                // Unsigned comparison trick
                if ((uint)newRow < (uint)rows && (uint)newCol < (uint)columns)
                {
                    if (!visited[newRow, newCol])
                    {
                        Block neighbor = grid[newRow, newCol];
                        if (neighbor != null && !neighbor.IsPowerUp() && neighbor.colorIndex == targetColor)
                        {
                            visited[newRow, newCol] = true;
                            bfsQueue.Enqueue(newRow * columns + newCol);
                        }
                    }
                }
            }
        }
    }
    
    public List<Block> GetGroupAt(int row, int col)
    {
        if ((uint)row >= (uint)rows || (uint)col >= (uint)columns) return null;
        if (grid[row, col] == null) return null;
        
        System.Array.Clear(visited, 0, visited.Length);
        FindGroupFast(row, col);
        
        // Return copy for safety
        List<Block> result = new List<Block>(currentGroup.Count);
        for (int i = 0; i < currentGroup.Count; i++)
            result.Add(currentGroup[i]);
        
        return result;
    }
    
    private void UpdateGroupIcons(int activeGroupCount)
    {
        if (SpriteManager.Instance == null || GameConfig.Instance == null) return;
        
        float blockSize = GameConfig.Instance.blockSize;
        
        for (int g = 0; g < activeGroupCount; g++)
        {
            List<Block> group = allGroups[g];
            int groupSize = group.Count;
            
            for (int i = 0; i < group.Count; i++)
            {
                Block block = group[i];
                if (block == null || block.IsPowerUp()) continue;
                
                block.SetGroupSize(groupSize);
                
                Sprite newSprite = SpriteManager.Instance.GetSprite(block.colorIndex, groupSize);
                if (newSprite == null) continue;
                
                block.UpdateVisual(newSprite);
                
                SpriteRenderer sr = block.spriteRenderer;
                if (sr != null && sr.sprite != null)
                {
                    float scaleX = blockSize / sr.sprite.bounds.size.x;
                    float scaleY = blockSize / sr.sprite.bounds.size.y;
                    block.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                }
            }
        }
    }
    
    public bool HasValidGroup()
    {
        System.Array.Clear(visited, 0, visited.Length);
        
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (!visited[r, c] && grid[r, c] != null)
                {
                    FindGroupFast(r, c);
                    if (currentGroup.Count >= 2) return true;
                }
            }
        }
        
        return false;
    }
}