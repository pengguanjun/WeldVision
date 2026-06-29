#include "SeamDetectionEngine.h"
#include "WeldVisionNativeApi.h"

#include <cstring>
#include <memory>
#include <new>
#include <string>

using weldvision::SeamDetectionEngine;
using weldvision::SerializeResultJson;

namespace
{
std::string ToUtf8Message(const std::string& message)
{
    return std::string("{\"error\":\"") + message + "\"}";
}
}

extern "C"
{
    const char* WeldVision_RunSeamDetection(
        const wchar_t* pointCloudPath,
        const wchar_t* gunModelPath,
        const wchar_t* referenceImagePath)
    {
        try
        {
            if (pointCloudPath == nullptr || gunModelPath == nullptr || referenceImagePath == nullptr)
            {
                const std::string payload = ToUtf8Message("Null input path.");
                auto* buffer = new char[payload.size() + 1];
                std::memcpy(buffer, payload.c_str(), payload.size() + 1);
                return buffer;
            }

            const SeamDetectionEngine engine;
            const auto result = engine.Run(pointCloudPath, gunModelPath, referenceImagePath);
            const auto payload = SerializeResultJson(result);
            auto* buffer = new char[payload.size() + 1];
            std::memcpy(buffer, payload.c_str(), payload.size() + 1);
            return buffer;
        }
        catch (const std::exception& ex)
        {
            const std::string payload = ToUtf8Message(ex.what());
            auto* buffer = new char[payload.size() + 1];
            std::memcpy(buffer, payload.c_str(), payload.size() + 1);
            return buffer;
        }
        catch (...)
        {
            const std::string payload = ToUtf8Message("Unknown native failure.");
            auto* buffer = new char[payload.size() + 1];
            std::memcpy(buffer, payload.c_str(), payload.size() + 1);
            return buffer;
        }
    }

    void WeldVision_FreeString(const char* value)
    {
        delete[] value;
    }
}
