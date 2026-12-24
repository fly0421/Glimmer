using System.IO;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private CursorStyleService? _cursorStyle;
    private Windows.CursorHaloWindow? _cursorHalo;
    public string CursorStyleStatus => _cursorStyle?.Status ?? "未启用 · 使用 Windows 原有鼠标";
    public void RefreshCursorStyle()
    {
        _cursorStyle ??= new CursorStyleService(new WindowsCursorSystem(), Path.Combine(Models.SettingsStore.Dir, "Cursors"));
        _cursorStyle.Update(_settings.CursorStyleEnabled, _settings.CursorPalette, _settings.CursorSize);
        if (!_settings.CursorHaloEnabled || !_settings.CursorStyleEnabled || !_cursorStyle.IsActive)
        {
            _cursorHalo?.Close();
            _cursorHalo = null;
        }
        else if (_cursorHalo == null)
        {
            _cursorHalo = new Windows.CursorHaloWindow(_settings.CursorHaloSize);
            _cursorHalo.Start();
        }
        else
        {
            _cursorHalo.SetDiameter(_settings.CursorHaloSize);
        }
    }
    public void RestoreWindowsCursor()
    {
        _settings.CursorStyleEnabled = false;
        RefreshCursorStyle();
        SaveNow();
    }
}

