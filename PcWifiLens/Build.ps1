$ErrorActionPreference = 'Stop'
$sourceFile = Join-Path $PSScriptRoot 'WiFiLens.cs'
$binaryFile = Join-Path $PSScriptRoot 'WiFiLens.exe'
if (Test-Path -LiteralPath $binaryFile) { throw 'WiFiLens.exe already exists. Preserve it or remove that specific file before rebuilding.' }
Add-Type -Path $sourceFile -OutputAssembly $binaryFile -OutputType WindowsApplication -ReferencedAssemblies 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll'
Write-Host ('Built: ' + $binaryFile)
