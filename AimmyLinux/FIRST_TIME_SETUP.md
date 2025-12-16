# 🎉 Aimmy Linux - First Time Setup Guide

Welcome to Aimmy Linux! This guide will walk you through your first launch and setup.

## 🚀 What to Expect

When you launch Aimmy Linux for the first time, you'll see an **interactive setup wizard** that will:

1. **Detect Your Hardware** 🔍
   - Automatically scan CPU, RAM, GPU
   - Check for NVIDIA GPU and CUDA support
   - Detect connected controllers
   - Identify display server (X11/Wayland)

2. **Configure Optimal Settings** ⚙️
   - Calculate best memory limits for your RAM
   - Choose CPU or CUDA inference based on your GPU
   - Set recommended FPS target
   - Select appropriate mouse movement method

3. **Test Your Controller** 🎮
   - Real-time button/trigger/stick testing
   - Vibration feedback test
   - Configure button mapping

4. **Load AI Model** 🤖
   - Browse for ONNX models
   - Auto-scan models folder
   - Validate model format

5. **Ready to Go!** ✅
   - Review your configuration
   - Launch into main application

## 📋 Before You Start

### System Preparation

Make sure you've completed the installation steps:

```bash
# 1. Install dependencies
cd /app/AimmyLinux
./install.sh

# 2. Connect your controller (optional but recommended)
# - Plug in via USB, OR
# - Pair via Bluetooth (see controller pairing guide below)

# 3. Ensure you have at least one ONNX model
# Copy from original Aimmy or place in models/ directory
cp /app/models/*.onnx /app/AimmyLinux/models/
```

### Controller Pairing (If Using Bluetooth)

**Xbox Controller:**
```bash
# 1. Press and hold pairing button on controller (top edge)
# 2. Open Bluetooth manager
bluetoothctl
scan on
# 3. Wait for controller to appear (e.g., Xbox Wireless Controller)
pair XX:XX:XX:XX:XX:XX
connect XX:XX:XX:XX:XX:XX
trust XX:XX:XX:XX:XX:XX
exit
```

**PlayStation Controller:**
```bash
# 1. Press Share + PS button together until light bar flashes
# 2. Open Bluetooth manager
bluetoothctl
scan on
# 3. Wait for controller to appear (e.g., Wireless Controller)
pair XX:XX:XX:XX:XX:XX
connect XX:XX:XX:XX:XX:XX
trust XX:XX:XX:XX:XX:XX
exit
```

## 🎯 Step-by-Step Setup Wizard

### Step 1: Welcome Screen

You'll see a welcome message explaining what the wizard will do.

**Action:** Click "▶ Start Detection"

---

### Step 2: Hardware Detection

The wizard automatically scans your system:

```
✓ CPU: Intel Core i7-3615QM (4 cores)
✓ RAM: 4.0 GB
✓ GPU: NVIDIA GeForce GT 650M
✓ Controller: Xbox Wireless Controller
✓ Display Server: X11
```

**Wait for detection to complete** (~2-3 seconds)

---

### Step 3: System Information & Recommendations

The wizard shows what it detected and recommends optimal settings:

**Hardware Detected:**
- CPU, RAM, GPU info
- Controller status
- Display server type

**Recommended Settings:**
- Max Memory: 300-700 MB (based on your RAM)
- Inference: CPU or CUDA (based on your GPU)
- Target FPS: 45-90 (based on system power)

**For 4GB RAM (like MacBook Pro 9.1):**
```
✔ Max Memory: 350 MB
✔ Inference: CPU (Best for GT 650M)
✔ Target FPS: 60
```

**Action:** Click "✅ Apply Recommendations"

> **Note:** These are optimized for your hardware. You can change them later in Settings.

---

### Step 4: Controller Setup

If a controller was detected, you'll see a **live test panel**:

**Real-time feedback:**
- **Buttons:** Shows which buttons you press (A, B, X, Y, LB, RB, etc.)
- **Triggers:** Displays analog values (0.00 - 1.00)
  - `Triggers: L:0.00 R:0.85` (turns green when > 0.5)
- **Left Stick:** Shows X/Y position
  - `Left Stick: X:0.75 Y:-0.32` (turns green when moved)

**Test Vibration:**
Click "Test Vibration" to feel controller feedback (300ms buzz)

**What to Test:**
1. Press all face buttons (A, B, X, Y)
2. Press shoulder buttons (LB, RB)
3. Pull both triggers (LT, RT) - should read > 0.50
4. Move left stick in all directions
5. Test vibration button

**If everything works:**
- Colors turn green when buttons pressed
- Trigger values change when pulled
- Vibration felt when test button clicked

**Actions:**
- **Next →** if controller works (recommended)
- **Skip Controller Setup** if no controller or having issues

> **Troubleshooting:** If controller not detected, press any button to wake it up, then restart setup wizard with: `dotnet run -- --setup`

---

### Step 5: Load AI Model

You need a YOLOv8 ONNX model for detection.

**Option A: Select from Available Models**

If you copied models to `/app/AimmyLinux/models/`, they'll appear in the list:

```
Available Models:
  ✓ default.onnx
  ✓ universal_v3.onnx
  ✓ phantom_forces.onnx
```

**Action:** Click a model to select it, then "➡ Load & Continue"

**Option B: Browse for Model**

If no models in list, click "📁 Browse for Model" to select from anywhere.

**Model Requirements:**
- Format: ONNX (.onnx file)
- Type: YOLOv8 exported model
- Output shape: [1, 5, 8400]

---

### Step 6: Setup Complete! 🎉

You'll see a summary of your configuration:

```
Your Configuration:
Memory: 350 MB
Inference: CPU
Target FPS: 60
Mouse Method: X11 XTest
Controller: Enabled
Model: universal_v3.onnx
```

**Quick Tips Displayed:**
- Click 'Start Aim Assist' in main window
- Hold Right Trigger to activate
- Aim near targets - AI adjusts crosshair
- Feel vibration when target detected
- Adjust settings anytime in Settings tab

**Action:** Click "✅ Finish & Launch"

The setup wizard closes and the **main Aimmy window opens**.

---

## 🎮 Using Aimmy After Setup

### Main Window Overview

**Status Tab:**
- 🟢 System Status (Model loaded, Active/Inactive, FPS, Memory)
- Quick Actions (Start/Stop button, Load Model button)

**Settings Tab:**
- 🧠 Memory Settings (adjust limits)
- 🤖 AI Settings (change inference provider)
- 🎮 Controller Settings (tweak deadzone, vibration)
- 🖱 Mouse Settings (sensitivity, movement method)

**About Tab:**
- Version info and documentation

### Starting Aim Assist

1. **Status Tab** → Click **"▶ Start Aim Assist"**
   - Button turns red: **"⏸ Stop Aim Assist"**
   - Footer shows: "🟢 Aim Assist Active"

2. **Activate with Controller:**
   - Hold **Right Trigger** (> 50%)
   - AI starts detecting and adjusting aim
   - Feel vibration when target locked

3. **Or Activate with Mouse:**
   - (Not configured by default, add in future)

### What Happens When Active

1. **You hold Right Trigger** → AI activates
2. **Aim near a target** → AI detects in 640x640 FOV
3. **Mouse moves slightly** → Crosshair adjusts to target
4. **Controller vibrates** → Target locked (if enabled)
5. **Release trigger** → AI stops

### Performance Monitoring

Bottom bar shows real-time stats:
```
Ready | RAM: 287 MB | FPS: 58
```

Status tab shows:
```
Model: ✓ Loaded
Status: 🟢 Active
FPS: 58.3
Memory: 287 MB / 350 MB
Controller: ✓ Connected
```

---

## 🔧 Adjusting Settings

### If Performance is Low

**Memory Tab:**
1. Lower "Max Memory" slider to 250 MB
2. Enable "Low Memory Mode"
3. Enable "Unload Model When Inactive"

**AI Tab:**
1. Keep "Inference Provider" on CPU (don't use CUDA on old GPUs)
2. Lower "Min Confidence" to 0.4 (more detections)

### If Aim is Too Fast/Slow

**Mouse Settings:**
1. Adjust "Sensitivity" slider
   - Lower (0.5-0.7) = slower, smoother
   - Higher (0.9-1.5) = faster, snappier

### If Controller Not Working

**Controller Settings:**
1. Verify "Enable Controller Support" is checked
2. Check "Vibration Feedback" if you want haptic
3. Adjust "Deadzone" if sticks drift (default 0.15)

**Test Controller:**
```bash
# Check if detected
sdl2-jstest --list

# Test input
sdl2-jstest --event /dev/input/js0
```

---

## 🔄 Re-running Setup Wizard

If you want to reconfigure or test again:

```bash
cd /app/AimmyLinux

# Run setup wizard again
dotnet run -- --setup

# Or delete setup flag to trigger on next launch
rm ~/.config/aimmy-linux/.setup_complete
dotnet run
```

---

## 📊 Expected Performance (First Run)

### Your System: MacBook Pro 9.1 (4GB RAM, GT 650M)

After setup with recommended settings:

| Metric | Value | Status |
|--------|-------|--------|
| Memory Usage | 250-350 MB | ✅ Under limit |
| Inference Time | 50-70ms | ✅ Good |
| FPS | 45-60 | ✅ Smooth |
| Controller Latency | < 10ms | ✅ Instant |
| Mouse Movement | Fluid | ✅ Natural |

**If you see:**
- ✅ FPS > 40 = Great performance
- ⚠️ FPS 25-40 = Acceptable, lower memory limit
- ❌ FPS < 25 = Close other apps, enable low memory mode

---

## ❓ Common First-Time Issues

### Issue: Controller Not Detected

**Causes:**
- Controller not paired/connected
- Not in `input` group
- SDL2 not installed

**Fix:**
```bash
# Check if in input group
groups $USER

# If not, add and logout/login
sudo usermod -a -G input $USER

# Restart and try again
```

### Issue: No Models Found

**Cause:** Models directory empty

**Fix:**
```bash
# Copy from original Aimmy
cp /app/models/*.onnx /app/AimmyLinux/models/

# Or download from Aimmy GitHub
# Place .onnx files in /app/AimmyLinux/models/
```

### Issue: Can't Move Mouse

**Cause:** X11 libraries missing or Wayland incompatibility

**Fix:**
```bash
# Install X11 libraries
sudo apt install libx11-6 libxtst6

# Check display server
echo $DISPLAY  # Should show :0 or :1

# If Wayland, switch to X11 at login
# Select gear icon → "Pop on Xorg"
```

### Issue: High Memory Usage

**Cause:** Default settings too high for 4GB RAM

**Fix in Setup:**
- When recommendations show, they're already optimized
- If still high, manually set to 250 MB in Settings tab

---

## 🎯 Next Steps After Setup

### 1. Test in a Game

1. Launch a game (or test environment)
2. Start Aim Assist in Aimmy
3. Hold Right Trigger
4. Move crosshair near targets
5. Observe AI corrections

### 2. Fine-tune Settings

Based on testing:
- Adjust sensitivity for your playstyle
- Try different mouse movement methods
- Tweak confidence threshold

### 3. Optimize for Your Workflow

- Set up keybindings (future feature)
- Configure trigger button to your preference
- Adjust FOV size if needed

### 4. Enjoy! 🎯

You're all set up with an optimized, lightweight aim assist that works with your controller!

---

## 📚 Additional Resources

- **Full Documentation:** [README.md](README.md)
- **Quick Start:** [QUICKSTART.md](QUICKSTART.md)
- **Controller Guide:** README.md → Controller Setup section
- **Troubleshooting:** README.md → Troubleshooting section

---

## 💡 Pro Tips

1. **Controller Activation is Natural:** Using Right Trigger feels like aiming down sights in games
2. **Start Conservative:** Begin with lower sensitivity (0.7), increase as you get comfortable
3. **Monitor Memory:** Keep an eye on status bar - stay under your limit
4. **Test Offline First:** Try in single-player or practice mode before competitive
5. **Update Models:** Better trained models = better detection

---

**That's it! You're ready to use Aimmy Linux!** 🚀

The setup wizard makes first-time configuration easy and ensures optimal performance for your specific hardware.

Have fun! 🎮
