using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AimmyLinux.Core;
using AimmyLinux.Input;

namespace AimmyLinux.UI;

public partial class SetupWizard : Window
{
    private int _currentStep = 1;
    private SystemInfo _systemInfo = new();
    private ControllerInput? _controllerInput;
    private DispatcherTimer? _controllerTestTimer;
    private string? _selectedModelPath;

    public SetupWizard()
    {
        InitializeComponent();
    }

    private void StartDetection_Click(object? sender, RoutedEventArgs e)
    {
        GoToStep(2);
        _ = DetectHardware();
    }

    private async Task DetectHardware()
    {
        await Task.Delay(500);

        // Detect CPU
        await DetectCPU();
        await Task.Delay(300);

        // Detect RAM
        await DetectRAM();
        await Task.Delay(300);

        // Detect GPU
        await DetectGPU();
        await Task.Delay(300);

        // Detect Controller
        await DetectController();
        await Task.Delay(300);

        // Detect Display Server
        await DetectDisplay();
        await Task.Delay(500);

        // Move to step 3
        GoToStep(3);
        DisplaySystemInfo();
    }

    private async Task DetectCPU()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectCPUText.Text = "⏳ Detecting CPU...";
        });

        try
        {
            var cpuInfo = File.ReadAllText("/proc/cpuinfo");
            var modelLine = cpuInfo.Split('\n')
                .FirstOrDefault(l => l.StartsWith("model name"))??
                .Split(':')
                .LastOrDefault()??
                .Trim();

            var coreCount = cpuInfo.Split('\n')
                .Count(l => l.StartsWith("processor"));

            _systemInfo.CPUName = modelLine ?? "Unknown CPU";
            _systemInfo.CPUCores = coreCount;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectCPUText.Text = $"✓ CPU: {_systemInfo.CPUName} ({coreCount} cores)";
                DetectCPUText.Foreground = Brushes.LightGreen;
            });
        }
        catch
        {
            _systemInfo.CPUName = "Unknown CPU";
            _systemInfo.CPUCores = Environment.ProcessorCount;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectCPUText.Text = $"✓ CPU: {_systemInfo.CPUCores} cores detected";
                DetectCPUText.Foreground = Brushes.LightGreen;
            });
        }
    }

    private async Task DetectRAM()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectRAMText.Text = "⏳ Detecting RAM...";
        });

        try
        {
            var memInfo = File.ReadAllText("/proc/meminfo");
            var totalLine = memInfo.Split('\n')
                .FirstOrDefault(l => l.StartsWith("MemTotal"));

            if (totalLine != null)
            {
                var totalKB = long.Parse(totalLine.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[1]);
                _systemInfo.TotalRAMGB = totalKB / (1024.0 * 1024.0);
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectRAMText.Text = $"✓ RAM: {_systemInfo.TotalRAMGB:F1} GB";
                DetectRAMText.Foreground = Brushes.LightGreen;
            });
        }
        catch
        {
            _systemInfo.TotalRAMGB = 4.0;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectRAMText.Text = "✓ RAM: ~4 GB (estimated)";
                DetectRAMText.Foreground = Brushes.LightGreen;
            });
        }
    }

    private async Task DetectGPU()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectGPUText.Text = "⏳ Detecting GPU...";
        });

        try
        {
            // Try nvidia-smi first
            var nvidiaProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=name --format=csv,noheader",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (nvidiaProcess != null)
            {
                var output = await nvidiaProcess.StandardOutput.ReadToEndAsync();
                await nvidiaProcess.WaitForExitAsync();

                if (nvidiaProcess.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                {
                    _systemInfo.GPUName = output.Trim();
                    _systemInfo.HasNVIDIA = true;
                    _systemInfo.HasCUDA = true;

                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        DetectGPUText.Text = $"✓ GPU: {_systemInfo.GPUName} (CUDA Available)";
                        DetectGPUText.Foreground = Brushes.LightGreen;
                    });
                    return;
                }
            }
        }
        catch { }

        // Fallback: Try lspci
        try
        {
            var lspciProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "lspci",
                Arguments = "-v",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (lspciProcess != null)
            {
                var output = await lspciProcess.StandardOutput.ReadToEndAsync();
                await lspciProcess.WaitForExitAsync();

                var gpuLine = output.Split('\n')
                    .FirstOrDefault(l => l.Contains("VGA") || l.Contains("3D"))??
                    .Split(':')
                    .LastOrDefault()??
                    .Trim();

                if (!string.IsNullOrEmpty(gpuLine))
                {
                    _systemInfo.GPUName = gpuLine;
                    _systemInfo.HasNVIDIA = gpuLine.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase);
                }
            }
        }
        catch { }

        if (string.IsNullOrEmpty(_systemInfo.GPUName))
        {
            _systemInfo.GPUName = "Integrated Graphics";
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectGPUText.Text = $"✓ GPU: {_systemInfo.GPUName}";
            DetectGPUText.Foreground = Brushes.LightGreen;
        });
    }

    private async Task DetectController()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectControllerText.Text = "⏳ Scanning for controllers...";
        });

        try
        {
            _controllerInput = new ControllerInput();
            _systemInfo.HasController = _controllerInput.IsConnected;
            _systemInfo.ControllerName = _controllerInput.ControllerName;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (_systemInfo.HasController)
                {
                    DetectControllerText.Text = $"✓ Controller: {_systemInfo.ControllerName}";
                    DetectControllerText.Foreground = Brushes.LightGreen;
                }
                else
                {
                    DetectControllerText.Text = "⚠ No controller detected";
                    DetectControllerText.Foreground = Brushes.Orange;
                }
            });
        }
        catch
        {
            _systemInfo.HasController = false;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectControllerText.Text = "⚠ No controller detected";
                DetectControllerText.Foreground = Brushes.Orange;
            });
        }
    }

    private async Task DetectDisplay()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectDisplayText.Text = "⏳ Detecting display server...";
        });

        var display = Environment.GetEnvironmentVariable("DISPLAY");
        var waylandDisplay = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");

        if (!string.IsNullOrEmpty(waylandDisplay))
        {
            _systemInfo.DisplayServer = "Wayland";
        }
        else if (!string.IsNullOrEmpty(display))
        {
            _systemInfo.DisplayServer = "X11";
        }
        else
        {
            _systemInfo.DisplayServer = "Unknown";
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            DetectDisplayText.Text = $"✓ Display Server: {_systemInfo.DisplayServer}";
            DetectDisplayText.Foreground = Brushes.LightGreen;
        });
    }

    private void DisplaySystemInfo()
    {
        // Update system info display
        InfoCPUText.Text = $"▪ CPU: {_systemInfo.CPUName} ({_systemInfo.CPUCores} cores)";
        InfoRAMText.Text = $"▪ RAM: {_systemInfo.TotalRAMGB:F1} GB";
        InfoGPUText.Text = $"▪ GPU: {_systemInfo.GPUName}" + (_systemInfo.HasCUDA ? " (CUDA)" : "");
        InfoControllerText.Text = _systemInfo.HasController ? 
            $"▪ Controller: {_systemInfo.ControllerName}" : 
            "▪ Controller: Not detected";
        InfoDisplayText.Text = $"▪ Display: {_systemInfo.DisplayServer}";

        // Calculate recommendations
        var recommendations = CalculateRecommendations();
        RecommendMemoryText.Text = $"✔ Max Memory: {recommendations.MaxMemoryMB} MB" + 
            (recommendations.LowMemoryMode ? " (Low Memory Mode)" : "");
        RecommendInferenceText.Text = $"✔ Inference: {recommendations.InferenceProvider}" +
            (recommendations.InferenceProvider == InferenceProvider.CPU ? " (Best for your GPU)" : "");
        RecommendFPSText.Text = $"✔ Target FPS: {recommendations.TargetFPS}";
    }

    private RecommendedSettings CalculateRecommendations()
    {
        var settings = new RecommendedSettings();

        // Memory recommendations
        if (_systemInfo.TotalRAMGB <= 4)
        {
            settings.MaxMemoryMB = 300;
            settings.LowMemoryMode = true;
            settings.TargetFPS = 45;
        }
        else if (_systemInfo.TotalRAMGB <= 8)
        {
            settings.MaxMemoryMB = 500;
            settings.LowMemoryMode = false;
            settings.TargetFPS = 60;
        }
        else
        {
            settings.MaxMemoryMB = 700;
            settings.LowMemoryMode = false;
            settings.TargetFPS = 90;
        }

        // GPU recommendations
        // Old GPUs (like GT 650M) work better with CPU
        bool isOldGPU = _systemInfo.GPUName.Contains("GT ") || 
                        _systemInfo.GPUName.Contains("GTX 6") ||
                        _systemInfo.GPUName.Contains("GTX 7");

        if (_systemInfo.HasCUDA && !isOldGPU && _systemInfo.TotalRAMGB > 6)
        {
            settings.InferenceProvider = InferenceProvider.CUDA;
        }
        else
        {
            settings.InferenceProvider = InferenceProvider.CPU;
        }

        // Display server
        settings.MouseMethod = _systemInfo.DisplayServer == "X11" ? 
            MouseMovementMethod.X11_XTest : 
            MouseMovementMethod.Wayland_UInput;

        return settings;
    }

    private void ApplyRecommendations_Click(object? sender, RoutedEventArgs e)
    {
        var recommendations = CalculateRecommendations();
        
        // Apply to config
        ConfigManager.Current.MaxMemoryMB = recommendations.MaxMemoryMB;
        ConfigManager.Current.LowMemoryMode = recommendations.LowMemoryMode;
        ConfigManager.Current.InferenceProvider = recommendations.InferenceProvider;
        ConfigManager.Current.TargetFPS = recommendations.TargetFPS;
        ConfigManager.Current.MouseMethod = recommendations.MouseMethod;
        ConfigManager.Current.ControllerEnabled = _systemInfo.HasController;
        ConfigManager.Save();

        // Move to controller setup
        GoToStep(4);
        SetupControllerStep();
    }

    private void SetupControllerStep()
    {
        if (_systemInfo.HasController && _controllerInput != null)
        {
            ControllerStatusText.Text = $"✓ Controller detected: {_systemInfo.ControllerName}\n\nLet's test your controller to make sure everything works correctly.";
            ControllerTestPanel.IsVisible = true;
            
            // Start controller test timer
            _controllerTestTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _controllerTestTimer.Tick += UpdateControllerTest;
            _controllerTestTimer.Start();
        }
        else
        {
            ControllerStatusText.Text = "⚠ No controller detected.\n\nYou can still use Aimmy with keyboard/mouse triggers.\nConnect a controller later and restart to enable controller features.";
            ControllerTestPanel.IsVisible = false;
        }
    }

    private void UpdateControllerTest(object? sender, EventArgs e)
    {
        if (_controllerInput == null) return;

        _controllerInput.Update();

        // Check for button presses
        var buttons = new List<string>();
        var buttonNames = new[] { "A", "B", "X", "Y", "LB", "RB", "Start", "Back" };
        foreach (var btn in buttonNames)
        {
            if (_controllerInput.IsButtonPressed(btn))
                buttons.Add(btn);
        }

        TestButtonText.Text = buttons.Count > 0 ? 
            $"Buttons: {string.Join(", ", buttons)}" : 
            "Buttons: None";

        // Triggers
        var lt = _controllerInput.GetLeftTrigger();
        var rt = _controllerInput.GetRightTrigger();
        TestTriggerText.Text = $"Triggers: L:{lt:F2} R:{rt:F2}";
        TestTriggerText.Foreground = (rt > 0.5f || lt > 0.5f) ? Brushes.LightGreen : Brushes.Gray;

        // Left stick
        var (lx, ly) = _controllerInput.GetLeftStick();
        TestStickText.Text = $"Left Stick: X:{lx:F2} Y:{ly:F2}";
        TestStickText.Foreground = (Math.Abs(lx) > 0.2f || Math.Abs(ly) > 0.2f) ? 
            Brushes.LightGreen : Brushes.Gray;
    }

    private void TestVibration_Click(object? sender, RoutedEventArgs e)
    {
        _controllerInput?.Vibrate(32000, 32000, 300);
    }

    private void SkipController_Click(object? sender, RoutedEventArgs e)
    {
        _controllerTestTimer?.Stop();
        GoToStep(5);
        LoadModelStep();
    }

    private void NextFromController_Click(object? sender, RoutedEventArgs e)
    {
        _controllerTestTimer?.Stop();
        GoToStep(5);
        LoadModelStep();
    }

    private void LoadModelStep()
    {
        // Scan for models
        var modelsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
        ModelPathText.Text = modelsDir;
        
        if (Directory.Exists(modelsDir))
        {
            var models = Directory.GetFiles(modelsDir, "*.onnx");
            if (models.Length > 0)
            {
                ModelListBox.Items.Clear();
                foreach (var model in models)
                {
                    ModelListBox.Items.Add(Path.GetFileName(model));
                }
                NoModelsText.IsVisible = false;
            }
            else
            {
                NoModelsText.IsVisible = true;
            }
        }
    }

    private void ModelList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ModelListBox.SelectedItem != null)
        {
            var modelsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
            _selectedModelPath = Path.Combine(modelsDir, ModelListBox.SelectedItem.ToString()!);
            LoadModelButton.IsEnabled = true;
        }
    }

    private async void BrowseModel_Click(object? sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select ONNX Model",
            Filters = new List<FileDialogFilter>
            {
                new FileDialogFilter { Name = "ONNX Models", Extensions = { "onnx" } },
                new FileDialogFilter { Name = "All Files", Extensions = { "*" } }
            }
        };

        var result = await dialog.ShowAsync(this);
        if (result != null && result.Length > 0)
        {
            _selectedModelPath = result[0];
            LoadModelButton.IsEnabled = true;
        }
    }

    private void LoadModel_Click(object? sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_selectedModelPath))
        {
            ConfigManager.Current.ModelPath = _selectedModelPath;
            ConfigManager.Save();
            
            GoToStep(6);
            ShowSummary();
        }
    }

    private void ShowSummary()
    {
        var config = ConfigManager.Current;
        var summary = $"Memory: {config.MaxMemoryMB} MB" +
            (config.LowMemoryMode ? " (Low Memory Mode)" : "") +
            $"\nInference: {config.InferenceProvider}" +
            $"\nTarget FPS: {config.TargetFPS}" +
            $"\nMouse Method: {config.MouseMethod}" +
            $"\nController: {(config.ControllerEnabled ? "Enabled" : "Disabled")}" +
            $"\nModel: {Path.GetFileName(config.ModelPath)}";

        SummaryText.Text = summary;
    }

    private void Finish_Click(object? sender, RoutedEventArgs e)
    {
        // Mark setup as complete
        ConfigManager.Current.GlobalActive = false; // Don't auto-start
        ConfigManager.Save();

        // Create a flag file to indicate setup is complete
        var setupFlagFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "aimmy-linux", ".setup_complete"
        );
        File.WriteAllText(setupFlagFile, DateTime.UtcNow.ToString());

        Close();
    }

    private void GoToStep(int step)
    {
        _currentStep = step;
        
        // Hide all steps
        Step1.IsVisible = false;
        Step2.IsVisible = false;
        Step3.IsVisible = false;
        Step4.IsVisible = false;
        Step5.IsVisible = false;
        Step6.IsVisible = false;

        // Show current step
        switch (step)
        {
            case 1: Step1.IsVisible = true; break;
            case 2: Step2.IsVisible = true; break;
            case 3: Step3.IsVisible = true; break;
            case 4: Step4.IsVisible = true; break;
            case 5: Step5.IsVisible = true; break;
            case 6: Step6.IsVisible = true; break;
        }

        // Update progress indicators
        var progressDots = new[] { Progress1, Progress2, Progress3, Progress4, Progress5, Progress6 };
        for (int i = 0; i < progressDots.Length; i++)
        {
            progressDots[i].Fill = i < step ? Brushes.LightGreen : Brushes.Gray;
        }

        StepIndicator.Text = $"Step {step} of 6";
    }
}

public class SystemInfo
{
    public string CPUName { get; set; } = "";
    public int CPUCores { get; set; }
    public double TotalRAMGB { get; set; }
    public string GPUName { get; set; } = "";
    public bool HasNVIDIA { get; set; }
    public bool HasCUDA { get; set; }
    public bool HasController { get; set; }
    public string ControllerName { get; set; } = "";
    public string DisplayServer { get; set; } = "";
}

public class RecommendedSettings
{
    public int MaxMemoryMB { get; set; }
    public bool LowMemoryMode { get; set; }
    public InferenceProvider InferenceProvider { get; set; }
    public int TargetFPS { get; set; }
    public MouseMovementMethod MouseMethod { get; set; }
}
