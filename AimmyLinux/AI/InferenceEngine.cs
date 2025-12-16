using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Supercluster.KDTree;
using AimmyLinux.Core;

namespace AimmyLinux.AI;

public class InferenceEngine : IDisposable
{
    private const int IMAGE_SIZE = 640;
    private const int NUM_DETECTIONS = 8400;
    
    private InferenceSession? _session;
    private List<string> _outputNames = new();
    private readonly SessionOptions _sessionOptions;
    private bool _isLoaded = false;
    private DateTime _lastUsed = DateTime.UtcNow;

    public bool IsLoaded => _isLoaded;
    public InferenceProvider Provider { get; private set; }

    public InferenceEngine()
    {
        _sessionOptions = CreateSessionOptions();
    }

    private SessionOptions CreateSessionOptions()
    {
        var options = new SessionOptions();
        var provider = ConfigManager.Current.InferenceProvider;

        try
        {
            if (provider == InferenceProvider.CUDA)
            {
                // Try CUDA first
                options.AppendExecutionProvider_CUDA(0);
                Provider = InferenceProvider.CUDA;
                Console.WriteLine("✓ CUDA execution provider enabled");
            }
            else
            {
                Provider = InferenceProvider.CPU;
                Console.WriteLine("✓ CPU execution provider enabled");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"! CUDA not available, falling back to CPU: {ex.Message}");
            Provider = InferenceProvider.CPU;
        }

        // Optimization settings for low memory
        options.EnableMemoryPattern = false;
        options.EnableCpuMemArena = ConfigManager.Current.LowMemoryMode ? false : true;
        options.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;

        return options;
    }

    public void LoadModel(string modelPath)
    {
        try
        {
            Console.WriteLine($"Loading model: {modelPath}");
            
            if (!System.IO.File.Exists(modelPath))
            {
                throw new FileNotFoundException($"Model file not found: {modelPath}");
            }

            _session = new InferenceSession(modelPath, _sessionOptions);
            _outputNames = _session.OutputMetadata.Keys.ToList();
            _isLoaded = true;
            _lastUsed = DateTime.UtcNow;

            ValidateModelShape();
            Console.WriteLine("✓ Model loaded successfully");
            Console.WriteLine($"  Provider: {Provider}");
            Console.WriteLine($"  Precision: {ConfigManager.Current.ModelPrecision}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error loading model: {ex.Message}");
            throw;
        }
    }

    private void ValidateModelShape()
    {
        if (_session == null) return;

        var expectedShape = new int[] { 1, 5, NUM_DETECTIONS };
        var outputMetadata = _session.OutputMetadata;
        
        var isValid = outputMetadata.Values.All(metadata => 
            metadata.Dimensions.Length == 3 &&
            metadata.Dimensions[0] == 1 &&
            metadata.Dimensions[1] == 5 &&
            metadata.Dimensions[2] == NUM_DETECTIONS
        );

        if (!isValid)
        {
            Console.WriteLine("⚠ Warning: Model shape doesn't match YOLOv8 expected format");
            Console.WriteLine($"  Expected: {string.Join("x", expectedShape)}");
        }
    }

    public async Task<Prediction[]> PredictAsync(Bitmap frame, Rectangle detectionBox)
    {
        if (!_isLoaded || _session == null)
        {
            return Array.Empty<Prediction>();
        }

        _lastUsed = DateTime.UtcNow;

        return await Task.Run(() =>
        {
            try
            {
                // Convert bitmap to tensor
                float[] inputArray = BitmapToFloatArray(frame);
                var inputTensor = new DenseTensor<float>(inputArray, new[] { 1, 3, frame.Height, frame.Width });
                
                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("images", inputTensor)
                };

                // Run inference
                using var results = _session.Run(inputs, _outputNames);
                var outputTensor = results[0].AsTensor<float>();

                // Process predictions
                return ProcessPredictions(outputTensor, detectionBox);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Inference error: {ex.Message}");
                return Array.Empty<Prediction>();
            }
        });
    }

    private float[] BitmapToFloatArray(Bitmap bitmap)
    {
        int width = bitmap.Width;
        int height = bitmap.Height;
        float[] result = new float[3 * width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                int idx = y * width + x;
                
                // Normalize to [0, 1] and split RGB channels
                result[idx] = pixel.R / 255f;                           // R channel
                result[width * height + idx] = pixel.G / 255f;          // G channel
                result[2 * width * height + idx] = pixel.B / 255f;      // B channel
            }
        }

        return result;
    }

    private Prediction[] ProcessPredictions(Tensor<float> outputTensor, Rectangle detectionBox)
    {
        var predictions = new List<Prediction>();
        var config = ConfigManager.Current;
        
        float fovSize = config.FovSize;
        float fovMinX = (IMAGE_SIZE - fovSize) / 2.0f;
        float fovMaxX = (IMAGE_SIZE + fovSize) / 2.0f;
        float fovMinY = (IMAGE_SIZE - fovSize) / 2.0f;
        float fovMaxY = (IMAGE_SIZE + fovSize) / 2.0f;

        var kdPoints = new List<double[]>();
        var kdPredictions = new List<Prediction>();

        // Parse YOLOv8 output format [1, 5, 8400]
        for (int i = 0; i < NUM_DETECTIONS; i++)
        {
            float x = outputTensor[0, 0, i];
            float y = outputTensor[0, 1, i];
            float w = outputTensor[0, 2, i];
            float h = outputTensor[0, 3, i];
            float confidence = outputTensor[0, 4, i];

            if (confidence < config.MinConfidence) continue;

            float xMin = x - w / 2;
            float yMin = y - h / 2;
            
            // Check if within FOV
            if (x >= fovMinX && x <= fovMaxX && y >= fovMinY && y <= fovMaxY)
            {
                var prediction = new Prediction
                {
                    Confidence = confidence,
                    CenterX = x,
                    CenterY = y,
                    Rectangle = new RectangleF(xMin, yMin, w, h)
                };

                kdPoints.Add(new double[] { x, y });
                kdPredictions.Add(prediction);
            }
        }

        if (kdPoints.Count == 0) return Array.Empty<Prediction>();

        // Use KD-Tree to find closest detection to center
        var tree = new KDTree<double, Prediction>(2, kdPoints.ToArray(), kdPredictions.ToArray(), Normalizer.SquaredDouble);
        var centerPoint = new[] { IMAGE_SIZE / 2.0, IMAGE_SIZE / 2.0 };
        var nearest = tree.NearestNeighbors(centerPoint, 1).FirstOrDefault();

        if (nearest != null)
        {
            var prediction = nearest.Item2;
            
            // Translate to screen coordinates
            float translatedXMin = prediction.Rectangle.X + detectionBox.Left;
            float translatedYMin = prediction.Rectangle.Y + detectionBox.Top;
            prediction.TranslatedRectangle = new RectangleF(
                translatedXMin, 
                translatedYMin, 
                prediction.Rectangle.Width, 
                prediction.Rectangle.Height
            );

            return new[] { prediction };
        }

        return Array.Empty<Prediction>();
    }

    public void UnloadModel()
    {
        if (_session != null)
        {
            _session.Dispose();
            _session = null;
            _isLoaded = false;
            Console.WriteLine("Model unloaded to free memory");
            
            // Force garbage collection
            MemoryManager.Instance.ForceGarbageCollection();
        }
    }

    public bool ShouldUnload()
    {
        // Unload if inactive for 30 seconds and unload on inactive is enabled
        if (ConfigManager.Current.UnloadModelWhenInactive)
        {
            return (DateTime.UtcNow - _lastUsed).TotalSeconds > 30;
        }
        return false;
    }

    public void Dispose()
    {
        UnloadModel();
        _sessionOptions?.Dispose();
    }
}
