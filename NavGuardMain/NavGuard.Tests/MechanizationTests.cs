using NavGuard.Shared;
using NavGuard.MathCore;
using NavGuard.Navigation;
using NavGuard.Navigation.Ins;
using Xunit;

namespace NavGuard.Tests;

// Replaces InsMechanizationTests.cs (lesson B) after lesson D:
// same physics, but through IMechanization / NEDMechanization.
public class MechanizationTests
{
    private const double Dt = 0.01;
    private const double G = 9.81;
    private static readonly double S = Math.Sqrt(0.5);
    private static readonly IMechanization Mech = new NEDMechanization();

    private static readonly NavState Start =
        new NavState(Vector3D.Zero, Vector3D.Zero, Quaternion.Identity, 0.0);

    private static NavState Run(NavState s, ImuSample imu, int steps, double dt = Dt)
    {
        for (int k = 0; k < steps; k++)
            s = Mech.Propagate(s, imu, dt);
        return s;
    }

    private static ImuSample Imu(double fx, double fy, double fz, double gx = 0, double gy = 0, double gz = 0)
        => new ImuSample(new Vector3D(gx, gy, gz), new Vector3D(fx, fy, fz));

    private static void AssertVec(Vector3D expected, Vector3D actual, double tol)
    {
        Assert.InRange(actual.X, expected.X - tol, expected.X + tol);
        Assert.InRange(actual.Y, expected.Y - tol, expected.Y + tol);
        Assert.InRange(actual.Z, expected.Z - tol, expected.Z + tol);
    }

    // A fake strategy for testing the engine alone: it records what it was given
    // and only advances the time.
    private sealed class RecordingMechanization : IMechanization
    {
        public int Calls { get; private set; }
        public double LastDt { get; private set; }
        public NavState LastInput { get; private set; }

        public NavState Propagate(NavState s, ImuSample imu, double dt)
        {
            Calls++;
            LastDt = dt;
            LastInput = s;
            return new NavState(s.Position, s.Velocity, s.Attitude, s.TimeSec + dt);
        }
    }

    // ---------- data types ----------

    [Fact]
    public void NavState_StoresValues()
    {
        var s = new NavState(new Vector3D(1, 2, 3), new Vector3D(4, 5, 6), new Quaternion(S, 0, 0, S), 7.5);
        AssertVec(new Vector3D(1, 2, 3), s.Position, 0);
        AssertVec(new Vector3D(4, 5, 6), s.Velocity, 0);
        Assert.Equal(S, s.Attitude.W);
        Assert.Equal(7.5, s.TimeSec);
    }

    [Fact]
    public void ImuSample_StoresValues()
    {
        var imu = Imu(1, 2, 3, 4, 5, 6);
        AssertVec(new Vector3D(1, 2, 3), imu.Accelerometer, 0);
        AssertVec(new Vector3D(4, 5, 6), imu.AngularRate, 0);
    }

    [Fact]
    public void Ned_IsAnIMechanization()
    {
        Assert.IsAssignableFrom<IMechanization>(new NEDMechanization());
    }

    [Fact]
    public void Gravity_Is9_81()
    {
        Assert.Equal(9.81, NEDMechanization.Gravity);
    }

    // ---------- NEDMechanization: physics ----------

    [Fact]
    public void AtRest_StaysInPlace()
    {
        var s = Run(Start, Imu(0, 0, -G), 100);
        AssertVec(Vector3D.Zero, s.Position, 1e-9);
        AssertVec(Vector3D.Zero, s.Velocity, 1e-9);
        Assert.Equal(1.0, s.TimeSec, 9);
    }

    [Fact]
    public void ConstantAcceleration_GivesHalfATSquared()
    {
        var s = Run(Start, Imu(2, 0, -G), 100);
        AssertVec(new Vector3D(2, 0, 0), s.Velocity, 1e-9);
        AssertVec(new Vector3D(1, 0, 0), s.Position, 1e-9);
    }

    [Fact]
    public void NoseEast_ForwardAccelerationGoesEast()
    {
        var east = new NavState(Vector3D.Zero, Vector3D.Zero, new Quaternion(S, 0, 0, S), 0);
        var s = Run(east, Imu(2, 0, -G), 100);
        AssertVec(new Vector3D(0, 2, 0), s.Velocity, 1e-9);
        AssertVec(new Vector3D(0, 1, 0), s.Position, 1e-9);
    }

    [Fact]
    public void TiltedAtRest_StaysInPlace()
    {
        var tilted = new NavState(Vector3D.Zero, Vector3D.Zero, new Quaternion(0.9659, 0, 0.2588, 0), 0);
        var s = Run(tilted, Imu(4.905, 0, -8.4957), 100);
        AssertVec(Vector3D.Zero, s.Position, 1e-3);
    }

    [Fact]
    public void Turn90_RotatesAttitudeButDoesNotMove()
    {
        var s = Run(Start, Imu(0, 0, -G, gz: Math.PI / 2), 100);
        AssertVec(new Vector3D(0, 1, 0), s.Attitude.RotateVector(new Vector3D(1, 0, 0)), 1e-9);
        AssertVec(Vector3D.Zero, s.Position, 1e-9);
    }

    [Fact]
    public void FreeFall_FallsDown()
    {
        var s = Run(Start, Imu(0, 0, 0), 100);
        AssertVec(new Vector3D(0, 0, G), s.Velocity, 1e-9);
        AssertVec(new Vector3D(0, 0, G / 2), s.Position, 1e-9);
    }

    [Fact]
    public void Climbing_HasNegativeDown()
    {
        var s = Run(Start, Imu(0, 0, -G - 1), 100);
        Assert.Equal(-1.0, s.Velocity.Z, 9);
        Assert.Equal(-0.5, s.Position.Z, 9);
    }

    [Fact]
    public void AccelBiasDrift_After60s_Is18m()
    {
        var s = Run(Start, Imu(0.01, 0, -G), 6000);
        Assert.InRange(s.Position.X, 18.0 - 1e-6, 18.0 + 1e-6);
    }

    [Fact]
    public void GyroBiasDrift_After60s_IsAbout353m()
    {
        var s = Run(Start, Imu(0, 0, -G, gx: 0.001), 6000);
        Assert.InRange(s.Position.Y, 353.17, 353.19);
        Assert.InRange(s.Position.Z, 5.29, 5.31);
    }

    [Fact]
    public void Propagate_DoesNotChangeInput()
    {
        var before = Start;
        Mech.Propagate(before, Imu(2, 0, -G), Dt);
        AssertVec(Vector3D.Zero, before.Position, 0);
        Assert.Equal(0.0, before.TimeSec);
    }

    [Fact]
    public void Propagate_KeepsAttitudeNormalized()
    {
        var s = Run(Start, Imu(0, 0, -G, 0.7, -1.1, 0.4), 10_000);
        Assert.Equal(1.0, s.Attitude.Norm(), 12);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.01)]
    [InlineData(double.NaN)]
    public void Propagate_BadDt_Throws(double dt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Mech.Propagate(Start, Imu(0, 0, -G), dt));
    }

    // ---------- NavigationEngine with a fake strategy ----------

    [Fact]
    public void Engine_NullMechanization_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new NavigationEngine(Start, null!));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.01)]
    [InlineData(double.NaN)]
    public void Engine_BadDt_Throws(double dt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NavigationEngine(Start, new RecordingMechanization(), dt));
    }

    [Fact]
    public void Engine_StartsAtInitialState_AndCallsNothing()
    {
        var fake = new RecordingMechanization();
        var engine = new NavigationEngine(Start, fake);
        Assert.Equal(0.0, engine.State.TimeSec);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public void Engine_EachStep_CallsMechanizationOnce_WithItsDt()
    {
        var fake = new RecordingMechanization();
        var engine = new NavigationEngine(Start, fake, 0.02);

        engine.Step(Imu(0, 0, -G));
        engine.Step(Imu(0, 0, -G));
        engine.Step(Imu(0, 0, -G));

        Assert.Equal(3, fake.Calls);
        Assert.Equal(0.02, fake.LastDt);
        Assert.Equal(0.06, engine.State.TimeSec, 9);
    }

    [Fact]
    public void Engine_PassesPreviousStateToNextStep()
    {
        var fake = new RecordingMechanization();
        var engine = new NavigationEngine(Start, fake);

        engine.Step(Imu(0, 0, -G));
        var afterFirst = engine.State;
        engine.Step(Imu(0, 0, -G));

        Assert.Equal(afterFirst.TimeSec, fake.LastInput.TimeSec);
    }

    [Fact]
    public void Engine_StepReturnsNewState()
    {
        var engine = new NavigationEngine(Start, new RecordingMechanization());
        var returned = engine.Step(Imu(0, 0, -G));
        Assert.Equal(engine.State.TimeSec, returned.TimeSec);
    }

    // ---------- NavigationEngine with the real strategy ----------

    [Fact]
    public void Engine_WithNed_ThreeSteps()
    {
        var engine = new NavigationEngine(Start, new NEDMechanization());
        var imu = Imu(2, 0, -G);
        engine.Step(imu);
        engine.Step(imu);
        engine.Step(imu);

        Assert.Equal(0.03, engine.State.TimeSec, 9);
        Assert.Equal(0.0009, engine.State.Position.X, 9);
    }

    [Fact]
    public void Engine_WithNed_MatchesDirectPropagate()
    {
        var engine = new NavigationEngine(Start, new NEDMechanization());
        var imu = Imu(0.3, -0.2, -G, 0.01, 0.02, -0.03);
        for (int k = 0; k < 500; k++)
            engine.Step(imu);

        var direct = Run(Start, imu, 500);
        AssertVec(direct.Position, engine.State.Position, 1e-12);
        AssertVec(direct.Velocity, engine.State.Velocity, 1e-12);
    }
}
