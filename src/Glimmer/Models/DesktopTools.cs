using System;
using System.Collections.Generic;
using System.Linq;

namespace Glimmer.Models;

public sealed class NoteTask
{
    public string Text { get; set; } = "";
    public bool Done { get; set; }
    public NoteTask Copy() => new() { Text = Text, Done = Done };
}

public sealed class DesktopNote
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "新便签";
    public string Text { get; set; } = "";
    public List<NoteTask> Tasks { get; set; } = new();
    public bool Visible { get; set; } = true;
    public bool Topmost { get; set; }
    public double Opacity { get; set; } = .96;
    public int Paper { get; set; }
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Width { get; set; } = 310;
    public double Height { get; set; } = 390;
    public DateTimeOffset? DueAt { get; set; }
    public bool ReminderShown { get; set; }
    public DesktopNote Copy() => new() { Id = Id, Title = Title, Text = Text,
        Tasks = Tasks.Select(t => t.Copy()).ToList(), Visible = Visible, Topmost = Topmost,
        Opacity = Opacity, Paper = Paper, Left = Left, Top = Top, Width = Width, Height = Height,
        DueAt = DueAt, ReminderShown = ReminderShown };
}

public sealed class ApplicationRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool PauseEffects { get; set; }
    public bool HideWeather { get; set; }
    public bool PauseWallpaperRotation { get; set; }
    public int FpsLimit { get; set; }
    public ApplicationRule Copy() => (ApplicationRule)MemberwiseClone();
    public static string NormalizeProcessName(string value)
    {
        string name = (value ?? "").Trim().Trim('"');
        int slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
        if (slash >= 0) name = name[(slash + 1)..];
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }
    public static ApplicationRule? Match(IEnumerable<ApplicationRule> rules, string processName) =>
        rules.FirstOrDefault(r => r.Enabled && r.ProcessName.Length > 0 &&
            string.Equals(NormalizeProcessName(r.ProcessName), NormalizeProcessName(processName), StringComparison.OrdinalIgnoreCase));
}
