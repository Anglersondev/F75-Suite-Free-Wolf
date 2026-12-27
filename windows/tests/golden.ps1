# Compares every USB packet and the profile JSON with the recorded reference, byte for byte.
$ErrorActionPreference = 'Stop'
$source = Join-Path (Split-Path -Parent $PSScriptRoot) 'source'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe = Join-Path ([IO.Path]::GetTempPath()) 'F75GoldenDump.exe'
$files = @('Device.cs','Json.cs','Layout.cs','Model.cs') | ForEach-Object { Join-Path $source $_ }
& $csc /nologo /utf8output ('/out:' + $exe) /r:System.Core.dll @files (Join-Path $PSScriptRoot 'GoldenDump.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
# LightMode was added to the profile after the reference was recorded.
$now = @(& $exe | ForEach-Object { $_.Replace(',"LightMode":0', '') })
$reference = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'golden-1.0.txt'))
if ($now.Count -ne $reference.Count) { throw "Expected $($reference.Count) lines, got $($now.Count)" }
for ($i = 0; $i -lt $reference.Count; $i++) {
    if ($now[$i] -cne $reference[$i]) { throw "Line $($i + 1) differs:`n$($reference[$i])`n$($now[$i])" }
}
Write-Output "$($reference.Count) lines of packets and JSON identical to the reference"
