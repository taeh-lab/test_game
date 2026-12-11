[CmdletBinding()]
param(
    [ValidateSet('List','Call')][string]$Mode = 'List',
    [string]$ToolName,
    [string]$InputFile,
    [switch]$AllowMutation,
    [ValidateRange(1,60)][int]$TimeoutSeconds = 15
)
$ErrorActionPreference = 'Stop'
$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
if (!(Test-Path (Join-Path $Root 'ProjectSettings/ProjectVersion.txt'))) { throw 'Unity project root not found.' }
$configText = [IO.File]::ReadAllText((Join-Path $Root '.codex/config.toml'))
$section = [regex]::Match($configText,'(?ms)^\[mcp_servers\.ai-game-developer\]\s*(.*?)(?=^\[|\z)').Groups[1].Value
$url = [regex]::Match($section,'(?m)^url\s*=\s*"([^"]+)"').Groups[1].Value
$routeHost = [regex]::Match($section,'http_headers\s*=\s*\{\s*host\s*=\s*"([^"]+)"').Groups[1].Value
if (!$url) { throw 'Expected local ai-game-developer URL missing. Inspect connection configuration without printing secrets.' }
$uri = [Uri]$url
if (!$uri.IsLoopback -or $uri.Scheme -notin @('http','https')) { throw 'Only the configured loopback MCP endpoint is supported.' }
$projectConfig = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $Root 'UserSettings/AI-Game-Developer-Config.json') | ConvertFrom-Json
if ($projectConfig.connectionMode -ne 'Custom') { throw 'This helper supports the existing Custom local connection only.' }
$headers = @{ Accept = 'application/json, text/event-stream' }
if ($routeHost) { $headers['Host'] = $routeHost }
if ($projectConfig.authOption -eq 'token') {
    if (!$projectConfig.token) { throw 'Configured authentication is missing. Do not print credentials.' }
    $headers['Authorization'] = 'Bearer ' + $projectConfig.token
} elseif ($projectConfig.authOption -ne 'none') { throw 'Unsupported local authentication mode.' }
if ($Mode -eq 'Call') {
    if (!$ToolName) { throw 'ToolName is required for Call.' }
    if ($ToolName -notin @('rql-schema','rql-query','unity-tool-list','package-list') -and !$AllowMutation) {
        throw 'Non-read-only tools require reviewed scope and AllowMutation.'
    }
    $arguments = @{}
    if ($InputFile) {
        if ((Get-Item -LiteralPath $InputFile).Length -gt 1MB) { throw 'Input exceeds 1 MiB.' }
        $arguments = Get-Content -Raw -Encoding UTF8 -LiteralPath $InputFile | ConvertFrom-Json
        if ($null -eq $arguments -or $arguments -is [Array] -or $arguments -is [string] -or $arguments -is [ValueType]) { throw 'Tool input must be a JSON object.' }
    }
}
function Send-Rpc([string]$Method, $RpcParams, [int]$Id = 0) {
    $body = @{ jsonrpc = '2.0'; method = $Method; params = $RpcParams }
    if ($Id) { $body.id = $Id }
    $payload = $body | ConvertTo-Json -Depth 40 -Compress
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri $url -Method Post -ContentType 'application/json' -Headers $headers -Body ([Text.Encoding]::UTF8.GetBytes($payload)) -TimeoutSec $TimeoutSeconds -MaximumRedirection 0
    } catch {
        $status = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 'unreachable/timeout' }
        throw ('Local MCP request failed: ' + $status + '. Credentials and endpoint omitted.')
    }
    if ($response.Headers['Mcp-Session-Id']) { $headers['Mcp-Session-Id'] = $response.Headers['Mcp-Session-Id'] }
    if (!$Id) { return }
    $content = [string]$response.Content
    if ($content.TrimStart().StartsWith('{')) { $answer = $content | ConvertFrom-Json }
    else {
        $answer = $null
        foreach ($line in ($content -split '\r?\n')) {
            if ($line.StartsWith('data: ')) {
                $candidate = $line.Substring(6) | ConvertFrom-Json
                if ($candidate.id -eq $Id) { $answer = $candidate }
            }
        }
    }
    if (!$answer -or $answer.id -ne $Id) { throw 'MCP response was not a matching JSON-RPC message.' }
    if ($answer.error) { throw ('MCP returned JSON-RPC error code ' + $answer.error.code + '. Inspect server state without exposing credentials.') }
    return $answer.result
}
$hello = Send-Rpc 'initialize' @{protocolVersion='2024-11-05';capabilities=@{};clientInfo=@{name='merchant-unity-workflow';version='1.0'}} 1
$headers['MCP-Protocol-Version'] = $hello.protocolVersion
Send-Rpc 'notifications/initialized' @{}
if ($Mode -eq 'List') { $result = Send-Rpc 'tools/list' @{} 2 }
else {
    $result = Send-Rpc 'tools/call' @{name=$ToolName;arguments=$arguments} 2
}
$result | ConvertTo-Json -Depth 50
if ($result.isError) { exit 1 }
