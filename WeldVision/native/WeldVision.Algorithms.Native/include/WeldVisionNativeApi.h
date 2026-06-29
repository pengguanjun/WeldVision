#pragma once

#include <cstdint>

#ifdef _WIN32
#define WELDVISION_API __declspec(dllexport)
#else
#define WELDVISION_API
#endif

extern "C"
{
    WELDVISION_API const char* WeldVision_RunSeamDetection(
        const wchar_t* pointCloudPath,
        const wchar_t* gunModelPath,
        const wchar_t* referenceImagePath);

    WELDVISION_API void WeldVision_FreeString(const char* value);
}
