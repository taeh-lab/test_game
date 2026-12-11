[CmdletBinding()]
param(
    [ValidateSet('Install','Check','State','Snapshot','Patch')][string]$Mode = 'Check',
    [string]$Output = 'Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT.zip',
    [string]$PatchRoot,
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')).TrimEnd('\','/')
$Utf8 = New-Object Text.UTF8Encoding($false)
$OwnRoots = @('Assets/Merchant')
$Required = @('AGENTS.md','CONTRACTS.md','PROJECT_STATE.md','NEXT_TASK.md','GAME_DESIGN.md','ROADMAP.md',
    'Assets/Merchant/Core/CollaborationContracts.cs','Tools/README.md',
    '.agents/skills/project-handoff/SKILL.md','.agents/skills/review-external-patch/SKILL.md')
$RunId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$Report = Join-Path $Root ('Tools/Reports/' + $RunId)

function Assert-NoLink([string]$Path) {
    $p = [IO.Path]::GetFullPath($Path)
    while ($p) {
        if (Test-Path -LiteralPath $p) {
            if ((Get-Item -Force -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw 'Symbolic links and junctions are not allowed.'
            }
        }
        $parent = [IO.Path]::GetDirectoryName($p)
        if ($parent -eq $p) { break }; $p = $parent
    }
}
function New-Only([string]$Path, [byte[]]$Bytes) {
    Assert-NoLink $Path
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    $f = [IO.File]::Open($Path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $f.Write($Bytes,0,$Bytes.Length) } finally { $f.Dispose() }
}
function Write-NewText([string]$Path, [string]$Value) { New-Only $Path ($Utf8.GetBytes($Value)) }
function Relative([string]$Path) { $Path.Substring($Root.Length + 1).Replace('\','/') }
function Files([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) { return }
    Assert-NoLink $Path
    foreach ($entry in Get-ChildItem -Force -LiteralPath $Path) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        if ($entry.PSIsContainer) { Files $entry.FullName } else { $entry }
    }
}
function Hash([byte[]]$Bytes) {
    $h = [Security.Cryptography.SHA256]::Create()
    try { ([BitConverter]::ToString($h.ComputeHash($Bytes))).Replace('-','').ToLowerInvariant() }
    finally { $h.Dispose() }
}
# Sanitize whole lines rather than attempting to export developer credentials.
function Clean([string]$Value) {
    $sensitive = '(?i)[A-Za-z0-9_]*(password|passwd|api[_-]?key|secret|access[_-]?token|refresh[_-]?token|authorization|private[_-]?key|keystore|credential)[A-Za-z0-9_]*\s*["'']?\s*[:=]\s*\S|^\s*-----BEGIN [A-Z ]*PRIVATE KEY-----|\b(?:gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|sk-[A-Za-z0-9_-]{20,}|AKIA[A-Z0-9]{16})\b|://[^/\s:@]+:[^/\s@]+@'
    $count = 0; $privateBlock = $false
    $lines = foreach ($line in ($Value -split '\r?\n')) {
        if ($line -match '^\s*-----BEGIN .*PRIVATE KEY-----') { $privateBlock = $true }
        if ($privateBlock -or $line -match $sensitive) { $count++; '# [REDACTED: sensitive pattern]' } else { $line }
        if ($line -match '^\s*-----END .*PRIVATE KEY-----') { $privateBlock = $false }
    }
    @{ text = ($lines -join "`n"); redactions = $count }
}
function OwnSources {
    foreach ($r in $OwnRoots) {
        Files (Join-Path $Root $r) | Where-Object { $_.Extension -in @('.cs','.asmdef') }
    }
}
function Project-UnityProcess {
    foreach ($process in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
        $match = [regex]::Match($process.CommandLine,'(?i)-projectpath\s+(?:"([^"]+)"|(\S+))')
        if ($match.Success) {
            $projectPath = if ($match.Groups[1].Success) { $match.Groups[1].Value } else { $match.Groups[2].Value }
            if ([IO.Path]::GetFullPath($projectPath).TrimEnd('\','/') -eq $Root) { $process.ProcessId }
        }
    }
}
function Get-State {
    $version = [IO.File]::ReadAllText((Join-Path $Root 'ProjectSettings/ProjectVersion.txt'))
    $manifest = Get-Content -Raw -LiteralPath (Join-Path $Root 'Packages/manifest.json') | ConvertFrom-Json
    $lock = Get-Content -Raw -LiteralPath (Join-Path $Root 'Packages/packages-lock.json') | ConvertFrom-Json
    $settings = [IO.File]::ReadAllText((Join-Path $Root 'ProjectSettings/ProjectSettings.asset'))
    $input = [regex]::Match($settings,'activeInputHandler:\s*(\d+)').Groups[1].Value
    $log = Join-Path $Root 'Logs/Editor.log'
    $errors = @(); $logTime = $null
    if (Test-Path -LiteralPath $log) {
        $logTime = (Get-Item -LiteralPath $log).LastWriteTimeUtc.ToString('o')
        $errors = @(Select-String -LiteralPath $log -Pattern 'error CS\d+|Compilation failed|Scripts have compiler errors' | ForEach-Object { $_.Line })
    }
    $state = [ordered]@{
        capturedAtUtc = [DateTime]::UtcNow.ToString('o'); projectVersion = $version.Trim()
        activeInputHandler = $input
        renderConfiguration = @{
            graphics = @((Select-String -LiteralPath (Join-Path $Root 'ProjectSettings/GraphicsSettings.asset') -Pattern 'm_CustomRenderPipeline:|UniversalRenderPipeline:') | ForEach-Object { $_.Line.Trim() })
            quality = @((Select-String -LiteralPath (Join-Path $Root 'ProjectSettings/QualitySettings.asset') -Pattern 'customRenderPipeline:') | ForEach-Object { $_.Line.Trim() })
            renderer = @((Select-String -LiteralPath (Join-Path $Root 'Assets/Settings/UniversalRP.asset') -Pattern 'm_RendererType:|m_DefaultRendererIndex:|guid:') | ForEach-Object { $_.Line.Trim() })
        }
        requestedPackages = $manifest.dependencies
        resolvedPackages = $lock.dependencies; sourceCandidates = @(OwnSources | ForEach-Object { Relative $_.FullName })
        unityEditorRunning = (@(Project-UnityProcess).Count -gt 0)
        compile = @{ verification = 'Not run. Existing log pattern extraction only.'; logLastWriteUtc = $logTime; errorPatternMatches = $errors.Count }
        sourceOwnership = 'Explicit project-local candidate roots; provenance not automatically verified.'
    }
    Write-NewText (Join-Path $Report 'state.json') ((Clean ($state | ConvertTo-Json -Depth 30)).text)
    Write-NewText (Join-Path $Report 'compile-errors.txt') ((Clean ((@('Existing Editor.log diagnostic matches only; current Unity compilation not verified.','Log UTC: ' + $logTime,'Match count: ' + $errors.Count) + $errors) -join "`n")).text)
}
function Install-Layout {
    foreach ($r in @('Core','Features','Art','Audio','Tests','Tests/Editor','Tests/PlayMode')) {
        $p = Join-Path $Root ('Assets/Merchant/' + $r); Assert-NoLink $p
        [void][IO.Directory]::CreateDirectory($p)
    }
    $merchant = Join-Path $Root 'Assets/Merchant'
    $entries = @((Get-Item $merchant)) + @(Get-ChildItem -LiteralPath $merchant -Directory -Recurse) + @(Files $merchant | Where-Object { $_.Extension -ne '.meta' })
    foreach ($e in $entries) {
        Assert-NoLink $e.FullName
        $meta = $e.FullName + '.meta'
        if (!(Test-Path -LiteralPath $meta)) {
            $text = "fileFormatVersion: 2`nguid: " + [Guid]::NewGuid().ToString('N') + "`n"
            if ($e.PSIsContainer) { $text += "folderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
            elseif ($e.Extension -eq '.cs') { $text += "MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
            else { $text += "DefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
            Write-NewText $meta $text
        }
    }
    Write-NewText (Join-Path $Report 'install.txt') 'Required folders and missing Merchant metadata created. Existing files preserved.'
}
function Check-Project {
    $issues = @()
    foreach ($r in $Required) { if (!(Test-Path -LiteralPath (Join-Path $Root $r) -PathType Leaf)) { $issues += "Missing: $r" } }
    foreach ($r in @('Core','Features','Art','Audio','Tests')) { if (!(Test-Path (Join-Path $Root ('Assets/Merchant/' + $r)) -PathType Container)) { $issues += "Missing Merchant folder: $r" } }
    $v = Get-Content -Raw (Join-Path $Root 'ProjectSettings/ProjectVersion.txt')
    if ($v -notmatch 'm_EditorVersion: 6000\.6\.12f1\s') { $issues += 'Unity version differs from documented baseline.' }
    $s = Get-Content -Raw (Join-Path $Root 'ProjectSettings/ProjectSettings.asset')
    if ($s -notmatch 'activeInputHandler: 1\s') { $issues += 'Input handler differs from baseline.' }
    $p = Get-Content -Raw (Join-Path $Root 'Packages/manifest.json') | ConvertFrom-Json
    foreach ($pair in @(@('com.unity.inputsystem','1.20.1'),@('com.unity.render-pipelines.universal','17.6.0'),@('com.unity.test-framework','1.8.0'))) {
        if ($p.dependencies.($pair[0]) -ne $pair[1]) { $issues += ('Package differs: ' + $pair[0]) }
    }
    $quality = Get-Content -Raw (Join-Path $Root 'ProjectSettings/QualitySettings.asset')
    $rp = Get-Content -Raw (Join-Path $Root 'Assets/Settings/UniversalRP.asset')
    $rpGuid = [regex]::Match((Get-Content -Raw (Join-Path $Root 'Assets/Settings/UniversalRP.asset.meta')),'guid: (\w+)').Groups[1].Value
    $rendererGuid = [regex]::Match((Get-Content -Raw (Join-Path $Root 'Assets/Settings/Renderer2D.asset.meta')),'guid: (\w+)').Groups[1].Value
    $refs = [regex]::Matches($quality,'customRenderPipeline:.*guid: (\w+)')
    if (!$refs.Count -or @($refs | Where-Object { $_.Groups[1].Value -ne $rpGuid }).Count -or !$rp.Contains($rendererGuid)) { $issues += 'Quality/URP/Renderer2D connection differs.' }
    $result = @{ scope = 'Static collaboration environment checks; Unity compilation/tests NOT run.'; passed = ($issues.Count -eq 0); issues = $issues }
    Write-NewText (Join-Path $Report 'check.json') ($result | ConvertTo-Json -Depth 5)
    if ($issues.Count) { throw ($issues -join '; ') }
    Write-Output 'Static collaboration checks passed. Unity compilation/tests not run.'
}
function Make-Snapshot {
    Check-Project
    Get-State
    $paths = @($Required) + @('README.md','Tools/Collaboration.ps1','Tools/Test-Collaboration.ps1','Packages/manifest.json','Packages/packages-lock.json')
    $paths += @(Get-ChildItem -LiteralPath (Join-Path $Root 'Docs') -File -Filter '*.md' | ForEach-Object { Relative $_.FullName })
    $paths += @(Files (Join-Path $Root '.agents/skills') | Where-Object { $_.Extension -in @('.md','.ps1','.yaml') } | ForEach-Object { Relative $_.FullName })
    if (Test-Path (Join-Path $Root 'Tools/VERIFICATION.json')) { $paths += 'Tools/VERIFICATION.json' }
    if (Test-Path (Join-Path $Root 'Tools/P3_VERIFICATION.json')) { $paths += 'Tools/P3_VERIFICATION.json' }
    if (Test-Path (Join-Path $Root 'Tools/ORGANIZATION.json')) { $paths += 'Tools/ORGANIZATION.json' }
    if (Test-Path (Join-Path $Root 'Tools/ASSET_ORGANIZATION.json')) { $paths += 'Tools/ASSET_ORGANIZATION.json' }
    if (Test-Path (Join-Path $Root 'Tools/Reports/P0-VERIFY-1796924909099/verification.json')) { $paths += 'Tools/Reports/P0-VERIFY-1796924909099/verification.json' }
    $paths += @(Files (Join-Path $Root 'ProjectSettings') | Where-Object { $_.Extension -in @('.asset','.txt','.json') } | ForEach-Object { Relative $_.FullName })
    $paths += @(Files (Join-Path $Root 'Assets/Settings') | Where-Object { $_.Extension -eq '.asset' } | ForEach-Object { Relative $_.FullName })
    $paths += @(OwnSources | ForEach-Object { Relative $_.FullName })
    $paths += @(Files (Join-Path $Root 'Assets/Merchant/Data') | Where-Object { $_.Extension -in @('.csv','.json','.md') } | ForEach-Object { Relative $_.FullName })
    $paths += @(Files (Join-Path $Root 'Assets/Merchant') | Where-Object { $_.Extension -in @('.md','.meta') } | ForEach-Object { Relative $_.FullName })
    foreach ($p in @($paths)) { if (Test-Path -LiteralPath (Join-Path $Root ($p + '.meta'))) { $paths += $p + '.meta' } }
    if (Test-Path (Join-Path $Root 'Assets/Merchant.meta')) { $paths += 'Assets/Merchant.meta' }
    $paths = @($paths | Sort-Object -Unique)
    $structure = @('Project structure; external-library subtrees omitted; no binary contents included.',
        'AGENTS.md','CONTRACTS.md','PROJECT_STATE.md','NEXT_TASK.md','GAME_DESIGN.md','ROADMAP.md',
        '.agents/skills/project-handoff/SKILL.md','.agents/skills/review-external-patch/SKILL.md',
        'Tools/Collaboration.ps1','Tools/Test-Collaboration.ps1','Tools/README.md','Tools/Reports/',
        'Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/')
    $structure += @($paths | Where-Object { $_ -like 'Docs/*' -or $_ -eq 'README.md' -or $_ -like '.agents/skills/*' })
    $structure += @('Docs/Archive/PlanningInputs/','Docs/References/','Tools/Artifacts/Snapshots/','Tools/Artifacts/Screenshots/')
    $structure += @(Files (Join-Path $Root 'ProjectSettings') | ForEach-Object { Relative $_.FullName })
    function Walk-Tree([string]$Dir) {
        foreach ($e in Get-ChildItem -Force -LiteralPath $Dir | Sort-Object Name) {
            if ($e.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
            $rel = Relative $e.FullName
            if ($e.PSIsContainer) {
                $rel + '/'
                if ($rel -notmatch '^Assets/(ThirdParty|Plugins|Welcome)(/|$)') { Walk-Tree $e.FullName }
            } elseif ($e.Extension -in @('.cs','.asmdef','.unity','.prefab','.asset','.inputactions','.md')) { $rel }
        }
    }
    $structure += @(Walk-Tree (Join-Path $Root 'Assets'))
    Write-NewText (Join-Path $Report 'structure.txt') ((Clean ($structure -join "`n")).text)
    $destination = if ([IO.Path]::IsPathRooted($Output)) { [IO.Path]::GetFullPath($Output) } else { [IO.Path]::GetFullPath((Join-Path $Root $Output)) }
    Assert-NoLink $destination
    if (Test-Path -LiteralPath $destination) { throw 'Output already exists; choose a new ZIP filename.' }
    $entries = @{}
    foreach ($p in $paths) {
        $full = Join-Path $Root $p; Assert-NoLink $full
        if ((Get-Item -LiteralPath $full).Length -gt 2MB) { throw "Snapshot text exceeds 2 MiB: $p" }
        $entries[$p] = Clean ([IO.File]::ReadAllText($full))
    }
    foreach ($name in @('state.json','compile-errors.txt','structure.txt','check.json')) {
        $entries['SNAPSHOT/' + $name] = Clean ([IO.File]::ReadAllText((Join-Path $Report $name)))
    }
    $records = foreach ($name in @($entries.Keys | Sort-Object)) {
        $b = $Utf8.GetBytes($entries[$name].text)
        @{ path = $name; bytes = $b.Length; sha256 = Hash $b; redactions = $entries[$name].redactions }
    }
    $inventory = @{ formatVersion = 1; createdAtUtc = [DateTime]::UtcNow.ToString('o'); purpose = 'Review and patch authoring; incomplete Unity project, no media/scenes.'; sourceRoots = $OwnRoots; exclusions = @('Library','Temp','Caches','Logs (raw)','UserSettings','.codex','.ai-game-dev','ThirdParty','Plugins','Welcome','images','audio','binaries','scene and prefab contents','credentials'); files = @($records) }
    $entries['SNAPSHOT/manifest.json'] = @{ text = ($inventory | ConvertTo-Json -Depth 12); redactions = 0 }
    Add-Type -AssemblyName System.IO.Compression
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
    $stream = [IO.File]::Open($destination,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try {
        $zip = New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
        try {
            foreach ($name in @($entries.Keys | Sort-Object)) {
                $entry = $zip.CreateEntry($name,[IO.Compression.CompressionLevel]::Optimal)
                $out = $entry.Open(); $b = $Utf8.GetBytes($entries[$name].text)
                try { $out.Write($b,0,$b.Length) } finally { $out.Dispose() }
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    Write-NewText (Join-Path $Report 'snapshot.json') (@{ output = [IO.Path]::GetFileName($destination); entries = $entries.Count; sha256 = Hash ([IO.File]::ReadAllBytes($destination)); redactedLines = ($records | ForEach-Object { $_.redactions } | Measure-Object -Sum).Sum } | ConvertTo-Json)
    Write-Output ('Snapshot created: ' + $destination)
}
function Process-Patch {
    if (!$PatchRoot) { throw 'PatchRoot is required.' }
    if ($Apply -and @(Project-UnityProcess).Count) { throw 'Close this project in Unity Editor before patch application.' }
    $base = [IO.Path]::GetFullPath($PatchRoot).TrimEnd('\','/')
    if ($base -eq $Root -or $base.StartsWith($Root + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'PatchRoot must be outside the project.' }
    Assert-NoLink $base
    $manifestPath = Join-Path $base 'patch.json'; Assert-NoLink $manifestPath
    if ((Get-Item $manifestPath).Length -gt 1MB) { throw 'Patch manifest exceeds 1 MiB.' }
    $manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
    if ($manifest.version -ne 1 -or !$manifest.files -or @($manifest.files).Count -gt 500) { throw 'Unsupported or empty patch manifest; maximum 500 entries.' }
    $seen = @{}; $guids = @{}; $prepared = @(); $total = 0
    foreach ($meta in (Files (Join-Path $Root 'Assets') | Where-Object { $_.Extension -eq '.meta' })) {
        $m = [regex]::Match([IO.File]::ReadAllText($meta.FullName),'(?m)^guid: ([a-fA-F0-9]{32})\s*$')
        if ($m.Success) { $guids[$m.Groups[1].Value.ToLowerInvariant()] = $true }
    }
    foreach ($item in $manifest.files) {
        $rel = [string]$item.path
        if ($rel -notmatch '^Assets/Merchant/(Core|Features|Art|Audio|Tests)/[A-Za-z0-9_./-]+$' -or $rel -match '(^|/)\.{1,2}(/|$)|//|(^|/)(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])([./]|$)|[. ](/|$)') { throw 'Invalid or out-of-scope patch path.' }
        if ($seen.ContainsKey($rel)) { throw 'Duplicate patch path.' }; $seen[$rel] = $true
        $target = [IO.Path]::GetFullPath((Join-Path $Root $rel)); Assert-NoLink $target
        if (!$target.StartsWith($Root + '\',[StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $target)) { throw 'Target collision or path escape.' }
        $source = Join-Path (Join-Path $base 'files') $rel; Assert-NoLink $source
        $ext = [IO.Path]::GetExtension($rel).ToLowerInvariant()
        if ($ext -notin @('.cs','.meta','.md','.json','.asmdef','.asset','.prefab','.unity','.png','.jpg','.jpeg','.wav','.ogg')) { throw 'File type not allowed.' }
        if ((Get-Item -LiteralPath $source).Length -gt 10MB) { throw 'Patch file exceeds 10 MiB.' }
        $bytes = [IO.File]::ReadAllBytes($source); $total += $bytes.Length
        if ($total -gt 50MB) { throw 'Patch total exceeds 50 MiB.' }
        if ([string]$item.sha256 -notmatch '^[a-fA-F0-9]{64}$' -or (Hash $bytes) -ne $item.sha256) { throw 'SHA-256 mismatch.' }
        if ($ext -notin @('.png','.jpg','.jpeg','.wav','.ogg')) {
            $text = $Utf8.GetString($bytes)
            if ((Clean $text).redactions) { throw 'Sensitive pattern in patch text.' }
            if ($ext -eq '.meta') {
                $m = [regex]::Match($text,'(?m)^guid: ([a-fA-F0-9]{32})\s*$')
                if (!$m.Success -or $guids.ContainsKey($m.Groups[1].Value.ToLowerInvariant())) { throw 'Missing or duplicate metadata GUID.' }
                $guids[$m.Groups[1].Value.ToLowerInvariant()] = $true
            }
            if ($ext -eq '.cs') {
                if ($rel -like 'Assets/Merchant/Core/*' -and $text -notmatch '\bnamespace\s+Merchant\.Core\b') { throw 'Core namespace contract missing.' }
                if ($rel -like 'Assets/Merchant/Features/*' -and $text -notmatch '\bnamespace\s+Merchant\.Features\.[A-Za-z_]') { throw 'Feature namespace contract missing.' }
                if ($text -match '\bUnityEditor\b' -and $rel -notmatch '/Editor/') { throw 'UnityEditor usage must be in Editor folder.' }
            }
        }
        $prepared += @{ path = $rel; target = $target; bytes = $bytes; sha256 = Hash $bytes }
    }
    foreach ($p in $prepared) {
        if ($p.path.EndsWith('.meta')) { if (!$seen.ContainsKey($p.path.Substring(0,$p.path.Length-5))) { throw 'Orphan metadata entry.' } }
        elseif (!$seen.ContainsKey($p.path + '.meta')) { throw 'Each new file must include metadata.' }
    }
    $review = @{ dryRun = !$Apply; files = @($prepared | ForEach-Object { @{path=$_.path;sha256=$_.sha256} }); bytes = $total; scope = 'Static checks only; manual code/resource review and Unity verification required.' }
    Write-NewText (Join-Path $Report 'patch-review.json') ($review | ConvertTo-Json -Depth 8)
    if ($Apply) {
        $journal = Join-Path $Report 'applied.txt'
        New-Only $journal ([byte[]]@())
        foreach ($p in $prepared) {
            New-Only $p.target $p.bytes
            [IO.File]::AppendAllText($journal, $p.path + "`n", $Utf8)
        }
        Write-Output 'New files applied. Run Install for missing folder metadata; Unity verification still required.'
    } else { Write-Output 'Dry-run passed. No project assets changed.' }
}
Assert-NoLink $Root
Assert-NoLink $Report
[void][IO.Directory]::CreateDirectory($Report)
try {
    switch ($Mode) {
        Install { Install-Layout }
        Check { Check-Project }
        State { Get-State }
        Snapshot { Make-Snapshot }
        Patch { Process-Patch }
    }
    Write-Output ('Report: ' + (Relative $Report))
} catch {
    Write-NewText (Join-Path $Report 'failure.txt') ((Clean $_.Exception.Message).text)
    throw
}
