using NavGuard.MathCore;
namespace NavGuard.Navigation;

/// <summary>
/// what the INS knows at a given moment (in NED format)
/// written as to package these properties in one variable.
/// readonly struct because it shouldnt change after its defined
/// w
/// 
/// </summary>

public readonly struct NavState
{
    public Vector3D   Position { get; }   // NED, m
    public Vector3D   Velocity { get; }   // NED, m/s
    public Quaternion Attitude { get; }   // body in NED
    public double     TimeSec  { get; }   // s since start
    public NavState(Vector3D position, Vector3D velocity, Quaternion attitude, double timeSec)
    {
        this.Position = position;
        this.Velocity = velocity;
        this.Attitude = attitude;
        this.TimeSec = timeSec;
    }
}