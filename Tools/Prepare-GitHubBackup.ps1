param([string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$ProjectRoot = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
$run = Join-Path $ProjectRoot ('Tools/Backups/GitHub-' + [Guid]::NewGuid().ToString('N'))
$repository = Join-Path $run 'repository'
New-Item -ItemType Directory -Path $repository | Out-Null
$selected = New-Object 'System.Collections.Generic.List[System.IO.FileInfo]'
foreach ($root in @('Assets', 'Packages', 'ProjectSettings', 'Docs', '.agents')) {
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $ProjectRoot $root) -Recurse -File -Force) { $selected.Add($file) }
}
foreach ($file in Get-ChildItem -LiteralPath $ProjectRoot -File -Force) {
    if ($file.Extension -eq '.md' -or $file.Name -in @('.gitignore', '.gitattributes')) { $selected.Add($file) }
}
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Tools') -File) {
    if ($file.Extension -in @('.ps1', '.json', '.md')) { $selected.Add($file) }
}
$summaries = @('setup.json', 'verification.json', 'review.json', 'changes.json', 'patch.json', 'attribution.json', 'configuration-check.txt', 'scene-check.txt', 'receipt-verification.json')
foreach ($dir in Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Tools/Reports') -Directory) {
    foreach ($file in Get-ChildItem -LiteralPath $dir.FullName -File) { if ($file.Name -in $summaries) { $selected.Add($file) } }
}
$manifest = New-Object 'System.Collections.Generic.List[object]'
$excluded = New-Object 'System.Collections.Generic.List[object]'
$findings = New-Object 'System.Collections.Generic.List[object]'
$textTypes = @('.cs', '.json', '.md', '.ps1', '.yaml', '.yml', '.txt', '.asset', '.prefab', '.unity', '.meta', '.csv', '.asmdef', '.asmref', '.xml', '.config', '.ini', '.toml')
$patterns = @(
    '-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----',
    '\bgh[pousr]_[A-Za-z0-9]{30,}\b',
    '\bgithub_pat_[A-Za-z0-9_]{30,}\b',
    '\bsk-[A-Za-z0-9_-]{24,}\b',
    '\bAKIA[A-Z0-9]{16}\b',
    'https?://[^/\s:@]+:[^/\s@]+@',
    '(?im)["'']?(?:api[_-]?key|access[_-]?token|auth[_-]?token|password|client[_-]?secret)["'']?\s*[:=]\s*["''][^"''$\r\n]{12,}["'']'
)
foreach ($file in $selected | Sort-Object FullName -Unique) {
    $relative = $file.FullName.Substring($ProjectRoot.Length + 1).Replace('\', '/')
    $reason = $null
    if ($relative -match '(^|/)(\.git|Library|Temp|Logs|UserSettings|obj|node_modules|\.codex|\.ai-game-dev)(/|$)') { $reason = 'cache-or-local-state' }
    elseif ($file.Extension -in @('.zip', '.unitypackage', '.log', '.tmp', '.pem', '.pfx', '.p12', '.key')) { $reason = 'archive-or-local-secret' }
    elseif ($file.Name -match '^(\.env($|\.)|credentials\.json$|secrets\.json$|auth\.json$|shop\.json$|savegame.*\.json$|playerdata.*\.json$)') { $reason = 'credential-or-user-save' }
    if ($reason) { $excluded.Add([ordered]@{path=$relative;reason=$reason});continue }
    if ($file.Length -gt 90MB) { throw ('Oversize file: ' + $relative) }
    if ($file.Extension -in $textTypes -and $file.Length -lt 4MB) {
        $content = [IO.File]::ReadAllText($file.FullName)
        foreach ($pattern in $patterns) {
            if ([regex]::IsMatch($content, $pattern)) { $findings.Add([ordered]@{path=$relative;rule=$pattern}) }
        }
    }
    $destination = Join-Path $repository $relative
    New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $destination
    $hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    $manifest.Add([ordered]@{path=$relative;bytes=$file.Length;sha256=$hash})
}
if ($findings.Count) {
    $findings | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $run 'review-required.json') -Encoding UTF8
    throw ('Review required; nothing committed or pushed. Report: ' + $run)
}
[ordered]@{version=1;date='2026-12-11 KST';purpose='pre-content-specification backup';files=$manifest;excluded=$excluded} |
    ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $repository 'BACKUP_MANIFEST.json') -Encoding UTF8
@'
# Pre-specification Unity backup

This commit preserves the current Assets, Packages, ProjectSettings, Markdown documentation, project skills and tools. It includes imported audio/art packs and dependency files already in Assets, with their existing license files and GUIDs.

Library, Temp, logs, UserSettings, credentials, user saves, local connector configuration, prior ZIPs, Tools/Backups, Tools/Reviews and raw report backups are excluded. Validation summaries are included. BACKUP_MANIFEST.json records captured source bytes and SHA-256 hashes.

Restore the project with Unity 6000.6.12f1. Unity recreates Library and resolves packages. Local MCP credentials must be configured separately. Existing code, settings and resources were captured; gameplay correctness and third-party provenance are not newly certified by this backup.

The original .gitignore is preserved. Documentation, skills and tool paths were explicitly staged for this one-time backup despite its root ignore rules. Review tracking rules before normal ongoing Git development.
'@ | Set-Content -LiteralPath (Join-Path $repository 'BACKUP_CONTENTS.md') -Encoding UTF8
$stage = @($manifest | ForEach-Object { ':(literal)' + $_.path }) + @(':(literal)BACKUP_MANIFEST.json', ':(literal)BACKUP_CONTENTS.md')
[IO.File]::WriteAllText((Join-Path $run 'stage-paths.txt'), ($stage -join [char]0) + [char]0, [Text.UTF8Encoding]::new($false))
[ordered]@{run=$run;repository=$repository;files=$manifest.Count;bytes=($manifest | ForEach-Object { $_.bytes } | Measure-Object -Sum).Sum;excluded=$excluded.Count;secretPatternFindings=0} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'collection.json') -Encoding UTF8
Get-Content -LiteralPath (Join-Path $run 'collection.json') -Raw
