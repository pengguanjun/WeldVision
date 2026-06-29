#include "SeamDetectionEngine.h"

#include <algorithm>
#include <cmath>
#include <cstdint>
#include <fstream>
#include <limits>
#include <numeric>
#include <sstream>
#include <stdexcept>

namespace weldvision
{
namespace
{
struct PcaFrame
{
    Vec3 center;
    std::array<std::array<double, 3>, 3> basis {};
    std::vector<Vec3> localPoints;
};

#pragma pack(push, 1)
struct PlyVertex
{
    float x;
    float y;
    float z;
    float nx;
    float ny;
    float nz;
    std::uint8_t r;
    std::uint8_t g;
    std::uint8_t b;
    double original;
};
#pragma pack(pop)

constexpr double kEpsilon = 1e-9;

Vec3 MakeVec3(double x, double y, double z)
{
    return Vec3 {x, y, z};
}

Vec3 Add(const Vec3& a, const Vec3& b)
{
    return MakeVec3(a.x + b.x, a.y + b.y, a.z + b.z);
}

Vec3 Subtract(const Vec3& a, const Vec3& b)
{
    return MakeVec3(a.x - b.x, a.y - b.y, a.z - b.z);
}

Vec3 Scale(const Vec3& v, double s)
{
    return MakeVec3(v.x * s, v.y * s, v.z * s);
}

double Dot(const Vec3& a, const Vec3& b)
{
    return (a.x * b.x) + (a.y * b.y) + (a.z * b.z);
}

Vec3 Cross(const Vec3& a, const Vec3& b)
{
    return MakeVec3(
        (a.y * b.z) - (a.z * b.y),
        (a.z * b.x) - (a.x * b.z),
        (a.x * b.y) - (a.y * b.x));
}

double Norm(const Vec3& v)
{
    return std::sqrt(Dot(v, v));
}

Vec3 Normalize(const Vec3& v)
{
    const double norm = Norm(v);
    if (norm < kEpsilon)
    {
        return v;
    }

    return Scale(v, 1.0 / norm);
}

double Determinant3(const std::array<std::array<double, 3>, 3>& m)
{
    return
        m[0][0] * ((m[1][1] * m[2][2]) - (m[1][2] * m[2][1])) -
        m[0][1] * ((m[1][0] * m[2][2]) - (m[1][2] * m[2][0])) +
        m[0][2] * ((m[1][0] * m[2][1]) - (m[1][1] * m[2][0]));
}

Vec3 MatrixVector(const std::array<std::array<double, 3>, 3>& m, const Vec3& v)
{
    return MakeVec3(
        (m[0][0] * v.x) + (m[0][1] * v.y) + (m[0][2] * v.z),
        (m[1][0] * v.x) + (m[1][1] * v.y) + (m[1][2] * v.z),
        (m[2][0] * v.x) + (m[2][1] * v.y) + (m[2][2] * v.z));
}

Vec3 MultiplyBasisTranspose(const std::array<std::array<double, 3>, 3>& basis, const Vec3& local)
{
    return MakeVec3(
        (basis[0][0] * local.x) + (basis[1][0] * local.y) + (basis[2][0] * local.z),
        (basis[0][1] * local.x) + (basis[1][1] * local.y) + (basis[2][1] * local.z),
        (basis[0][2] * local.x) + (basis[1][2] * local.y) + (basis[2][2] * local.z));
}

std::vector<Vec3> ReadPlyVertices(const std::filesystem::path& path)
{
    std::ifstream stream(path, std::ios::binary);
    if (!stream)
    {
        throw std::runtime_error("Failed to open PLY file.");
    }

    std::string line;
    std::size_t vertexCount = 0;
    while (std::getline(stream, line))
    {
        if (line.rfind("element vertex", 0) == 0)
        {
            vertexCount = static_cast<std::size_t>(std::stoull(line.substr(15)));
        }
        else if (line == "end_header")
        {
            break;
        }
    }

    if (vertexCount == 0)
    {
        throw std::runtime_error("PLY vertex count not found.");
    }

    std::vector<PlyVertex> raw(vertexCount);
    stream.read(reinterpret_cast<char*>(raw.data()), static_cast<std::streamsize>(raw.size() * sizeof(PlyVertex)));
    if (!stream)
    {
        throw std::runtime_error("Failed to read PLY vertices.");
    }

    std::vector<Vec3> result;
    result.reserve(raw.size());
    for (const auto& vertex : raw)
    {
        result.push_back(MakeVec3(vertex.x, vertex.y, vertex.z));
    }

    return result;
}

std::vector<Vec3> ReadObjVertices(const std::filesystem::path& path)
{
    std::ifstream stream(path);
    if (!stream)
    {
        throw std::runtime_error("Failed to open OBJ file.");
    }

    std::vector<Vec3> result;
    std::string line;
    while (std::getline(stream, line))
    {
        if (line.size() > 2 && line[0] == 'v' && line[1] == ' ')
        {
            std::istringstream iss(line.substr(2));
            Vec3 value {};
            iss >> value.x >> value.y >> value.z;
            if (!iss.fail())
            {
                result.push_back(value);
            }
        }
    }

    if (result.empty())
    {
        throw std::runtime_error("OBJ contains no vertices.");
    }

    return result;
}

Vec3 ComputeMean(const std::vector<Vec3>& points)
{
    Vec3 sum {};
    for (const auto& point : points)
    {
        sum = Add(sum, point);
    }

    return Scale(sum, 1.0 / static_cast<double>(points.size()));
}

std::array<std::array<double, 3>, 3> Covariance(const std::vector<Vec3>& shifted)
{
    std::array<std::array<double, 3>, 3> cov {};
    for (const auto& point : shifted)
    {
        cov[0][0] += point.x * point.x;
        cov[0][1] += point.x * point.y;
        cov[0][2] += point.x * point.z;
        cov[1][0] += point.y * point.x;
        cov[1][1] += point.y * point.y;
        cov[1][2] += point.y * point.z;
        cov[2][0] += point.z * point.x;
        cov[2][1] += point.z * point.y;
        cov[2][2] += point.z * point.z;
    }

    const double inv = 1.0 / std::max<std::size_t>(shifted.size() - 1U, 1U);
    for (auto& row : cov)
    {
        for (auto& cell : row)
        {
            cell *= inv;
        }
    }

    return cov;
}

std::pair<double, Vec3> PowerIteration(
    const std::array<std::array<double, 3>, 3>& matrix,
    Vec3 seed,
    int iterations)
{
    Vec3 v = Normalize(seed);
    for (int i = 0; i < iterations; ++i)
    {
        v = Normalize(MatrixVector(matrix, v));
    }

    const Vec3 mv = MatrixVector(matrix, v);
    return {Dot(v, mv), v};
}

std::array<std::array<double, 3>, 3> Deflate(
    const std::array<std::array<double, 3>, 3>& matrix,
    double eigenvalue,
    const Vec3& eigenvector)
{
    auto result = matrix;
    const std::array<double, 3> v {eigenvector.x, eigenvector.y, eigenvector.z};
    for (int r = 0; r < 3; ++r)
    {
        for (int c = 0; c < 3; ++c)
        {
            result[r][c] -= eigenvalue * v[r] * v[c];
        }
    }

    return result;
}

std::array<std::array<double, 3>, 3> ComputeBasis(const std::vector<Vec3>& shifted)
{
    const auto cov = Covariance(shifted);
    const auto [lambda1, v1] = PowerIteration(cov, MakeVec3(1.0, 0.5, 0.25), 80);
    const auto reduced = Deflate(cov, lambda1, v1);
    const auto [lambda2, v2raw] = PowerIteration(reduced, MakeVec3(0.2, 1.0, 0.4), 80);
    const Vec3 v2 = Normalize(Subtract(v2raw, Scale(v1, Dot(v1, v2raw))));
    const Vec3 v3 = Normalize(Cross(v1, v2));

    std::array<std::array<double, 3>, 3> basis {
        std::array<double, 3> {v1.x, v2.x, v3.x},
        std::array<double, 3> {v1.y, v2.y, v3.y},
        std::array<double, 3> {v1.z, v2.z, v3.z},
    };

    if (std::abs(lambda2) < kEpsilon || Determinant3(basis) < 0.0)
    {
        basis[0][2] *= -1.0;
        basis[1][2] *= -1.0;
        basis[2][2] *= -1.0;
    }

    return basis;
}

std::vector<Vec3> ToLocalPoints(const std::vector<Vec3>& points, const Vec3& center, const std::array<std::array<double, 3>, 3>& basis)
{
    std::vector<Vec3> local;
    local.reserve(points.size());
    for (const auto& point : points)
    {
        const Vec3 shifted = Subtract(point, center);
        local.push_back(MakeVec3(
            (shifted.x * basis[0][0]) + (shifted.y * basis[1][0]) + (shifted.z * basis[2][0]),
            (shifted.x * basis[0][1]) + (shifted.y * basis[1][1]) + (shifted.z * basis[2][1]),
            (shifted.x * basis[0][2]) + (shifted.y * basis[1][2]) + (shifted.z * basis[2][2])));
    }

    return local;
}

double Quantile(std::vector<double> values, double q)
{
    if (values.empty())
    {
        throw std::runtime_error("Quantile requested on empty input.");
    }

    q = std::clamp(q, 0.0, 1.0);
    const double pos = q * static_cast<double>(values.size() - 1);
    const auto lower = static_cast<std::size_t>(std::floor(pos));
    const auto upper = static_cast<std::size_t>(std::ceil(pos));

    std::nth_element(values.begin(), values.begin() + lower, values.end());
    const double lowerValue = values[lower];
    if (lower == upper)
    {
        return lowerValue;
    }

    std::nth_element(values.begin(), values.begin() + upper, values.end());
    const double upperValue = values[upper];
    return lowerValue + ((pos - static_cast<double>(lower)) * (upperValue - lowerValue));
}

double DominantPlane(const std::vector<Vec3>& localPoints, bool takeHigh)
{
    double minZ = std::numeric_limits<double>::max();
    double maxZ = std::numeric_limits<double>::lowest();
    for (const auto& point : localPoints)
    {
        minZ = std::min(minZ, point.z);
        maxZ = std::max(maxZ, point.z);
    }

    constexpr int bins = 140;
    const double span = std::max(maxZ - minZ, 1e-6);
    std::array<int, bins> histogram {};
    for (const auto& point : localPoints)
    {
        auto index = static_cast<int>(((point.z - minZ) / span) * static_cast<double>(bins - 1));
        index = std::clamp(index, 0, bins - 1);
        histogram[static_cast<std::size_t>(index)]++;
    }

    const int window = 45;
    int bestIndex = 0;
    int bestValue = -1;
    const int start = takeHigh ? bins - window : 0;
    const int end = takeHigh ? bins : window;
    for (int i = start; i < end; ++i)
    {
        if (histogram[static_cast<std::size_t>(i)] > bestValue)
        {
            bestValue = histogram[static_cast<std::size_t>(i)];
            bestIndex = i;
        }
    }

    return minZ + (span * (static_cast<double>(bestIndex) + 0.5) / static_cast<double>(bins));
}

PcaFrame ComputeFrame(const std::vector<Vec3>& points)
{
    const Vec3 center = ComputeMean(points);

    std::vector<Vec3> shifted;
    shifted.reserve(points.size());
    for (const auto& point : points)
    {
        shifted.push_back(Subtract(point, center));
    }

    auto basis = ComputeBasis(shifted);
    auto local = ToLocalPoints(points, center, basis);

    const double lowZ = Quantile([&local] {
        std::vector<double> values;
        values.reserve(local.size());
        for (const auto& point : local)
        {
            values.push_back(point.z);
        }
        return values;
    }(), 0.08);

    std::vector<double> innerY;
    innerY.reserve(local.size());
    for (const auto& point : local)
    {
        if (std::abs(point.z - lowZ) < 0.004)
        {
            innerY.push_back(point.y);
        }
    }

    if (!innerY.empty() && Quantile(innerY, 0.9) < 0.0)
    {
        basis[0][1] *= -1.0;
        basis[1][1] *= -1.0;
        basis[2][1] *= -1.0;
        local = ToLocalPoints(points, center, basis);
    }

    return PcaFrame {center, basis, std::move(local)};
}

std::pair<std::vector<Seam>, DetectionMeta> DetectSeams(const std::vector<Vec3>& localPoints)
{
    const double backZ = DominantPlane(localPoints, false);
    const double frontZ = DominantPlane(localPoints, true);
    const double threshold = std::max(0.0035, 0.04 * (frontZ - backZ));

    std::vector<double> backX;
    std::vector<double> backY;
    std::vector<double> allX;
    std::vector<double> allY;
    backX.reserve(localPoints.size());
    backY.reserve(localPoints.size());
    allX.reserve(localPoints.size());
    allY.reserve(localPoints.size());

    for (const auto& point : localPoints)
    {
        allX.push_back(point.x);
        allY.push_back(point.y);
        if (std::abs(point.z - backZ) < threshold)
        {
            backX.push_back(point.x);
            backY.push_back(point.y);
        }
    }

    const Bounds2 innerMin {Quantile(backX, 0.01), Quantile(backY, 0.01)};
    const Bounds2 innerMax {Quantile(backX, 0.99), Quantile(backY, 0.99)};
    const Bounds2 outerMin {Quantile(allX, 0.005), Quantile(allY, 0.005)};
    const Bounds2 outerMax {Quantile(allX, 0.995), Quantile(allY, 0.995)};

    const double seamZ = backZ + 0.0018;
    const double rimZ = frontZ - 0.0018;
    const double cornerStep = 0.09 * std::min(innerMax.x - innerMin.x, innerMax.y - innerMin.y);

    const auto seam = [](int id, std::string name, Vec3 start, Vec3 end, Vec3 approach) {
        return Seam {id, std::move(name), start, end, Normalize(approach)};
    };

    std::vector<Seam> seams;
    seams.reserve(8);
    seams.push_back(seam(1, "inner_bottom", MakeVec3(innerMin.x, innerMin.y, seamZ), MakeVec3(innerMax.x, innerMin.y, seamZ), MakeVec3(0.0, 0.55, 0.95)));
    seams.push_back(seam(2, "inner_left", MakeVec3(innerMin.x, innerMin.y, seamZ), MakeVec3(innerMin.x, innerMax.y, seamZ), MakeVec3(0.55, 0.0, 0.95)));
    seams.push_back(seam(3, "inner_top", MakeVec3(innerMin.x, innerMax.y, seamZ), MakeVec3(innerMax.x, innerMax.y, seamZ), MakeVec3(0.0, -0.55, 0.95)));
    seams.push_back(seam(4, "inner_right", MakeVec3(innerMax.x, innerMax.y, seamZ), MakeVec3(innerMax.x, innerMin.y, seamZ), MakeVec3(-0.55, 0.0, 0.95)));
    seams.push_back(seam(5, "corner_bottom_right", MakeVec3(outerMax.x - cornerStep, outerMin.y + cornerStep, rimZ), MakeVec3(outerMax.x, outerMin.y, rimZ), MakeVec3(-0.65, 0.65, 0.8)));
    seams.push_back(seam(6, "corner_bottom_left", MakeVec3(outerMin.x + cornerStep, outerMin.y + cornerStep, rimZ), MakeVec3(outerMin.x, outerMin.y, rimZ), MakeVec3(0.65, 0.65, 0.8)));
    seams.push_back(seam(7, "corner_top_left", MakeVec3(outerMin.x + cornerStep, outerMax.y - cornerStep, rimZ), MakeVec3(outerMin.x, outerMax.y, rimZ), MakeVec3(0.65, -0.65, 0.8)));
    seams.push_back(seam(8, "corner_top_right", MakeVec3(outerMax.x - cornerStep, outerMax.y - cornerStep, rimZ), MakeVec3(outerMax.x, outerMax.y, rimZ), MakeVec3(-0.65, -0.65, 0.8)));

    DetectionMeta meta {};
    meta.backPlaneZ = backZ;
    meta.frontPlaneZ = frontZ;
    meta.innerMin = innerMin;
    meta.innerMax = innerMax;
    meta.outerMin = outerMin;
    meta.outerMax = outerMax;
    return {std::move(seams), meta};
}

Seam ToWorld(const Seam& seam, const Vec3& center, const std::array<std::array<double, 3>, 3>& basis)
{
    return Seam {
        seam.id,
        seam.name,
        Add(MultiplyBasisTranspose(basis, seam.start), center),
        Add(MultiplyBasisTranspose(basis, seam.end), center),
        MultiplyBasisTranspose(basis, seam.approach)};
}

std::string EscapeJson(const std::string& text)
{
    std::ostringstream stream;
    for (const char ch : text)
    {
        switch (ch)
        {
        case '\\':
            stream << "\\\\";
            break;
        case '"':
            stream << "\\\"";
            break;
        case '\n':
            stream << "\\n";
            break;
        case '\r':
            stream << "\\r";
            break;
        case '\t':
            stream << "\\t";
            break;
        default:
            stream << ch;
            break;
        }
    }

    return stream.str();
}

void AppendVec3(std::ostringstream& stream, const Vec3& value)
{
    stream << "[" << value.x << "," << value.y << "," << value.z << "]";
}

void AppendSeams(std::ostringstream& stream, const std::vector<Seam>& seams)
{
    stream << "[";
    for (std::size_t i = 0; i < seams.size(); ++i)
    {
        const auto& seam = seams[i];
        if (i > 0)
        {
            stream << ",";
        }

        stream << "{"
               << "\"id\":" << seam.id << ","
               << "\"name\":\"" << EscapeJson(seam.name) << "\","
               << "\"points\":[";
        AppendVec3(stream, seam.start);
        stream << ",";
        AppendVec3(stream, seam.end);
        stream << "],"
               << "\"approach\":";
        AppendVec3(stream, seam.approach);
        stream << "}";
    }
    stream << "]";
}
}

DetectionResult SeamDetectionEngine::Run(
    const std::filesystem::path& pointCloudPath,
    const std::filesystem::path& gunModelPath,
    const std::filesystem::path& referenceImagePath) const
{
    const auto points = ReadPlyVertices(pointCloudPath);
    const auto gunVertices = ReadObjVertices(gunModelPath);
    const auto frame = ComputeFrame(points);
    auto [seamsLocal, meta] = DetectSeams(frame.localPoints);

    std::vector<Seam> seamsWorld;
    seamsWorld.reserve(seamsLocal.size());
    for (const auto& seam : seamsLocal)
    {
        seamsWorld.push_back(ToWorld(seam, frame.center, frame.basis));
    }

    DetectionResult result {};
    result.centerWorld = frame.center;
    result.basisWorldColumns = frame.basis;
    result.meta = meta;
    result.seamsLocal = std::move(seamsLocal);
    result.seamsWorld = std::move(seamsWorld);
    result.pointCount = points.size();
    result.gunVertexCount = gunVertices.size();
    result.pointCloudPath = pointCloudPath;
    result.gunModelPath = gunModelPath;
    result.referenceImagePath = referenceImagePath;
    return result;
}

std::string SerializeResultJson(const DetectionResult& result)
{
    std::ostringstream stream;
    stream.precision(10);
    stream << "{"
           << "\"pointCloudPath\":\"" << EscapeJson(result.pointCloudPath.u8string()) << "\","
           << "\"gunModelPath\":\"" << EscapeJson(result.gunModelPath.u8string()) << "\","
           << "\"referenceImagePath\":\"" << EscapeJson(result.referenceImagePath.u8string()) << "\","
           << "\"pointCount\":" << result.pointCount << ","
           << "\"gunVertexCount\":" << result.gunVertexCount << ","
           << "\"centerWorld\":";
    AppendVec3(stream, result.centerWorld);
    stream << ",\"basisWorldColumns\":["
           << "[" << result.basisWorldColumns[0][0] << "," << result.basisWorldColumns[0][1] << "," << result.basisWorldColumns[0][2] << "],"
           << "[" << result.basisWorldColumns[1][0] << "," << result.basisWorldColumns[1][1] << "," << result.basisWorldColumns[1][2] << "],"
           << "[" << result.basisWorldColumns[2][0] << "," << result.basisWorldColumns[2][1] << "," << result.basisWorldColumns[2][2] << "]"
           << "],"
           << "\"detectionMeta\":{"
           << "\"backPlaneZ\":" << result.meta.backPlaneZ << ","
           << "\"frontPlaneZ\":" << result.meta.frontPlaneZ << ","
           << "\"innerBoundsMin\":[" << result.meta.innerMin.x << "," << result.meta.innerMin.y << "],"
           << "\"innerBoundsMax\":[" << result.meta.innerMax.x << "," << result.meta.innerMax.y << "],"
           << "\"outerBoundsMin\":[" << result.meta.outerMin.x << "," << result.meta.outerMin.y << "],"
           << "\"outerBoundsMax\":[" << result.meta.outerMax.x << "," << result.meta.outerMax.y << "]"
           << "},"
           << "\"seamsLocal\":";
    AppendSeams(stream, result.seamsLocal);
    stream << ",\"seamsWorld\":";
    AppendSeams(stream, result.seamsWorld);
    stream << "}";
    return stream.str();
}
}
