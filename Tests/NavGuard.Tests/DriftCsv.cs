using NavGuard.Simulation;
using NavGuard.Shared;
using static System.Globalization.CultureInfo;
namespace NavGuard.Tests;
using NavGuard.MathCore;
using NavGuard.Navigation;
using NavGuard.Navigation.Ins;

/// <summary>
/// creates a graph that showcases INS results
/// </summary>
public static class DriftCsv
{

    public static void RunAtRest(string path, ImuModel model, double seconds, double dt = 0.01, int every = 10)
    {
        using StreamWriter writer = new StreamWriter(path);
        writer.WriteLine("time_sec,north_error_m,east_error_m,down_error_m,horizontal_error_m");

        NEDMechanization mech = new NEDMechanization();

        NavState s = new NavState(Vector3D.Zero, Vector3D.Zero, Quaternion.Identity, 0.0);
        ImuSample truth = new ImuSample(new Vector3D(0, 0, 0), new Vector3D(0, 0, -9.81));
        NavigationEngine engine = new NavigationEngine(s, mech, dt);
        WriteRow(writer, s);
        int steps = (int)Math.Round(seconds / dt);   // 60 / 0.01 = 6000

        for (int k = 1; k <= steps; k++)
        {
            engine.Step(model.Measure(truth));

            if (k % every == 0)
                WriteRow(writer, engine.State);
        }

    }
    private static void WriteRow(StreamWriter writer, NavState s)
    {
        double horizontal = Math.Sqrt(s.Position.X * s.Position.X + s.Position.Y * s.Position.Y);
        string t = s.TimeSec.ToString();
        string h = horizontal.ToString();
        string x = s.Position.X.ToString();
        string y = s.Position.Y.ToString();
        string z = s.Position.Z.ToString();
        string line = string.Join(",", t, x, y, z, h);
        writer.WriteLine(line);
    }
}