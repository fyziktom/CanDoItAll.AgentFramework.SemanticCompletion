<#
.SYNOPSIS
Runs the repository's structural, build, test, and package release gates.
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'Medium')]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$Version = '0.0.0-local.1',

    [string]$OutputDirectory,

    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$driverProjectPath = Join-Path (
    $repositoryRoot
) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\CanDoItAll.AgentFramework.SemanticCompletion.Driver.csproj'
$onnxProjectPath = Join-Path (
    $repositoryRoot
) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Onnx\CanDoItAll.AgentFramework.SemanticCompletion.Onnx.csproj'
$sandboxProjectPath = Join-Path (
    $repositoryRoot
) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj'
$buildScriptPath = Join-Path (
    $repositoryRoot
) 'tools\deployment\nugets\Build-NuGets.ps1'
$publishScriptPath = Join-Path (
    $repositoryRoot
) 'tools\deployment\nugets\Publish-NuGets.ps1'
$packageValidatorPath = Join-Path $PSScriptRoot 'Test-NuGetPackages.ps1'

$requiredPaths = @(
    '.editorconfig',
    '.gitattributes',
    '.gitignore',
    'AGENTS.md',
    'CONTRIBUTING.md',
    'SECURITY.md',
    'LICENSE',
    'README.md',
    'NuGet.config',
    'Directory.Build.props',
    'Directory.Build.targets',
    'global.json',
    '.github\workflows\ci.yml',
    'docs\architecture\semantic-completion-boundaries.md',
    'docs\validation-report.md',
    'docs\package-icon.png',
    'src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\README.md',
    'src\CanDoItAll.AgentFramework.SemanticCompletion.Onnx\README.md',
    'tools\deployment\nugets\Build-NuGets.ps1',
    'tools\deployment\nugets\Publish-NuGets.ps1',
    'tools\validation\Test-NuGetPackages.ps1'
)
foreach ($relativePath in $requiredPaths) {
    $fullPath = Join-Path $repositoryRoot $relativePath
    if (-not (Test-Path -LiteralPath $fullPath)) {
        throw "Required repository path does not exist: $relativePath"
    }
}

$expectedIconHash = '02B338424A63193ECE3E25BC7E15A1E8F382E3E64C6DF80D24279C0C0FDA130E'
$iconHash = (
    Get-FileHash `
        -LiteralPath (Join-Path $repositoryRoot 'docs\package-icon.png') `
        -Algorithm SHA256
).Hash
if ($iconHash -ne $expectedIconHash) {
    throw "Repository package icon hash '$iconHash' is not the approved corporate icon."
}

$licenseText = Get-Content -Raw -LiteralPath (Join-Path $repositoryRoot 'LICENSE')
if ($licenseText -notmatch 'Permission is hereby granted, free of charge' -or
    $licenseText -notmatch 'THE SOFTWARE IS PROVIDED "AS IS"' -or
    $licenseText -match 'website[- ]link requirement') {
    throw 'Repository LICENSE is not the canonical unmodified MIT license.'
}

[xml]$nugetConfig = Get-Content -Raw -LiteralPath (
    Join-Path $repositoryRoot 'NuGet.config'
)
$packageSources = @($nugetConfig.configuration.packageSources.add)
if ($packageSources.Count -ne 1 -or
    $packageSources[0].key -ne 'nuget.org' -or
    $packageSources[0].value -ne 'https://api.nuget.org/v3/index.json') {
    throw 'NuGet.config must select only the canonical nuget.org v3 source.'
}

function Read-ProjectXml {
    param(
        [Parameter(Mandatory)]
        [string]$Path
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required project does not exist: $Path"
    }

    [xml](Get-Content -Raw -LiteralPath $Path)
}

function Get-PackageReferenceIds {
    param(
        [Parameter(Mandatory)]
        [xml]$Project
    )

    @(
        $Project.SelectNodes("//*[local-name()='PackageReference']") |
            ForEach-Object { $_.GetAttribute('Include').Trim() } |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    )
}

function Test-ContainsDependency {
    param(
        [Parameter(Mandatory)]
        [AllowEmptyCollection()]
        [string[]]$Dependencies,

        [Parameter(Mandatory)]
        [string]$ExpectedDependency
    )

    foreach ($dependency in $Dependencies) {
        if ([string]::Equals(
                $dependency,
                $ExpectedDependency,
                [System.StringComparison]::OrdinalIgnoreCase
            )) {
            return $true
        }
        if ($ExpectedDependency -eq 'Microsoft.ML.OnnxRuntime' -and
            $dependency.StartsWith(
                'Microsoft.ML.OnnxRuntime.',
                [System.StringComparison]::OrdinalIgnoreCase
            )) {
            return $true
        }
    }

    return $false
}

$driverProject = Read-ProjectXml -Path $driverProjectPath
$onnxProject = Read-ProjectXml -Path $onnxProjectPath
$sandboxProject = Read-ProjectXml -Path $sandboxProjectPath
$driverDependencies = @(Get-PackageReferenceIds -Project $driverProject)
$onnxDependencies = @(Get-PackageReferenceIds -Project $onnxProject)

if (Test-ContainsDependency `
        -Dependencies $driverDependencies `
        -ExpectedDependency 'Microsoft.ML.OnnxRuntime') {
    throw 'Driver must not reference Microsoft.ML.OnnxRuntime.'
}
if (-not (Test-ContainsDependency `
        -Dependencies $onnxDependencies `
        -ExpectedDependency 'Microsoft.ML.OnnxRuntime')) {
    throw 'Onnx must reference Microsoft.ML.OnnxRuntime.'
}
$baseLibReference = $sandboxProject.SelectSingleNode(
    "/Project/ItemGroup/ProjectReference[@Include='../../vendor/CanDoItAll.Components/src/CanDoItAll.Components.BaseLib/CanDoItAll.Components.BaseLib.csproj']"
)
if ($null -eq $baseLibReference) {
    throw 'Sandbox must reference BaseLib from the pinned Components submodule.'
}

$repositoryPrefix = $repositoryRoot.TrimEnd(
    [System.IO.Path]::DirectorySeparatorChar,
    [System.IO.Path]::AltDirectorySeparatorChar
) + [System.IO.Path]::DirectorySeparatorChar
$pathComparison = if ([System.IO.Path]::DirectorySeparatorChar -eq '\') {
    [System.StringComparison]::OrdinalIgnoreCase
}
else {
    [System.StringComparison]::Ordinal
}
$sourceProjects = @(
    Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'src') -Recurse -File -Filter '*.csproj'
)
foreach ($sourceProject in $sourceProjects) {
    [xml]$sourceProjectXml = Get-Content -Raw -LiteralPath $sourceProject.FullName
    foreach ($projectReference in @(
            $sourceProjectXml.SelectNodes("//*[local-name()='ProjectReference']")
        )) {
        $include = $projectReference.GetAttribute('Include').Trim()
        if ([string]::IsNullOrWhiteSpace($include)) {
            continue
        }
        $resolvedReference = [System.IO.Path]::GetFullPath(
            (Join-Path $sourceProject.DirectoryName $include)
        )
        if (-not $resolvedReference.StartsWith($repositoryPrefix, $pathComparison)) {
            throw (
                "Shipping project '$($sourceProject.FullName)' references sibling source " +
                "'$resolvedReference'."
            )
        }
    }

    $forbiddenMetadataNodes = @(
        $sourceProjectXml.SelectNodes(
            "//*[local-name()='PackageLicenseExpression' or local-name()='PackageIconUrl']"
        ) |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_.InnerText) }
    )
    if ($forbiddenMetadataNodes.Count -gt 0) {
        throw (
            "Project '$($sourceProject.FullName)' uses forbidden PackageLicenseExpression " +
            'or PackageIconUrl metadata.'
        )
    }
}

$readmeAndPolicyFiles = @(
    'README.md',
    'AGENTS.md',
    'CONTRIBUTING.md',
    'SECURITY.md'
)
foreach ($relativePath in $readmeAndPolicyFiles) {
    $content = Get-Content -Raw -LiteralPath (Join-Path $repositoryRoot $relativePath)
    if ($content -match '\$\{[A-Z0-9_]+\}') {
        throw "Unresolved template placeholder found in '$relativePath'."
    }
}

$effectiveVersion = $Version.Trim()
if ([string]::IsNullOrWhiteSpace($effectiveVersion)) {
    throw 'Version must not be empty for repository package validation.'
}

$powerShellScriptPaths = @(
    $buildScriptPath,
    $publishScriptPath,
    $packageValidatorPath,
    $PSCommandPath
)
foreach ($scriptPath in $powerShellScriptPaths) {
    $tokens = $null
    $parseErrors = $null
    [System.Management.Automation.Language.Parser]::ParseFile(
        $scriptPath,
        [ref]$tokens,
        [ref]$parseErrors
    ) | Out-Null
    if (@($parseErrors).Count -gt 0) {
        $errorDescription = @(
            $parseErrors |
                ForEach-Object {
                    "$($_.Extent.StartLineNumber):$($_.Extent.StartColumnNumber) " +
                    $_.Message
                }
        ) -join '; '
        throw "PowerShell syntax validation failed for '$scriptPath': $errorDescription"
    }
}

$previewOutputDirectory = Join-Path (
    $repositoryRoot
) "artifacts\validation\publish-preview\$([guid]::NewGuid().ToString('N'))"
$previewResults = @(
    & $publishScriptPath `
        -Version $effectiveVersion `
        -Source 'https://packages.invalid/v3/index.json' `
        -PackageDirectory $previewOutputDirectory `
        -WhatIf
)
$previewReceipts = @(
    $previewResults |
        Where-Object {
            $null -ne $_.PSObject.Properties['Status'] -and
            $_.Status -eq 'Preview'
        }
)
if ($previewReceipts.Count -ne 1) {
    throw (
        'Publish-NuGets.ps1 credential-free preview must return exactly one Preview ' +
        "receipt; found $($previewReceipts.Count)."
    )
}
if (Test-Path -LiteralPath $previewOutputDirectory) {
    throw (
        "Publish-NuGets.ps1 -WhatIf created its output directory: " +
        $previewOutputDirectory
    )
}

$markdownFiles = @(
    foreach ($relativePath in @(
            'README.md',
            'AGENTS.md',
            'CONTRIBUTING.md',
            'SECURITY.md',
            'src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\README.md',
            'src\CanDoItAll.AgentFramework.SemanticCompletion.Onnx\README.md'
        )) {
        Get-Item -LiteralPath (Join-Path $repositoryRoot $relativePath)
    }
    Get-ChildItem `
        -LiteralPath (Join-Path $repositoryRoot 'docs') `
        -Recurse `
        -File `
        -Filter '*.md'
)
$markdownLinkPattern = '!?\[[^\]]*\]\((?<target>[^)\s]+)'
foreach ($markdownFile in @($markdownFiles | Sort-Object FullName -Unique)) {
    $markdownContent = Get-Content -Raw -LiteralPath $markdownFile.FullName
    foreach ($linkMatch in [regex]::Matches(
            $markdownContent,
            $markdownLinkPattern
        )) {
        $target = $linkMatch.Groups['target'].Value.Trim('<', '>')
        if ([string]::IsNullOrWhiteSpace($target) -or
            $target.StartsWith('#') -or
            $target.StartsWith('/') -or
            $target -match '^[A-Za-z]:[\\/]' -or
            $target -match '^(?i:https?|mailto|data):') {
            continue
        }

        $pathPart = @($target -split '[?#]', 2)[0]
        if ([string]::IsNullOrWhiteSpace($pathPart)) {
            continue
        }
        try {
            $pathPart = [uri]::UnescapeDataString($pathPart)
            $resolvedTarget = [System.IO.Path]::GetFullPath(
                (Join-Path $markdownFile.DirectoryName $pathPart)
            )
        }
        catch {
            throw (
                "Markdown '$($markdownFile.FullName)' contains an invalid local link " +
                "target '$target': $($_.Exception.Message)"
            )
        }
        if (-not $resolvedTarget.StartsWith($repositoryPrefix, $pathComparison) -or
            -not (Test-Path -LiteralPath $resolvedTarget)) {
            throw (
                "Markdown '$($markdownFile.FullName)' has a missing or external local " +
                "target '$target' resolved as '$resolvedTarget'."
            )
        }
    }
}

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path (
        $repositoryRoot
    ) "artifacts\validation\packages\$effectiveVersion"
}
elseif (-not [System.IO.Path]::IsPathRooted($OutputDirectory)) {
    $OutputDirectory = Join-Path $repositoryRoot $OutputDirectory
}
$OutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)

if (-not $PSCmdlet.ShouldProcess(
        $OutputDirectory,
        "Build, test, pack, and inspect repository packages at version '$effectiveVersion'"
    )) {
    [pscustomobject]@{
        Repository = Split-Path $repositoryRoot -Leaf
        Version = $effectiveVersion
        OutputDirectory = $OutputDirectory
        Status = 'Preview'
    }
    return
}

$buildParameters = @{
    Configuration = $Configuration
    OutputDirectory = $OutputDirectory
    Version = $effectiveVersion
}
if ($NoRestore) {
    $buildParameters.NoRestore = $true
}
& $buildScriptPath @buildParameters

$validatedPackages = @(
    & $packageValidatorPath `
        -PackageDirectory $OutputDirectory `
        -ExpectedVersion $effectiveVersion `
        -RejectUnexpectedPackages
)

[pscustomobject]@{
    Repository = Split-Path $repositoryRoot -Leaf
    Configuration = $Configuration
    Version = $effectiveVersion
    OutputDirectory = $OutputDirectory
    ValidatedPackages = @($validatedPackages.PackageId)
    Status = 'Succeeded'
}
