using System;
using System.IO;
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

        // Check if this is first run
        var setupFlagFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "aimmy-linux", ".setup_complete"
        );

        // Allow force setup with --setup flag
        bool forceSetup = args.Length > 0 && args[0] == "--setup";
        bool isFirstRun = !File.Exists(setupFlagFile) || forceSetup;

        if (isFirstRun)
        {
            Console.WriteLine("🎉 First time launch detected!");
            Console.WriteLine("Starting setup wizard...\n");
        }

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
