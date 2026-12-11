[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$Utf8 = New-Object Text.UTF8Encoding($false)
$Fixture = Join-Path ([IO.Path]::GetTempPath()) ('MerchantCollaboration-' + [Guid]::NewGuid().ToString('N'))
$Project = Join-Path $Fixture 'Project'
$Script = Join-Path $Project 'Tools/Collaboration.ps1'
[void][IO.Directory]::CreateDirectory((Split-Path $Script))
function Write-New([string]$Path,[byte[]]$Bytes) {
    [void][IO.Directory]::CreateDirectory((Split-Path $Path))
    $f = [IO.File]::Open($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
    try { $f.Write($Bytes,0,$Bytes.Length) } finally { $f.Dispose() }
}
function Digest([byte[]]$Bytes) {
    $h = [Security.Cryptography.SHA256]::Create()
    try { ([BitConverter]::ToString($h.ComputeHash($Bytes))).Replace('-','').ToLowerInvariant() } finally { $h.Dispose() }
}
Write-New $Script ([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'Collaboration.ps1')))
$results = New-Object Collections.Generic.List[object]
function Run-Case([string]$Name,[object[]]$Records,[bool]$Expected,[bool]$Apply) {
    $patch = Join-Path $Fixture $Name
    [void][IO.Directory]::CreateDirectory($patch)
    $manifest = @{version=1;files=@($Records | ForEach-Object { @{path=$_.path;sha256=$_.sha256} })}
    foreach ($r in $Records) {
        # Invalid path cases are rejected before any source lookup.
        if ($r.path -notmatch '\.\.') { Write-New (Join-Path (Join-Path $patch 'files') $r.path) $r.bytes }
    }
    Write-New (Join-Path $patch 'patch.json') ($Utf8.GetBytes(($manifest | ConvertTo-Json -Depth 8)))
    $argsList = @('-NoProfile','-ExecutionPolicy','Bypass','-File',$Script,'-Mode','Patch','-PatchRoot',$patch)
    if ($Apply) { $argsList += '-Apply' }
    $ErrorActionPreference = 'Continue'
    $output = & powershell @argsList 2>&1
    $code = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if (($code -eq 0) -ne $Expected) { throw ('Unexpected result for test: ' + $Name) }
    $results.Add(@{name=$Name;passed=$true;expectedSuccess=$Expected})
}
function Pair([string]$Path,[string]$Text,[string]$Guid) {
    $bytes = $Utf8.GetBytes($Text)
    $meta = $Utf8.GetBytes("fileFormatVersion: 2`nguid: $Guid`n")
    @(@{path=$Path;bytes=$bytes;sha256=(Digest $bytes)},@{path=($Path+'.meta');bytes=$meta;sha256=(Digest $meta)})
}
$rel = 'Assets/Merchant/Features/Probe/Probe.cs'
$guid = [Guid]::NewGuid().ToString('N')
$pair = Pair $rel 'namespace Merchant.Features.Probe { public sealed class Probe {} }' $guid
Run-Case 'ValidDryRun' $pair $true $false
if (Test-Path (Join-Path $Project $rel)) { throw 'Dry-run wrote assets.' }
Run-Case 'ValidApply' $pair $true $true
$original = Digest ([IO.File]::ReadAllBytes((Join-Path $Project $rel)))
Run-Case 'RejectOverwrite' $pair $false $true
if ((Digest ([IO.File]::ReadAllBytes((Join-Path $Project $rel)))) -ne $original) { throw 'Collision changed existing data.' }
$bad = Pair 'Assets/Merchant/Features/Other/Other.cs' 'namespace Merchant.Features.Other { public class Other {} }' ([Guid]::NewGuid().ToString('N'))
$bad[0].sha256 = '0' * 64
Run-Case 'RejectHashMismatch' $bad $false $true
$traversal = @(@{path='Assets/Merchant/Features/../../escaped.cs';bytes=$Utf8.GetBytes('x');sha256=('0'*64)})
Run-Case 'RejectTraversal' $traversal $false $true
$duplicate = Pair 'Assets/Merchant/Features/Other/Other.cs' 'namespace Merchant.Features.Other { public class Other {} }' $guid
Run-Case 'RejectDuplicateGuid' $duplicate $false $true
$sensitiveCase = Pair 'Assets/Merchant/Features/Other/Other.cs' ('namespace Merchant.Features.Other { public class Other { string ' + ('api' + 'Key') + ' = "fixture-only"; } }') ([Guid]::NewGuid().ToString('N'))
Run-Case 'RejectSensitiveText' $sensitiveCase $false $true
$orphan = Pair 'Assets/Merchant/Features/Other/Other.cs' 'namespace Merchant.Features.Other { public class Other {} }' ([Guid]::NewGuid().ToString('N'))
Run-Case 'RejectMissingMeta' @($orphan[0]) $false $true
if (Test-Path (Join-Path $Project 'Assets/Merchant/Features/Other/Other.cs')) { throw 'Rejected patch left an asset.' }
Add-Type -Path (Join-Path $PSScriptRoot '../Assets/Merchant/Core/CollaborationContracts.cs')
if (([Merchant.Core.DomainEvent]::new()).SchemaVersion -ne 1) { throw 'Core schema default differs.' }
$report = @{ tests=@($results.ToArray()); coreStandaloneCompilation='Passed; Unity compilation not run'; fixture=$Fixture; note='Isolated temporary fixture retained; no original project assets patched.' }
Write-New (Join-Path $Fixture 'verification.json') ($Utf8.GetBytes(($report | ConvertTo-Json -Depth 8)))
$report | ConvertTo-Json -Depth 8
