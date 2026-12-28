param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Versiya,

    [Parameter(Mandatory)]
    [string]$Qovluq
)

$ErrorActionPreference = 'Stop'
$layihe = Join-Path $PSScriptRoot 'ToDoList.csproj'
$exe = Join-Path $Qovluq 'Islerim.exe'
$zip = Join-Path $Qovluq 'Islerim.zip'

dotnet publish $layihe -c Release -o $Qovluq -p:Version=$Versiya -v q
if ($LASTEXITCODE -ne 0) { throw 'Yığmaq alınmadı.' }

Compress-Archive -Path $exe -DestinationPath $zip -Force

$melumat = [ordered]@{
    version = $Versiya
    size    = (Get-Item $zip).Length
    sha256  = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
} | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $Qovluq 'surum.json'), $melumat)
