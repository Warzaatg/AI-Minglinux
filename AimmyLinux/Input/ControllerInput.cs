using System;
using System.Collections.Generic;
using SDL2;
using AimmyLinux.Core;

namespace AimmyLinux.Input;

/// <summary>
/// SDL2-based controller input/output for Linux
/// Supports Xbox, PlayStation, and generic USB controllers
/// </summary>
public class ControllerInput : IDisposable
{
    private IntPtr _controller = IntPtr.Zero;
    private IntPtr _joystick = IntPtr.Zero;
    private bool _initialized = false;
    private Dictionary<string, bool> _buttonStates = new();
    private DateTime _lastVibrationTime = DateTime.MinValue;

    public bool IsConnected => _initialized && _controller != IntPtr.Zero;
    public string ControllerName { get; private set; } = "Unknown";

    public ControllerInput()
    {
        Initialize();
    }

    private void Initialize()
    {
        try
        {
            // Initialize SDL2 with gamecontroller subsystem
            if (SDL.SDL_Init(SDL.SDL_INIT_GAMECONTROLLER | SDL.SDL_INIT_HAPTIC) < 0)
            {
                throw new Exception($"SDL2 Init failed: {SDL.SDL_GetError()}");
            }

            // Check for available controllers
            int numControllers = 0;
            for (int i = 0; i < SDL.SDL_NumJoysticks(); i++)
            {
                if (SDL.SDL_IsGameController(i) == SDL.SDL_bool.SDL_TRUE)
                {
                    numControllers++;
                }
            }

            if (numControllers == 0)
            {
                Console.WriteLine("! No controllers detected. Controller support disabled.");
                return;
            }

            // Open the first available controller (or configured index)
            int controllerIndex = Math.Min(ConfigManager.Current.ControllerIndex, numControllers - 1);
            _controller = SDL.SDL_GameControllerOpen(controllerIndex);
            
            if (_controller == IntPtr.Zero)
            {
                throw new Exception($"Failed to open controller {controllerIndex}: {SDL.SDL_GetError()}");
            }

            _joystick = SDL.SDL_GameControllerGetJoystick(_controller);
            ControllerName = SDL.SDL_GameControllerName(_controller);
            _initialized = true;

            Console.WriteLine($"✓ Controller initialized: {ControllerName}");
            Console.WriteLine($"  Index: {controllerIndex}");
            Console.WriteLine($"  Vibration: {(ConfigManager.Current.ControllerVibrationEnabled ? "Enabled" : "Disabled")}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Controller initialization failed: {ex.Message}");
            Console.WriteLine("  Controller support disabled");
        }
    }

    public void Update()
    {
        if (!_initialized) return;

        // Poll SDL events to update controller state
        SDL.SDL_Event evt;
        while (SDL.SDL_PollEvent(out evt) != 0)
        {
            // Process controller events if needed
        }
    }

    public bool IsButtonPressed(string buttonName)
    {
        if (!_initialized) return false;

        try
        {
            var button = ParseButton(buttonName);
            var state = SDL.SDL_GameControllerGetButton(_controller, button);
            return state == 1;
        }
        catch
        {
            return false;
        }
    }

    public float GetAxis(SDL.SDL_GameControllerAxis axis)
    {
        if (!_initialized) return 0f;

        try
        {
            short value = SDL.SDL_GameControllerGetAxis(_controller, axis);
            float normalized = value / 32767f;
            
            // Apply deadzone
            float deadzone = ConfigManager.Current.ControllerDeadzone;
            if (Math.Abs(normalized) < deadzone)
                return 0f;
            
            return normalized;
        }
        catch
        {
            return 0f;
        }
    }

    public (float X, float Y) GetLeftStick()
    {
        return (
            GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_LEFTX),
            GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_LEFTY)
        );
    }

    public (float X, float Y) GetRightStick()
    {
        return (
            GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_RIGHTX),
            GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_RIGHTY)
        );
    }

    public float GetLeftTrigger()
    {
        return GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERLEFT);
    }

    public float GetRightTrigger()
    {
        return GetAxis(SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERRIGHT);
    }

    public void Vibrate(ushort lowFrequency, ushort highFrequency, uint durationMs = 100)
    {
        if (!_initialized || !ConfigManager.Current.ControllerVibrationEnabled)
            return;

        try
        {
            // Prevent vibration spam
            if ((DateTime.UtcNow - _lastVibrationTime).TotalMilliseconds < 50)
                return;

            SDL.SDL_GameControllerRumble(_controller, lowFrequency, highFrequency, durationMs);
            _lastVibrationTime = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Vibration error: {ex.Message}");
        }
    }

    public void VibrateOnTarget()
    {
        // Light vibration when target is detected
        Vibrate(8000, 8000, 50);
    }

    public void VibrateOnLock()
    {
        // Medium vibration when locked on target
        Vibrate(16000, 16000, 100);
    }

    private SDL.SDL_GameControllerButton ParseButton(string buttonName)
    {
        return buttonName.ToLower() switch
        {
            "a" or "cross" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_A,
            "b" or "circle" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_B,
            "x" or "square" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_X,
            "y" or "triangle" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_Y,
            "back" or "select" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_BACK,
            "guide" or "home" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_GUIDE,
            "start" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_START,
            "leftstick" or "l3" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_LEFTSTICK,
            "rightstick" or "r3" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_RIGHTSTICK,
            "leftshoulder" or "lb" or "l1" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_LEFTSHOULDER,
            "rightshoulder" or "rb" or "r1" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_RIGHTSHOULDER,
            "dpadup" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_DPAD_UP,
            "dpaddown" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_DPAD_DOWN,
            "dpadleft" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_DPAD_LEFT,
            "dpadright" => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_DPAD_RIGHT,
            _ => SDL.SDL_GameControllerButton.SDL_CONTROLLER_BUTTON_A
        };
    }

    public void Dispose()
    {
        if (_initialized)
        {
            if (_controller != IntPtr.Zero)
            {
                SDL.SDL_GameControllerClose(_controller);
                _controller = IntPtr.Zero;
            }
            SDL.SDL_Quit();
            _initialized = false;
            Console.WriteLine("Controller input disposed");
        }
    }
}
