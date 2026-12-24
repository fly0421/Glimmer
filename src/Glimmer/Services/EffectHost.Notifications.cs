using System;
using System.Collections.Generic;
using System.Linq;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private readonly List<NotificationCardWindow> _notificationCards = new();
    private readonly List<(string Title, string Message, NotificationCardMode Mode)> _pendingNotifications = new();
    private readonly List<(string Title, string Message, DateTime DueUtc)> _snoozedNotifications = new();

    private void ShowAppNotification(string title, string message)
        => ShowNotification(title, message, NotificationCardMode.Timed);

    private void ShowNotification(string title, string message, NotificationCardMode mode)
    {
        if (_disposed) return;
        if (WidgetsHidden || _notificationCards.Count >= 3)
        {
            int existing = _pendingNotifications.FindIndex(n => n.Title == title && n.Mode == mode
                && (mode == NotificationCardMode.Timed || n.Message == message));
            if (existing >= 0) _pendingNotifications[existing] = (title, message, mode);
            else _pendingNotifications.Add((title, message, mode));
            if (_pendingNotifications.Count > 12)
            {
                int timed = _pendingNotifications.FindIndex(n => n.Mode == NotificationCardMode.Timed);
                if (timed >= 0) _pendingNotifications.RemoveAt(timed);
            }
            return;
        }
        var card = new NotificationCardWindow(title, message, _settings.UiTheme, mode);
        card.SnoozeRequested += () => _snoozedNotifications.Add((title, message, DateTime.UtcNow.AddMinutes(5)));
        _notificationCards.Add(card);
        card.PlacementChanged += ArrangeNotificationCards;
        card.Closed += (_, _) =>
        {
            _notificationCards.Remove(card);
            if (!_disposed) RefreshAppNotifications();
        };
        card.Show(); ArrangeNotificationCards();
    }

    private void RefreshAppNotifications()
    {
        if (_disposed) return;
        foreach (var reminder in _snoozedNotifications.Where(n => n.DueUtc <= DateTime.UtcNow).ToArray())
        {
            _snoozedNotifications.Remove(reminder);
            ShowNotification(reminder.Title, reminder.Message, NotificationCardMode.Snoozable);
        }
        foreach (var card in _notificationCards.ToArray())
        {
            if (WidgetsHidden) card.Hide();
            else if (!card.IsVisible) card.Show();
        }
        if (WidgetsHidden) return;
        while (_pendingNotifications.Count > 0 && _notificationCards.Count < 3)
        {
            var next = _pendingNotifications[0]; _pendingNotifications.RemoveAt(0);
            ShowNotification(next.Title, next.Message, next.Mode);
        }
        ArrangeNotificationCards();
    }

    private void ArrangeNotificationCards()
    {
        double offset = _noteReminderWindow?.IsVisible == true ? _noteReminderWindow.ActualHeight + 10 : 0;
        foreach (var card in _notificationCards.AsEnumerable().Reverse())
        { card.PlaceAbove(offset); offset += card.ActualHeight + 10; }
    }

    private void DisposeAppNotifications()
    {
        _pendingNotifications.Clear();
        _snoozedNotifications.Clear();
        foreach (var card in _notificationCards.ToArray()) card.Close();
        _notificationCards.Clear();
    }
}
