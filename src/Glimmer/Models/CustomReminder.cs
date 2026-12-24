using System;

namespace Glimmer.Models;

public sealed class CustomReminder
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "自定义提醒";
    public string Text { get; set; } = "";
    public DateTimeOffset DueAt { get; set; } = DateTimeOffset.Now.AddHours(1);
    public bool Enabled { get; set; } = true;
    public bool Delivered { get; set; }
    public CustomReminder Copy() => (CustomReminder)MemberwiseClone();
}
