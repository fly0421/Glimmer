using System;
using System.Linq;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private void UpdateCustomReminder()
    {
        // Leave reminders due until a visible card slot is available. This also keeps
        // identical titles/content as separate reminders without merging the queue.
        if (WidgetsHidden || _notificationCards.Count >= 3) return;
        var due = _settings.CustomReminders.Where(r => r.Enabled && !r.Delivered
            && !string.IsNullOrWhiteSpace(r.Text) && r.DueAt <= DateTimeOffset.Now)
            .OrderBy(r => r.DueAt).ToArray();
        foreach (var reminder in due)
        {
            if (_notificationCards.Count >= 3) break;
            ShowNotification(reminder.Title, reminder.Text, NotificationCardMode.Acknowledge);
            reminder.Delivered = true;
            ScheduleSave();
        }
    }
}
