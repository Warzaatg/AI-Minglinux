#!/bin/bash
# Aimmy Linux Installation Script

set -e

echo "=== Aimmy Linux Installation ==="
echo ""

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

# Detect distro
if [ -f /etc/os-release ]; then
    . /etc/os-release
    DISTRO=$ID
    VERSION=$VERSION_ID
    echo -e "${BLUE}Detected: $PRETTY_NAME${NC}"
    echo ""
else
    echo -e "${RED}Cannot detect Linux distribution${NC}"
    exit 1
fi

# Install system dependencies
echo "Installing system dependencies..."
echo ""

case $DISTRO in
    ubuntu|pop|debian)
        sudo apt update
        sudo apt install -y \
            libx11-6 libx11-dev \
            libxtst6 libxtst-dev \
            libsdl2-2.0-0 libsdl2-dev \
            libgdiplus \
            wget curl
        ;;
    fedora|rhel|centos)
        sudo dnf install -y \
            libX11 libX11-devel \
            libXtst libXtst-devel \
            SDL2 SDL2-devel \
            libgdiplus \
            wget curl
        ;;
    arch|manjaro)
        sudo pacman -S --noconfirm \
            libx11 \
            libxtst \
            sdl2 \
            libgdiplus \
            wget curl
        ;;
    *)
        echo -e "${YELLOW}! Unsupported distribution: $DISTRO${NC}"
        echo "Please install manually: libx11, libxtst, sdl2, libgdiplus"
        read -p "Continue anyway? (y/N): " -n 1 -r
        echo
        if [[ ! $REPLY =~ ^[Yy]$ ]]; then
            exit 1
        fi
        ;;
esac

echo ""
echo -e "${GREEN}✓ System dependencies installed${NC}"

# Install .NET 8 SDK
echo ""
echo "Checking for .NET 8 SDK..."

if command -v dotnet &> /dev/null; then
    DOTNET_VERSION=$(dotnet --version)
    echo -e "${GREEN}✓ .NET SDK found: $DOTNET_VERSION${NC}"
else
    echo -e "${YELLOW}! .NET 8 SDK not found${NC}"
    echo "Installing .NET 8 SDK..."
    
    wget https://dot.net/v1/dotnet-install.sh -O /tmp/dotnet-install.sh
    chmod +x /tmp/dotnet-install.sh
    /tmp/dotnet-install.sh --channel 8.0 --install-dir $HOME/.dotnet
    
    # Add to PATH
    if ! grep -q "DOTNET_ROOT" ~/.bashrc; then
        echo "" >> ~/.bashrc
        echo "# .NET SDK" >> ~/.bashrc
        echo "export DOTNET_ROOT=\$HOME/.dotnet" >> ~/.bashrc
        echo "export PATH=\$PATH:\$HOME/.dotnet" >> ~/.bashrc
    fi
    
    export DOTNET_ROOT=$HOME/.dotnet
    export PATH=$PATH:$HOME/.dotnet
    
    echo -e "${GREEN}✓ .NET 8 SDK installed${NC}"
    echo -e "${YELLOW}! Please restart your terminal or run: source ~/.bashrc${NC}"
fi

# Controller permissions
echo ""
echo "Setting up controller permissions..."

if ! groups $USER | grep -q "input"; then
    sudo usermod -a -G input $USER
    echo -e "${GREEN}✓ Added $USER to 'input' group${NC}"
fi

if ! groups $USER | grep -q "plugdev"; then
    sudo usermod -a -G plugdev $USER
    echo -e "${GREEN}✓ Added $USER to 'plugdev' group${NC}"
fi

# Create config directory
CONFIG_DIR="$HOME/.config/aimmy-linux"
mkdir -p "$CONFIG_DIR"
echo -e "${GREEN}✓ Config directory created: $CONFIG_DIR${NC}"

# Create models directory
MODELS_DIR="./models"
mkdir -p "$MODELS_DIR"
echo -e "${GREEN}✓ Models directory created: $MODELS_DIR${NC}"

# Optional: CUDA support
echo ""
read -p "Do you have an NVIDIA GPU? (y/N): " -n 1 -r
echo
if [[ $REPLY =~ ^[Yy]$ ]]; then
    echo "Checking NVIDIA driver..."
    if command -v nvidia-smi &> /dev/null; then
        echo -e "${GREEN}✓ NVIDIA driver detected${NC}"
        nvidia-smi --query-gpu=name --format=csv,noheader
        
        read -p "Install CUDA toolkit? (y/N): " -n 1 -r
        echo
        if [[ $REPLY =~ ^[Yy]$ ]]; then
            case $DISTRO in
                ubuntu|pop|debian)
                    sudo apt install -y nvidia-cuda-toolkit
                    ;;
                fedora|rhel|centos)
                    sudo dnf install -y cuda
                    ;;
                arch|manjaro)
                    sudo pacman -S --noconfirm cuda
                    ;;
            esac
            echo -e "${GREEN}✓ CUDA toolkit installed${NC}"
        fi
    else
        echo -e "${YELLOW}! NVIDIA driver not detected${NC}"
        echo "Install NVIDIA drivers first for GPU acceleration."
    fi
fi

# Build the application
echo ""
read -p "Build Aimmy Linux now? (Y/n): " -n 1 -r
echo
if [[ ! $REPLY =~ ^[Nn]$ ]]; then
    ./build.sh
fi

# Final instructions
echo ""
echo -e "${GREEN}=== Installation Complete! ===${NC}"
echo ""
echo "Next steps:"
echo "1. Place your ONNX model in: $MODELS_DIR"
echo "2. If you added groups, logout and login for changes to take effect"
echo "3. Run Aimmy Linux with: dotnet run"
echo ""
echo "For controller support:"
echo "  - Connect your controller via USB or Bluetooth"
echo "  - Test with: sdl2-jstest --list"
echo ""
echo "Enjoy! 🎯"
