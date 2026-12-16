using NavGuard.MathCore;
namespace NavGuard.Navigation;

public readonly struct ImuSample
{
    public Vector3D AngularRate  { get; }   // body, rad/s
    public Vector3D Accelerometer { get; }   // body, m/s^2, specific force
    public ImuSample(Vector3D angularRate, Vector3D accelerometer){
        this.AngularRate = angularRate;
        this.Accelerometer = accelerometer;
    }
}