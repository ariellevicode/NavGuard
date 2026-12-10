using NavGuard.MathCore;
using Xunit;

namespace NavGuard.Tests;

public class MatrixTests
{
    private const int P = 12;

    private static Matrix M(double[,] v) => new Matrix(v);

    // ---------- constructors ----------

    [Fact]
    public void Constructor_Size_SetsRowsColsAndZeros()
    {
        var m = new Matrix(2, 3);
        Assert.Equal(2, m.Rows);
        Assert.Equal(3, m.Cols);
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 3; j++)
                Assert.Equal(0.0, m[i, j]);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(-1, 2)]
    public void Constructor_Size_NonPositive_Throws(int rows, int cols)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Matrix(rows, cols));
    }

    [Fact]
    public void Constructor_Array_CopiesValues()
    {
        var m = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        Assert.Equal(2, m.Rows);
        Assert.Equal(3, m.Cols);
        Assert.Equal(1.0, m[0, 0]);
        Assert.Equal(3.0, m[0, 2]);
        Assert.Equal(4.0, m[1, 0]);
        Assert.Equal(6.0, m[1, 2]);
    }

    [Fact]
    public void Constructor_Array_IsIndependentOfSourceArray()
    {
        var source = new double[,] { { 1, 2 }, { 3, 4 } };
        var m = new Matrix(source);
        source[0, 0] = 99;
        Assert.Equal(1.0, m[0, 0]);
    }

    [Fact]
    public void Constructor_Array_Empty_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Matrix(new double[0, 3]));
    }

    // ---------- indexer ----------

    [Fact]
    public void Indexer_SetThenGet()
    {
        var m = new Matrix(2, 2);
        m[1, 0] = 7.5;
        Assert.Equal(7.5, m[1, 0]);
        Assert.Equal(0.0, m[0, 1]);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(2, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 2)]
    public void Indexer_OutOfRange_Throws(int row, int col)
    {
        var m = new Matrix(2, 2);
        Assert.Throws<IndexOutOfRangeException>(() => m[row, col]);
        Assert.Throws<IndexOutOfRangeException>(() => m[row, col] = 1.0);
    }

    // ---------- FromColumn / ToVector3D ----------

    [Fact]
    public void FromColumn_Makes3x1()
    {
        var m = Matrix.FromColumn(new Vector3D(1, 2, 3));
        Assert.Equal(3, m.Rows);
        Assert.Equal(1, m.Cols);
        Assert.Equal(1.0, m[0, 0]);
        Assert.Equal(2.0, m[1, 0]);
        Assert.Equal(3.0, m[2, 0]);
    }

    [Fact]
    public void ToVector3D_RoundTrip()
    {
        var v = Matrix.FromColumn(new Vector3D(1, -2, 3)).ToVector3D();
        Assert.Equal(1.0, v.X);
        Assert.Equal(-2.0, v.Y);
        Assert.Equal(3.0, v.Z);
    }

    [Fact]
    public void ToVector3D_WrongSize_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new Matrix(2, 2).ToVector3D());
        Assert.Throws<InvalidOperationException>(() => new Matrix(1, 3).ToVector3D());
    }

    // ---------- Skew ----------

    [Fact]
    public void Skew_KnownMatrix()
    {
        var expected = M(new double[,]
        {
            {  0, -3,  2 },
            {  3,  0, -1 },
            { -2,  1,  0 },
        });
        Assert.True(Matrix.Skew(new Vector3D(1, 2, 3)).ApproxEquals(expected));
    }

    [Fact]
    public void Skew_TimesV_EqualsCrossProduct()
    {
        var u = new Vector3D(1, 2, 3);
        var v = new Vector3D(4, 5, 6);
        var byMatrix = (Matrix.Skew(u) * Matrix.FromColumn(v)).ToVector3D();
        var byCross = u.Cross(v);
        Assert.Equal(byCross.X, byMatrix.X, P);
        Assert.Equal(byCross.Y, byMatrix.Y, P);
        Assert.Equal(byCross.Z, byMatrix.Z, P);
    }

    [Fact]
    public void Skew_TransposeIsNegative()
    {
        var S = Matrix.Skew(new Vector3D(1, -2, 0.5));
        Assert.True(S.Transpose().ApproxEquals(S * -1.0));
    }

    // ---------- ApproxEquals ----------

    [Fact]
    public void ApproxEquals_WithinTolerance_True()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var b = M(new double[,] { { 1 + 1e-12, 2 }, { 3, 4 } });
        Assert.True(a.ApproxEquals(b));
    }

    [Fact]
    public void ApproxEquals_OutsideTolerance_False()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var b = M(new double[,] { { 1, 2 }, { 3, 4.001 } });
        Assert.False(a.ApproxEquals(b));
        Assert.True(a.ApproxEquals(b, 0.01));
    }

    [Fact]
    public void ApproxEquals_DifferentSize_False()
    {
        Assert.False(new Matrix(2, 3).ApproxEquals(new Matrix(3, 2)));
    }

    [Fact]
    public void ApproxEquals_NaN_False()
    {
        var a = M(new double[,] { { double.NaN } });
        Assert.False(a.ApproxEquals(a));
    }

    // ---------- Identity ----------

    [Fact]
    public void Identity_OnesOnDiagonalZerosElsewhere()
    {
        var I = Matrix.Identity(3);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                Assert.Equal(i == j ? 1.0 : 0.0, I[i, j]);
    }

    // ---------- + and - ----------

    [Fact]
    public void Add_IsElementWise()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var b = M(new double[,] { { 10, 20 }, { 30, 40 } });
        Assert.True((a + b).ApproxEquals(M(new double[,] { { 11, 22 }, { 33, 44 } })));
    }

    [Fact]
    public void Subtract_IsElementWise()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var b = M(new double[,] { { 10, 20 }, { 30, 40 } });
        Assert.True((b - a).ApproxEquals(M(new double[,] { { 9, 18 }, { 27, 36 } })));
    }

    [Fact]
    public void AddSubtract_SizeMismatch_Throws()
    {
        var a = new Matrix(2, 2);
        var b = new Matrix(2, 3);
        Assert.Throws<ArgumentException>(() => a + b);
        Assert.Throws<ArgumentException>(() => a - b);
    }

    [Fact]
    public void Add_DoesNotChangeInputs()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        _ = a + a;
        Assert.Equal(1.0, a[0, 0]);
    }

    // ---------- scalar ----------

    [Fact]
    public void MultiplyByScalar_BothSidesGiveSameResult()
    {
        var a = M(new double[,] { { 1, -2 }, { 3, 4 } });
        var expected = M(new double[,] { { 2, -4 }, { 6, 8 } });
        Assert.True((a * 2.0).ApproxEquals(expected));
        Assert.True((2.0 * a).ApproxEquals(expected));
    }

    // ---------- matrix * matrix ----------

    [Fact]
    public void Multiply_KnownValue()
    {
        var a = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });         // 2x3
        var b = M(new double[,] { { 7, 8 }, { 9, 10 }, { 11, 12 } });  // 3x2
        var expected = M(new double[,] { { 58, 64 }, { 139, 154 } });  // 2x2
        var c = a * b;
        Assert.Equal(2, c.Rows);
        Assert.Equal(2, c.Cols);
        Assert.True(c.ApproxEquals(expected));
    }

    [Fact]
    public void Multiply_ByIdentity_ReturnsSame()
    {
        var a = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        Assert.True((Matrix.Identity(2) * a).ApproxEquals(a));
        Assert.True((a * Matrix.Identity(3)).ApproxEquals(a));
    }

    [Fact]
    public void Multiply_InnerSizeMismatch_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Matrix(2, 3) * new Matrix(2, 3));
    }

    [Fact]
    public void Multiply_IsNotCommutative()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var b = M(new double[,] { { 0, 1 }, { 1, 0 } });
        Assert.False((a * b).ApproxEquals(b * a));
    }

    // ---------- Clone ----------

    [Fact]
    public void Clone_IsEqualButIndependent()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        var c = a.Clone();
        Assert.True(c.ApproxEquals(a));
        c[0, 0] = 99;
        Assert.Equal(1.0, a[0, 0]);
    }

    // ---------- Transpose ----------

    [Fact]
    public void Transpose_SwapsRowsAndCols()
    {
        var a = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        var t = a.Transpose();
        Assert.Equal(3, t.Rows);
        Assert.Equal(2, t.Cols);
        Assert.True(t.ApproxEquals(M(new double[,] { { 1, 4 }, { 2, 5 }, { 3, 6 } })));
    }

    [Fact]
    public void Transpose_Twice_ReturnsOriginal()
    {
        var a = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        Assert.True(a.Transpose().Transpose().ApproxEquals(a));
    }

    [Fact]
    public void Transpose_OfProduct_IsReversedProductOfTransposes()
    {
        var a = M(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        var b = M(new double[,] { { 7, 8 }, { 9, 10 }, { 11, 12 } });
        Assert.True((a * b).Transpose().ApproxEquals(b.Transpose() * a.Transpose()));
    }

    // ---------- ToString ----------

    [Fact]
    public void ToString_OneRowPerLine()
    {
        var a = M(new double[,] { { 1, 2 }, { 3, 4 } });
        Assert.Equal("[1 2]" + Environment.NewLine + "[3 4]", a.ToString());
    }
}
