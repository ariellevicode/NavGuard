using NavGuard.MathCore;
using Xunit;

namespace NavGuard.Tests;

public class Vector3DTests
{
    private const int P = 12; // decimal places for Assert.Equal

    private static void AssertVec(Vector3D expected, Vector3D actual, int precision = P)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Z, actual.Z, precision);
    }

    [Fact]
    public void Constructor_StoresComponents()
    {
        var v = new Vector3D(1.5, -2.0, 3.25);
        Assert.Equal(1.5, v.X);
        Assert.Equal(-2.0, v.Y);
        Assert.Equal(3.25, v.Z);
    }

    [Fact]
    public void Zero_IsAllZeros()
    {
        AssertVec(new Vector3D(0, 0, 0), Vector3D.Zero);
    }

    [Theory]
    [InlineData(3, 4, 0, 5)]
    [InlineData(1, 2, 2, 3)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(-3, -4, 0, 5)]
    public void Norm_IsEuclideanLength(double x, double y, double z, double expected)
    {
        Assert.Equal(expected, new Vector3D(x, y, z).Norm(), P);
    }

    [Fact]
    public void Add_IsComponentWise()
    {
        AssertVec(new Vector3D(5, 7, 9), new Vector3D(1, 2, 3) + new Vector3D(4, 5, 6));
    }

    [Fact]
    public void Subtract_IsComponentWise()
    {
        AssertVec(new Vector3D(-3, -3, -3), new Vector3D(1, 2, 3) - new Vector3D(4, 5, 6));
    }

    [Fact]
    public void MultiplyByScalar_ScalesEachComponent()
    {
        AssertVec(new Vector3D(2, -4, 6), new Vector3D(1, -2, 3) * 2.0);
    }

    [Fact]
    public void Dot_KnownValue()
    {
        Assert.Equal(32.0, new Vector3D(1, 2, 3).Dot(new Vector3D(4, 5, 6)), P);
    }

    [Fact]
    public void Dot_PerpendicularVectors_IsZero()
    {
        Assert.Equal(0.0, new Vector3D(1, 0, 0).Dot(new Vector3D(0, 1, 0)), P);
    }

    [Fact]
    public void Dot_WithItself_IsNormSquared()
    {
        var v = new Vector3D(1, 2, 3);
        Assert.Equal(v.Norm() * v.Norm(), v.Dot(v), P);
    }

    [Fact]
    public void Cross_KnownValue()
    {
        AssertVec(new Vector3D(-3, 6, -3), new Vector3D(1, 2, 3).Cross(new Vector3D(4, 5, 6)));
    }

    [Fact]
    public void Cross_XCrossY_IsZ()
    {
        AssertVec(new Vector3D(0, 0, 1), new Vector3D(1, 0, 0).Cross(new Vector3D(0, 1, 0)));
    }

    [Fact]
    public void Cross_IsAntiCommutative()
    {
        var a = new Vector3D(1, 2, 3);
        var b = new Vector3D(-2, 0.5, 4);
        AssertVec(a.Cross(b) * -1.0, b.Cross(a));
    }

    [Fact]
    public void Cross_IsPerpendicularToBothInputs()
    {
        var a = new Vector3D(1, 2, 3);
        var b = new Vector3D(-2, 0.5, 4);
        var c = a.Cross(b);
        Assert.Equal(0.0, c.Dot(a), P);
        Assert.Equal(0.0, c.Dot(b), P);
    }

    [Fact]
    public void Cross_WithItself_IsZero()
    {
        var v = new Vector3D(1, 2, 3);
        AssertVec(Vector3D.Zero, v.Cross(v));
    }
}
