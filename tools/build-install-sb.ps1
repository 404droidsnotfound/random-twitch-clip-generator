# Regenerates install.sb from streamer-bot/clip-rotator.cs.
#
# Streamer.bot's .sb import format is: base64( "SBAE" + gzip( export JSON ) ).
# Schema copied from SoClip's builder (itself taken from a real Streamer.bot
# 1.0.4 export). This action has NO triggers and NO commands: the overlay
# calls it by name over the WebSocket server when its OBS scene goes live.
#
# Usage:  powershell -File tools\build-install-sb.ps1 [-Version 1.0.0]

param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

# --- embed the C# source (CRLF, UTF-8, base64) ---
$code = [IO.File]::ReadAllText("$root\streamer-bot\clip-rotator.cs")
$code = ($code -replace "`r`n", "`n") -replace "`n", "`r`n"
$byteCode = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($code))

# Stable ids: re-importing a newer install.sb refers to the same objects.
$actionId    = "b6d0e3f2-8a41-4c7e-9f15-2e7a4c9d1b38"
$subActionId = "e91c5a07-3d6b-4f28-a4e0-7b2c8f5d6a19"

$export = [ordered]@{
    meta = [ordered]@{
        name           = "install.sb"
        author         = "404DroidsNotFound"
        version        = $Version
        description    = "Clip Rotator - self-running clip playlist for your Starting Soon scene"
        autoRunAction  = $null
        minimumVersion = $null
    }
    data = [ordered]@{
        actions = @(
            [ordered]@{
                id                 = $actionId
                queue              = "00000000-0000-0000-0000-000000000000"
                enabled            = $true
                excludeFromHistory = $false
                excludeFromPending = $false
                name               = "Clip Rotator - Load Clips"   # overlay.html calls this exact name
                group              = "Clip Rotator"
                alwaysRun          = $false
                randomAction       = $false
                concurrent         = $false
                triggers           = @()
                subActions         = @(
                    [ordered]@{
                        name                 = ""
                        description          = ""
                        references           = @(
                            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
                            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
                            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll",
                            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Net.Http.dll",
                            ".\Newtonsoft.Json.dll"
                        )
                        byteCode             = $byteCode
                        precompile           = $false
                        delayStart           = $false
                        saveResultToVariable = $false
                        saveToVariable       = ""
                        id                   = $subActionId
                        weight               = 0.0
                        type                 = 99999  # Execute C# Code
                        parentId             = ""
                        enabled              = $true
                        index                = 0
                    }
                )
                collapsedGroups    = @()
            }
        )
        queues           = @()
        commands         = @()
        websocketServers = @()
        websocketClients = @()
        timers           = @()
    }
    version        = 23
    exportedFrom   = "1.0.4"
    minimumVersion = "1.0.0-alpha.1"
}

$json = $export | ConvertTo-Json -Depth 12 -Compress

# --- wrap: "SBAE" + gzip, then base64 ---
$jsonBytes = [Text.Encoding]::UTF8.GetBytes($json)
$ms = New-Object IO.MemoryStream
$gz = New-Object IO.Compression.GzipStream($ms, [IO.Compression.CompressionMode]::Compress)
$gz.Write($jsonBytes, 0, $jsonBytes.Length)
$gz.Close()
$payload = [byte[]]([Text.Encoding]::ASCII.GetBytes("SBAE") + $ms.ToArray())

$out = Join-Path $root "install.sb"
[IO.File]::WriteAllText($out, [Convert]::ToBase64String($payload))
Write-Host "Wrote $out (v$Version, $((Get-Item $out).Length) chars)" -ForegroundColor Green
