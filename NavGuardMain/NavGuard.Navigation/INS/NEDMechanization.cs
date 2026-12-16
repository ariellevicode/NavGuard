namespace NavGuard.Navigation.Ins;


using NavGuard.MathCore;



public class NEDMechanization : IMechanization
{
    public const double Gravity = 9.81;
    public NavState Propagate(NavState s, ImuSample imu, double dt)
    {
        if (!(dt > 0))
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be positive.");
        
        Quaternion q = s.Attitude.Integrate(imu.AngularRate, dt);
        Vector3D forceNed = q.RotateVector(imu.Accelerometer);
        Vector3D accelerationNed = forceNed + new Vector3D(0.0, 0.0, Gravity);
        Vector3D vNew = s.Velocity + accelerationNed * dt;
        Vector3D pNew = s.Position + (vNew + s.Velocity) * 0.5 * dt;
        return new NavState(pNew, vNew, q, s.TimeSec + dt);


    }
}