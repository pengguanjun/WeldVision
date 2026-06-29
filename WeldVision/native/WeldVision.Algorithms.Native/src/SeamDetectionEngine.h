#pragma once

#include <array>
#include <filesystem>
#include <string>
#include <vector>

namespace weldvision
{
struct Vec3
{
    double x {};
    double y {};
    double z {};
};

struct Bounds2
{
    double x {};
    double y {};
};

struct Seam
{
    int id {};
    std::string name;
    Vec3 start;
    Vec3 end;
    Vec3 approach;
};

struct DetectionMeta
{
    double backPlaneZ {};
    double frontPlaneZ {};
    Bounds2 innerMin;
    Bounds2 innerMax;
    Bounds2 outerMin;
    Bounds2 outerMax;
};

struct DetectionResult
{
    Vec3 centerWorld;
    std::array<std::array<double, 3>, 3> basisWorldColumns {};
    DetectionMeta meta;
    std::vector<Seam> seamsLocal;
    std::vector<Seam> seamsWorld;
    std::size_t pointCount {};
    std::size_t gunVertexCount {};
    std::filesystem::path pointCloudPath;
    std::filesystem::path gunModelPath;
    std::filesystem::path referenceImagePath;
};

class SeamDetectionEngine
{
public:
    DetectionResult Run(
        const std::filesystem::path& pointCloudPath,
        const std::filesystem::path& gunModelPath,
        const std::filesystem::path& referenceImagePath) const;
};

std::string SerializeResultJson(const DetectionResult& result);
}
