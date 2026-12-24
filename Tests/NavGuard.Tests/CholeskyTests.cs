using NavGuard.MathCore;
using Xunit;
using MN = MathNet.Numerics.LinearAlgebra;

namespace NavGuard.Tests;

public class CholeskyTests
{
    // Classic textbook example: A = L * L^T with integer L
    private static readonly Matrix A = new Matrix(new double[,]
    {
        {   4,  12, -16 },
        {  12,  37, -43 },
        { -16, -43,  98 },
    });

    private static readonly Matrix ExpectedL = new Matrix(new double[,]
    {
        {  2, 0, 0 },
        {  6, 1, 0 },
        { -8, 5, 3 },
    });

    private static Matrix Column(params double[] values)
    {
        var m = new Matrix(values.Length, 1);
        for (int i = 0; i < values.Length; i++)
            m[i, 0] = values[i];
        return m;
    }

    // ---------- Decompose ----------

    [Fact]
    public void Decompose_KnownMatrix_GivesKnownL()
    {
        Assert.True(Cholesky.Decompose(A).ApproxEquals(ExpectedL));
    }

    [Fact]
    public void Decompose_LTimesLTranspose_GivesBackA()
    {
        var L = Cholesky.Decompose(A);
        Assert.True((L * L.Transpose()).ApproxEquals(A));
    }

    [Fact]
    public void Decompose_IsLowerTriangularWithPositiveDiagonal()
    {
        var L = Cholesky.Decompose(A);
        for (int i = 0; i < 3; i++)
        {
            Assert.True(L[i, i] > 0);
            for (int j = i + 1; j < 3; j++)
                Assert.Equal(0.0, L[i, j]);
        }
    }

    [Fact]
    public void Decompose_Identity_GivesIdentity()
    {
        Assert.True(Cholesky.Decompose(Matrix.Identity(4)).ApproxEquals(Matrix.Identity(4)));
    }

    [Fact]
    public void Decompose_DoesNotChangeInput()
    {
        var copy = A.Clone();
        Cholesky.Decompose(copy);
        Assert.True(copy.ApproxEquals(A));
    }

    [Fact]
    public void Decompose_NotSquare_Throws()
    {
        Assert.Throws<ArgumentException>(() => Cholesky.Decompose(new Matrix(2, 3)));
    }

    [Fact]
    public void Decompose_NotSymmetric_Throws()
    {
        var m = new Matrix(new double[,] { { 4, 1 }, { 2, 3 } });
        Assert.Throws<ArgumentException>(() => Cholesky.Decompose(m));
    }

    [Fact]
    public void Decompose_NotPositiveDefinite_Throws()
    {
        var m = new Matrix(new double[,] { { 1, 2 }, { 2, 1 } }); // eigenvalues 3 and -1
        Assert.Throws<InvalidOperationException>(() => Cholesky.Decompose(m));
    }

    [Fact]
    public void Decompose_Zero_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Cholesky.Decompose(new Matrix(2, 2)));
    }

    // ---------- Forward / Back substitution ----------

    [Fact]
    public void ForwardSubstitution_KnownValue()
    {
        // L * y = (1,2,3)  ->  y = (0.5, -1, 4)
        var y = Cholesky.ForwardSubstitution(ExpectedL, Column(1, 2, 3));
        Assert.True(y.ApproxEquals(Column(0.5, -1, 4)));
    }

    [Fact]
    public void ForwardSubstitution_ResultSatisfiesLy_EqualsB()
    {
        var b = Column(1, 2, 3);
        var y = Cholesky.ForwardSubstitution(ExpectedL, b);
        Assert.True((ExpectedL * y).ApproxEquals(b));
    }

    [Fact]
    public void BackSubstitution_ResultSatisfiesLTx_EqualsY()
    {
        var y = Column(0.5, -1, 4);
        var x = Cholesky.BackSubstitution(ExpectedL, y);
        Assert.True((ExpectedL.Transpose() * x).ApproxEquals(y));
    }

    [Fact]
    public void Substitution_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => Cholesky.ForwardSubstitution(null!, Column(1)));
        Assert.Throws<ArgumentNullException>(() => Cholesky.ForwardSubstitution(Matrix.Identity(1), null!));
        Assert.Throws<ArgumentNullException>(() => Cholesky.BackSubstitution(null!, Column(1)));
        Assert.Throws<ArgumentNullException>(() => Cholesky.BackSubstitution(Matrix.Identity(1), null!));
    }

    [Fact]
    public void Substitution_WrongSizes_Throw()
    {
        Assert.Throws<ArgumentException>(() => Cholesky.ForwardSubstitution(new Matrix(2, 3), Column(1, 2)));
        Assert.Throws<ArgumentException>(() => Cholesky.ForwardSubstitution(ExpectedL, Column(1, 2)));
        Assert.Throws<ArgumentException>(() => Cholesky.BackSubstitution(new Matrix(2, 3), Column(1, 2)));
        Assert.Throws<ArgumentException>(() => Cholesky.BackSubstitution(ExpectedL, Column(1, 2)));
    }

    // ---------- Solve ----------

    [Fact]
    public void Solve_KnownValue()
    {
        // x = (343/12, -23/3, 4/3)
        var x = Cholesky.Solve(A, Column(1, 2, 3));
        Assert.True(x.ApproxEquals(Column(343.0 / 12, -23.0 / 3, 4.0 / 3), 1e-9));
    }

    [Fact]
    public void Solve_ResultSatisfiesAx_EqualsB()
    {
        var b = Column(1, 2, 3);
        var x = Cholesky.Solve(A, b);
        Assert.True((A * x).ApproxEquals(b, 1e-9));
    }

    [Fact]
    public void Solve_SeveralRightHandSides_AtOnce()
    {
        // b has 2 columns: each is solved separately
        var b = new Matrix(new double[,] { { 1, 4 }, { 2, 5 }, { 3, 6 } });
        var x = Cholesky.Solve(A, b);
        Assert.Equal(2, x.Cols);
        Assert.True((A * x).ApproxEquals(b, 1e-9));
    }

    [Fact]
    public void Solve_WithIdentityRightHandSide_GivesInverse()
    {
        var inv = Cholesky.Solve(A, Matrix.Identity(3));
        Assert.True((A * inv).ApproxEquals(Matrix.Identity(3), 1e-9));
    }

    // ---------- MathNet oracle (random SPD matrices) ----------

    private static (Matrix ours, MN.Matrix<double> theirs) RandomSpd(int n, Random rng)
    {
        // B * B^T + n*I is always symmetric positive definite
        var B = MN.Matrix<double>.Build.Dense(n, n, (i, j) => rng.NextDouble() * 2 - 1);
        var spd = B * B.Transpose() + MN.Matrix<double>.Build.DenseIdentity(n) * n;

        var ours = new Matrix(n, n);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                ours[i, j] = spd[i, j];
        return (ours, spd);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(15)] // ESKF state size
    public void Decompose_MatchesMathNet(int n)
    {
        var rng = new Random(42);
        for (int trial = 0; trial < 10; trial++)
        {
            var (ours, theirs) = RandomSpd(n, rng);
            var L = Cholesky.Decompose(ours);
            var Lref = theirs.Cholesky().Factor;

            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    Assert.Equal(Lref[i, j], L[i, j], 9);
        }
    }

    [Theory]
    [InlineData(6)]
    [InlineData(15)]
    public void Solve_MatchesMathNet(int n)
    {
        var rng = new Random(42);
        var (ours, theirs) = RandomSpd(n, rng);

        var bRef = MN.Vector<double>.Build.Dense(n, i => rng.NextDouble() * 10 - 5);
        var b = new Matrix(n, 1);
        for (int i = 0; i < n; i++)
            b[i, 0] = bRef[i];

        var x = Cholesky.Solve(ours, b);
        var xRef = theirs.Cholesky().Solve(bRef);

        for (int i = 0; i < n; i++)
            Assert.Equal(xRef[i], x[i, 0], 9);
    }
}
