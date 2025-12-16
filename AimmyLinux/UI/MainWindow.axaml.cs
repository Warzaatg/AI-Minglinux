using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AimmyLinux.AI;
using AimmyLinux.Core;

namespace AimmyLinux.UI;

public partial class MainWindow : Window
{
    private AIManager? _aiManager;
    private DispatcherTimer? _uiUpdateTimer;
    private bool _isActive = false;

    public MainWindow()
    {
        InitializeComponent();
        InitializeUI();
        StartUIUpdateTimer();
    }

    private void InitializeUI()
    {
        // Initialize AI Manager
        _aiManager = new AIManager();
        _aiManager.PredictionReceived += OnPredictionReceived;

        // Load configuration into UI
        var config = ConfigManager.Current;
        
        MaxMemorySlider.Value = config.MaxMemoryMB;
        LowMemoryModeCheck.IsChecked = config.LowMemoryMode;
        UnloadModelCheck.IsChecked = config.UnloadModelWhenInactive;
        ConfidenceSlider.Value = config.MinConfidence;
        SensitivitySlider.Value = config.MouseSensitivity;
        ControllerEnabledCheck.IsChecked = config.ControllerEnabled;
        ControllerVibrationCheck.IsChecked = config.ControllerVibrationEnabled;
        DeadzoneSlider.Value = config.ControllerDeadzone;
        InferenceProviderCombo.SelectedIndex = (int)config.InferenceProvider;
        MouseMethodCombo.SelectedIndex = (int)config.MouseMethod;

        // Try to auto-load model if it exists
        if (File.Exists(config.ModelPath))
        {
            LoadModelAsync(config.ModelPath);
        }

        UpdateStatusUI();
    }

    private void StartUIUpdateTimer()
    {
        _uiUpdateTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _uiUpdateTimer.Tick += (s, e) => UpdateStatusUI();
        _uiUpdateTimer.Start();
    }

    private void UpdateStatusUI()
    {
        if (_aiManager == null) return;

        // Update status texts
        StatusModelText.Text = $"Model: {(_aiManager.IsModelLoaded ? "✓ Loaded" : "✗ Not Loaded")}";
        StatusActiveText.Text = $"Status: {(_aiManager.IsActive ? "🟢 Active" : "⚪ Inactive")}";
        StatusFPSText.Text = $"FPS: {_aiManager.CurrentFPS:F1}";
        
        var memStats = MemoryManager.Instance.GetMemoryStats();
        StatusMemoryText.Text = $"Memory: {MemoryManager.Instance.CurrentMemoryMB} MB / {MemoryManager.Instance.MaxMemoryMB} MB";
        
        // Footer updates
        FooterMemoryText.Text = $"RAM: {MemoryManager.Instance.CurrentMemoryMB} MB";
        FooterFPSText.Text = $"FPS: {_aiManager.CurrentFPS:F0}";
        
        if (_isActive)
        {
            FooterStatusText.Text = "🟢 Aim Assist Active - Press trigger to aim";
        }
        else if (_aiManager.IsModelLoaded)
        {
            FooterStatusText.Text = "Ready - Click 'Start Aim Assist' to begin";
        }
        else
        {
            FooterStatusText.Text = "Please load a model to start";
        }
    }

    // Button Handlers
    private void ToggleActive_Click(object? sender, RoutedEventArgs e)
    {
        if (_aiManager == null || !_aiManager.IsModelLoaded)
        {
            ShowNotification("Please load a model first!");
            return;
        }

        _isActive = !_isActive;
        
        if (_isActive)
        {
            ConfigManager.Current.GlobalActive = true;
            _aiManager.Start();
            ToggleActiveButton.Content = "⏸ Stop Aim Assist";
            ToggleActiveButton.Background = Avalonia.Media.Brushes.OrangeRed;
            ShowNotification("Aim assist started!");
        }
        else
        {
            ConfigManager.Current.GlobalActive = false;
            _aiManager.Stop();
            ToggleActiveButton.Content = "▶ Start Aim Assist";
            ToggleActiveButton.Background = Avalonia.Media.Brush.Parse("#00cc66");
            ShowNotification("Aim assist stopped.");
        }
    }

    private async void LoadModel_Click(object? sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select ONNX Model",
            Filters = new System.Collections.Generic.List<FileDialogFilter>
            {
                new FileDialogFilter { Name = "ONNX Models", Extensions = { "onnx" } },
                new FileDialogFilter { Name = "All Files", Extensions = { "*" } }
            }
        };

        var result = await dialog.ShowAsync(this);
        if (result != null && result.Length > 0)
        {
            await LoadModelAsync(result[0]);
        }
    }

    private async Task LoadModelAsync(string modelPath)
    {
        try
        {
            ShowNotification("Loading model...");
            
            await Task.Run(() =>
            {
                _aiManager?.LoadModel(modelPath);
                ConfigManager.Current.ModelPath = modelPath;
                ConfigManager.Save();
            });

            ShowNotification($"✓ Model loaded: {Path.GetFileName(modelPath)}");
        }
        catch (Exception ex)
        {
            ShowNotification($"✗ Failed to load model: {ex.Message}");
        }
    }

    // Settings Handlers
    private void MaxMemory_Changed(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (MaxMemoryValue == null) return;
        MaxMemoryValue.Text = $"{(int)e.NewValue}";
        ConfigManager.Current.MaxMemoryMB = (int)e.NewValue;
        ConfigManager.Save();
    }

    private void LowMemoryMode_Changed(object? sender, RoutedEventArgs e)
    {
        if (LowMemoryModeCheck == null) return;
        ConfigManager.Current.LowMemoryMode = LowMemoryModeCheck.IsChecked ?? false;
        ConfigManager.Save();
    }

    private void UnloadModel_Changed(object? sender, RoutedEventArgs e)
    {
        if (UnloadModelCheck == null) return;
        ConfigManager.Current.UnloadModelWhenInactive = UnloadModelCheck.IsChecked ?? false;
        ConfigManager.Save();
    }

    private void Confidence_Changed(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (ConfidenceValue == null) return;
        ConfidenceValue.Text = $"{e.NewValue:F2}";
        ConfigManager.Current.MinConfidence = (float)e.NewValue;
        ConfigManager.Save();
    }

    private void Sensitivity_Changed(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (SensitivityValue == null) return;
        SensitivityValue.Text = $"{e.NewValue:F2}";
        ConfigManager.Current.MouseSensitivity = (float)e.NewValue;
        ConfigManager.Save();
    }

    private void Deadzone_Changed(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (DeadzoneValue == null) return;
        DeadzoneValue.Text = $"{e.NewValue:F2}";
        ConfigManager.Current.ControllerDeadzone = (float)e.NewValue;
        ConfigManager.Save();
    }

    private void ControllerEnabled_Changed(object? sender, RoutedEventArgs e)
    {
        if (ControllerEnabledCheck == null) return;
        ConfigManager.Current.ControllerEnabled = ControllerEnabledCheck.IsChecked ?? false;
        ConfigManager.Save();
    }

    private void ControllerVibration_Changed(object? sender, RoutedEventArgs e)
    {
        if (ControllerVibrationCheck == null) return;
        ConfigManager.Current.ControllerVibrationEnabled = ControllerVibrationCheck.IsChecked ?? false;
        ConfigManager.Save();
    }

    private void InferenceProvider_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (InferenceProviderCombo == null) return;
        ConfigManager.Current.InferenceProvider = (InferenceProvider)InferenceProviderCombo.SelectedIndex;
        ConfigManager.Save();
        ShowNotification("Restart required for provider change to take effect.");
    }

    private void MouseMethod_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (MouseMethodCombo == null) return;
        ConfigManager.Current.MouseMethod = (MouseMovementMethod)MouseMethodCombo.SelectedIndex;
        ConfigManager.Save();
    }

    private void OnPredictionReceived(object? sender, PredictionEventArgs e)
    {
        // Handle prediction visualization if needed
    }

    private void ShowNotification(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            FooterStatusText.Text = message;
        });
        Console.WriteLine(message);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _uiUpdateTimer?.Stop();
        _aiManager?.Dispose();
        base.OnClosing(e);
    }
}
