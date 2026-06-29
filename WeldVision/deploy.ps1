param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$PythonHome = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$publishDir = Join-Path $repoRoot "deploy"
$appPublishDir = Join-Path $publishDir "app"
$pythonDir = Join-Path $publishDir "python"
$nativeDll = Join-Path $repoRoot "native\\build\\Release\\WeldVision.Algorithms.Native.dll"
$pipelinePath = Get-ChildItem -Path $repoRoot -Recurse -Filter "weld_pipeline.py" |
    Where-Object { $_.FullName -notlike "$publishDir*" } |
    Select-Object -First 1 -ExpandProperty FullName

function Resolve-PythonHome {
    param(
        [string]$ExplicitPythonHome
    )

    $candidates = New-Object System.Collections.Generic.List[string]
    if (-not [string]::IsNullOrWhiteSpace($ExplicitPythonHome)) {
        $candidates.Add($ExplicitPythonHome)
    }

    foreach ($envName in @("WELDVISION_PYTHON_HOME", "PYTHONHOME")) {
        $value = [Environment]::GetEnvironmentVariable($envName)
        if (-not [string]::IsNullOrWhiteSpace($value)) {
            $candidates.Add($value)
        }
    }

    foreach ($defaultPath in @(
        "C:\\Python314",
        "C:\\Python313",
        "C:\\Python312",
        "C:\\Program Files\\Python314",
        "C:\\Program Files\\Python313",
        "C:\\Program Files\\Python312"
    )) {
        $candidates.Add($defaultPath)
    }

    foreach ($candidate in $candidates | Select-Object -Unique) {
        if (Test-Path (Join-Path $candidate "python.exe")) {
            return $candidate
        }
    }

    $pyLauncher = Get-Command py.exe -ErrorAction SilentlyContinue
    if ($pyLauncher) {
        $resolvedPython = & $pyLauncher.Source -3.14 -c "import sys; print(sys.base_prefix)" 2>$null
        if (-not $resolvedPython) {
            $resolvedPython = & $pyLauncher.Source -3 -c "import sys; print(sys.base_prefix)" 2>$null
        }

        if ($resolvedPython) {
            $resolvedPython = $resolvedPython.Trim()
            if (Test-Path (Join-Path $resolvedPython "python.exe")) {
                return $resolvedPython
            }
        }
    }

    throw "Python runtime not found. Use -PythonHome or set WELDVISION_PYTHON_HOME."
}

if (-not $pipelinePath) {
    throw "weld_pipeline.py not found under $repoRoot"
}

$pythonSource = Resolve-PythonHome -ExplicitPythonHome $PythonHome

$pipelineSourceDir = Split-Path -Parent $pipelinePath
$dataDirName = Split-Path -Leaf $pipelineSourceDir
$dataDir = Join-Path $appPublishDir $dataDirName
$pointCloudPath = Get-ChildItem -Path $pipelineSourceDir -Filter "*.ply" | Select-Object -First 1 -ExpandProperty FullName
$gunModelPath = Get-ChildItem -Path $pipelineSourceDir -Filter "*.obj" | Select-Object -First 1 -ExpandProperty FullName
$referenceImagePath = Get-ChildItem -Path $pipelineSourceDir -Filter "*.png" | Select-Object -First 1 -ExpandProperty FullName

if (-not $pointCloudPath -or -not $gunModelPath -or -not $referenceImagePath) {
    throw "Dataset files (*.ply, *.obj, *.png) were not found next to $pipelinePath"
}

if ([string]::IsNullOrWhiteSpace($dataDirName)) {
    throw "Dataset directory name could not be resolved from $pipelineSourceDir"
}

Write-Host "Preparing deploy directory: $publishDir"
New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
foreach ($path in @($appPublishDir, $pythonDir, $dataDir)) {
    if (Test-Path $path) {
        Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue
    }
}

$env:DOTNET_CLI_HOME = Join-Path $repoRoot ".dotnet"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

Write-Host "Publishing WPF app..."
dotnet publish (Join-Path $repoRoot "src\\WeldVision.App\\WeldVision.App.csproj") `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:UseSharedCompilation=false `
    -o $appPublishDir

if (-not (Test-Path $nativeDll)) {
    throw "Native DLL not found: $nativeDll"
}

Copy-Item -LiteralPath $nativeDll -Destination (Join-Path $appPublishDir "WeldVision.Algorithms.Native.dll") -Force

Write-Host "Copying dataset and pipeline..."
New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
Copy-Item -LiteralPath $pipelinePath -Destination (Join-Path $dataDir "weld_pipeline.py") -Force
Copy-Item -LiteralPath $pointCloudPath -Destination (Join-Path $dataDir (Split-Path $pointCloudPath -Leaf)) -Force
Copy-Item -LiteralPath $gunModelPath -Destination (Join-Path $dataDir (Split-Path $gunModelPath -Leaf)) -Force
Copy-Item -LiteralPath $referenceImagePath -Destination (Join-Path $dataDir (Split-Path $referenceImagePath -Leaf)) -Force

Write-Host "Copying Python runtime..."
Copy-Item -LiteralPath $pythonSource -Destination $pythonDir -Recurse -Force

$sitePackages = Join-Path $pythonDir "Lib\\site-packages"
foreach ($package in @("imageio", "numpy", "PIL", "pillow.libs", "imageio_ffmpeg")) {
    $packagePath = Join-Path $sitePackages $package
    if (-not (Test-Path $packagePath)) {
        Write-Warning "Python package path missing: $packagePath"
    }
}

Write-Host "Writing launcher notes..."
@"
Run:
  .\\app\\WeldVision.App.exe

Package layout:
  deploy\\app        WPF self-contained app
  deploy\\python     Bundled Python runtime
  deploy\\app\\$dataDirName  Dataset and weld_pipeline.py

The app will prioritize:
  1. deploy\\python\\python.exe
  2. deploy\\app\\$dataDirName dataset
"@ | Set-Content -LiteralPath (Join-Path $publishDir "README.txt") -Encoding UTF8

Write-Host "Deploy package ready: $publishDir"
