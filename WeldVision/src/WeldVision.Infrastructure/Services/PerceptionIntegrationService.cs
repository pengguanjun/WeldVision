using WeldVision.Application.Abstractions;
using WeldVision.Domain.Models;
using WeldVision.Domain.Modules;

namespace WeldVision.Infrastructure.Services;

public sealed class PerceptionIntegrationService : IPerceptionIntegrationService
{
    private readonly IReadOnlyList<IPerceptionModule> _modules;

    public PerceptionIntegrationService(IEnumerable<IPerceptionModule>? modules = null)
    {
        _modules = modules?.ToArray() ?? [new SlamMappingModule(), new DeepLearningInferenceModule()];
    }

    public IReadOnlyList<ModelBinding> GetBindings() => _modules.Select(static module => module.Binding).ToArray();

    public async Task<IReadOnlyList<PerceptionModuleResult>> RunAsync(PerceptionRequest request, CancellationToken cancellationToken)
    {
        var results = new List<PerceptionModuleResult>(_modules.Count);
        foreach (var module in _modules)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await module.RunAsync(request, cancellationToken));
        }

        return results;
    }

    private sealed class SlamMappingModule : IPerceptionModule
    {
        public string Name => "Scene SLAM Mapper";

        public string Category => "SLAM";

        public string Runtime => "Python / ROS2";

        public ModelBinding Binding { get; } = new(
            "slam_mapper",
            "SLAM Mapping Pipeline",
            "Python / ROS2",
            "models/slam/scene_mapper.py",
            [
                new ModelArtifact("Entry Script", "models/slam/scene_mapper.py", "Main SLAM entry point for online registration and mapping."),
                new ModelArtifact("Config", "models/slam/config.yaml", "Sensor, calibration, and map optimization settings.")
            ],
            "Expected integration mode: stream point cloud frames, publish poses, and store map updates in a robot-side runtime.");

        public Task<PerceptionModuleResult> RunAsync(PerceptionRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rosDomainId = Environment.GetEnvironmentVariable("ROS_DOMAIN_ID");
            var rosExecutable = FindExecutable("ros2.exe") ?? FindExecutable("ros2");
            var runtimeStatus = rosExecutable is null
                ? "ROS2 runtime not detected on PATH."
                : $"ROS2 CLI detected at {rosExecutable}.";

            return Task.FromResult(new PerceptionModuleResult(
                Name,
                $"SLAM adapter ready. {runtimeStatus} Domain={rosDomainId ?? "default"}. Connect live depth frames, odometry, and pose-graph optimization for production deployment.",
                Binding.Artifacts.Select(static artifact => artifact.RelativePath).Append("runtime:ros2").ToArray()));
        }
    }

    private sealed class DeepLearningInferenceModule : IPerceptionModule
    {
        public string Name => "Seam DL Inference";

        public string Category => "DeepLearning";

        public string Runtime => "ONNX Runtime / TensorRT";

        public ModelBinding Binding { get; } = new(
            "seam_dl_inference",
            "Deep Learning Seam Detector",
            "ONNX Runtime / TensorRT",
            "models/detection/seam_detector.onnx",
            [
                new ModelArtifact("ONNX Model", "models/detection/seam_detector.onnx", "Inference model for seam classification or refinement."),
                new ModelArtifact("Preprocess", "models/detection/preprocess.json", "Normalization and tensor formatting contract.")
            ],
            "Recommended integration mode: export training model to ONNX, validate offline, then bind to a runtime adapter in Infrastructure.");

        public Task<PerceptionModuleResult> RunAsync(PerceptionRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hasTensorRt = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TENSORRT_ROOT"));
            var hasCuda = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CUDA_PATH"));
            var onnxRuntime = FindExecutable("onnxruntime_perf_test.exe") ?? FindExecutable("trtexec.exe");
            var runtimeStatus = onnxRuntime is null
                ? "No ONNX Runtime / TensorRT executable detected on PATH."
                : $"Inference runtime probe detected: {onnxRuntime}.";

            return Task.FromResult(new PerceptionModuleResult(
                Name,
                $"Deep learning adapter ready. {runtimeStatus} CUDA={(hasCuda ? "yes" : "no")} TensorRT={(hasTensorRt ? "yes" : "no")}. Bind the trained ONNX/TensorRT model here for seam refinement or segmentation.",
                Binding.Artifacts.Select(static artifact => artifact.RelativePath).Append("runtime:onnx-tensorrt").ToArray()));
        }
    }

    private static string? FindExecutable(string executableName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        foreach (var segment in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(segment.Trim(), executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
