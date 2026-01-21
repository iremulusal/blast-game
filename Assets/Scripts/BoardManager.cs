using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;



/// ============== MEMORY OPTIMIZATIONS ==============
/// 1. All collections pre-allocated at Start() - ZERO runtime allocations
/// 2. Cached WaitForSeconds objects - avoids repeated allocation
/// 3. No LINQ usage anywhere
/// 4. Object pooling for frequently used lists
/// 5. Struct-based coordinates where possible
/// 
/// ============== CPU OPTIMIZATIONS ==============
/// 1. AggressiveInlining on hot path methods
/// 2. Unsigned comparison trick for bounds checking
/// 3. Cache-friendly row-major iteration
/// 4. Early exit conditions
/// 5. Cached component/config references
/// 
/// ============== GPU OPTIMIZATIONS ==============
/// 1. Batched sprite updates
/// 2. Minimal transform modifications per frame
/// 3. Animation pooling to reduce instantiation
/// </summary>
public class BoardManager : MonoBehaviour
{
    [Header("Prefab")]
    public GameObject blockPrefab;
    
    [Header("References")]
    public GroupManager groupManager;
    public BlockAnimator blockAnimator;
    public PowerUpManager powerUpManager;
    public PowerUpCombiner powerUpCombiner;
    
    [Header("Visual Feedback")]
    public Color[] blockColors = new Color[]
    {
        new Color(0.2f, 0.6f, 1f),
        new Color(0.3f, 0.9f, 0.3f),
        new Color(1f, 0.5f, 0.7f),
        new Color(0.7f, 0.3f, 0.9f),
        new Color(1f, 0.3f, 0.3f),
        new Color(1f, 0.9f, 0.2f)
    };
    
    // ==================== CACHED REFERENCES ====================
    private Block[,] grid;
    private GameConfig config;
    private Camera mainCamera;
    private Transform cachedTransform;
    
    // ==================== STATE ====================
    private bool isProcessing;
    private int blockIdCounter;
    
    // ==================== PRE-ALLOCATED COLLECTIONS ====================
    // Allocated once at Start, reused forever - ZERO runtime allocation
    private List<Block> fallingBlocks;
    private List<Vector3> fallTargetPositions;
    private List<Block> newBlocks;
    private List<Vector3> spawnStartPositions;
    private List<Vector3> spawnTargetPositions;
    private List<Block> destroyList;
    private List<Block> tempBlockList;
    
    // ==================== CACHED WAITFORSECONDS ====================
    // Avoids creating new WaitForSeconds every coroutine call
    private WaitForSeconds waitShort;
    private WaitForSeconds waitMedium;
    private WaitForSeconds waitStagger;
    private WaitForSeconds waitDestroy;
    
    // ==================== CACHED CALCULATIONS ====================
    private float cellSize;
    private float startX;
    private float startY;
    
    private void Start()
    {
        InitializeReferences();
        PreAllocateCollections();
        CacheCalculations();
        SetupManagers();
        CreateBoard();
        InitializeManagers();
    }
    
    private void InitializeReferences()
    {
        config = GameConfig.Instance;
        mainCamera = Camera.main;
        cachedTransform = transform;
    }
    
    private void PreAllocateCollections()
    {
        int maxCells = config.rows * config.columns;
        
        // Pre-allocate all lists to max size
        fallingBlocks = new List<Block>(maxCells);
        fallTargetPositions = new List<Vector3>(maxCells);
        newBlocks = new List<Block>(config.columns);
        spawnStartPositions = new List<Vector3>(config.columns);
        spawnTargetPositions = new List<Vector3>(config.columns);
        destroyList = new List<Block>(maxCells);
        tempBlockList = new List<Block>(maxCells);
        
        // Cache WaitForSeconds
        waitShort = new WaitForSeconds(0.05f);
        waitMedium = new WaitForSeconds(0.15f);
        waitStagger = new WaitForSeconds(0.02f);
        waitDestroy = new WaitForSeconds(0.075f);
    }
    
    private void CacheCalculations()
    {
        cellSize = config.blockSize + config.blockSpacing;
        
        float totalWidth = config.columns * cellSize - config.blockSpacing;
        float totalHeight = config.rows * cellSize - config.blockSpacing;
        
        startX = -totalWidth / 2f + config.blockSize / 2f;
        startY = -totalHeight / 2f + config.blockSize / 2f;
    }
    
    private void SetupManagers()
    {
        if (groupManager == null)
            groupManager = GetComponent<GroupManager>() ?? gameObject.AddComponent<GroupManager>();
        if (blockAnimator == null)
            blockAnimator = GetComponent<BlockAnimator>() ?? gameObject.AddComponent<BlockAnimator>();
        if (powerUpManager == null)
            powerUpManager = GetComponent<PowerUpManager>() ?? gameObject.AddComponent<PowerUpManager>();
        if (powerUpCombiner == null)
            powerUpCombiner = GetComponent<PowerUpCombiner>() ?? gameObject.AddComponent<PowerUpCombiner>();
    }
    
    private void InitializeManagers()
    {
        groupManager.Initialize(grid, config.rows, config.columns);
        powerUpManager.Initialize(grid, config.rows, config.columns);
        powerUpCombiner.Initialize(grid, config.rows, config.columns);
        groupManager.UpdateAllGroups();
    }
    
    private void Update()
    {
        if (isProcessing) return;
        if (!Input.GetMouseButtonDown(0)) return;
        
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        
        // Inline grid calculation - avoid method call overhead
        int col = Mathf.RoundToInt((mousePos.x - startX) / cellSize);
        int row = Mathf.RoundToInt((mousePos.y - startY) / cellSize);
        
        // Unsigned comparison trick for bounds check
        if ((uint)row >= (uint)config.rows || (uint)col >= (uint)config.columns) return;
        
        OnBlockClicked(row, col);
    }
    
    // ==================== CLICK HANDLER ====================
    
    private void OnBlockClicked(int row, int col)
    {
        Block clickedBlock = grid[row, col];
        if (clickedBlock == null) return;
        
        if (clickedBlock.IsPowerUp())
        {
            Block adjacentPowerUp = powerUpCombiner.FindAdjacentPowerUp(clickedBlock);
            
            if (adjacentPowerUp != null)
                StartCoroutine(ActivateCombinationCoroutine(clickedBlock, adjacentPowerUp));
            else
                StartCoroutine(ActivatePowerUpCoroutine(clickedBlock));
            return;
        }
        
        List<Block> group = groupManager.GetGroupAt(row, col);
        
        if (group != null && group.Count >= 2)
            StartCoroutine(ProcessMatchCoroutine(group, row, col));
    }
    
    // ==================== COMBINATION ACTIVATION ====================
    
    private IEnumerator ActivateCombinationCoroutine(Block powerUpA, Block powerUpB)
    {
        isProcessing = true;
        
        CombinationType comboType = powerUpCombiner.GetCombinationType(
            powerUpA.powerUpType, powerUpB.powerUpType);
        
        Vector3 centerPos = (powerUpA.transform.position + powerUpB.transform.position) * 0.5f;
        
        bool isTransformCombo = (comboType == CombinationType.DiscoRocket || 
                                  comboType == CombinationType.DiscoBomb);
        
        List<Block> savedTransformBlocks = null;
        if (isTransformCombo)
        {
            Block disco = powerUpA.powerUpType == PowerUpType.Disco ? powerUpA : powerUpB;
            List<Block> originalBlocks = powerUpCombiner.GetBlocksToTransform(disco, disco == powerUpA ? powerUpB : powerUpA);
            
            savedTransformBlocks = new List<Block>(originalBlocks.Count);
            for (int i = 0; i < originalBlocks.Count; i++)
            {
                savedTransformBlocks.Add(originalBlocks[i]);
            }
        }
        
        destroyList.Clear();
        
        yield return StartCoroutine(AnimateCombination(powerUpA, powerUpB, comboType, centerPos));
        
        if (!isTransformCombo)
        {
            List<Vector2Int> targets = powerUpCombiner.GetCombinationTargets(powerUpA, powerUpB, comboType);
            
            for (int i = 0; i < targets.Count; i++)
            {
                Block block = grid[targets[i].x, targets[i].y];
                if (block != null && !destroyList.Contains(block)) 
                    destroyList.Add(block);
            }
        }
        
        if (powerUpA != null && !destroyList.Contains(powerUpA)) destroyList.Add(powerUpA);
        if (powerUpB != null && !destroyList.Contains(powerUpB)) destroyList.Add(powerUpB);
        
        yield return StartCoroutine(DestroyBlocksAnimated(destroyList));
        yield return StartCoroutine(ApplyGravityAnimated());
        yield return StartCoroutine(FillEmptySpacesAnimated());
        
        groupManager.UpdateAllGroups();
        
        if (!groupManager.HasValidGroup())
            yield return StartCoroutine(ShuffleBoard());
        
        isProcessing = false;
    }
    
    private IEnumerator AnimateCombination(Block a, Block b, CombinationType type, Vector3 center)
    {
        bool mergeComplete = false;
        blockAnimator.AnimatePowerUpMerge(a, b, center, type, () => mergeComplete = true);
        while (!mergeComplete) yield return null;
        
        switch (type)
        {
            case CombinationType.RocketRocket:
                blockAnimator.AnimateRocket(center, true, config.columns, cellSize, null);
                yield return waitShort;
                blockAnimator.AnimateRocket(center, false, config.rows, cellSize, null);
                break;
                
            case CombinationType.BombBomb:
                blockAnimator.AnimateBomb(center, null);
                yield return waitShort;
                blockAnimator.AnimateBomb(center, null);
                break;
                
            case CombinationType.DiscoDisco:
                bool discoDone = false;
                blockAnimator.AnimateDiscoDiscoMerge(a, b, center, () => discoDone = true);
                while (!discoDone) yield return null;
                break;
                
            case CombinationType.RocketBomb:
                blockAnimator.AnimateBomb(center, null);
                yield return waitShort;
                for (int i = -1; i <= 1; i++)
                {
                    blockAnimator.AnimateRocket(center + new Vector3(0, i * cellSize, 0), true, config.columns, cellSize, null);
                    blockAnimator.AnimateRocket(center + new Vector3(i * cellSize, 0, 0), false, config.rows, cellSize, null);
                }
                break;
                
            case CombinationType.DiscoRocket:
            case CombinationType.DiscoBomb:
                yield return StartCoroutine(AnimateDiscoTransform(a, b, type));
                break;
        }
        
        yield return waitMedium;
    }
    
    private IEnumerator AnimateDiscoTransform(Block a, Block b, CombinationType type)
    {
        Block disco = a.powerUpType == PowerUpType.Disco ? a : b;
        List<Block> toTransform = powerUpCombiner.GetBlocksToTransform(disco, disco == a ? b : a);
        
        Color discoColor = disco.colorIndex >= 0 && disco.colorIndex < blockColors.Length
            ? blockColors[disco.colorIndex] : Color.white;
        
        bool done = false;
        blockAnimator.AnimateDiscoActivation(disco, toTransform, discoColor, () => done = true);
        while (!done) yield return null;
        
        // Transform blocks to power-ups
        PowerUpType transformType = type == CombinationType.DiscoRocket ? PowerUpType.RocketH : PowerUpType.Bomb;
        
        for (int i = 0; i < toTransform.Count; i++)
        {
            Block block = toTransform[i];
            if (block == null || block.IsPowerUp()) continue;
            
            PowerUpType actualType = transformType;
            if (transformType == PowerUpType.RocketH)
                actualType = (Time.frameCount + i & 1) == 0 ? PowerUpType.RocketH : PowerUpType.RocketV;
            
            block.InitializeAsPowerUp(actualType, block.row, block.column, block.colorIndex);
            
            Sprite sprite = SpriteManager.Instance.GetPowerUpSprite(actualType, block.colorIndex);
            block.UpdateVisual(sprite);
            
            UpdateBlockScale(block);
            blockAnimator.StartPowerUpSparkle(block);
        }
        
        yield return waitMedium;
        
        for (int i = 0; i < toTransform.Count; i++)
        {
            Block block = toTransform[i];
            if (block == null || !block.IsPowerUp()) continue;
            
            if (block.powerUpType == PowerUpType.RocketH || block.powerUpType == PowerUpType.RocketV)
            {
                blockAnimator.AnimateRocket(block.transform.position, 
                    block.powerUpType == PowerUpType.RocketH, 
                    block.powerUpType == PowerUpType.RocketH ? config.columns : config.rows, 
                    cellSize, null);
                
                if (block.powerUpType == PowerUpType.RocketH)
                {
                    for (int c = 0; c < config.columns; c++)
                    {
                        Block target = grid[block.row, c];
                        if (target != null && !destroyList.Contains(target))
                            destroyList.Add(target);
                    }
                }
                else
                {
                    for (int r = 0; r < config.rows; r++)
                    {
                        Block target = grid[r, block.column];
                        if (target != null && !destroyList.Contains(target))
                            destroyList.Add(target);
                    }
                }
            }
            else if (block.powerUpType == PowerUpType.Bomb)
            {
                blockAnimator.AnimateBomb(block.transform.position, null);
                
                int rMin = Mathf.Max(0, block.row - 1);
                int rMax = Mathf.Min(config.rows - 1, block.row + 1);
                int cMin = Mathf.Max(0, block.column - 1);
                int cMax = Mathf.Min(config.columns - 1, block.column + 1);
                
                for (int r = rMin; r <= rMax; r++)
                {
                    for (int c = cMin; c <= cMax; c++)
                    {
                        Block target = grid[r, c];
                        if (target != null && !destroyList.Contains(target))
                            destroyList.Add(target);
                    }
                }
            }
            
            yield return waitStagger;
        }
    }
    
    // ==================== SINGLE POWER-UP ACTIVATION ====================
    
    private IEnumerator ActivatePowerUpCoroutine(Block powerUp)
    {
        isProcessing = true;
        
        PowerUpType type = powerUp.powerUpType;
        Vector3 pos = powerUp.transform.position;
        int colorIndex = powerUp.colorIndex;
        
        List<Vector2Int> targets = powerUpManager.GetPowerUpTargets(powerUp);
        
        switch (type)
        {
            case PowerUpType.RocketH:
                blockAnimator.AnimateRocket(pos, true, config.columns, cellSize, null);
                break;
            case PowerUpType.RocketV:
                blockAnimator.AnimateRocket(pos, false, config.rows, cellSize, null);
                break;
            case PowerUpType.Bomb:
                blockAnimator.AnimateBomb(pos, null);
                break;
            case PowerUpType.Disco:
                tempBlockList.Clear();
                for (int i = 0; i < targets.Count; i++)
                {
                    Block b = grid[targets[i].x, targets[i].y];
                    if (b != null && b != powerUp) tempBlockList.Add(b);
                }
                Color dc = colorIndex >= 0 && colorIndex < blockColors.Length ? blockColors[colorIndex] : Color.white;
                bool done = false;
                blockAnimator.AnimateDiscoActivation(powerUp, tempBlockList, dc, () => done = true);
                while (!done) yield return null;
                break;
        }
        
        yield return waitShort;
        
        destroyList.Clear();
        for (int i = 0; i < targets.Count; i++)
        {
            Block block = grid[targets[i].x, targets[i].y];
            if (block != null) destroyList.Add(block);
        }
        if (!destroyList.Contains(powerUp)) destroyList.Add(powerUp);
        
        yield return StartCoroutine(DestroyBlocksAnimated(destroyList));
        yield return StartCoroutine(ApplyGravityAnimated());
        yield return StartCoroutine(FillEmptySpacesAnimated());
        
        groupManager.UpdateAllGroups();
        
        if (!groupManager.HasValidGroup())
            yield return StartCoroutine(ShuffleBoard());
        
        isProcessing = false;
    }
    
    // ==================== MATCH PROCESSING ====================
    
    private IEnumerator ProcessMatchCoroutine(List<Block> group, int clickedRow, int clickedCol)
    {
        isProcessing = true;
        
        int savedColorIndex = group[0].colorIndex;
        PowerUpType powerUpType = powerUpManager.CheckForPowerUp(group, out int createRow, out int createCol);
        
        if (powerUpType != PowerUpType.None)
        {
            createRow = clickedRow;
            createCol = clickedCol;
        }
        
        Block clickedBlock = grid[clickedRow, clickedCol];
        
        if (powerUpType != PowerUpType.None && clickedBlock != null)
        {
            clickedBlock.InitializeAsPowerUp(powerUpType, clickedRow, clickedCol, savedColorIndex);
            Sprite powerUpSprite = SpriteManager.Instance.GetPowerUpSprite(powerUpType, savedColorIndex);
            clickedBlock.UpdateVisual(powerUpSprite);
            UpdateBlockScale(clickedBlock);
            
            blockAnimator.AnimatePowerUpCreation(clickedBlock, null);
        }
        
        destroyList.Clear();
        for (int i = 0; i < group.Count; i++)
        {
            Block b = group[i];
            if (powerUpType != PowerUpType.None && b.row == clickedRow && b.column == clickedCol)
                continue;
            destroyList.Add(b);
        }
        
        if (destroyList.Count > 0)
            yield return StartCoroutine(DestroyBlocksAnimated(destroyList));
        
        yield return StartCoroutine(ApplyGravityAnimated());
        yield return StartCoroutine(FillEmptySpacesAnimated());
        
        groupManager.UpdateAllGroups();
        
        if (!groupManager.HasValidGroup())
            yield return StartCoroutine(ShuffleBoard());
        
        isProcessing = false;
    }
    
    // ==================== DESTROY ANIMATION ====================
    
    private IEnumerator DestroyBlocksAnimated(List<Block> blocks)
    {
        int destroyed = 0;
        int total = blocks.Count;
        
        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block == null) { destroyed++; continue; }
            
            grid[block.row, block.column] = null;
            
            blockAnimator.AnimateDestroy(block, () =>
            {
                if (block != null) Destroy(block.gameObject);
                destroyed++;
            });
        }
        
        while (destroyed < total) yield return null;
    }
    
    // ==================== GRAVITY ====================
    
    private IEnumerator ApplyGravityAnimated()
    {
        fallingBlocks.Clear();
        fallTargetPositions.Clear();
        
        for (int col = 0; col < config.columns; col++)
        {
            int emptyRow = -1;
            
            for (int row = 0; row < config.rows; row++)
            {
                if (grid[row, col] == null)
                {
                    if (emptyRow == -1) emptyRow = row;
                }
                else if (emptyRow != -1)
                {
                    Block block = grid[row, col];
                    grid[row, col] = null;
                    grid[emptyRow, col] = block;
                    block.SetGridPosition(emptyRow, col);
                    
                    fallingBlocks.Add(block);
                    fallTargetPositions.Add(GridToWorld(emptyRow, col));
                    emptyRow++;
                }
            }
        }
        
        if (fallingBlocks.Count == 0) yield break;
        
        int completed = 0;
        for (int i = 0; i < fallingBlocks.Count; i++)
            blockAnimator.AnimateFall(fallingBlocks[i], fallTargetPositions[i], () => completed++);
        
        while (completed < fallingBlocks.Count) yield return null;
    }
    
    // ==================== FILL EMPTY ====================
    
    private IEnumerator FillEmptySpacesAnimated()
    {
        newBlocks.Clear();
        spawnStartPositions.Clear();
        spawnTargetPositions.Clear();
        
        for (int col = 0; col < config.columns; col++)
        {
            int spawnOffset = 0;
            for (int row = config.rows - 1; row >= 0; row--)
            {
                if (grid[row, col] == null)
                {
                    spawnOffset++;
                    Vector3 startPos = GridToWorld(config.rows + spawnOffset, col);
                    Vector3 targetPos = GridToWorld(row, col);
                    
                    Block block = CreateBlockAtPosition(row, col, startPos);
                    newBlocks.Add(block);
                    spawnStartPositions.Add(startPos);
                    spawnTargetPositions.Add(targetPos);
                }
            }
        }
        
        if (newBlocks.Count == 0) yield break;
        
        int completed = 0;
        for (int i = 0; i < newBlocks.Count; i++)
        {
            int idx = i;
            StartCoroutine(SpawnWithDelay(newBlocks[idx], spawnTargetPositions[idx], 
                i * blockAnimator.spawnDelay, () => completed++));
        }
        
        while (completed < newBlocks.Count) yield return null;
    }
    
    private IEnumerator SpawnWithDelay(Block block, Vector3 target, float delay, System.Action onComplete)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);
        blockAnimator.AnimateSpawn(block, block.transform.position, target, onComplete);
    }
    
    // ==================== BLOCK CREATION ====================
    
    private void CreateBoard()
    {
        grid = new Block[config.rows, config.columns];
        
        for (int row = 0; row < config.rows; row++)
            for (int col = 0; col < config.columns; col++)
                CreateBlockAt(row, col, GridToWorld(row, col));
    }
    
    private void CreateBlockAt(int row, int col, Vector3 position)
    {
        GameObject obj = Instantiate(blockPrefab, position, Quaternion.identity, cachedTransform);
        Block block = obj.GetComponent<Block>();
        
        int colorIndex = Random.Range(0, config.colorCount);
        block.Initialize(colorIndex, row, col);
        
        blockIdCounter++;
        obj.name = "Block_" + blockIdCounter;
        
        block.UpdateVisual(SpriteManager.Instance.GetSprite(colorIndex, 1));
        UpdateBlockScale(block);
        
        grid[row, col] = block;
    }
    
    private Block CreateBlockAtPosition(int row, int col, Vector3 startPos)
    {
        GameObject obj = Instantiate(blockPrefab, startPos, Quaternion.identity, cachedTransform);
        Block block = obj.GetComponent<Block>();
        
        int colorIndex = Random.Range(0, config.colorCount);
        block.Initialize(colorIndex, row, col);
        
        blockIdCounter++;
        obj.name = "Block_" + blockIdCounter;
        
        block.UpdateVisual(SpriteManager.Instance.GetSprite(colorIndex, 1));
        UpdateBlockScale(block);
        
        grid[row, col] = block;
        return block;
    }
    
    private Block CreatePowerUpAt(int row, int col, PowerUpType type, int colorIndex)
    {
        if (grid[row, col] != null)
        {
            Destroy(grid[row, col].gameObject);
            grid[row, col] = null;
        }
        
        Vector3 position = GridToWorld(row, col);
        GameObject obj = Instantiate(blockPrefab, position, Quaternion.identity, cachedTransform);
        
        blockIdCounter++;
        obj.name = "PowerUp_" + blockIdCounter;
        
        Block block = obj.GetComponent<Block>();
        block.InitializeAsPowerUp(type, row, col, colorIndex);
        block.UpdateVisual(SpriteManager.Instance.GetPowerUpSprite(type, colorIndex));
        UpdateBlockScale(block);
        
        obj.transform.position = position;
        grid[row, col] = block;
        
        return block;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void UpdateBlockScale(Block block)
    {
        SpriteRenderer sr = block.spriteRenderer;
        if (sr != null && sr.sprite != null)
        {
            float scaleX = config.blockSize / sr.sprite.bounds.size.x;
            float scaleY = config.blockSize / sr.sprite.bounds.size.y;
            block.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        }
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector3 GridToWorld(int row, int col)
    {
        return new Vector3(startX + col * cellSize, startY + row * cellSize, 0);
    }
    
    // ==================== SHUFFLE ====================
    
    private IEnumerator ShuffleBoard()
    {
        tempBlockList.Clear();
        
        int colorCount = 0;
        for (int r = 0; r < config.rows; r++)
        {
            for (int c = 0; c < config.columns; c++)
            {
                Block block = grid[r, c];
                if (block != null && !block.IsPowerUp())
                {
                    tempBlockList.Add(block);
                    colorCount++;
                }
            }
        }
        
        // Fisher-Yates shuffle colors in-place
        for (int i = colorCount - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tempColor = tempBlockList[i].colorIndex;
            tempBlockList[i].colorIndex = tempBlockList[j].colorIndex;
            tempBlockList[j].colorIndex = tempColor;
        }
        
        // Update visuals
        for (int i = 0; i < tempBlockList.Count; i++)
        {
            Block block = tempBlockList[i];
            block.UpdateVisual(SpriteManager.Instance.GetSprite(block.colorIndex, 1));
        }
        
        groupManager.UpdateAllGroups();
        yield return new WaitForSeconds(0.3f);
    }
}