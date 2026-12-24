using NavGuard.MathCore;
using NavGuard.Simulation;
using Xunit;

namespace NavGuard.Tests;

public class RandomGaussianTests
{
    private const int N = 100_000;

    private static (double mean, double std) Stats(Func<double> next, int n)
    {
        double sum = 0, sumSq = 0;
        for (int i = 0; i < n; i++)
        {
            double z = next();
            sum += z;
            sumSq += z * z;
        }
        double mean = sum / n;
        double variance = sumSq / n - mean * mean;
        return (mean, Math.Sqrt(variance));
    }

    // ---------- BoxMuller (pure formula) ----------

    [Fact]
    public void BoxMuller_HandExample()
    {
        // lesson C, chapter 4: u1 = 0.1, u2 = 0.6 -> z = -1.7361
        Assert.Equal(-1.7361, RandomGaussian.BoxMuller(0.1, 0.6), 4);
    }

    [Fact]
    public void BoxMuller_RightAngle_IsZero()
    {
        // theta = 2*pi*0.25 = 90 deg, cos(90) = 0
        Assert.Equal(0.0, RandomGaussian.BoxMuller(0.5, 0.25), 12);
    }

    [Fact]
    public void BoxMuller_U1IsOne_IsZero()
    {
        // ln(1) = 0 -> r = 0 -> z = 0, whatever the angle
        Assert.Equal(0.0, RandomGaussian.BoxMuller(1.0, 0.3), 12);
    }

    [Fact]
    public void BoxMuller_U2IsZero_IsPositiveR()
    {
        // theta = 0, cos(0) = 1 -> z = r = sqrt(-2 ln 0.5) = 1.1774
        Assert.Equal(1.1774, RandomGaussian.BoxMuller(0.5, 0.0), 4);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(1.0000001)]
    [InlineData(double.NaN)]
    public void BoxMuller_BadU1_Throws(double u1)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RandomGaussian.BoxMuller(u1, 0.3));
    }

    // ---------- Next ----------

    [Fact]
    public void Next_SameSeed_SameSequence()
    {
        var a = new RandomGaussian(7);
        var b = new RandomGaussian(7);
        for (int i = 0; i < 10; i++)
            Assert.Equal(a.Next(), b.Next());
    }

    [Fact]
    public void Next_DifferentSeeds_DifferentSequence()
    {
        var a = new RandomGaussian(1);
        var b = new RandomGaussian(2);
        bool anyDifferent = false;
        for (int i = 0; i < 10; i++)
            if (a.Next() != b.Next()) anyDifferent = true;
        Assert.True(anyDifferent);
    }

    [Fact]
    public void Next_ConsecutiveValuesDiffer()
    {
        // guards against creating a new Random on every call
        var rng = new RandomGaussian(3);
        double first = rng.Next();
        double second = rng.Next();
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Next_IsAlwaysFinite()
    {
        var rng = new RandomGaussian(5);
        for (int i = 0; i < N; i++)
            Assert.True(double.IsFinite(rng.Next()));
    }

    [Fact]
    public void Next_HasMeanZeroAndStdOne()
    {
        // standard error of the mean is 1/sqrt(N) = 0.0032, so 0.015 is ~4.7 sigma
        var rng = new RandomGaussian(42);
        var (mean, std) = Stats(rng.Next, N);
        Assert.InRange(mean, -0.015, 0.015);
        Assert.InRange(std, 0.99, 1.01);
    }

    [Fact]
    public void Next_About68PercentWithinOneSigma()
    {
        // bell-curve shape, not just the right mean and std
        var rng = new RandomGaussian(11);
        int inside = 0;
        for (int i = 0; i < N; i++)
            if (Math.Abs(rng.Next()) <= 1.0) inside++;
        double fraction = (double)inside / N;
        Assert.InRange(fraction, 0.677, 0.689); // true value 0.6827
    }

    // ---------- NextVector ----------

    [Fact]
    public void NextVector_ZeroSigma_IsZero()
    {
        var v = new RandomGaussian(1).NextVector(0.0);
        Assert.Equal(0.0, v.X);
        Assert.Equal(0.0, v.Y);
        Assert.Equal(0.0, v.Z);
    }

    [Fact]
    public void NextVector_EqualsSigmaTimesThreeNexts()
    {
        // same seed: the vector must be exactly sigma * the next three z values, in order X, Y, Z
        var a = new RandomGaussian(9);
        var b = new RandomGaussian(9);
        var v = a.NextVector(0.02);
        Assert.Equal(0.02 * b.Next(), v.X, 15);
        Assert.Equal(0.02 * b.Next(), v.Y, 15);
        Assert.Equal(0.02 * b.Next(), v.Z, 15);
    }

    [Fact]
    public void NextVector_AxesAreNotIdentical()
    {
        // guards against using one z for all three axes
        var v = new RandomGaussian(4).NextVector(1.0);
        Assert.False(v.X == v.Y && v.Y == v.Z);
    }

    [Fact]
    public void NextVector_EachAxisHasStdSigma()
    {
        const double sigma = 0.02;
        var rng = new RandomGaussian(42);
        var xs = new double[N];
        var ys = new double[N];
        var zs = new double[N];
        for (int i = 0; i < N; i++)
        {
            var v = rng.NextVector(sigma);
            xs[i] = v.X; ys[i] = v.Y; zs[i] = v.Z;
        }
        int k = 0;
        Assert.InRange(Stats(() => xs[k++], N).std, 0.0198, 0.0202);
        k = 0;
        Assert.InRange(Stats(() => ys[k++], N).std, 0.0198, 0.0202);
        k = 0;
        Assert.InRange(Stats(() => zs[k++], N).std, 0.0198, 0.0202);
    }
}
