<#
.SYNOPSIS
Builds, validates, and publishes the repository's exact NuGet package artifacts.

.PARAMETER Version
Required package version. The tool never edits project files to set it.

.PARAMETER Source
Required NuGet source name or URL supplied by the caller.

.PARAMETER ApiKey
NuGet API key. Uses NUGET_API_KEY when set. The key is never written to output.

.PARAMETER NoBuild
Publishes already-built exact artifacts from PackageDirectory.

.PARAMETER PackageDirectory
Exact package directory. When omitted for a build-and-publish run, a
versioned, timestamped child is created below artifacts/packages. It is
required with -NoBuild.
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$Version,

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$PackageDirectory,

    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$Source,

    [string]$ApiKey = $env:NUGET_API_KEY,

    [switch]$NoBuild,

    [switch]$NoRestore,

    [switch]$SkipDuplicate
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Assert-NuGetVersion {
    param(
        [Parameter(Mandatory)]
        [string]$Value
    )

    $semanticVersionPattern = (
        '^[0-9]+\.[0-9]+\.[0-9]+' +
        '(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?' +
        '(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$'
    )
    if ($Value -notmatch $semanticVersionPattern) {
        throw "Version '$Value' is not a supported SemVer 2 package version."
    }
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$buildScriptPath = Join-Path $PSScriptRoot 'Build-NuGets.ps1'
$packageValidatorPath = Join-Path (
    $repositoryRoot
) 'tools\validation\Test-NuGetPackages.ps1'

foreach ($requiredPath in @($buildScriptPath, $packageValidatorPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required publishing tool does not exist: $requiredPath"
    }
}

$effectiveVersion = $Version.Trim()
Assert-NuGetVersion -Value $effectiveVersion

$Source = $Source.Trim()
if ([string]::IsNullOrWhiteSpace($Source)) {
    throw 'Source must be a non-empty NuGet source name or URL supplied by the caller.'
}
if ($Source -match '[\x00-\x1F\x7F]') {
    throw 'Source must not contain control characters.'
}
$sourceUri = $null
if ([System.Uri]::TryCreate(
        $Source,
        [System.UriKind]::Absolute,
        [ref]$sourceUri
    ) -and
    (
        -not [string]::IsNullOrWhiteSpace($sourceUri.UserInfo) -or
        -not [string]::IsNullOrWhiteSpace($sourceUri.Query) -or
        -not [string]::IsNullOrWhiteSpace($sourceUri.Fragment)
    )) {
    throw (
        'Absolute Source URLs must not contain user information, query parameters, or ' +
        'fragments. Supply credentials through -ApiKey or NUGET_API_KEY.'
    )
}

if ([string]::IsNullOrWhiteSpace($PackageDirectory)) {
    if ($NoBuild) {
        throw 'PackageDirectory is required with -NoBuild so an exact prior run is selected.'
    }
    $runTimestamp = Get-Date -Format 'yyyyMMdd-HHmmssfff'
    $PackageDirectory = Join-Path $repositoryRoot (
        "artifacts\packages\${effectiveVersion}_$runTimestamp"
    )
}
elseif (-not [System.IO.Path]::IsPathRooted($PackageDirectory)) {
    $PackageDirectory = Join-Path $repositoryRoot $PackageDirectory
}
$PackageDirectory = [System.IO.Path]::GetFullPath($PackageDirectory)

$operation = if ($NoBuild) {
    "Validate and publish both exact packages at version '$effectiveVersion'"
}
else {
    "Build, validate, and publish both exact packages at version '$effectiveVersion'"
}
if (-not $PSCmdlet.ShouldProcess($Source, $operation)) {
    [pscustomobject]@{
        Repository = Split-Path $repositoryRoot -Leaf
        PackageVersion = $effectiveVersion
        PackageDirectory = $PackageDirectory
        Source = $Source
        BuildPackages = -not $NoBuild
        Status = 'Preview'
    }
    return
}

if ([string]::IsNullOrWhiteSpace($ApiKey)) {
    throw (
        'A NuGet API key is required. Pass -ApiKey or set NUGET_API_KEY in the caller ' +
        'environment.'
    )
}

if (-not $NoBuild) {
    $buildParameters = @{
        Configuration = $Configuration
        OutputDirectory = $PackageDirectory
        Version = $effectiveVersion
    }
    if ($NoRestore) {
        $buildParameters.NoRestore = $true
    }
    & $buildScriptPath @buildParameters | Out-Null
}

$validatedPackages = @(
    & $packageValidatorPath `
        -PackageDirectory $PackageDirectory `
        -ExpectedVersion $effectiveVersion `
        -RejectUnexpectedPackages
)
if ($validatedPackages.Count -ne 2) {
    throw (
        "Expected two validated release packages; found $($validatedPackages.Count)."
    )
}

$successfulPushes = [System.Collections.Generic.List[object]]::new()
foreach ($package in ($validatedPackages | Sort-Object PackageId)) {
    $pushArguments = @(
        'nuget',
        'push',
        $package.Path,
        '--source', $Source,
        '--api-key', $ApiKey
    )
    if ($SkipDuplicate) {
        $pushArguments += '--skip-duplicate'
    }

    try {
        & dotnet @pushArguments
        if ($LASTEXITCODE -ne 0) {
            throw (
                "dotnet nuget push returned exit code $LASTEXITCODE for " +
                "'$($package.PackageId)'."
            )
        }

        $receipt = [pscustomobject]@{
            PackageId = $package.PackageId
            Version = $effectiveVersion
            Path = $package.Path
            SymbolPath = $package.SymbolPath
            Source = $Source
            Status = if ($SkipDuplicate) {
                'PushSucceededOrSkipped'
            }
            else {
                'PushSucceeded'
            }
        }
        $successfulPushes.Add($receipt)
        Write-Output $receipt
    }
    catch {
        $successfulDescription = if ($successfulPushes.Count -eq 0) {
            'No package push completed before this failure.'
        }
        else {
            "Already successful or skipped: $(@(
                    $successfulPushes |
                        ForEach-Object { "$($_.PackageId)@$($_.Version)" }
                ) -join ', ')."
        }
        $sourceLiteral = $Source.Replace("'", "''")
        $packageDirectoryLiteral = $PackageDirectory.Replace("'", "''")
        $recoveryCommand = (
            ".\tools\deployment\nugets\Publish-NuGets.ps1 " +
            "-Version '$effectiveVersion' -Source '$sourceLiteral' " +
            "-PackageDirectory '$packageDirectoryLiteral' -NoBuild -SkipDuplicate"
        )
        $message = (
            "Publishing '$($package.PackageId)' at version '$effectiveVersion' failed. " +
            "$successfulDescription NuGet publication is not atomic. After resolving " +
            "the failure, recover with: $recoveryCommand"
        )
        $publishException = [System.InvalidOperationException]::new(
            $message,
            $_.Exception
        )
        $publishException.Data['FailedPackageId'] = $package.PackageId
        $publishException.Data['Version'] = $effectiveVersion
        $publishException.Data['Source'] = $Source
        $publishException.Data['SuccessfulPackageIds'] = @(
            $successfulPushes |
                ForEach-Object { $_.PackageId }
        )
        throw $publishException
    }
}
