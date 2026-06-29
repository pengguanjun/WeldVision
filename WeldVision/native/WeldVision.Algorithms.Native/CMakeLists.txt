cmake_minimum_required(VERSION 3.20)

project(WeldVisionAlgorithmsNative LANGUAGES CXX)

add_library(WeldVision.Algorithms.Native SHARED
    src/NativeExports.cpp
    src/SeamDetectionEngine.cpp
)

target_include_directories(WeldVision.Algorithms.Native
    PUBLIC
        ${CMAKE_CURRENT_SOURCE_DIR}/include
)

target_compile_features(WeldVision.Algorithms.Native PRIVATE cxx_std_17)

if (MSVC)
    target_compile_options(WeldVision.Algorithms.Native PRIVATE /W4 /EHsc)
else()
    target_compile_options(WeldVision.Algorithms.Native PRIVATE -Wall -Wextra -Wpedantic)
endif()
