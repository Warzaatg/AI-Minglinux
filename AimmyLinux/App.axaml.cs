using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AimmyLinux.UI;

namespace AimmyLinux;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Check if setup is needed
            var setupFlagFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".config", "aimmy-linux", ".setup_complete"
            );

            // Check for --setup flag
            bool forceSetup = Environment.GetCommandLineArgs().Length > 1 && 
                              Environment.GetCommandLineArgs()[1] == "--setup";
            
            bool needsSetup = !File.Exists(setupFlagFile) || forceSetup;

            if (needsSetup)
            {
                // Show setup wizard first
                var wizard = new SetupWizard();
                wizard.Closed += (s, e) =>
                {
                    // After wizard closes, show main window
                    desktop.MainWindow = new MainWindow();
                    desktop.MainWindow.Show();
                };
                wizard.Show();
            }
            else
            {
                // Show main window directly
                desktop.MainWindow = new MainWindow();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
