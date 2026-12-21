# Gera dist\NoPeeking.exe: um único arquivo, autocontido (não precisa ter o .NET instalado).
$ErrorActionPreference = 'Stop'
$dotnet = if (Get-Command dotnet -ErrorAction SilentlyContinue) { 'dotnet' } else { 'C:\Program Files\dotnet\dotnet.exe' }
$dist = Join-Path $PSScriptRoot 'dist'

& $dotnet publish (Join-Path $PSScriptRoot 'src\NoPeeking.App') -c Release -o $dist `
    -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
if ($LASTEXITCODE -ne 0) { throw 'Falha ao publicar.' }

# Remove sobras (símbolos) para deixar só o executável.
Get-ChildItem $dist -Filter *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force

$exe = Get-Item (Join-Path $dist 'NoPeeking.exe')
"Pronto: $($exe.FullName) ($([math]::Round($exe.Length / 1MB, 1)) MB)"
