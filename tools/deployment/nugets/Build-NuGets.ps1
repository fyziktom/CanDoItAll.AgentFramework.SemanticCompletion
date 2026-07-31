<#
.SYNOPSIS
Restores, builds, tests, and packs the repository's two public NuGet packages.

.PARAMETER Configuration
Build configuration. The default is Release.

.PARAMETER OutputDirectory
Absolute or repository-relative package destination. When omitted, a
versioned, timestamped run directory is created below artifacts/packages.

.PARAMETER NoRestore
Skips restore when the caller guarantees it has already completed.

.PARAMETER Version
Optional package version override without editing committed project files.

.PARAMETER CreateRunDirectory
Treats an explicitly supplied OutputDirectory as a root and creates a
versioned, timestamped child below it.

.EXAMPLE
.\tools\deployment\nugets\Build-NuGets.ps1 -Version '1.2.3'
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'Medium')]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$OutputDirectory,

    [switch]$NoRestore,

    [string]$Version = '',

    [switch]$CreateRunDirectory
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Assert-NuGetVersion {
    param(
        [AllowEmptyString()]
        [string]$Value
    )

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return
    }

    $semanticVersionPattern = (
        '^[0-9]+\.[0-9]+\.[0-9]+' +
        '(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?' +
        '(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$'
    )
    if ($Value -notmatch $semanticVersionPattern) {
        throw "Version '$Value' is not a supported SemVer 2 package version."
    }
}

function Invoke-DotNet {
    param(
        [Parameter(Mandatory)]
        [string]$Operation,

        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    Push-Location -LiteralPath $repositoryRoot
    try {
        & dotnet @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "$Operation failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$globalJsonPath = Join-Path $repositoryRoot 'global.json'
$solutionPath = Join-Path (
    $repositoryRoot
) 'CanDoItAll.AgentFramework.SemanticCompletion.slnx'
$nugetConfigPath = Join-Path $repositoryRoot 'NuGet.config'
$directoryBuildPropsPath = Join-Path $repositoryRoot 'Directory.Build.props'
$packageProjects = @(
    Join-Path (
        $repositoryRoot
    ) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\CanDoItAll.AgentFramework.SemanticCompletion.Driver.csproj'
    Join-Path (
        $repositoryRoot
    ) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Onnx\CanDoItAll.AgentFramework.SemanticCompletion.Onnx.csproj'
)
$packageValidatorPath = Join-Path (
    $repositoryRoot
) 'tools\validation\Test-NuGetPackages.ps1'

foreach ($requiredPath in @(
        $globalJsonPath,
        $solutionPath,
        $nugetConfigPath,
        $directoryBuildPropsPath,
        $packageValidatorPath
    ) + $packageProjects) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required packaging input does not exist: $requiredPath"
    }
}

$effectiveVersion = $Version.Trim()
if ([string]::IsNullOrWhiteSpace($effectiveVersion)) {
    [xml]$directoryBuildProps = Get-Content -LiteralPath $directoryBuildPropsPath -Raw
    $versionNode = $directoryBuildProps.SelectSingleNode(
        '/Project/PropertyGroup/*[self::Version or self::VersionPrefix][normalize-space(text()) != "" and not(contains(text(), "$("))]'
    )
    if ($null -eq $versionNode) {
        throw 'Directory.Build.props must define a literal committed Version or VersionPrefix.'
    }
    $effectiveVersion = $versionNode.InnerText.Trim()
}
Assert-NuGetVersion -Value $effectiveVersion
$msbuildProperties = @()
if (-not [string]::IsNullOrWhiteSpace($effectiveVersion)) {
    $msbuildProperties += "-p:Version=$effectiveVersion"
}

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $outputRoot = Join-Path $repositoryRoot 'artifacts\packages'
    $createRunDirectory = $true
}
elseif ([System.IO.Path]::IsPathRooted($OutputDirectory)) {
    $outputRoot = $OutputDirectory
    $createRunDirectory = $CreateRunDirectory.IsPresent
}
else {
    $outputRoot = Join-Path $repositoryRoot $OutputDirectory
    $createRunDirectory = $CreateRunDirectory.IsPresent
}
if ($createRunDirectory) {
    $runTimestamp = Get-Date -Format 'yyyyMMdd-HHmmssfff'
    $OutputDirectory = Join-Path $outputRoot "${effectiveVersion}_$runTimestamp"
}
else {
    $OutputDirectory = $outputRoot
}
$OutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)

$operation = if ($NoRestore) {
    'Build, test, and pack'
}
else {
    'Restore, build, test, and pack'
}
$versionDescription = if ([string]::IsNullOrWhiteSpace($effectiveVersion)) {
    'using the committed package versions'
}
else {
    "at package version '$effectiveVersion'"
}

if (-not $PSCmdlet.ShouldProcess(
        $OutputDirectory,
        "$operation both NuGet packages $versionDescription"
    )) {
    [pscustomobject]@{
        Repository = Split-Path $repositoryRoot -Leaf
        Configuration = $Configuration
        PackageVersion = $effectiveVersion
        OutputDirectory = $OutputDirectory
        Status = 'Preview'
    }
    return
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

if (-not $NoRestore) {
    $restoreArguments = @(
        'restore',
        $solutionPath,
        '--configfile', $nugetConfigPath,
        '--nologo'
    ) + $msbuildProperties
    Invoke-DotNet -Operation 'dotnet restore' -Arguments $restoreArguments
}

$buildArguments = @(
    'build',
    $solutionPath,
    '--configuration', $Configuration,
    '--no-restore',
    '--nologo'
) + $msbuildProperties
Invoke-DotNet -Operation 'dotnet build' -Arguments $buildArguments

$testArguments = @(
    'test',
    $solutionPath,
    '--configuration', $Configuration,
    '--no-build',
    '--no-restore',
    '--nologo'
) + $msbuildProperties
Invoke-DotNet -Operation 'dotnet test' -Arguments $testArguments

foreach ($packageProject in $packageProjects) {
    $packArguments = @(
        'pack',
        $packageProject,
        '--configuration', $Configuration,
        '--no-build',
        '--no-restore',
        '--output', $OutputDirectory,
        '--nologo',
        '-p:ContinuousIntegrationBuild=true'
    ) + $msbuildProperties
    Invoke-DotNet `
        -Operation "dotnet pack '$packageProject'" `
        -Arguments $packArguments
}

& $packageValidatorPath `
    -PackageDirectory $OutputDirectory `
    -ExpectedVersion $effectiveVersion |
    Out-Null

[pscustomobject]@{
    Repository = Split-Path $repositoryRoot -Leaf
    Configuration = $Configuration
    PackageVersion = $effectiveVersion
    OutputDirectory = $OutputDirectory
    PackageProjects = $packageProjects
    Status = 'Succeeded'
}
