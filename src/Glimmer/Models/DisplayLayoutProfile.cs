using System.Collections.Generic;

namespace Glimmer.Models;

public sealed class DisplayLayoutProfile
{
    public List<MonitorConfig> Monitors { get; set; } = new();
    public Dictionary<string, NotePlacement> Notes { get; set; } = new();
    public double WeatherX { get; set; }
    public double WeatherY { get; set; }
    public double CountdownX { get; set; }
    public double CountdownY { get; set; }
    public double MonitorOffset { get; set; }
    public double WeatherTaskbarOffset { get; set; }
}

public sealed record NotePlacement(double? Left, double? Top, double Width, double Height);
