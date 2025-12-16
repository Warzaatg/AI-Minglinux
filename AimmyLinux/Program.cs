using System;
using System.Threading;
using Avalonia;
using AimmyLinux.Core;

namespace AimmyLinux;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Console.WriteLine("=== Aimmy Linux Edition ===");
        Console.WriteLine("Lightweight AI Aim Assist for Linux");
        Console.WriteLine("Optimized for low-end systems\n");

        // Initialize configuration
        ConfigManager.Initialize();

        // Start Avalonia UI
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
