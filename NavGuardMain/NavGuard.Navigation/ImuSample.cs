using NavGuard.MathCore;
namespace NavGuard.Navigation;
/// <summary>
/// single sample of the IMU
/// this the input of the INS at any given moment
/// </summary>

public readonly struct ImuSample
{
    public Vector3D AngularRate  { get; }   // body, rad/s
    public Vector3D Accelerometer { get; }   // body, m/s^2, specific force
    public ImuSample(Vector3D angularRate, Vector3D accelerometer){
        this.AngularRate = angularRate;
        this.Accelerometer = accelerometer;
    }
}