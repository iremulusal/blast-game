using NUnit.Framework;
using System.Collections.Generic;

/// <summary>
/// Edit Mode Tests - Unity Editor'da çalışır
/// 
/// Bu dosya BAĞIMSIZ çalışır - ana oyun kodlarına referans gerektirmez.
/// Tüm test edilecek logic burada kopyalanmıştır.
/// 
/// KURULUM:
/// 1. Assets/Tests/EditMode klasörüne koy
/// 2. Window > General > Test Runner aç
/// 3. EditMode sekmesinde "Run All" tıkla
/// </summary>
namespace BlastGame.Tests.EditMode
{
    #region Duplicated Types (Test için)
    
    // Ana oyundaki enum'ların kopyası - test bağımsızlığı için
    public enum TestPowerUpType
    {
        None = 0,
        RocketH = 1,
        RocketV = 2,
        Bomb = 3,
        Disco = 4
    }
    
    public enum TestCombinationType
    {
        None = 0,
        RocketRocket = 1,
        BombBomb = 2,
        DiscoDisco = 3,
        RocketBomb = 4,
        DiscoRocket = 5,
        DiscoBomb = 6
    }
    
    #endregion
    
    #region Logic Classes (Test edilecek mantık)
    
    /// <summary>
    /// PowerUpCombiner logic - Pure C# implementation
    /// </summary>
    public static class CombinationLogic
    {
        public static int GetTypeFlag(TestPowerUpType type)
        {
            switch (type)
            {
                case TestPowerUpType.RocketH:
                case TestPowerUpType.RocketV: return 1;
                case TestPowerUpType.Bomb: return 2;
                case TestPowerUpType.Disco: return 4;
                default: return 0;
            }
        }
        
        public static TestCombinationType GetCombinationType(TestPowerUpType typeA, TestPowerUpType typeB)
        {
            int flagA = GetTypeFlag(typeA);
            int flagB = GetTypeFlag(typeB);
            int combined = flagA | flagB;
            
            if (flagA == flagB)
            {
                if (flagA == 1) return TestCombinationType.RocketRocket;
                if (flagA == 2) return TestCombinationType.BombBomb;
                if (flagA == 4) return TestCombinationType.DiscoDisco;
            }
            
            if (combined == 3) return TestCombinationType.RocketBomb;
            if (combined == 5) return TestCombinationType.DiscoRocket;
            if (combined == 6) return TestCombinationType.DiscoBomb;
            
            return TestCombinationType.None;
        }
        
        public static List<(int row, int col)> GetRowTargets(int row, int columns)
        {
            var targets = new List<(int, int)>();
            for (int c = 0; c < columns; c++)
                targets.Add((row, c));
            return targets;
        }
        
        public static List<(int row, int col)> GetColumnTargets(int col, int rows)
        {
            var targets = new List<(int, int)>();
            for (int r = 0; r < rows; r++)
                targets.Add((r, col));
            return targets;
        }
        
        public static List<(int row, int col)> GetAreaTargets(int centerRow, int centerCol, int radius, int rows, int columns)
        {
            var targets = new List<(int, int)>();
            int rMin = System.Math.Max(0, centerRow - radius);
            int rMax = System.Math.Min(rows - 1, centerRow + radius);
            int cMin = System.Math.Max(0, centerCol - radius);
            int cMax = System.Math.Min(columns - 1, centerCol + radius);
            
            for (int r = rMin; r <= rMax; r++)
                for (int c = cMin; c <= cMax; c++)
                    targets.Add((r, c));
            return targets;
        }
    }
    
    /// <summary>
    /// PowerUpManager threshold logic
    /// </summary>
    public static class PowerUpThresholds
    {
        public const int ROCKET_THRESHOLD = 5;
        public const int BOMB_THRESHOLD = 7;
        public const int DISCO_THRESHOLD = 9;
        
        public static TestPowerUpType GetPowerUpForGroupSize(int groupSize)
        {
            if (groupSize < ROCKET_THRESHOLD) return TestPowerUpType.None;
            if (groupSize < BOMB_THRESHOLD) return TestPowerUpType.RocketH;
            if (groupSize < DISCO_THRESHOLD) return TestPowerUpType.Bomb;
            return TestPowerUpType.Disco;
        }
    }
    
    /// <summary>
    /// GroupManager BFS logic
    /// </summary>
    public static class GroupFinder
    {
        public static List<(int row, int col)> FindGroup(int?[,] grid, int startRow, int startCol, int rows, int cols)
        {
            var result = new List<(int, int)>();
            if (grid[startRow, startCol] == null) return result;
            
            int targetColor = grid[startRow, startCol].Value;
            var visited = new bool[rows, cols];
            var queue = new Queue<(int, int)>();
            
            queue.Enqueue((startRow, startCol));
            visited[startRow, startCol] = true;
            
            int[] dr = { 0, 0, -1, 1 };
            int[] dc = { 1, -1, 0, 0 };
            
            while (queue.Count > 0)
            {
                var (r, c) = queue.Dequeue();
                result.Add((r, c));
                
                for (int i = 0; i < 4; i++)
                {
                    int nr = r + dr[i];
                    int nc = c + dc[i];
                    
                    if (nr >= 0 && nr < rows && nc >= 0 && nc < cols)
                    {
                        if (!visited[nr, nc] && grid[nr, nc] == targetColor)
                        {
                            visited[nr, nc] = true;
                            queue.Enqueue((nr, nc));
                        }
                    }
                }
            }
            
            return result;
        }
        
        public static bool HasValidGroup(int?[,] grid, int rows, int cols, int minGroupSize = 2)
        {
            var visited = new bool[rows, cols];
            
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!visited[r, c] && grid[r, c] != null)
                    {
                        var group = FindGroupWithVisited(grid, r, c, rows, cols, visited);
                        if (group.Count >= minGroupSize) return true;
                    }
                }
            }
            return false;
        }
        
        private static List<(int, int)> FindGroupWithVisited(int?[,] grid, int startRow, int startCol, int rows, int cols, bool[,] visited)
        {
            var result = new List<(int, int)>();
            if (grid[startRow, startCol] == null) return result;
            
            int targetColor = grid[startRow, startCol].Value;
            var queue = new Queue<(int, int)>();
            
            queue.Enqueue((startRow, startCol));
            visited[startRow, startCol] = true;
            
            int[] dr = { 0, 0, -1, 1 };
            int[] dc = { 1, -1, 0, 0 };
            
            while (queue.Count > 0)
            {
                var (r, c) = queue.Dequeue();
                result.Add((r, c));
                
                for (int i = 0; i < 4; i++)
                {
                    int nr = r + dr[i];
                    int nc = c + dc[i];
                    
                    if (nr >= 0 && nr < rows && nc >= 0 && nc < cols)
                    {
                        if (!visited[nr, nc] && grid[nr, nc] == targetColor)
                        {
                            visited[nr, nc] = true;
                            queue.Enqueue((nr, nc));
                        }
                    }
                }
            }
            
            return result;
        }
    }
    
    /// <summary>
    /// Gravity logic
    /// </summary>
    public static class GravitySystem
    {
        public static int?[,] ApplyGravity(int?[,] grid, int rows, int columns)
        {
            var result = new int?[rows, columns];
            
            for (int col = 0; col < columns; col++)
            {
                int writeRow = 0;
                
                for (int row = 0; row < rows; row++)
                {
                    if (grid[row, col] != null)
                    {
                        result[writeRow, col] = grid[row, col];
                        writeRow++;
                    }
                }
            }
            
            return result;
        }
    }
    
    #endregion
    
    // ============================================================
    // TEST CLASSES
    // ============================================================
    
    [TestFixture]
    public class PowerUpCombinationTests
    {
        #region Combination Type Tests
        
        [Test]
        public void GetCombinationType_RocketH_RocketH_ReturnsRocketRocket()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.RocketH, TestPowerUpType.RocketH);
            Assert.AreEqual(TestCombinationType.RocketRocket, result);
        }
        
        [Test]
        public void GetCombinationType_RocketH_RocketV_ReturnsRocketRocket()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.RocketH, TestPowerUpType.RocketV);
            Assert.AreEqual(TestCombinationType.RocketRocket, result);
        }
        
        [Test]
        public void GetCombinationType_RocketV_RocketV_ReturnsRocketRocket()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.RocketV, TestPowerUpType.RocketV);
            Assert.AreEqual(TestCombinationType.RocketRocket, result);
        }
        
        [Test]
        public void GetCombinationType_Bomb_Bomb_ReturnsBombBomb()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Bomb, TestPowerUpType.Bomb);
            Assert.AreEqual(TestCombinationType.BombBomb, result);
        }
        
        [Test]
        public void GetCombinationType_Disco_Disco_ReturnsDiscoDisco()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Disco, TestPowerUpType.Disco);
            Assert.AreEqual(TestCombinationType.DiscoDisco, result);
        }
        
        [Test]
        public void GetCombinationType_RocketH_Bomb_ReturnsRocketBomb()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.RocketH, TestPowerUpType.Bomb);
            Assert.AreEqual(TestCombinationType.RocketBomb, result);
        }
        
        [Test]
        public void GetCombinationType_Bomb_RocketV_ReturnsRocketBomb()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Bomb, TestPowerUpType.RocketV);
            Assert.AreEqual(TestCombinationType.RocketBomb, result);
        }
        
        [Test]
        public void GetCombinationType_Disco_RocketH_ReturnsDiscoRocket()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Disco, TestPowerUpType.RocketH);
            Assert.AreEqual(TestCombinationType.DiscoRocket, result);
        }
        
        [Test]
        public void GetCombinationType_RocketV_Disco_ReturnsDiscoRocket()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.RocketV, TestPowerUpType.Disco);
            Assert.AreEqual(TestCombinationType.DiscoRocket, result);
        }
        
        [Test]
        public void GetCombinationType_Disco_Bomb_ReturnsDiscoBomb()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Disco, TestPowerUpType.Bomb);
            Assert.AreEqual(TestCombinationType.DiscoBomb, result);
        }
        
        [Test]
        public void GetCombinationType_Bomb_Disco_ReturnsDiscoBomb()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.Bomb, TestPowerUpType.Disco);
            Assert.AreEqual(TestCombinationType.DiscoBomb, result);
        }
        
        [Test]
        public void GetCombinationType_None_Rocket_ReturnsNone()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.None, TestPowerUpType.RocketH);
            Assert.AreEqual(TestCombinationType.None, result);
        }
        
        [Test]
        public void GetCombinationType_None_None_ReturnsNone()
        {
            var result = CombinationLogic.GetCombinationType(TestPowerUpType.None, TestPowerUpType.None);
            Assert.AreEqual(TestCombinationType.None, result);
        }
        
        #endregion
        
        #region Target Calculation Tests
        
        [Test]
        public void GetRowTargets_Row3_8Columns_Returns8Targets()
        {
            var targets = CombinationLogic.GetRowTargets(3, 8);
            
            Assert.AreEqual(8, targets.Count);
            for (int c = 0; c < 8; c++)
            {
                Assert.IsTrue(targets.Contains((3, c)), $"Missing target at (3, {c})");
            }
        }
        
        [Test]
        public void GetColumnTargets_Col5_10Rows_Returns10Targets()
        {
            var targets = CombinationLogic.GetColumnTargets(5, 10);
            
            Assert.AreEqual(10, targets.Count);
            for (int r = 0; r < 10; r++)
            {
                Assert.IsTrue(targets.Contains((r, 5)), $"Missing target at ({r}, 5)");
            }
        }
        
        [Test]
        public void GetAreaTargets_Center4_4_Radius1_8x8Board_Returns9Targets()
        {
            var targets = CombinationLogic.GetAreaTargets(4, 4, 1, 8, 8);
            Assert.AreEqual(9, targets.Count);
        }
        
        [Test]
        public void GetAreaTargets_Corner_0_0_Radius2_8x8Board_Returns9Targets()
        {
            var targets = CombinationLogic.GetAreaTargets(0, 0, 2, 8, 8);
            Assert.AreEqual(9, targets.Count);
        }
        
        [Test]
        public void GetAreaTargets_Center4_4_Radius2_8x8Board_Returns25Targets()
        {
            var targets = CombinationLogic.GetAreaTargets(4, 4, 2, 8, 8);
            Assert.AreEqual(25, targets.Count);
        }
        
        [Test]
        public void GetAreaTargets_Corner_7_7_Radius2_8x8Board_Returns9Targets()
        {
            var targets = CombinationLogic.GetAreaTargets(7, 7, 2, 8, 8);
            Assert.AreEqual(9, targets.Count);
        }
        
        #endregion
        
        #region RocketRocket Combination Tests
        
        [Test]
        public void RocketRocket_CombinesRowAndColumn_Returns15UniqueTargets()
        {
            int centerRow = 4;
            int centerCol = 4;
            int rows = 8;
            int columns = 8;
            
            var rowTargets = CombinationLogic.GetRowTargets(centerRow, columns);
            var colTargets = CombinationLogic.GetColumnTargets(centerCol, rows);
            
            var allTargets = new HashSet<(int, int)>(rowTargets);
            foreach (var t in colTargets)
                allTargets.Add(t);
            
            // 8 (row) + 8 (column) - 1 (intersection at 4,4) = 15
            Assert.AreEqual(15, allTargets.Count);
        }
        
        #endregion
    }
    
    [TestFixture]
    public class PowerUpThresholdTests
    {
        [Test]
        public void GroupOf2_ReturnsNone()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(2);
            Assert.AreEqual(TestPowerUpType.None, result);
        }
        
        [Test]
        public void GroupOf4_ReturnsNone()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(4);
            Assert.AreEqual(TestPowerUpType.None, result);
        }
        
        [Test]
        public void GroupOf5_ReturnsRocket()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(5);
            Assert.AreEqual(TestPowerUpType.RocketH, result);
        }
        
        [Test]
        public void GroupOf6_ReturnsRocket()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(6);
            Assert.AreEqual(TestPowerUpType.RocketH, result);
        }
        
        [Test]
        public void GroupOf7_ReturnsBomb()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(7);
            Assert.AreEqual(TestPowerUpType.Bomb, result);
        }
        
        [Test]
        public void GroupOf8_ReturnsBomb()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(8);
            Assert.AreEqual(TestPowerUpType.Bomb, result);
        }
        
        [Test]
        public void GroupOf9_ReturnsDisco()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(9);
            Assert.AreEqual(TestPowerUpType.Disco, result);
        }
        
        [Test]
        public void GroupOf15_ReturnsDisco()
        {
            var result = PowerUpThresholds.GetPowerUpForGroupSize(15);
            Assert.AreEqual(TestPowerUpType.Disco, result);
        }
    }
    
    [TestFixture]
    public class GroupManagerTests
    {
        [Test]
        public void FindGroup_SingleBlock_ReturnsGroupOf1()
        {
            var grid = new int?[8, 8];
            grid[4, 4] = 0;
            
            var group = GroupFinder.FindGroup(grid, 4, 4, 8, 8);
            
            Assert.AreEqual(1, group.Count);
        }
        
        [Test]
        public void FindGroup_HorizontalLine5_ReturnsGroupOf5()
        {
            var grid = new int?[8, 8];
            for (int c = 0; c < 5; c++)
                grid[3, c] = 1;
            
            var group = GroupFinder.FindGroup(grid, 3, 0, 8, 8);
            
            Assert.AreEqual(5, group.Count);
        }
        
        [Test]
        public void FindGroup_VerticalLine4_ReturnsGroupOf4()
        {
            var grid = new int?[8, 8];
            for (int r = 2; r < 6; r++)
                grid[r, 5] = 2;
            
            var group = GroupFinder.FindGroup(grid, 2, 5, 8, 8);
            
            Assert.AreEqual(4, group.Count);
        }
        
        [Test]
        public void FindGroup_LShape_ReturnsGroupOf5()
        {
            var grid = new int?[8, 8];
            grid[0, 0] = 0;
            grid[1, 0] = 0;
            grid[2, 0] = 0;
            grid[2, 1] = 0;
            grid[2, 2] = 0;
            
            var group = GroupFinder.FindGroup(grid, 0, 0, 8, 8);
            
            Assert.AreEqual(5, group.Count);
        }
        
        [Test]
        public void FindGroup_Diagonal_NotConnected()
        {
            var grid = new int?[8, 8];
            grid[0, 0] = 0;
            grid[1, 1] = 0; // Diagonal - should NOT connect
            
            var group = GroupFinder.FindGroup(grid, 0, 0, 8, 8);
            
            Assert.AreEqual(1, group.Count, "Diagonal blocks should NOT be connected");
        }
        
        [Test]
        public void FindGroup_DifferentColors_NotConnected()
        {
            var grid = new int?[8, 8];
            grid[0, 0] = 0;
            grid[0, 1] = 1; // Different color
            grid[0, 2] = 0;
            
            var group = GroupFinder.FindGroup(grid, 0, 0, 8, 8);
            
            Assert.AreEqual(1, group.Count, "Different colors should NOT connect");
        }
        
        [Test]
        public void FindGroup_3x3Region_ReturnsGroupOf9()
        {
            var grid = new int?[8, 8];
            for (int r = 2; r <= 4; r++)
                for (int c = 2; c <= 4; c++)
                    grid[r, c] = 3;
            
            var group = GroupFinder.FindGroup(grid, 3, 3, 8, 8);
            
            Assert.AreEqual(9, group.Count);
        }
        
        [Test]
        public void HasValidGroup_WithPair_ReturnsTrue()
        {
            var grid = new int?[4, 4];
            grid[0, 0] = 0;
            grid[0, 1] = 0;
            
            bool result = GroupFinder.HasValidGroup(grid, 4, 4);
            
            Assert.IsTrue(result);
        }
        
        [Test]
        public void HasValidGroup_AllDifferent_ReturnsFalse()
        {
            var grid = new int?[4, 4];
            grid[0, 0] = 0;
            grid[0, 1] = 1;
            grid[1, 0] = 2;
            grid[1, 1] = 3;
            
            bool result = GroupFinder.HasValidGroup(grid, 4, 4);
            
            Assert.IsFalse(result);
        }
    }
    
    [TestFixture]
    public class GravityTests
    {
        [Test]
        public void ApplyGravity_SingleGap_BlockFalls()
        {
            var grid = new int?[4, 1];
            grid[0, 0] = null;
            grid[1, 0] = 1;
            grid[2, 0] = null;
            grid[3, 0] = null;
            
            var result = GravitySystem.ApplyGravity(grid, 4, 1);
            
            Assert.AreEqual(1, result[0, 0], "Block should fall to row 0");
            Assert.IsNull(result[1, 0]);
        }
        
        [Test]
        public void ApplyGravity_MultipleBlocks_AllFallCorrectly()
        {
            var grid = new int?[5, 1];
            grid[0, 0] = null;
            grid[1, 0] = 1;
            grid[2, 0] = null;
            grid[3, 0] = 2;
            grid[4, 0] = 3;
            
            var result = GravitySystem.ApplyGravity(grid, 5, 1);
            
            Assert.AreEqual(1, result[0, 0]);
            Assert.AreEqual(2, result[1, 0]);
            Assert.AreEqual(3, result[2, 0]);
            Assert.IsNull(result[3, 0]);
            Assert.IsNull(result[4, 0]);
        }
        
        [Test]
        public void ApplyGravity_NoGaps_NoChange()
        {
            var grid = new int?[3, 1];
            grid[0, 0] = 1;
            grid[1, 0] = 2;
            grid[2, 0] = 3;
            
            var result = GravitySystem.ApplyGravity(grid, 3, 1);
            
            Assert.AreEqual(1, result[0, 0]);
            Assert.AreEqual(2, result[1, 0]);
            Assert.AreEqual(3, result[2, 0]);
        }
        
        [Test]
        public void ApplyGravity_AllEmpty_StaysEmpty()
        {
            var grid = new int?[4, 1];
            
            var result = GravitySystem.ApplyGravity(grid, 4, 1);
            
            for (int r = 0; r < 4; r++)
                Assert.IsNull(result[r, 0]);
        }
        
        [Test]
        public void ApplyGravity_MultipleColumns_IndependentGravity()
        {
            var grid = new int?[3, 3];
            // Column 0: block at top
            grid[2, 0] = 0;
            // Column 1: block at middle
            grid[1, 1] = 1;
            // Column 2: blocks at bottom and top
            grid[0, 2] = 2;
            grid[2, 2] = 3;
            
            var result = GravitySystem.ApplyGravity(grid, 3, 3);
            
            Assert.AreEqual(0, result[0, 0], "Col 0: block should fall to bottom");
            Assert.AreEqual(1, result[0, 1], "Col 1: block should fall to bottom");
            Assert.AreEqual(2, result[0, 2], "Col 2: first block stays at bottom");
            Assert.AreEqual(3, result[1, 2], "Col 2: second block falls to row 1");
        }
    }
}
