using NavGuard.MathCore;
using Xunit;
using MN = MathNet.Numerics.LinearAlgebra;

namespace NavGuard.Tests;

public class MatrixBlockTests
{
    // rows x cols matrix filled with 1, 2, 3, ... row by row: every cell is unique
    private static Matrix Counting(int rows, int cols)
    {
        var m = new Matrix(rows, cols);
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                m[i, j] = i * cols + j + 1;
        return m;
    }

    // ---------- GetBlock ----------

    [Fact]
    public void GetBlock_KnownValue()
    {
        var block = Counting(4, 4).GetBlock(1, 2, 2, 2);
        Assert.True(block.ApproxEquals(new Matrix(new double[,] { { 7, 8 }, { 11, 12 } })));
    }

    [Fact]
    public void GetBlock_IsACopy()
    {
        var m = Counting(4, 4);
        var block = m.GetBlock(1, 2, 2, 2);
        block[0, 0] = 99;
        Assert.Equal(7.0, m[1, 2]);
    }

    [Fact]
    public void GetBlock_FromColumn_GivesVector()
    {
        // error state 15x1, velocity part starts at row 3
        Vector3D dv = Counting(15, 1).GetBlock(3, 0, 3, 1).ToVector3D();
        Assert.Equal(4.0, dv.X);
        Assert.Equal(5.0, dv.Y);
        Assert.Equal(6.0, dv.Z);
    }

    [Theory]
    [InlineData(-1, 0, 3, 3)]
    [InlineData(0, -1, 3, 3)]
    [InlineData(13, 0, 3, 3)]
    [InlineData(0, 13, 3, 3)]
    [InlineData(0, 0, 0, 3)]
    [InlineData(0, 0, 3, 0)]
    public void GetBlock_DoesNotFit_Throws(int row, int col, int rows, int cols)
    {
        var m = new Matrix(15, 15);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.GetBlock(row, col, rows, cols));
    }

    // ---------- SetBlock ----------

    [Fact]
    public void SetBlock_KnownValue()
    {
        var m = Counting(4, 4);
        m.SetBlock(2, 0, new Matrix(new double[,] { { -1, -2 }, { -3, -4 } }));
        var expected = new Matrix(new double[,]
        {
            { 1, 2, 3, 4 }, { 5, 6, 7, 8 }, { -1, -2, 11, 12 }, { -3, -4, 15, 16 },
        });
        Assert.True(m.ApproxEquals(expected));
    }

    [Fact]
    public void SetBlock_NotSquareTarget_ChangesOnlyTheBlock()
    {
        // 3x15, like the GPS matrix H: catches Rows used instead of Cols
        var m = new Matrix(3, 15);
        m.SetBlock(0, 12, Matrix.Identity(3));
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 15; j++)
                Assert.Equal(j == 12 + i ? 1.0 : 0.0, m[i, j]);
    }

    [Fact]
    public void SetBlock_CopiesTheValues()
    {
        var m = new Matrix(15, 15);
        var block = Matrix.Identity(3);
        m.SetBlock(12, 12, block);          // last block that still fits
        block[0, 0] = 99;
        Assert.Equal(1.0, m[12, 12]);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(13, 0)]
    [InlineData(0, 13)]
    public void SetBlock_DoesNotFit_ThrowsAndChangesNothing(int row, int col)
    {
        var m = Counting(15, 15);
        var before = m.Clone();
        Assert.Throws<ArgumentOutOfRangeException>(() => m.SetBlock(row, col, Matrix.Identity(3)));
        Assert.True(m.ApproxEquals(before));
    }

    [Fact]
    public void SetBlock_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Matrix(3, 3).SetBlock(0, 0, null!));
    }

    // ---------- both, against MathNet ----------

    [Fact]
    public void Blocks_MatchMathNet()
    {
        var rng = new Random(42);
        for (int t = 0; t < 200; t++)
        {
            int R = rng.Next(1, 16), C = rng.Next(1, 16);
            int r = rng.Next(1, R + 1), c = rng.Next(1, C + 1);
            int row = rng.Next(0, R - r + 1), col = rng.Next(0, C - c + 1);
            var mine = Counting(R, C);
            var oracle = MN.Matrix<double>.Build.Dense(R, C, (i, j) => mine[i, j]);

            // note MathNet's order: rowIndex, rowCount, columnIndex, columnCount
            AssertSame(oracle.SubMatrix(row, r, col, c), mine.GetBlock(row, col, r, c));

            var block = Counting(r, c) * -1.0;
            mine.SetBlock(row, col, block);
            oracle.SetSubMatrix(row, col, MN.Matrix<double>.Build.Dense(r, c, (i, j) => block[i, j]));
            AssertSame(oracle, mine);
        }
    }

    private static void AssertSame(MN.Matrix<double> expected, Matrix actual)
    {
        Assert.Equal(expected.RowCount, actual.Rows);
        Assert.Equal(expected.ColumnCount, actual.Cols);
        for (int i = 0; i < actual.Rows; i++)
            for (int j = 0; j < actual.Cols; j++)
                Assert.Equal(expected[i, j], actual[i, j]);
    }
}
