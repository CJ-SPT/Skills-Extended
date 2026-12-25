# Build both SPT variants from their own worktrees. Never deploy to either game.
[CmdletBinding()]
param(
    [string]$OtherRepo,
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

function Get-ReleaseSettings([string]$Root) {
    $common = Join-Path $Root 'SkillsExtended.Common/SkillsExtended.Common.csproj'
    $fika = Join-Path $Root 'Client/SkillsExtended.Client.Fika/SkillsExtended.Client.Fika.csproj'
    $props = dotnet msbuild $common -nologo '-getProperty:Version,SkillsExtendedSptTarget'
    if ($LASTEXITCODE) { throw "Cannot read release settings in $Root" }
    $settings = ($props | ConvertFrom-Json).Properties
    $addon = dotnet msbuild $fika -nologo -getProperty:Version
    if ($LASTEXITCODE) { throw "Cannot read Fika version in $Root" }
    [pscustomobject]@{
        Root = $Root
        Spt = $settings.SkillsExtendedSptTarget
        Version = $settings.Version
        Fika = $addon
    }
}

$local = Get-ReleaseSettings $repo
$otherTarget = switch ($local.Spt) {
    '4.1.x' { '5.0.x' }
    '5.0.x' { '4.1.x' }
    default { throw "Unknown SPT target in $repo" }
}
if (!$OtherRepo) {
    $OtherRepo = Join-Path $repo "../../../SPT $otherTarget/Development/Skills-Extended"
}
$other = Get-ReleaseSettings (Resolve-Path -LiteralPath $OtherRepo).Path
if ($other.Spt -ne $otherTarget) { throw "Expected an SPT $otherTarget worktree at $OtherRepo" }
if ($local.Version -cne $other.Version -or $local.Fika -cne $other.Fika) {
    throw "Align both Directory.Build.props files before packaging. Core $($local.Version) / $($other.Version), Fika $($local.Fika) / $($other.Fika)."
}

$packages = foreach ($build in $local, $other) {
    $configuration = if ($build.Spt -eq '5.0.x') { 'Release-Fika' } else { 'Release' }
    $label = "SPT-$($build.Spt)"
    $solution = Join-Path $build.Root 'Skills Extended.sln'
    dotnet build $solution -c $configuration -p:DeploySkillsExtended=false -p:PackageSkillsExtended=true "-p:SkillsExtendedPackageConfiguration=$label" | Out-Host
    if ($LASTEXITCODE) { throw "$label build failed" }
    $folder = Join-Path $build.Root "artifacts/packages/$label"
    $core = Join-Path $folder "SkillsExtended-$($build.Version)-$label.zip"
    $addon = Join-Path $folder "SkillsExtendedFika-$($build.Fika)-$label.zip"
    foreach ($file in $core, $addon) {
        $archive = [IO.Compression.ZipFile]::OpenRead($file)
        try {
            $files = $archive.Entries.FullName -replace '\\', '/'
            $plugins = 'BepInEx/plugins/SkillsExtended'
            if ($file -eq $core) {
                $required = @("$plugins/SkillsExtended.Client.Skills.dll", "$plugins/SkillsExtended.Client.API.dll",
                    'SPT_Runtime/user/mods/SkillsExtended/SkillsExtended.Server.dll',
                    'SPT_Runtime/user/patchers/com.cj.skillsextended/EnumExtensions.json')
                $hasPatcher = $files -contains 'BepInEx/patchers/SkillsExtended.Client.Prepatch.dll'
                if ($hasPatcher -ne ($build.Spt -eq '4.1.x')) { throw "Wrong client prepatcher layout in $file" }
            } else {
                $required = @("$plugins/SkillsExtendedFika.dll")
            }
            foreach ($path in $required) {
                if ($files -notcontains $path) { throw "Missing $path in $file" }
            }
        } finally { $archive.Dispose() }
        $file
    }
}

# Only collect files after both builds and archive checks have succeeded.
if (!$OutputDirectory) { $OutputDirectory = Join-Path $repo "release/$($local.Version)" }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
Copy-Item -LiteralPath $packages -Destination $OutputDirectory -Force -PassThru
