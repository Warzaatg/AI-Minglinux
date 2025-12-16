#!/bin/bash
# Aimmy Linux Build Script

set -e

echo "=== Aimmy Linux Build Script ==="
echo ""

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Check if .NET 8 is installed
if ! command -v dotnet &> /dev/null; then
    echo -e "${RED}Error: .NET 8 SDK not found${NC}"
    echo "Please install .NET 8 SDK first:"
    echo "  wget https://dot.net/v1/dotnet-install.sh"
    echo "  chmod +x dotnet-install.sh"
    echo "  ./dotnet-install.sh --channel 8.0"
    exit 1
fi

echo -e "${GREEN}✓ .NET SDK found: $(dotnet --version)${NC}"

# Check system dependencies
echo ""
echo "Checking system dependencies..."

check_lib() {
    if ldconfig -p | grep -q "$1"; then
        echo -e "${GREEN}✓ $1${NC}"
        return 0
    else
        echo -e "${RED}✗ $1 (missing)${NC}"
        return 1
    fi
}

missing_deps=false
check_lib "libX11.so" || missing_deps=true
check_lib "libXtst.so" || missing_deps=true
check_lib "libSDL2" || missing_deps=true

if [ "$missing_deps" = true ]; then
    echo ""
    echo -e "${YELLOW}! Missing dependencies detected${NC}"
    echo "Install them with:"
    echo "  sudo apt install libx11-dev libxtst-dev libsdl2-dev libgdiplus"
    echo ""
    read -p "Continue anyway? (y/N): " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        exit 1
    fi
fi

# Build configuration
echo ""
echo "Select build configuration:"
echo "1) Debug"
echo "2) Release (default)"
read -p "Choice [2]: " build_config
build_config=${build_config:-2}

if [ "$build_config" = "1" ]; then
    CONFIG="Debug"
else
    CONFIG="Release"
fi

# CUDA support
echo ""
read -p "Enable CUDA support? (y/N): " -n 1 -r
echo
if [[ $REPLY =~ ^[Yy]$ ]]; then
    CUDA_FLAG="-p:EnableCuda=true"
    echo -e "${GREEN}CUDA support enabled${NC}"
else
    CUDA_FLAG=""
    echo "CPU-only build"
fi

# Clean previous build
echo ""
echo "Cleaning previous build..."
rm -rf bin/ obj/

# Restore dependencies
echo ""
echo "Restoring dependencies..."
dotnet restore

# Build
echo ""
echo "Building Aimmy Linux ($CONFIG)..."
dotnet build -c $CONFIG $CUDA_FLAG

if [ $? -eq 0 ]; then
    echo ""
    echo -e "${GREEN}=== Build Successful! ===${NC}"
    echo ""
    echo "Run with: dotnet run"
    echo "Or: ./bin/$CONFIG/net8.0/AimmyLinux"
    echo ""
    
    # Ask if user wants to create standalone binary
    read -p "Create standalone binary? (Y/n): " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Nn]$ ]]; then
        echo ""
        echo "Creating standalone binary..."
        dotnet publish -c $CONFIG -r linux-x64 --self-contained true $CUDA_FLAG
        
        if [ $? -eq 0 ]; then
            echo ""
            echo -e "${GREEN}✓ Standalone binary created:${NC}"
            echo "  bin/$CONFIG/net8.0/linux-x64/publish/AimmyLinux"
            echo ""
            echo "You can copy this file anywhere and run it directly."
        fi
    fi
else
    echo ""
    echo -e "${RED}=== Build Failed ===${NC}"
    exit 1
fi
