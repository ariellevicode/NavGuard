
namespace NavGuard.Simulation;
using NavGuard.MathCore;
using NavGuard.Navigation;
/// <summary>
/// simulated IMU model , uses the known bias and random noise.
/// </summary>
public class ImuModel
{

    private readonly double _gyroSigma;
    private readonly double _accelSigma;
    private readonly RandomGaussian _rng;

    public Vector3D GyroBias { get; }
    public Vector3D AccelBias { get; }

     public ImuModel(Vector3D gyroBias, Vector3D accelBias,double gyroSigma, double accelSigma, RandomGaussian rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        if (!(gyroSigma >= 0))
            throw new ArgumentOutOfRangeException (nameof(gyroSigma),gyroSigma,"gyroSigma must be a number bigger than or equal to 0");
        if (!(accelSigma >= 0))
            throw new ArgumentOutOfRangeException (nameof(accelSigma),accelSigma,"accelSigma must be a number bigger than or equal to 0");
        
        this.GyroBias = gyroBias;
        this.AccelBias = accelBias;
        _rng = rng;
        _accelSigma = accelSigma;
        _gyroSigma = gyroSigma;

    }
    public ImuSample Measure(ImuSample truth)
    {
        Vector3D gyro = truth.AngularRate + GyroBias + _rng.NextVector(_gyroSigma);
        Vector3D accel = truth.Accelerometer + AccelBias + _rng.NextVector(_accelSigma);
        return new ImuSample(gyro,accel);
    }
}