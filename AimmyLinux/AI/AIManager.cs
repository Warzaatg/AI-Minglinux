using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using AimmyLinux.Core;
using AimmyLinux.Input;

namespace AimmyLinux.AI;

/// <summary>
/// Main AI loop manager - coordinates screen capture, inference, and input
/// </summary>
public class AIManager : IDisposable
{
    private readonly InferenceEngine _inferenceEngine;
    private readonly ScreenCapture _screenCapture;
    private readonly X11MouseInput _mouseInput;
    private readonly ControllerInput? _controllerInput;
    
    private Thread? _aiThread;
    private bool _running = false;
    private bool _active = false;
    private DateTime _lastInferenceTime = DateTime.UtcNow;
    private int _frameCount = 0;
    private DateTime _lastFpsUpdate = DateTime.UtcNow;
    private float _currentFps = 0;

    public bool IsActive => _active;
    public float CurrentFPS => _currentFps;
    public bool IsModelLoaded => _inferenceEngine.IsLoaded;

    public event EventHandler<PredictionEventArgs>? PredictionReceived;

    public AIManager()
    {
        _inferenceEngine = new InferenceEngine();
        _screenCapture = new ScreenCapture();
        _mouseInput = new X11MouseInput();
        
        if (ConfigManager.Current.ControllerEnabled)
        {
            _controllerInput = new ControllerInput();
        }

        // Register memory pressure handler
        MemoryManager.Instance.MemoryPressureDetected += OnMemoryPressure;

        Console.WriteLine("✓ AI Manager initialized");
    }

    public void LoadModel(string modelPath)
    {
        try
        {
            _inferenceEngine.LoadModel(modelPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to load model: {ex.Message}");
        }
    }

    public void Start()
    {
        if (_running) return;

        if (!IsModelLoaded)
        {
            Console.WriteLine("✗ Cannot start: No model loaded");
            return;
        }

        _running = true;
        _aiThread = new Thread(AILoop)
        {
            Priority = ThreadPriority.AboveNormal,
            IsBackground = true,
            Name = "AI Loop Thread"
        };
        _aiThread.Start();
        Console.WriteLine("▶ AI Manager started");
    }

    public void Stop()
    {
        if (!_running) return;

        _running = false;
        _aiThread?.Join(1000);
        Console.WriteLine("⏸ AI Manager stopped");
    }

    public void SetActive(bool active)
    {
        _active = active;
        Console.WriteLine($"AI Active: {active}");
    }

    private async void AILoop()
    {
        var config = ConfigManager.Current;
        int targetFrameTime = 1000 / config.TargetFPS;

        while (_running)
        {
            try
            {
                // Update controller state
                _controllerInput?.Update();

                // Check if active (via trigger key or controller)
                bool shouldBeActive = CheckActivationTriggers();
                
                if (shouldBeActive && IsModelLoaded)
                {
                    if (!_active)
                    {
                        _active = true;
                    }

                    await ProcessFrame();
                    UpdateFPS();
                }
                else
                {
                    if (_active)
                    {
                        _active = false;
                    }
                    await Task.Delay(10);
                }

                // Check if model should be unloaded (memory optimization)
                if (_inferenceEngine.ShouldUnload())
                {
                    _inferenceEngine.UnloadModel();
                }

                // Frame rate limiting
                var elapsed = (DateTime.UtcNow - _lastInferenceTime).TotalMilliseconds;
                if (elapsed < targetFrameTime)
                {
                    await Task.Delay((int)(targetFrameTime - elapsed));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ AI Loop error: {ex.Message}");
                await Task.Delay(100);
            }
        }
    }

    private bool CheckActivationTriggers()
    {
        // Check controller trigger if enabled
        if (_controllerInput != null && _controllerInput.IsConnected)
        {
            var triggerButton = ConfigManager.Current.ControllerTriggerButton;
            
            // Support trigger axis (Right Trigger > 0.5)
            if (triggerButton.Contains("Trigger", StringComparison.OrdinalIgnoreCase))
            {
                float triggerValue = triggerButton.Contains("Right") ? 
                    _controllerInput.GetRightTrigger() : 
                    _controllerInput.GetLeftTrigger();
                
                if (triggerValue > 0.5f)
                    return true;
            }
            
            // Support button press
            if (_controllerInput.IsButtonPressed(triggerButton))
                return true;
        }

        // TODO: Add keyboard/mouse trigger checking
        // For now, always active if global toggle is on
        return ConfigManager.Current.GlobalActive;
    }

    private async Task ProcessFrame()
    {
        _lastInferenceTime = DateTime.UtcNow;

        var captureArea = _screenCapture.CaptureArea;
        var cursorPos = _mouseInput.GetCursorPosition();

        // Define detection box (640x640 around cursor or center)
        int detectionSize = 640;
        int detectionX = cursorPos.X - detectionSize / 2;
        int detectionY = cursorPos.Y - detectionSize / 2;
        
        // Clamp to screen bounds
        detectionX = Math.Clamp(detectionX, 0, captureArea.Width - detectionSize);
        detectionY = Math.Clamp(detectionY, 0, captureArea.Height - detectionSize);

        Rectangle detectionBox = new Rectangle(detectionX, detectionY, detectionSize, detectionSize);

        // Capture frame
        var frame = _screenCapture.Capture(detectionBox);
        if (frame == null) return;

        // Run inference
        var predictions = await _inferenceEngine.PredictAsync(frame, detectionBox);

        if (predictions.Length > 0)
        {
            var prediction = predictions[0];
            
            // Notify UI
            PredictionReceived?.Invoke(this, new PredictionEventArgs { Prediction = prediction });

            // Move mouse to target
            MoveCrosshairToPrediction(prediction, detectionBox);

            // Controller feedback
            if (_controllerInput != null && ConfigManager.Current.ControllerVibrationEnabled)
            {
                _controllerInput.VibrateOnTarget();
            }
        }
    }

    private void MoveCrosshairToPrediction(Prediction prediction, Rectangle detectionBox)
    {
        var config = ConfigManager.Current;
        
        int halfWidth = detectionBox.Width / 2;
        int halfHeight = detectionBox.Height / 2;

        int targetX = (int)prediction.CenterX - halfWidth;
        int targetY = (int)prediction.CenterY - halfHeight;

        // Apply sensitivity
        targetX = (int)(targetX * config.MouseSensitivity);
        targetY = (int)(targetY * config.MouseSensitivity);

        // Apply jitter if configured
        if (config.MouseJitter > 0)
        {
            Random rnd = new Random();
            targetX += rnd.Next(-config.MouseJitter, config.MouseJitter);
            targetY += rnd.Next(-config.MouseJitter, config.MouseJitter);
        }

        // Clamp movement range
        targetX = Math.Clamp(targetX, -150, 150);
        targetY = Math.Clamp(targetY, -150, 150);

        // Move mouse
        _mouseInput.MoveRelative(targetX, targetY);
    }

    private void UpdateFPS()
    {
        _frameCount++;
        var elapsed = (DateTime.UtcNow - _lastFpsUpdate).TotalSeconds;
        
        if (elapsed >= 1.0)
        {
            _currentFps = _frameCount / (float)elapsed;
            _frameCount = 0;
            _lastFpsUpdate = DateTime.UtcNow;
        }
    }

    private void OnMemoryPressure(object? sender, MemoryPressureEventArgs e)
    {
        Console.WriteLine($"⚠ Memory pressure detected: {e.CurrentMB}MB / {e.MaxMB}MB ({e.UsagePercentage:F1}%)");
        
        if (e.UsagePercentage > 95)
        {
            Console.WriteLine("  ⇨ Unloading model to free memory");
            _inferenceEngine.UnloadModel();
        }
    }

    public void Dispose()
    {
        Stop();
        _inferenceEngine?.Dispose();
        _screenCapture?.Dispose();
        _mouseInput?.Dispose();
        _controllerInput?.Dispose();
        Console.WriteLine("AI Manager disposed");
    }
}

public class PredictionEventArgs : EventArgs
{
    public Prediction Prediction { get; set; } = null!;
}
