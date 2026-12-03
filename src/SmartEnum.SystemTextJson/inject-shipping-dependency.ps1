#Requires -Version 5.1
param(
    [Parameter(Mandatory = $true)]
    [string] $NupkgPath,

    [Parameter(Mandatory = $true)]
    [string] $DependencyId,

    [Parameter(Mandatory = $true)]
    [string] $DependencyVersion,

    [Parameter(Mandatory = $true)]
    [string] $TargetFramework,

    [int] $LockTimeoutSeconds = 60
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Test-ShippingDependencyNuspec {
    param(
        [Parameter(Mandatory = $true)]
        [string] $PackagePath,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedId,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedVersion,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedFramework
    )

    $verifyRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("smartenum-nuspec-verify-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $verifyRoot | Out-Null
    try {
        [System.IO.Compression.ZipFile]::ExtractToDirectory($PackagePath, $verifyRoot)
        $verifyNuspec = Get-ChildItem -LiteralPath $verifyRoot -Filter *.nuspec | Select-Object -First 1
        if ($null -eq $verifyNuspec) {
            throw "Verification failed: package has no .nuspec ($PackagePath)."
        }

        [xml] $verifyXml = Get-Content -LiteralPath $verifyNuspec.FullName -Raw
        $matches = @()
        $coreMatches = @()
        foreach ($node in $verifyXml.GetElementsByTagName('dependency')) {
            $id = $node.GetAttribute('id')
            if ($id -eq $ExpectedId) {
                $matches += $node
            }
            if ($id -eq 'SmartEnum.Core') {
                $coreMatches += $node
            }
        }

        if ($coreMatches.Count -gt 0) {
            throw "Verification failed: package must not depend on SmartEnum.Core ($PackagePath)."
        }

        if ($matches.Count -ne 1) {
            throw "Verification failed: expected exactly one dependency id='$ExpectedId', found $($matches.Count) ($PackagePath)."
        }

        $dep = $matches[0]
        if ($dep.GetAttribute('version') -ne $ExpectedVersion) {
            throw "Verification failed: dependency version '$($dep.GetAttribute('version'))' != '$ExpectedVersion' ($PackagePath)."
        }

        $group = $dep.ParentNode
        if ($null -eq $group -or $group.LocalName -ne 'group' -or $group.GetAttribute('targetFramework') -ne $ExpectedFramework) {
            throw "Verification failed: dependency is not under group targetFramework='$ExpectedFramework' ($PackagePath)."
        }
    }
    finally {
        Remove-Item -LiteralPath $verifyRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Replace-PackageAtomically {
    param(
        [Parameter(Mandatory = $true)]
        [string] $StagedPath,

        [Parameter(Mandatory = $true)]
        [string] $DestinationPath,

        [Parameter(Mandatory = $true)]
        [string] $BackupPath
    )

    if (-not (Test-Path -LiteralPath $StagedPath)) {
        throw "Staged package missing: $StagedPath"
    }

    if (-not (Test-Path -LiteralPath $DestinationPath)) {
        throw "Destination package missing before replace: $DestinationPath"
    }

    try {
        # Same-volume replace with backup; rolls back destination on failure when possible.
        [System.IO.File]::Replace($StagedPath, $DestinationPath, $BackupPath, $true)
        return
    }
    catch {
        $replaceError = $_
    }

    # Fallback: copy destination aside, then overwrite destination from staged.
    try {
        if (Test-Path -LiteralPath $BackupPath) {
            Remove-Item -LiteralPath $BackupPath -Force -ErrorAction SilentlyContinue
        }
        [System.IO.File]::Copy($DestinationPath, $BackupPath, $true)
        [System.IO.File]::Copy($StagedPath, $DestinationPath, $true)
    }
    catch {
        $fallbackError = $_
        if (Test-Path -LiteralPath $BackupPath) {
            try {
                [System.IO.File]::Copy($BackupPath, $DestinationPath, $true)
            }
            catch {
                $rollbackError = $_
                throw "Package replacement failed and rollback also failed. Destination may be inconsistent: $DestinationPath. Replace error: $replaceError. Fallback error: $fallbackError. Rollback error: $rollbackError"
            }
        }

        throw "Package replacement failed; destination restored from backup when possible. Replace error: $replaceError. Fallback error: $fallbackError"
    }
}

if ([string]::IsNullOrWhiteSpace($NupkgPath)) {
    throw 'NupkgPath is required.'
}
if ([string]::IsNullOrWhiteSpace($DependencyId)) {
    throw 'DependencyId is required.'
}
if ([string]::IsNullOrWhiteSpace($DependencyVersion)) {
    throw 'DependencyVersion is required.'
}
if ([string]::IsNullOrWhiteSpace($TargetFramework)) {
    throw 'TargetFramework is required.'
}
if ($LockTimeoutSeconds -lt 1) {
    throw 'LockTimeoutSeconds must be >= 1.'
}

$resolvedNupkg = [System.IO.Path]::GetFullPath($NupkgPath)
if (-not (Test-Path -LiteralPath $resolvedNupkg)) {
    throw "Package not found: $resolvedNupkg"
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$lockPath = $resolvedNupkg + '.inject.lock'
$mutexName = 'Local\SmartEnum.STJ.Inject.' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($resolvedNupkg.ToLowerInvariant())).Replace('+', '-').Replace('/', '_').TrimEnd('=')
$mutex = New-Object System.Threading.Mutex($false, $mutexName)
$lockStream = $null
$ownedMutex = $false
$workRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("smartenum-nuspec-" + [Guid]::NewGuid().ToString('N'))

try {
    $deadline = [datetime]::UtcNow.AddSeconds($LockTimeoutSeconds)
    while (-not $ownedMutex) {
        try {
            $ownedMutex = $mutex.WaitOne(500)
        }
        catch [System.Threading.AbandonedMutexException] {
            $ownedMutex = $true
        }

        if (-not $ownedMutex -and [datetime]::UtcNow -ge $deadline) {
            throw "Timed out after ${LockTimeoutSeconds}s waiting for inject mutex on '$resolvedNupkg'."
        }
    }

    while ($null -eq $lockStream) {
        try {
            $lockStream = [System.IO.File]::Open(
                $lockPath,
                [System.IO.FileMode]::OpenOrCreate,
                [System.IO.FileAccess]::ReadWrite,
                [System.IO.FileShare]::None)
        }
        catch {
            if ([datetime]::UtcNow -ge $deadline) {
                throw "Timed out after ${LockTimeoutSeconds}s waiting for inject lock file '$lockPath'."
            }
            Start-Sleep -Milliseconds 100
        }
    }

    New-Item -ItemType Directory -Path $workRoot | Out-Null
    $extractDir = Join-Path $workRoot 'extract'
    # Stage/backup beside the destination so File.Replace stays same-volume.
    $stagedNupkg = $resolvedNupkg + '.inject.staged.nupkg'
    $backupNupkg = $resolvedNupkg + '.inject.bak.nupkg'
    New-Item -ItemType Directory -Path $extractDir | Out-Null

    foreach ($sidePath in @($stagedNupkg, $backupNupkg)) {
        if (Test-Path -LiteralPath $sidePath) {
            Remove-Item -LiteralPath $sidePath -Force
        }
    }

    # Snapshot under lock so concurrent writers cannot partially feed the rewrite.
    $snapshotPath = Join-Path $workRoot 'source.snapshot.nupkg'
    [System.IO.File]::Copy($resolvedNupkg, $snapshotPath, $true)
    [System.IO.Compression.ZipFile]::ExtractToDirectory($snapshotPath, $extractDir)

    $nuspecPath = Get-ChildItem -LiteralPath $extractDir -Filter *.nuspec | Select-Object -First 1
    if ($null -eq $nuspecPath) {
        throw "No .nuspec found inside $resolvedNupkg"
    }

    [xml] $xml = Get-Content -LiteralPath $nuspecPath.FullName -Raw
    $nsUri = $xml.DocumentElement.NamespaceURI
    if (-not [string]::IsNullOrWhiteSpace($nsUri)) {
        $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
        $ns.AddNamespace('n', $nsUri)
        $metadata = $xml.SelectSingleNode('/n:package/n:metadata', $ns)
    }
    else {
        $metadata = $xml.SelectSingleNode('/package/metadata')
    }

    if ($null -eq $metadata) {
        throw "nuspec metadata node missing in $($nuspecPath.Name)"
    }

    $dependencies = $null
    foreach ($child in $metadata.ChildNodes) {
        if ($child.LocalName -eq 'dependencies') {
            $dependencies = $child
            break
        }
    }

    if ($null -eq $dependencies) {
        $dependencies = $xml.CreateElement('dependencies', $nsUri)
        [void] $metadata.AppendChild($dependencies)
    }

    $group = $null
    foreach ($child in $dependencies.ChildNodes) {
        if ($child.LocalName -eq 'group' -and $child.GetAttribute('targetFramework') -eq $TargetFramework) {
            $group = $child
            break
        }
    }

    if ($null -eq $group) {
        $group = $xml.CreateElement('group', $nsUri)
        $group.SetAttribute('targetFramework', $TargetFramework)
        [void] $dependencies.AppendChild($group)
    }

    foreach ($child in @($group.ChildNodes)) {
        if ($child.LocalName -eq 'dependency') {
            [void] $group.RemoveChild($child)
        }
    }

    $dependency = $xml.CreateElement('dependency', $nsUri)
    $dependency.SetAttribute('id', $DependencyId)
    $dependency.SetAttribute('version', $DependencyVersion)
    $dependency.SetAttribute('exclude', 'Build,Analyzers')
    [void] $group.AppendChild($dependency)

    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.OmitXmlDeclaration = $false
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $settings.Indent = $true
    $writer = [System.Xml.XmlWriter]::Create($nuspecPath.FullName, $settings)
    try {
        $xml.Save($writer)
    }
    finally {
        $writer.Dispose()
    }

    if (Test-Path -LiteralPath $stagedNupkg) {
        Remove-Item -LiteralPath $stagedNupkg -Force
    }
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $extractDir,
        $stagedNupkg,
        [System.IO.Compression.CompressionLevel]::Optimal,
        $false)

    # Validate staged package before touching the destination.
    Test-ShippingDependencyNuspec `
        -PackagePath $stagedNupkg `
        -ExpectedId $DependencyId `
        -ExpectedVersion $DependencyVersion `
        -ExpectedFramework $TargetFramework

    Replace-PackageAtomically -StagedPath $stagedNupkg -DestinationPath $resolvedNupkg -BackupPath $backupNupkg

    # Confirm destination after replacement.
    Test-ShippingDependencyNuspec `
        -PackagePath $resolvedNupkg `
        -ExpectedId $DependencyId `
        -ExpectedVersion $DependencyVersion `
        -ExpectedFramework $TargetFramework
}
finally {
    foreach ($sidePath in @(
            ($resolvedNupkg + '.inject.staged.nupkg'),
            ($resolvedNupkg + '.inject.bak.nupkg'))) {
        if (Test-Path -LiteralPath $sidePath) {
            Remove-Item -LiteralPath $sidePath -Force -ErrorAction SilentlyContinue
        }
    }

    if ($null -ne $lockStream) {
        $lockStream.Dispose()
        $lockStream = $null
    }

    if (Test-Path -LiteralPath $lockPath) {
        Remove-Item -LiteralPath $lockPath -Force -ErrorAction SilentlyContinue
    }

    if (Test-Path -LiteralPath $workRoot) {
        Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction SilentlyContinue
    }

    if ($ownedMutex) {
        try { $mutex.ReleaseMutex() } catch { }
    }

    if ($null -ne $mutex) {
        $mutex.Dispose()
    }
}
