using System.Globalization;
using NavGuard.MathCore;
using NavGuard.Simulation;
using Xunit;

namespace NavGuard.Tests;

public class DriftCsvTests
{
    private const string Header = "time_sec,north_error_m,east_error_m,down_error_m,horizontal_error_m";

    private static ImuModel NoNoise(Vector3D gyroBias, Vector3D accelBias)
        => new ImuModel(gyroBias, accelBias, 0, 0, new RandomGaussian(1));

    // Runs DriftCsv into a temp file and returns all lines of the file.
    private static string[] RunAndRead(ImuModel model, double seconds, int every = 10)
    {
        string path = Path.Combine(Path.GetTempPath(), $"drift_{Guid.NewGuid():N}.csv");
        try
        {
            DriftCsv.RunAtRest(path, model, seconds, 0.01, every);
            return File.ReadAllLines(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Parsed with the current culture, because WriteRow uses plain ToString().
    private static double[] Row(string line)
        => line.Split(',').Select(v => double.Parse(v, CultureInfo.CurrentCulture)).ToArray();

    // ---------- file shape ----------

    [Fact]
    public void FirstLine_IsHeader()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, Vector3D.Zero), 1);
        Assert.Equal(Header, lines[0]);
    }

    [Fact]
    public void SixtySeconds_EveryTen_Gives602Lines()
    {
        // header + row at t=0 + 6000/10 rows
        var lines = RunAndRead(NoNoise(Vector3D.Zero, Vector3D.Zero), 60);
        Assert.Equal(602, lines.Length);
    }

    [Theory]
    [InlineData(1.0, 10, 12)]   // header + t=0 + 100/10
    [InlineData(1.0, 1, 102)]   // header + t=0 + 100/1
    [InlineData(1.0, 25, 6)]    // header + t=0 + 100/25
    public void LineCount_DependsOnSecondsAndEvery(double seconds, int every, int expected)
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, Vector3D.Zero), seconds, every);
        Assert.Equal(expected, lines.Length);
    }

    [Fact]
    public void EveryRow_HasFiveNumbers()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, new Vector3D(0.01, 0, 0)), 5);
        foreach (var line in lines.Skip(1))
            Assert.Equal(5, Row(line).Length);
    }

    [Fact]
    public void FirstDataRow_IsTheStart()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, new Vector3D(0.01, 0, 0)), 1);
        Assert.Equal(new double[] { 0, 0, 0, 0, 0 }, Row(lines[1]));
    }

    [Fact]
    public void Times_GoUpByTenthOfASecond()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, Vector3D.Zero), 2);
        for (int i = 1; i < lines.Length; i++)
            Assert.Equal(0.1 * (i - 1), Row(lines[i])[0], 9);
    }

    // ---------- the numbers ----------

    [Fact]
    public void AtRestNoBias_AllZeros()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, Vector3D.Zero), 10);
        var last = Row(lines[^1]);
        Assert.Equal(10.0, last[0], 9);
        for (int c = 1; c < 5; c++)
            Assert.Equal(0.0, last[c], 9);
    }

    [Fact]
    public void AccelBias_LastRow_Is18mNorth()
    {
        var lines = RunAndRead(NoNoise(Vector3D.Zero, new Vector3D(0.01, 0, 0)), 60);
        var last = Row(lines[^1]);
        Assert.Equal(60.0, last[0], 9);
        Assert.InRange(last[1], 18.0 - 1e-6, 18.0 + 1e-6);   // north
        Assert.InRange(last[4], 18.0 - 1e-6, 18.0 + 1e-6);   // horizontal
    }

    [Fact]
    public void AccelBias_MiddleRow_IsHalfATSquared()
    {
        // t = 30 s is row 300 (+1 for the header): 0.5 * 0.01 * 30^2 = 4.5 m
        var lines = RunAndRead(NoNoise(Vector3D.Zero, new Vector3D(0.01, 0, 0)), 60);
        var row = Row(lines[301]);
        Assert.Equal(30.0, row[0], 9);
        Assert.InRange(row[1], 4.5 - 1e-6, 4.5 + 1e-6);
    }

    [Fact]
    public void GyroBias_LastRow_IsAbout353mEast()
    {
        var lines = RunAndRead(NoNoise(new Vector3D(0.001, 0, 0), Vector3D.Zero), 60);
        var last = Row(lines[^1]);
        Assert.InRange(last[2], 353.17, 353.19);   // east
        Assert.InRange(last[3], 5.29, 5.31);       // down
    }

    [Fact]
    public void HorizontalColumn_IsSqrtOfNorthSquaredPlusEastSquared()
    {
        var model = new ImuModel(new Vector3D(0.001, 0, 0), new Vector3D(0.01, 0, 0), 0.0005, 0.02, new RandomGaussian(1));
        var lines = RunAndRead(model, 10);
        foreach (var line in lines.Skip(1))
        {
            var r = Row(line);
            Assert.Equal(Math.Sqrt(r[1] * r[1] + r[2] * r[2]), r[4], 9);
        }
    }

    // ---------- the three graph files ----------
    // Not a check: writes the three CSV files for the Excel graph.
    // They land in NavGuard.Tests\bin\Debug\net9.0\graphs\

    [Fact]
    public void Export_ThreeGraphFiles()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "graphs");
        Directory.CreateDirectory(dir);

        DriftCsv.RunAtRest(Path.Combine(dir, "drift_accel_bias.csv"),
            new ImuModel(Vector3D.Zero, new Vector3D(0.01, 0, 0), 0.0005, 0.02, new RandomGaussian(1)), 60);
        DriftCsv.RunAtRest(Path.Combine(dir, "drift_gyro_bias.csv"),
            new ImuModel(new Vector3D(0.001, 0, 0), Vector3D.Zero, 0.0005, 0.02, new RandomGaussian(1)), 60);
        DriftCsv.RunAtRest(Path.Combine(dir, "drift_noise_only.csv"),
            new ImuModel(Vector3D.Zero, Vector3D.Zero, 0.0005, 0.02, new RandomGaussian(1)), 60);

        Assert.True(File.Exists(Path.Combine(dir, "drift_noise_only.csv")));
    }
}
