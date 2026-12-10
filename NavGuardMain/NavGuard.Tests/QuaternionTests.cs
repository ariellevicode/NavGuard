using NavGuard.MathCore;
using Xunit;

namespace NavGuard.Tests;

public class QuaternionTests
{
    private const int P = 9;
    private static readonly double S = Math.Sqrt(0.5); // cos(45°) = sin(45°)

    // Common rotations (body -> NED)
    private static readonly Quaternion Yaw90 = new Quaternion(S, 0, 0, S);   // nose North -> East
    private static readonly Quaternion Roll90 = new Quaternion(S, S, 0, 0);  // right wing -> Down

    private static void AssertVec(Vector3D expected, Vector3D actual, int precision = P)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Z, actual.Z, precision);
    }

    private static void AssertQuat(Quaternion expected, Quaternion actual, int precision = P)
    {
        Assert.Equal(expected.W, actual.W, precision);
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Z, actual.Z, precision);
    }

    // ---------- basics ----------

    [Fact]
    public void Constructor_StoresComponents()
    {
        var q = new Quaternion(1, 2, 3, 4);
        Assert.Equal(1.0, q.W);
        Assert.Equal(2.0, q.X);
        Assert.Equal(3.0, q.Y);
        Assert.Equal(4.0, q.Z);
    }

    [Fact]
    public void Identity_IsOneZeroZeroZero()
    {
        AssertQuat(new Quaternion(1, 0, 0, 0), Quaternion.Identity);
    }

    [Fact]
    public void Norm_KnownValue()
    {
        Assert.Equal(Math.Sqrt(30), new Quaternion(1, 2, 3, 4).Norm(), P);
    }

    [Fact]
    public void Normalize_GivesUnitNorm()
    {
        Assert.Equal(1.0, new Quaternion(1, 2, 3, 4).Normalize().Norm(), P);
    }

    [Fact]
    public void Normalize_KeepsDirection()
    {
        var n = new Quaternion(2, 0, 0, 2).Normalize();
        AssertQuat(new Quaternion(S, 0, 0, S), n);
    }

    [Fact]
    public void Normalize_ZeroQuaternion_ReturnsIdentity()
    {
        AssertQuat(Quaternion.Identity, new Quaternion(0, 0, 0, 0).Normalize());
    }

    [Fact]
    public void Conjugate_FlipsVectorPart()
    {
        AssertQuat(new Quaternion(1, -2, -3, -4), new Quaternion(1, 2, 3, 4).Conjugate());
    }

    // ---------- multiplication (Hamilton) ----------

    [Fact]
    public void Multiply_ByIdentity_ReturnsSame()
    {
        var q = new Quaternion(1, 2, 3, 4);
        AssertQuat(q, Quaternion.Identity * q);
        AssertQuat(q, q * Quaternion.Identity);
    }

    [Fact]
    public void Multiply_IJ_IsK_AndJI_IsMinusK()
    {
        var i = new Quaternion(0, 1, 0, 0);
        var j = new Quaternion(0, 0, 1, 0);
        AssertQuat(new Quaternion(0, 0, 0, 1), i * j);
        AssertQuat(new Quaternion(0, 0, 0, -1), j * i);
    }

    [Fact]
    public void Multiply_ISquared_IsMinusOne()
    {
        var i = new Quaternion(0, 1, 0, 0);
        AssertQuat(new Quaternion(-1, 0, 0, 0), i * i);
    }

    [Fact]
    public void Multiply_ByConjugate_GivesNormSquared()
    {
        var q = new Quaternion(1, 2, 3, 4);
        AssertQuat(new Quaternion(30, 0, 0, 0), q * q.Conjugate());
    }

    [Fact]
    public void Multiply_KnownValue()
    {
        // (1,2,3,4) * (5,6,7,8) = (-60, 12, 30, 24)
        AssertQuat(new Quaternion(-60, 12, 30, 24), new Quaternion(1, 2, 3, 4) * new Quaternion(5, 6, 7, 8));
    }

    // ---------- RotateVector ----------

    [Fact]
    public void RotateVector_Identity_LeavesVectorUnchanged()
    {
        var v = new Vector3D(1, 2, 3);
        AssertVec(v, Quaternion.Identity.RotateVector(v));
    }

    [Fact]
    public void RotateVector_Yaw90_NoseGoesEast()
    {
        AssertVec(new Vector3D(0, 1, 0), Yaw90.RotateVector(new Vector3D(1, 0, 0)));
    }

    [Fact]
    public void RotateVector_Roll90_RightWingGoesDown()
    {
        AssertVec(new Vector3D(0, 0, 1), Roll90.RotateVector(new Vector3D(0, 1, 0)));
    }

    [Fact]
    public void RotateVector_KeepsLength()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        var v = new Vector3D(1, 2, 3);
        Assert.Equal(v.Norm(), q.RotateVector(v).Norm(), P);
    }

    [Fact]
    public void RotateVector_KnownValue()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        AssertVec(new Vector3D(1.8, 2.0, 2.6), q.RotateVector(new Vector3D(1, 2, 3)));
    }

    [Fact]
    public void RotateVector_ThenConjugate_ReturnsOriginal()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        var v = new Vector3D(1, 2, 3);
        AssertVec(v, q.Conjugate().RotateVector(q.RotateVector(v)));
    }

    // ---------- Integrate ----------

    [Fact]
    public void Integrate_ZeroRate_StaysTheSame()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        AssertQuat(q, q.Integrate(Vector3D.Zero, 0.01));
    }

    [Fact]
    public void Integrate_YawRate_ForOneSecond_TurnsNinetyDegrees()
    {
        var q = Quaternion.Identity;
        var omega = new Vector3D(0, 0, Math.PI / 2); // 90°/s about body z
        for (int k = 0; k < 100; k++)
            q = q.Integrate(omega, 0.01);

        AssertQuat(Yaw90, q);
        AssertVec(new Vector3D(0, 1, 0), q.RotateVector(new Vector3D(1, 0, 0)));
    }

    [Fact]
    public void Integrate_OneBigStep_EqualsManySmallSteps()
    {
        // constant rate about a fixed axis: the exact formula does not depend on the step size
        var omega = new Vector3D(0.3, -0.2, 0.5);
        var big = Quaternion.Identity.Integrate(omega, 1.0);

        var small = Quaternion.Identity;
        for (int k = 0; k < 100; k++)
            small = small.Integrate(omega, 0.01);

        AssertQuat(big, small);
    }

    [Fact]
    public void Integrate_ResultIsNormalized()
    {
        var q = Quaternion.Identity;
        var omega = new Vector3D(0.7, -1.1, 0.4);
        for (int k = 0; k < 10_000; k++)
            q = q.Integrate(omega, 0.01);
        Assert.Equal(1.0, q.Norm(), 12);
    }

    [Fact]
    public void Integrate_TinyRate_UsesSmallAngleBranch()
    {
        // angle = 1e-14 < Epsilon, result should be (almost) unchanged and still unit
        var q = Quaternion.Identity.Integrate(new Vector3D(1e-12, 0, 0), 0.01);
        Assert.Equal(1.0, q.Norm(), 12);
        AssertQuat(Quaternion.Identity, q);
    }

    [Fact]
    public void Integrate_UsesBodyFrame_RightMultiply()
    {
        // Rolled 90° (right wing down). A body-z (yaw) rate now turns the nose DOWN, not East.
        var q = Roll90;
        var omega = new Vector3D(0, 0, Math.PI / 2);
        for (int k = 0; k < 100; k++)
            q = q.Integrate(omega, 0.01);

        AssertVec(new Vector3D(0, 0, 1), q.RotateVector(new Vector3D(1, 0, 0)));
    }

    // ---------- ToRotationMatrix ----------

    [Fact]
    public void ToRotationMatrix_Identity_GivesIdentityMatrix()
    {
        Assert.True(Quaternion.Identity.ToRotationMatrix().ApproxEquals(Matrix.Identity(3)));
    }

    [Fact]
    public void ToRotationMatrix_Yaw90_KnownMatrix()
    {
        var expected = new Matrix(new double[,]
        {
            { 0, -1, 0 },
            { 1,  0, 0 },
            { 0,  0, 1 },
        });
        Assert.True(Yaw90.ToRotationMatrix().ApproxEquals(expected));
    }

    [Fact]
    public void ToRotationMatrix_Roll90_KnownMatrix()
    {
        var expected = new Matrix(new double[,]
        {
            { 1, 0,  0 },
            { 0, 0, -1 },
            { 0, 1,  0 },
        });
        Assert.True(Roll90.ToRotationMatrix().ApproxEquals(expected));
    }

    [Theory]
    [InlineData(1, 2, 3, 4)]
    [InlineData(0.9, -0.1, 0.3, 0.2)]
    [InlineData(0, 1, 0, 0)]
    [InlineData(-0.5, 0.5, -0.5, 0.5)]
    public void ToRotationMatrix_MatchesRotateVector(double w, double x, double y, double z)
    {
        var q = new Quaternion(w, x, y, z).Normalize();
        var v = new Vector3D(1, -2, 3);

        var byMatrix = (q.ToRotationMatrix() * Matrix.FromColumn(v)).ToVector3D();
        var byQuat = q.RotateVector(v);

        AssertVec(byQuat, byMatrix);
    }

    [Fact]
    public void ToRotationMatrix_IsOrthonormal()
    {
        var R = new Quaternion(1, 2, 3, 4).Normalize().ToRotationMatrix();
        Assert.True((R * R.Transpose()).ApproxEquals(Matrix.Identity(3)));
    }

    [Fact]
    public void ToRotationMatrix_ColumnsAreBodyAxesInNed()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        var R = q.ToRotationMatrix();

        var nose = q.RotateVector(new Vector3D(1, 0, 0));
        var wing = q.RotateVector(new Vector3D(0, 1, 0));
        var floor = q.RotateVector(new Vector3D(0, 0, 1));

        AssertVec(nose, new Vector3D(R[0, 0], R[1, 0], R[2, 0]));
        AssertVec(wing, new Vector3D(R[0, 1], R[1, 1], R[2, 1]));
        AssertVec(floor, new Vector3D(R[0, 2], R[1, 2], R[2, 2]));
    }

    [Fact]
    public void ToRotationMatrix_OfConjugate_IsTranspose()
    {
        var q = new Quaternion(1, 2, 3, 4).Normalize();
        Assert.True(q.Conjugate().ToRotationMatrix().ApproxEquals(q.ToRotationMatrix().Transpose()));
    }
}
