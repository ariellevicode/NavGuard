using NavGuard.Shared;
using NavGuard.MathCore;
using NavGuard.Navigation;
using NavGuard.Navigation.Ins;
using NavGuard.Simulation;
using Xunit;

namespace NavGuard.Tests;

public class ImuModelTests
{
    private const double G = 9.81;
    private const int N = 100_000;

    private static readonly ImuSample AtRest =
        new ImuSample(new Vector3D(0, 0, 0), new Vector3D(0, 0, -G));

    private static ImuModel Model(Vector3D gyroBias, Vector3D accelBias,
                                  double gyroSigma, double accelSigma, int seed = 1)
        => new ImuModel(gyroBias, accelBias, gyroSigma, accelSigma, new RandomGaussian(seed));

    private static void AssertVec(Vector3D expected, Vector3D actual, int precision = 12)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Z, actual.Z, precision);
    }

    private static double Std(double[] xs)
    {
        double mean = xs.Average();
        double sumSq = 0;
        foreach (var x in xs) sumSq += (x - mean) * (x - mean);
        return Math.Sqrt(sumSq / xs.Length);
    }

    // ---------- constructor ----------

    [Fact]
    public void Constructor_ExposesBiases()
    {
        var m = Model(new Vector3D(0.001, 0, 0), new Vector3D(0.01, 0, 0), 0, 0);
        AssertVec(new Vector3D(0.001, 0, 0), m.GyroBias);
        AssertVec(new Vector3D(0.01, 0, 0), m.AccelBias);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void Constructor_BadGyroSigma_Throws(double sigma)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Model(Vector3D.Zero, Vector3D.Zero, sigma, 0.02));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void Constructor_BadAccelSigma_Throws(double sigma)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Model(Vector3D.Zero, Vector3D.Zero, 0.0005, sigma));
    }

    [Fact]
    public void Constructor_ZeroSigma_IsAllowed()
    {
        var m = Model(Vector3D.Zero, Vector3D.Zero, 0, 0);
        Assert.NotNull(m);
    }

    [Fact]
    public void Constructor_NullRng_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ImuModel(Vector3D.Zero, Vector3D.Zero, 0, 0, null!));
    }

    // ---------- Measure without noise ----------

    [Fact]
    public void Measure_NoBiasNoNoise_ReturnsTruth()
    {
        var m = Model(Vector3D.Zero, Vector3D.Zero, 0, 0);
        var truth = new ImuSample(new Vector3D(0.1, -0.2, 0.3), new Vector3D(1, 2, -9.81));
        var s = m.Measure(truth);
        AssertVec(truth.AngularRate, s.AngularRate);
        AssertVec(truth.Accelerometer, s.Accelerometer);
    }

    [Fact]
    public void Measure_NoNoise_IsTruthPlusBias_EachSensorItsOwn()
    {
        // truth gyro and accel are different on purpose: catches mixing AngularRate and Accelerometer
        var m = Model(new Vector3D(0.001, 0.002, 0.003), new Vector3D(0.01, 0.02, 0.03), 0, 0);
        var truth = new ImuSample(new Vector3D(0.1, 0, 0), new Vector3D(0, 0, -G));
        var s = m.Measure(truth);
        AssertVec(new Vector3D(0.101, 0.002, 0.003), s.AngularRate);
        AssertVec(new Vector3D(0.01, 0.02, -G + 0.03), s.Accelerometer);
    }

    [Fact]
    public void Measure_BiasIsTheSameEverySample()
    {
        var m = Model(new Vector3D(0.001, 0, 0), new Vector3D(0.01, 0, 0), 0, 0);
        var a = m.Measure(AtRest);
        var b = m.Measure(AtRest);
        AssertVec(a.AngularRate, b.AngularRate);
        AssertVec(a.Accelerometer, b.Accelerometer);
    }

    // ---------- Measure with noise ----------

    [Fact]
    public void Measure_UsesRngInOrder_GyroThenAccel()
    {
        // same seed: measured = truth + bias + gyroSigma*(z1,z2,z3), then accelSigma*(z4,z5,z6)
        var m = Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02, seed: 9);
        var reference = new RandomGaussian(9);
        var s = m.Measure(AtRest);
        AssertVec(reference.NextVector(0.0005), s.AngularRate, 15);
        AssertVec(AtRest.Accelerometer + reference.NextVector(0.02), s.Accelerometer, 15);
    }

    [Fact]
    public void Measure_NoiseChangesEverySample()
    {
        var m = Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02);
        var a = m.Measure(AtRest);
        var b = m.Measure(AtRest);
        Assert.NotEqual(a.Accelerometer.X, b.Accelerometer.X);
        Assert.NotEqual(a.AngularRate.X, b.AngularRate.X);
    }

    [Fact]
    public void Measure_NoiseHasStdSigma()
    {
        var m = Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02, seed: 42);
        var ax = new double[N];
        var gx = new double[N];
        for (int i = 0; i < N; i++)
        {
            var s = m.Measure(new ImuSample(Vector3D.Zero, Vector3D.Zero));
            ax[i] = s.Accelerometer.X;
            gx[i] = s.AngularRate.X;
        }
        Assert.InRange(Std(ax), 0.0196, 0.0204);
        Assert.InRange(Std(gx), 0.00049, 0.00051);
    }

    [Fact]
    public void Measure_AverageWithNoise_IsTruthPlusBias()
    {
        // noise averages out, bias does not (the kitchen-scale example)
        var m = Model(Vector3D.Zero, new Vector3D(0.01, 0, 0), 0.0005, 0.02, seed: 3);
        double sum = 0;
        for (int i = 0; i < N; i++)
            sum += m.Measure(AtRest).Accelerometer.X;
        Assert.InRange(sum / N, 0.01 - 0.0003, 0.01 + 0.0003);
    }

    [Fact]
    public void Measure_SameSeed_SameSamples()
    {
        var a = Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02, seed: 7);
        var b = Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02, seed: 7);
        for (int i = 0; i < 10; i++)
        {
            var sa = a.Measure(AtRest);
            var sb = b.Measure(AtRest);
            Assert.Equal(sa.Accelerometer.X, sb.Accelerometer.X);
            Assert.Equal(sa.AngularRate.Z, sb.AngularRate.Z);
        }
    }

    // ---------- drift through the INS, 60 s at rest ----------
    // Bounds checked with a Python simulation of 300 runs: spread is about 3 m (1 sigma),
    // so each range is about 4 sigma around the noise-free value.

    private static NavState RunAtRest(ImuModel model, int steps = 6000, double dt = 0.01)
    {
        var mech = new NEDMechanization();
        var s = new NavState(Vector3D.Zero, Vector3D.Zero, Quaternion.Identity, 0);
        for (int k = 0; k < steps; k++)
            s = mech.Propagate(s, model.Measure(AtRest), dt);
        return s;
    }

    [Fact]
    public void Drift_AccelBiasNoNoise_IsExactly18m()
    {
        var s = RunAtRest(Model(Vector3D.Zero, new Vector3D(0.01, 0, 0), 0, 0));
        Assert.InRange(s.Position.X, 18.0 - 1e-6, 18.0 + 1e-6);
    }

    [Fact]
    public void Drift_AccelBiasWithNoise_About18mNorth()
    {
        var s = RunAtRest(Model(Vector3D.Zero, new Vector3D(0.01, 0, 0), 0.0005, 0.02));
        Assert.InRange(s.Position.X, 6.0, 30.0);
    }

    [Fact]
    public void Drift_GyroBiasWithNoise_About353mEast()
    {
        var s = RunAtRest(Model(new Vector3D(0.001, 0, 0), Vector3D.Zero, 0.0005, 0.02));
        Assert.InRange(s.Position.Y, 340.0, 366.0);
    }

    [Fact]
    public void Drift_NoiseOnly_SmallHorizontalError()
    {
        var s = RunAtRest(Model(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02));
        double horizontal = Math.Sqrt(s.Position.X * s.Position.X + s.Position.Y * s.Position.Y);
        Assert.True(horizontal < 15.0, $"horizontal error {horizontal:F2} m");
    }
}
