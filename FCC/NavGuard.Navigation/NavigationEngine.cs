using NavGuard.Shared;
namespace NavGuard.Navigation;
/// <summary>
/// runs the INS Mechanization for a period of time
/// 
/// </summary>
public class NavigationEngine
{
    private IMechanization _mechanization;
    private double _dt;
    public NavState State { get; private set; }
    public NavigationEngine(NavState initial,IMechanization mechanization, double dt = 0.01)
    {
        ArgumentNullException.ThrowIfNull(mechanization);
        if (!(dt > 0))
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt must be positive.");
        this.State = initial;
        this._mechanization = mechanization;
        this._dt =dt;
    }
    public NavState Step(ImuSample imu)
    {
        this.State = this._mechanization.Propagate(this.State, imu, this._dt);
        return this.State;
    }
 
}

