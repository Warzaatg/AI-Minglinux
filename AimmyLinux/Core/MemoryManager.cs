using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace AimmyLinux.Core;

public class MemoryManager
{
    private static readonly object _lock = new();
    private static MemoryManager? _instance;
    private Process _currentProcess;
    private Timer? _monitorTimer;

    public static MemoryManager Instance
    {
        get
        {
            lock (_lock)
            {
                return _instance ??= new MemoryManager();
            }
        }
    }

    public long CurrentMemoryMB => _currentProcess.WorkingSet64 / (1024 * 1024);
    public long MaxMemoryMB => ConfigManager.Current.MaxMemoryMB;
    public bool IsMemoryPressure => CurrentMemoryMB > MaxMemoryMB * 0.9;

    public event EventHandler<MemoryPressureEventArgs>? MemoryPressureDetected;

    private MemoryManager()
    {
        _currentProcess = Process.GetCurrentProcess();
        StartMonitoring();
    }

    private void StartMonitoring()
    {
        _monitorTimer = new Timer(_ =>
        {
            _currentProcess.Refresh();
            
            if (IsMemoryPressure)
            {
                MemoryPressureDetected?.Invoke(this, new MemoryPressureEventArgs
                {
                    CurrentMB = CurrentMemoryMB,
                    MaxMB = MaxMemoryMB
                });

                // Trigger garbage collection in low memory mode
                if (ConfigManager.Current.LowMemoryMode)
                {
                    GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
                    GC.WaitForPendingFinalizers();
                }
            }
        }, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    public void ForceGarbageCollection()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    public string GetMemoryStats()
    {
        _currentProcess.Refresh();
        var workingSet = _currentProcess.WorkingSet64 / (1024 * 1024);
        var privateMemory = _currentProcess.PrivateMemorySize64 / (1024 * 1024);
        var gcMemory = GC.GetTotalMemory(false) / (1024 * 1024);
        
        return $"Working Set: {workingSet}MB | Private: {privateMemory}MB | GC: {gcMemory}MB | Max: {MaxMemoryMB}MB";
    }

    public void Dispose()
    {
        _monitorTimer?.Dispose();
    }
}

public class MemoryPressureEventArgs : EventArgs
{
    public long CurrentMB { get; set; }
    public long MaxMB { get; set; }
    public float UsagePercentage => (float)CurrentMB / MaxMB * 100;
}
