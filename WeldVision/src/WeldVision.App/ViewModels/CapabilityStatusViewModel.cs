using System.Text.RegularExpressions;
using WeldVision.Application.Models;
using WeldVision.App.Services;

namespace WeldVision.App.ViewModels;

public sealed class CapabilityStatusViewModel
{
    private readonly string _capabilityKey;
    private readonly string _statusKey;
    private readonly string _description;

    public CapabilityStatusViewModel(CapabilityStatus model, ILocalizationService localizationService)
    {
        _capabilityKey = model.Capability;
        _statusKey = model.Status;
        _description = model.Description;

        Capability = TranslateCapability(_capabilityKey, localizationService);
        Status = TranslateStatus(_statusKey, localizationService);
        Description = TranslateDescription(_description, localizationService);
    }

    public string Capability { get; }

    public string Status { get; }

    public string Description { get; }

    private static string TranslateCapability(string capability, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return capability;
        }

        return capability switch
        {
            "Seam Detection" => "焊缝检测",
            "Path Planning" => "路径规划",
            "SLAM and Deep Learning" => "SLAM 与深度学习",
            "Parameter Optimization" => "参数优化",
            "Quality Monitoring" => "质量监测",
            _ => capability
        };
    }

    private static string TranslateStatus(string status, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return status;
        }

        return status switch
        {
            "Integrated" => "已集成",
            "Skeleton Ready" => "骨架就绪",
            "Interface Ready" => "接口就绪",
            "Pending" => "待实现",
            _ => status
        };
    }

    private static string TranslateDescription(string description, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return description;
        }

        description = Regex.Replace(
            description,
            @"Generated\s+(\d+)\s+robot-oriented path segments with pose alignment, inverse-kinematics feasibility scoring, and coarse collision clearance checks\.",
            match => string.Format(localizationService.GetString("IntegratedPlannerSummary"), match.Groups[1].Value),
            RegexOptions.IgnoreCase);

        description = Regex.Replace(
            description,
            @"Detected\s+(\d+)\s+seams,\s+planned\s+(\d+)\s+path\s+segments\.",
            match => string.Format(localizationService.GetString("HistoryDetectionSummary"), match.Groups[1].Value, match.Groups[2].Value),
            RegexOptions.IgnoreCase);

        return description
            .Replace("Native C++ seam detection remains the current production module for point cloud and weld seam analysis.", "当前点云与焊缝分析仍以 Native C++ 焊缝检测模块为主。", StringComparison.Ordinal)
            .Replace("The planning module can now be swapped for robot-specific inverse kinematics and collision avoidance.", "当前规划模块已可替换为面向机器人本体的逆运动学与碰撞规避实现。", StringComparison.Ordinal)
            .Replace("The domain contract remains open for process parameter optimization based on seam geometry and material context.", "领域层已预留基于焊缝几何和材料上下文的工艺参数优化扩展位。", StringComparison.Ordinal)
            .Replace("The architecture still reserves a quality monitoring extension point for melt pool inspection and closed-loop feedback.", "当前架构已预留熔池检测与闭环反馈所需的质量监测扩展点。", StringComparison.Ordinal)
            .Replace("No deep learning or SLAM bindings have been registered yet.", "当前尚未注册深度学习或 SLAM 绑定。", StringComparison.Ordinal)
            .Replace("Perception integration interfaces are ready; no module execution has been bound yet.", "感知集成接口已准备好，但尚未绑定实际模块执行链路。", StringComparison.Ordinal)
            .Replace("Detected", "检测到", StringComparison.Ordinal)
            .Replace("seams, planned", "条焊缝，规划了", StringComparison.Ordinal)
            .Replace("path segments.", "条路径段。", StringComparison.Ordinal)
            .Replace("SLAM adapter ready.", "SLAM 适配器已就绪。", StringComparison.Ordinal)
            .Replace("Deep learning adapter ready.", "深度学习适配器已就绪。", StringComparison.Ordinal)
            .Replace("ROS2 runtime not detected on PATH.", "未在 PATH 中检测到 ROS2 运行时。", StringComparison.Ordinal)
            .Replace("ROS2 CLI detected at", "已检测到 ROS2 CLI：", StringComparison.Ordinal)
            .Replace("Connect live depth frames, odometry, and pose-graph optimization for production deployment.", "如需生产部署，请接入实时深度帧、里程计与位姿图优化。", StringComparison.Ordinal)
            .Replace("No ONNX Runtime / TensorRT executable detected on PATH.", "未在 PATH 中检测到 ONNX Runtime / TensorRT 可执行程序。", StringComparison.Ordinal)
            .Replace("Inference runtime probe detected:", "已检测到推理运行时：", StringComparison.Ordinal)
            .Replace("Bind the trained ONNX/TensorRT model here for seam refinement or segmentation.", "可在此接入训练后的 ONNX/TensorRT 模型进行焊缝精修或分割。", StringComparison.Ordinal)
            .Replace("CUDA=yes", "CUDA=是", StringComparison.Ordinal)
            .Replace("CUDA=no", "CUDA=否", StringComparison.Ordinal)
            .Replace("TensorRT=yes", "TensorRT=是", StringComparison.Ordinal)
            .Replace("TensorRT=no", "TensorRT=否", StringComparison.Ordinal)
            .Replace("Domain=default", "域=default", StringComparison.Ordinal);
    }
}
