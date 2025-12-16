using System;
using System.IO;
using Newtonsoft.Json;

namespace AimmyLinux.Core;

public class ConfigManager
{
    private static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "aimmy-linux", "config.json"
    );

    public static AppConfig Current { get; private set; } = new();

    public static void Initialize()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                Current = JsonConvert.DeserializeObject<AppConfig>(json) ?? new AppConfig();
                Console.WriteLine($"✓ Configuration loaded from {ConfigPath}");
            }
            else
            {
                Console.WriteLine("! No configuration found, using defaults");
                Save();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error loading config: {ex.Message}");
            Current = new AppConfig();
        }
    }

    public static void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonConvert.SerializeObject(Current, Formatting.Indented);
            File.WriteAllText(ConfigPath, json);
            Console.WriteLine($"✓ Configuration saved to {ConfigPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error saving config: {ex.Message}");
        }
    }
}

public class AppConfig
{
    // Memory Settings
    public int MaxMemoryMB { get; set; } = 400;
    public bool LowMemoryMode { get; set; } = false;
    public bool UnloadModelWhenInactive { get; set; } = true;

    // AI Settings
    public string ModelPath { get; set; } = "models/default.onnx";
    public InferenceProvider InferenceProvider { get; set; } = InferenceProvider.CPU;
    public ModelPrecision ModelPrecision { get; set; } = ModelPrecision.FP32;
    public float MinConfidence { get; set; } = 0.5f;
    public int FovSize { get; set; } = 640;

    // Input Settings
    public bool GlobalActive { get; set; } = false;
    public string TriggerKey { get; set; } = "XButton2";
    public MouseMovementMethod MouseMethod { get; set; } = MouseMovementMethod.X11_XTest;
    
    // Controller Settings
    public bool ControllerEnabled { get; set; } = true;
    public int ControllerIndex { get; set; } = 0;
    public string ControllerTriggerButton { get; set; } = "RightTrigger";
    public bool ControllerVibrationEnabled { get; set; } = true;
    public float ControllerDeadzone { get; set; } = 0.15f;
    public bool ControllerOutputEnabled { get; set; } = false;

    // Performance Settings
    public int TargetFPS { get; set; } = 60;
    public float MouseSensitivity { get; set; } = 0.8f;
    public int MouseJitter { get; set; } = 0;
    
    // Display Settings
    public bool ShowOverlay { get; set; } = true;
    public bool ShowFPS { get; set; } = true;
    public bool ShowMemoryUsage { get; set; } = true;
}

public enum InferenceProvider
{
    CPU,
    CUDA
}

public enum ModelPrecision
{
    FP32,
    FP16,
    INT8
}

public enum MouseMovementMethod
{
    X11_XTest,
    X11_XWarpPointer,
    Wayland_UInput,
    Wayland_YDotool
}
