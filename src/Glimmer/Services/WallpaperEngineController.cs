using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Glimmer.Services;

/// <summary>只控制已经运行的 Wallpaper Engine，并只恢复本程序停止过的实例。</summary>
internal sealed class WallpaperEngineController
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _executable;
    private int _instanceId;
    private bool _stoppedByUs;

    public Task SetStoppedAsync(bool shouldStop) => Task.Run(async () =>
    {
        await _gate.WaitAsync();
        try
        {
            if (shouldStop)
            {
                using Process? instance = FindRunningInstance();
                if (instance == null) return;
                if (_stoppedByUs && instance.Id == _instanceId) return;
                _stoppedByUs = false;
                string? executable;
                try { executable = instance.MainModule?.FileName; }
                catch { return; }
                if (string.IsNullOrEmpty(executable) || !File.Exists(executable)) return;

                if (Send(executable, "stop"))
                {
                    _executable = executable;
                    _instanceId = instance.Id;
                    _stoppedByUs = true;
                }
            }
            else
            {
                ResumeCore();
            }
        }
        catch (Exception ex) { Log.Write(ex); }
        finally { _gate.Release(); }
    });

    public void ResumeOnExit()
    {
        _gate.Wait();
        try { ResumeCore(); }
        catch (Exception ex) { Log.Write(ex); }
        finally { _gate.Release(); }
    }

    private void ResumeCore()
    {
        if (!_stoppedByUs) return;
        try
        {
            using Process? instance = FindRunningInstance();
            if (instance?.Id == _instanceId && _executable != null)
                Send(_executable, "play");
        }
        finally
        {
            _stoppedByUs = false;
            _executable = null;
            _instanceId = 0;
        }
    }

    private static Process? FindRunningInstance()
    {
        foreach (string name in new[] { "wallpaper64", "wallpaper32" })
        {
            Process[] processes = Process.GetProcessesByName(name);
            if (processes.Length == 0) continue;
            for (int i = 1; i < processes.Length; i++) processes[i].Dispose();
            return processes[0];
        }
        return null;
    }

    private static bool Send(string executable, string action)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(executable, $"-control {action}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(executable)!,
            });
            return process != null && process.WaitForExit(3000) && process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            return false;
        }
    }
}
