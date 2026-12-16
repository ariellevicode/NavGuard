using NavGuard.MathCore;
namespace NavGuard.Navigation;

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