<#
.SYNOPSIS
Validates the repository's two public NuGet packages and symbol packages.

.DESCRIPTION
Reads nuspec metadata and payloads directly from nupkg and snupkg archives. The command
verifies exact IDs and versions, repository metadata, repository-owned assets, XML
documentation, assembly boundaries, symbol payloads, and dependency IDs/version ranges.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$PackageDirectory,

    [Parameter(Mandatory)]
    [string]$ExpectedVersion,

    [switch]$RejectUnexpectedPackages
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$PackageDirectory = if ([System.IO.Path]::IsPathRooted($PackageDirectory)) {
    [System.IO.Path]::GetFullPath($PackageDirectory)
}
else {
    [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot $PackageDirectory))
}
$ExpectedVersion = $ExpectedVersion.Trim()

if ([string]::IsNullOrWhiteSpace($ExpectedVersion)) {
    throw 'ExpectedVersion must not be empty.'
}
if (-not (Test-Path -LiteralPath $PackageDirectory -PathType Container)) {
    throw "Package directory does not exist: $PackageDirectory"
}

$driverPackageId = 'CanDoItAll.AgentFramework.SemanticCompletion.Driver'
$onnxPackageId = 'CanDoItAll.AgentFramework.SemanticCompletion.Onnx'
$expectedProjectUrl = 'https://aicandoitall.com/'
$expectedRepositoryUrl = (
    'https://github.com/fyziktom/CanDoItAll.AgentFramework.SemanticCompletion'
)
$licensePath = Join-Path $repositoryRoot 'LICENSE'
$iconPath = Join-Path $repositoryRoot 'docs\package-icon.png'
$expectedIconHash = '02B338424A63193ECE3E25BC7E15A1E8F382E3E64C6DF80D24279C0C0FDA130E'
$packageSpecifications = @(
    [pscustomobject]@{
        Id = $driverPackageId
        ReadmePath = Join-Path (
            $repositoryRoot
        ) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\README.md'
        RequiredDependencies = @()
        ForbiddenDependencies = @(
            $onnxPackageId,
            'Microsoft.ML.OnnxRuntime'
        )
        ForbiddenEntryPatterns = @(
            '^runtimes/',
            '/CanDoItAll\.AgentFramework\.SemanticCompletion\.Onnx\.',
            '/Microsoft\.ML\.OnnxRuntime\.'
        )
    },
    [pscustomobject]@{
        Id = $onnxPackageId
        ReadmePath = Join-Path (
            $repositoryRoot
        ) 'src\CanDoItAll.AgentFramework.SemanticCompletion.Onnx\README.md'
        RequiredDependencies = @(
            $driverPackageId,
            'Microsoft.ML.OnnxRuntime'
        )
        ForbiddenDependencies = @()
        ForbiddenEntryPatterns = @(
            '/CanDoItAll\.AgentFramework\.SemanticCompletion\.Driver\.'
        )
    }
)

foreach ($requiredPath in @($licensePath, $iconPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required repository asset does not exist: $requiredPath"
    }
}
foreach ($specification in $packageSpecifications) {
    if (-not (Test-Path -LiteralPath $specification.ReadmePath -PathType Leaf)) {
        throw "Package README does not exist: $($specification.ReadmePath)"
    }
}

$actualIconHash = (Get-FileHash -LiteralPath $iconPath -Algorithm SHA256).Hash
if ($actualIconHash -ne $expectedIconHash) {
    throw (
        "Repository package icon hash '$actualIconHash' does not match the approved " +
        "corporate icon hash '$expectedIconHash'."
    )
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-Sha256Hex {
    param(
        [Parameter(Mandatory)]
        [byte[]]$Bytes
    )

    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    try {
        return (
            [System.BitConverter]::ToString($sha256.ComputeHash($Bytes)).Replace('-', '')
        )
    }
    finally {
        $sha256.Dispose()
    }
}

function Get-ZipEntryHash {
    param(
        [Parameter(Mandatory)]
        [System.IO.Compression.ZipArchiveEntry]$Entry
    )

    $entryStream = $Entry.Open()
    $memoryStream = [System.IO.MemoryStream]::new()
    try {
        $entryStream.CopyTo($memoryStream)
        return Get-Sha256Hex -Bytes $memoryStream.ToArray()
    }
    finally {
        $memoryStream.Dispose()
        $entryStream.Dispose()
    }
}

function Get-RequiredMetadataText {
    param(
        [Parameter(Mandatory)]
        [System.Xml.XmlElement]$Metadata,

        [Parameter(Mandatory)]
        [string]$Name
    )

    $node = $Metadata.SelectSingleNode("*[local-name()='$Name']")
    if ($null -eq $node -or [string]::IsNullOrWhiteSpace($node.InnerText)) {
        throw "NuGet metadata is missing '$Name'."
    }

    return $node.InnerText.Trim()
}

function Read-PackageRecord {
    param(
        [Parameter(Mandatory)]
        [System.IO.FileInfo]$Package,

        [switch]$MetadataOnly
    )

    try {
        $archive = [System.IO.Compression.ZipFile]::OpenRead($Package.FullName)
    }
    catch {
        throw "Package archive '$($Package.FullName)' is not a readable ZIP archive: $($_.Exception.Message)"
    }

    try {
        $nuspecEntries = @(
            $archive.Entries |
                Where-Object {
                    -not [string]::IsNullOrWhiteSpace($_.Name) -and
                    $_.FullName.EndsWith(
                        '.nuspec',
                        [System.StringComparison]::OrdinalIgnoreCase
                    )
                }
        )
        if ($nuspecEntries.Count -ne 1) {
            throw (
                "Package '$($Package.FullName)' must contain exactly one nuspec; " +
                "found $($nuspecEntries.Count)."
            )
        }

        $nuspecStream = $nuspecEntries[0].Open()
        $reader = [System.IO.StreamReader]::new($nuspecStream)
        try {
            [xml]$nuspec = $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
            $nuspecStream.Dispose()
        }

        $metadata = $nuspec.SelectSingleNode(
            "/*[local-name()='package']/*[local-name()='metadata']"
        )
        if ($null -eq $metadata) {
            throw "Package '$($Package.FullName)' has no nuspec metadata element."
        }

        $dependencyRecords = @(
            $metadata.SelectNodes(".//*[local-name()='dependency']") |
                ForEach-Object {
                    [pscustomobject]@{
                        Id = $_.GetAttribute('id').Trim()
                        Version = $_.GetAttribute('version').Trim()
                    }
                } |
                Where-Object { -not [string]::IsNullOrWhiteSpace($_.Id) }
        )
        $entryNames = @($archive.Entries | ForEach-Object { $_.FullName })
        $packageId = Get-RequiredMetadataText -Metadata $metadata -Name 'id'
        $packageVersion = Get-RequiredMetadataText -Metadata $metadata -Name 'version'

        if ($MetadataOnly) {
            return [pscustomobject]@{
                Path = $Package.FullName
                PackageId = $packageId
                Version = $packageVersion
                DependencyRecords = $dependencyRecords
                EntryNames = $entryNames
            }
        }

        $licenseNode = $metadata.SelectSingleNode("*[local-name()='license']")
        $repositoryNode = $metadata.SelectSingleNode("*[local-name()='repository']")
        $assetHashes = @{}
        foreach ($assetName in @('LICENSE', 'package-icon.png', 'README.md')) {
            $matchingEntries = @(
                $archive.Entries |
                    Where-Object {
                        [string]::Equals(
                            $_.FullName,
                            $assetName,
                            [System.StringComparison]::Ordinal
                        )
                    }
            )
            if ($matchingEntries.Count -ne 1) {
                throw (
                    "Package '$($Package.FullName)' must contain exactly one root " +
                    "'$assetName' entry; found $($matchingEntries.Count)."
                )
            }
            $assetHashes[$assetName] = Get-ZipEntryHash -Entry $matchingEntries[0]
        }

        return [pscustomobject]@{
            Path = $Package.FullName
            PackageId = $packageId
            Version = $packageVersion
            ProjectUrl = Get-RequiredMetadataText -Metadata $metadata -Name 'projectUrl'
            Icon = Get-RequiredMetadataText -Metadata $metadata -Name 'icon'
            Readme = Get-RequiredMetadataText -Metadata $metadata -Name 'readme'
            LicenseType = if ($null -eq $licenseNode) {
                ''
            }
            else {
                $licenseNode.GetAttribute('type').Trim()
            }
            LicenseValue = if ($null -eq $licenseNode) {
                ''
            }
            else {
                $licenseNode.InnerText.Trim()
            }
            RepositoryUrl = if ($null -eq $repositoryNode) {
                ''
            }
            else {
                $repositoryNode.GetAttribute('url').Trim()
            }
            RepositoryType = if ($null -eq $repositoryNode) {
                ''
            }
            else {
                $repositoryNode.GetAttribute('type').Trim()
            }
            DependencyRecords = $dependencyRecords
            AssetHashes = $assetHashes
            EntryNames = $entryNames
        }
    }
    finally {
        $archive.Dispose()
    }
}

function Get-DependencyMatches {
    param(
        [Parameter(Mandatory)]
        [object[]]$DependencyRecords,

        [Parameter(Mandatory)]
        [string]$ExpectedDependency
    )

    @(
        $DependencyRecords |
            Where-Object {
                [string]::Equals(
                    $_.Id,
                    $ExpectedDependency,
                    [System.StringComparison]::OrdinalIgnoreCase
                ) -or
                (
                    $ExpectedDependency -eq 'Microsoft.ML.OnnxRuntime' -and
                    $_.Id.StartsWith(
                        'Microsoft.ML.OnnxRuntime.',
                        [System.StringComparison]::OrdinalIgnoreCase
                    )
                )
            }
    )
}

function Test-ExpectedProjectDependencyRange {
    param(
        [Parameter(Mandatory)]
        [string]$VersionRange,

        [Parameter(Mandatory)]
        [string]$ExpectedVersion
    )

    $range = $VersionRange.Trim()
    if ([string]::Equals(
            $range,
            $ExpectedVersion,
            [System.StringComparison]::Ordinal
        ) -or
        [string]::Equals(
            $range,
            "[$ExpectedVersion]",
            [System.StringComparison]::Ordinal
        )) {
        return $true
    }

    $rangeMatch = [System.Text.RegularExpressions.Regex]::Match(
        $range,
        '^\[\s*([^,\]]+)\s*,\s*([^\]\)]*)\s*([\]\)])$'
    )
    if (-not $rangeMatch.Success) {
        return $false
    }

    $lowerBound = $rangeMatch.Groups[1].Value.Trim()
    $upperBound = $rangeMatch.Groups[2].Value.Trim()
    $upperDelimiter = $rangeMatch.Groups[3].Value
    if (-not [string]::Equals(
            $lowerBound,
            $ExpectedVersion,
            [System.StringComparison]::Ordinal
        )) {
        return $false
    }

    if ([string]::IsNullOrWhiteSpace($upperBound)) {
        return $true
    }

    return (
        [string]::Equals(
            $upperBound,
            $ExpectedVersion,
            [System.StringComparison]::Ordinal
        ) -and
        $upperDelimiter -eq ']'
    )
}

function Test-ExactEntry {
    param(
        [Parameter(Mandatory)]
        [string[]]$EntryNames,

        [Parameter(Mandatory)]
        [string]$ExpectedEntry
    )

    return @(
        $EntryNames |
            Where-Object {
                [string]::Equals(
                    $_,
                    $ExpectedEntry,
                    [System.StringComparison]::OrdinalIgnoreCase
                )
            }
    ).Count -eq 1
}

function Get-UnexpectedRecords {
    param(
        [Parameter(Mandatory)]
        [object[]]$Records
    )

    @(
        $Records |
            Where-Object {
                $candidate = $_
                @(
                    $packageSpecifications |
                        Where-Object {
                            [string]::Equals(
                                $candidate.PackageId,
                                $_.Id,
                                [System.StringComparison]::OrdinalIgnoreCase
                            ) -and
                            [string]::Equals(
                                $candidate.Version,
                                $ExpectedVersion,
                                [System.StringComparison]::Ordinal
                            )
                        }
                ).Count -eq 0
            }
    )
}

$packageFiles = @(
    Get-ChildItem -LiteralPath $PackageDirectory -File |
        Where-Object { $_.Extension -eq '.nupkg' } |
        Sort-Object Name
)
$symbolPackageFiles = @(
    Get-ChildItem -LiteralPath $PackageDirectory -File |
        Where-Object { $_.Extension -eq '.snupkg' } |
        Sort-Object Name
)
if ($packageFiles.Count -eq 0) {
    throw "No nupkg files were found in '$PackageDirectory'."
}
if ($symbolPackageFiles.Count -eq 0) {
    throw "No snupkg files were found in '$PackageDirectory'."
}

$records = @($packageFiles | ForEach-Object { Read-PackageRecord -Package $_ })
$symbolRecords = @(
    $symbolPackageFiles |
        ForEach-Object { Read-PackageRecord -Package $_ -MetadataOnly }
)
$selectedRecords = [System.Collections.Generic.List[object]]::new()

foreach ($specification in $packageSpecifications) {
    $matches = @(
        $records |
            Where-Object {
                [string]::Equals(
                    $_.PackageId,
                    $specification.Id,
                    [System.StringComparison]::OrdinalIgnoreCase
                ) -and
                [string]::Equals(
                    $_.Version,
                    $ExpectedVersion,
                    [System.StringComparison]::Ordinal
                )
            }
    )
    if ($matches.Count -ne 1) {
        throw (
            "Expected exactly one '$($specification.Id)' package at version " +
            "'$ExpectedVersion' in '$PackageDirectory'; found $($matches.Count)."
        )
    }

    $record = $matches[0]
    $symbolMatches = @(
        $symbolRecords |
            Where-Object {
                [string]::Equals(
                    $_.PackageId,
                    $specification.Id,
                    [System.StringComparison]::OrdinalIgnoreCase
                ) -and
                [string]::Equals(
                    $_.Version,
                    $ExpectedVersion,
                    [System.StringComparison]::Ordinal
                )
            }
    )
    if ($symbolMatches.Count -ne 1) {
        throw (
            "Expected exactly one '$($specification.Id)' symbol package at version " +
            "'$ExpectedVersion' in '$PackageDirectory'; found $($symbolMatches.Count)."
        )
    }
    $symbolRecord = $symbolMatches[0]

    $expectedSymbolPath = [System.IO.Path]::ChangeExtension($record.Path, '.snupkg')
    if (-not [string]::Equals(
            $symbolRecord.Path,
            $expectedSymbolPath,
            [System.StringComparison]::OrdinalIgnoreCase
        )) {
        throw (
            "Symbol package for '$($record.PackageId)' must use the matching path " +
            "'$expectedSymbolPath'; found '$($symbolRecord.Path)'."
        )
    }

    if ($record.ProjectUrl -ne $expectedProjectUrl) {
        throw (
            "Package '$($record.PackageId)' projectUrl '$($record.ProjectUrl)' must be " +
            "'$expectedProjectUrl'."
        )
    }
    if ($record.RepositoryUrl -ne $expectedRepositoryUrl -or
        $record.RepositoryType -ne 'git') {
        throw (
            "Package '$($record.PackageId)' repository metadata must use type 'git' " +
            "and URL '$expectedRepositoryUrl'."
        )
    }
    if ($record.LicenseType -ne 'file' -or $record.LicenseValue -ne 'LICENSE') {
        throw (
            "Package '$($record.PackageId)' must declare " +
            "<license type=`"file`">LICENSE</license>."
        )
    }
    if ($record.Icon -ne 'package-icon.png') {
        throw "Package '$($record.PackageId)' icon must be 'package-icon.png'."
    }
    if ($record.Readme -ne 'README.md') {
        throw "Package '$($record.PackageId)' readme must be 'README.md'."
    }

    $expectedAssemblyPath = "lib/net10.0/$($record.PackageId).dll"
    $expectedDocumentationPath = "lib/net10.0/$($record.PackageId).xml"
    $expectedSymbolPayloadPath = "lib/net10.0/$($record.PackageId).pdb"
    if (-not (Test-ExactEntry `
            -EntryNames $record.EntryNames `
            -ExpectedEntry $expectedAssemblyPath)) {
        throw (
            "Package '$($record.PackageId)' must contain exactly one assembly at " +
            "'$expectedAssemblyPath'."
        )
    }
    if (-not (Test-ExactEntry `
            -EntryNames $record.EntryNames `
            -ExpectedEntry $expectedDocumentationPath)) {
        throw (
            "Package '$($record.PackageId)' must contain exactly one XML document at " +
            "'$expectedDocumentationPath'."
        )
    }
    if (-not (Test-ExactEntry `
            -EntryNames $symbolRecord.EntryNames `
            -ExpectedEntry $expectedSymbolPayloadPath)) {
        throw (
            "Symbol package '$($symbolRecord.Path)' must contain exactly one PDB at " +
            "'$expectedSymbolPayloadPath'."
        )
    }

    $mainAssemblyEntries = @(
        $record.EntryNames |
            Where-Object { $_ -match '^lib/net10\.0/[^/]+\.dll$' }
    )
    if ($mainAssemblyEntries.Count -ne 1) {
        throw (
            "Package '$($record.PackageId)' must contain only its own net10.0 assembly; " +
            "found: $($mainAssemblyEntries -join ', ')."
        )
    }
    $symbolPayloadEntries = @(
        $symbolRecord.EntryNames |
            Where-Object { $_ -match '^lib/net10\.0/[^/]+\.pdb$' }
    )
    if ($symbolPayloadEntries.Count -ne 1) {
        throw (
            "Symbol package '$($symbolRecord.Path)' must contain only its own net10.0 " +
            "PDB; found: $($symbolPayloadEntries -join ', ')."
        )
    }
    foreach ($forbiddenPattern in $specification.ForbiddenEntryPatterns) {
        $forbiddenEntries = @(
            $record.EntryNames |
                Where-Object {
                    $_ -match $forbiddenPattern
                }
        )
        if ($forbiddenEntries.Count -gt 0) {
            throw (
                "Package '$($record.PackageId)' contains forbidden provider/bundled " +
                "payload: $($forbiddenEntries -join ', ')."
            )
        }
    }

    $expectedAssetHashes = @{
        'LICENSE' = (Get-FileHash -LiteralPath $licensePath -Algorithm SHA256).Hash
        'package-icon.png' = $expectedIconHash
        'README.md' = (
            Get-FileHash -LiteralPath $specification.ReadmePath -Algorithm SHA256
        ).Hash
    }
    foreach ($assetName in $expectedAssetHashes.Keys) {
        if ($record.AssetHashes[$assetName] -ne $expectedAssetHashes[$assetName]) {
            throw (
                "Package '$($record.PackageId)' root '$assetName' bytes do not match " +
                "the repository-owned source file."
            )
        }
    }

    foreach ($requiredDependency in $specification.RequiredDependencies) {
        $requiredMatches = @(
            Get-DependencyMatches `
                -DependencyRecords $record.DependencyRecords `
                -ExpectedDependency $requiredDependency
        )
        if ($requiredMatches.Count -ne 1) {
            throw (
                "Package '$($record.PackageId)' must have exactly one dependency on " +
                "'$requiredDependency'; found $($requiredMatches.Count)."
            )
        }
    }
    foreach ($forbiddenDependency in $specification.ForbiddenDependencies) {
        $forbiddenMatches = @(
            Get-DependencyMatches `
                -DependencyRecords $record.DependencyRecords `
                -ExpectedDependency $forbiddenDependency
        )
        if ($forbiddenMatches.Count -gt 0) {
            throw (
                "Package '$($record.PackageId)' must not depend on " +
                "'$forbiddenDependency'."
            )
        }
    }

    if ($record.PackageId -eq $onnxPackageId) {
        $driverDependencies = @(
            Get-DependencyMatches `
                -DependencyRecords $record.DependencyRecords `
                -ExpectedDependency $driverPackageId
        )
        if (-not (Test-ExpectedProjectDependencyRange `
                -VersionRange $driverDependencies[0].Version `
                -ExpectedVersion $ExpectedVersion)) {
            throw (
                "Package '$onnxPackageId' dependency on '$driverPackageId' must use " +
                "the exact expected version as an inclusive lower bound; found " +
                "'$($driverDependencies[0].Version)' for '$ExpectedVersion'."
            )
        }
    }

    $record | Add-Member -NotePropertyName SymbolPath -NotePropertyValue $symbolRecord.Path
    $selectedRecords.Add($record)
}

if ($RejectUnexpectedPackages) {
    $unexpectedRecords = @(Get-UnexpectedRecords -Records $records)
    $unexpectedSymbolRecords = @(Get-UnexpectedRecords -Records $symbolRecords)
    if ($unexpectedRecords.Count -gt 0 -or
        $unexpectedSymbolRecords.Count -gt 0 -or
        $records.Count -ne $packageSpecifications.Count -or
        $symbolRecords.Count -ne $packageSpecifications.Count) {
        $unexpectedDescription = @(
            @($unexpectedRecords) + @($unexpectedSymbolRecords) |
                ForEach-Object { "$($_.PackageId)@$($_.Version) [$($_.Path)]" }
        ) -join '; '
        throw (
            "Package directory must contain only two exact nupkg and two exact snupkg " +
            "release artifacts. Unexpected artifacts: $unexpectedDescription"
        )
    }
}

$selectedRecords |
    Sort-Object PackageId |
    Select-Object `
        Path,
        SymbolPath,
        PackageId,
        Version,
        ProjectUrl,
        RepositoryUrl,
        @{
            Name = 'Dependencies'
            Expression = {
                @(
                    $_.DependencyRecords |
                        ForEach-Object { "$($_.Id) $($_.Version)" }
                )
            }
        }
