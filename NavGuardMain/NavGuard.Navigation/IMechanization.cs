using NavGuard.Shared;
namespace NavGuard.Navigation;

public interface IMechanization
{
    NavState Propagate(NavState s, ImuSample imu, double dt);
}