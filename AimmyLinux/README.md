# Aimmy Linux Edition

**Lightweight AI Aim Assist for Linux** 🐧

Optimized for low-end systems with full controller support.

## ✨ Features

- 💨 **Extremely Lightweight**: Optimized for 4GB RAM systems
- 🎮 **Full Controller Support**: Xbox, PlayStation, Generic USB (SDL2)
- 🤖 **AI-Powered**: YOLOv8 with ONNX Runtime (CPU/CUDA)
- 🔧 **Configurable Memory**: Set RAM limits (100MB-800MB)
- 🖎 **X11 & Wayland**: Multiple input methods
- ⚡ **Fast Inference**: Optimized for GeForce GT 650M and similar GPUs
- 📦 **Cross-Platform UI**: Built with Avalonia

## 💻 System Requirements

### Minimum
- **OS**: Pop!_OS 24.04, Ubuntu 22.04+, or any modern Linux distro
- **RAM**: 4GB (works with 2GB with low memory mode)
- **CPU**: Dual-core 2.0GHz+
- **GPU**: Any (CPU inference), NVIDIA for CUDA acceleration
- **Display**: X11 or Wayland

### Recommended
- **RAM**: 8GB+
- **GPU**: NVIDIA with CUDA support

## 🎉 First Time Setup Wizard

**NEW!** Aimmy Linux now includes an **interactive setup wizard** for first-time users!

When you launch for the first time, the wizard will:
- 🔍 **Auto-detect** your hardware (CPU, RAM, GPU, controller)
- ⚙️ **Configure** optimal settings based on your system
- 🎮 **Test** your controller with real-time feedback
- 🤖 **Guide** you through model loading
- ✅ **Verify** everything works before you start

**No manual configuration needed!** Just run and follow the wizard.

See [FIRST_TIME_SETUP.md](FIRST_TIME_SETUP.md) for detailed walkthrough.

## 🚀 Installation

### Prerequisites

```bash
# Install .NET 8 SDK
wget https://dot.net/v1/dotnet-install.sh -O dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 8.0

# Add to PATH (add to ~/.bashrc or ~/.zshrc)
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$PATH:$HOME/.dotnet

# Install system dependencies
sudo apt update
sudo apt install -y \
    libx11-dev \
    libxtst-dev \
    libsdl2-dev \
    libskia-dev \
    libgdiplus

# For NVIDIA GPU support (optional)
sudo apt install -y nvidia-cuda-toolkit
```

### Build from Source

```bash
cd /app/AimmyLinux
dotnet restore
dotnet build -c Release

# Run
dotnet run
```

### Create Standalone Binary

```bash
dotnet publish -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true

# Binary will be in: bin/Release/net8.0/linux-x64/publish/AimmyLinux
```

## 🎮 Controller Setup

### Supported Controllers
- ✅ Xbox One/Series Controllers
- ✅ PlayStation 4/5 DualShock
- ✅ Generic USB/Bluetooth gamepads
- ✅ Steam Controller

### Configuration

1. Connect controller via USB or Bluetooth
2. Launch Aimmy Linux
3. Go to **Settings** → **Controller Settings**
4. Enable "Enable Controller Support"
5. Configure trigger button (default: Right Trigger)
6. Adjust deadzone and vibration settings

### Testing Controller

```bash
# Check if controller is detected
sdl2-jstest --list

# Test controller input
sdl2-jstest --event /dev/input/js0
```

## ⚙️ Configuration

### Memory Settings

- **Max Memory**: Set RAM limit (100-800 MB)
- **Low Memory Mode**: Aggressive memory optimization
- **Unload Model When Inactive**: Free memory when not in use

### AI Settings

- **Inference Provider**: 
  - **CPU** (Default): Works everywhere, ~50-100ms inference
  - **CUDA**: NVIDIA GPUs only, ~10-30ms inference
- **Min Confidence**: Detection threshold (0.1-0.95)
- **FOV Size**: Detection area size

### Mouse Settings

- **Sensitivity**: Mouse movement multiplier
- **Movement Method**:
  - **X11 XTest** (Recommended): Most compatible
  - **X11 XWarpPointer**: Direct pointer manipulation
  - **Wayland UInput**: For Wayland compositors

### Controller Settings

- **Enable Controller**: Toggle controller support
- **Vibration Feedback**: Haptic feedback on target detection
- **Deadzone**: Stick input threshold (0.0-0.5)
- **Trigger Button**: Button to activate aim assist

## 📊 Performance Optimization

### For 4GB RAM Systems

1. Set **Max Memory** to 300-400 MB
2. Enable **Low Memory Mode**
3. Enable **Unload Model When Inactive**
4. Use **CPU inference** (lower memory overhead than CUDA on GT 650M)
5. Set **Target FPS** to 30-60

### For 8GB+ RAM Systems

1. Set **Max Memory** to 600-800 MB
2. Disable **Low Memory Mode**
3. Try **CUDA inference** if you have NVIDIA GPU
4. Set **Target FPS** to 60-120

## 🖋 Input Methods

### Mouse Activation
- Configure trigger key in settings
- Default: XButton2 (side mouse button)

### Controller Activation
- Press configured trigger button (default: Right Trigger > 50%)
- Aim assist activates while held
- Vibration feedback when target detected

## 📝 Models

Place ONNX models in `/app/AimmyLinux/models/`

### Compatible Models
- YOLOv8 exported to ONNX format
- Output shape: [1, 5, 8400]
- Use models from original Aimmy repository

### Converting Models

```python
from ultralytics import YOLO

# Load YOLOv8 model
model = YOLO('best.pt')

# Export to ONNX
model.export(format='onnx', dynamic=False, simplify=True)
```

## 🐛 Troubleshooting

### Controller Not Detected

```bash
# Check permissions
sudo usermod -a -G input $USER
sudo usermod -a -G plugdev $USER
# Logout and login again

# Check udev rules
ls -l /dev/input/js*
```

### X11 Mouse Input Not Working

```bash
# Install required libraries
sudo apt install libxtst6 libx11-6

# Check if X11 is running
echo $DISPLAY
# Should output something like :0 or :1
```

### CUDA Not Available

```bash
# Check NVIDIA driver
nvidia-smi

# Install CUDA toolkit
sudo apt install nvidia-cuda-toolkit

# Check CUDA version
nvcc --version
```

### High Memory Usage

1. Lower **Max Memory** setting
2. Enable **Low Memory Mode**
3. Enable **Unload Model When Inactive**
4. Use CPU inference instead of CUDA
5. Close other applications

## 📊 Benchmarks

### MacBook Pro 9.1 (GT 650M, 4GB RAM)

| Configuration | RAM Usage | FPS | Inference Time |
|---------------|-----------|-----|----------------|
| CPU, Low Memory | ~250 MB | 45 | ~60ms |
| CPU, Normal | ~400 MB | 60 | ~50ms |
| CUDA, Normal | ~600 MB | 55 | ~80ms* |

*CUDA has high overhead on GT 650M - CPU is recommended for this GPU

## ℹ️ FAQ

**Q: Does this work on Wayland?**  
A: Yes, but X11 is more reliable. Use X11 XTest mode for best compatibility.

**Q: Can I use this with Proton/Wine games?**  
A: Yes, it works with any game running on your Linux system.

**Q: Is this detectable?**  
A: This is an AI-based tool that uses screen capture and simulates input. Use responsibly.

**Q: Why is CPU faster than CUDA on my GPU?**  
A: Old NVIDIA GPUs (like GT 650M) have high CUDA overhead. Modern GPUs benefit from CUDA.

## 📜 License

Source-available (not open source). See main Aimmy repository for details.

## 🚀 Credits

Based on [Aimmy](https://github.com/Babyhamsta/Aimmy) by BabyHamsta, MarsQQ & Taylor.  
Linux port optimized for low-end hardware and controller support.
