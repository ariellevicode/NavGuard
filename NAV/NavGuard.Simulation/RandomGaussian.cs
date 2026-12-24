using System.Numerics;
using NavGuard.MathCore;

/// <summary>
/// create random nois in a gaussian format as to simulate real life IMU noise.
/// </summary>

namespace NavGuard.Simulation;
public class RandomGaussian
{
    private readonly Random _r;

    public RandomGaussian(int seed)
    {
        _r = new Random(seed);
    }

    public static double BoxMuller(double u1, double u2)
    {
        if (!(u1 > 0 && u1 <= 1))
            throw new ArgumentOutOfRangeException(nameof(u1),u1,"u1 must be a number bigger than zero and smaller or equal to 1");
            
        double r = Math.Sqrt(-2*Math.Log(u1));
        double theta = 2 * Math.PI * u2;
        return r * Math.Cos(theta);
    }

    public double Next()
    {
        double u1 = 1.0 - _r.NextDouble();
        double u2 = _r.NextDouble();
        return BoxMuller(u1,u2);

    }
    public Vector3D NextVector(double sigma)
    {
       return new Vector3D(sigma * Next(), sigma * Next(), sigma * Next());
    }


}