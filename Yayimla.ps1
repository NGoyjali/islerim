param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Versiya,

    [Parameter(Mandatory)]
    [string]$Yenilik
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Set-Location $PSScriptRoot

function Invoke-Git {
    git @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args[0]) alınmadı." }
}

$qovluq = Join-Path $PSScriptRoot "Hazir\$Versiya"
if (Test-Path $qovluq) { throw "$Versiya versiyası artıq var. Yeni nömrə yazın." }
if (git tag --list "v$Versiya") { throw "v$Versiya artıq yayımlanıb. Yeni nömrə yazın." }

$layihe = Join-Path $PSScriptRoot 'ToDoList.csproj'
$metn = [IO.File]::ReadAllText($layihe)
$metn = $metn -replace '<Version>[^<]*</Version>', "<Version>$Versiya</Version>"
[IO.File]::WriteAllText($layihe, $metn)

dotnet build $layihe -c Debug -v q
if ($LASTEXITCODE -ne 0) { throw 'Kodda xəta var, heç nə göndərilmədi.' }

$izah = Join-Path $env:TEMP 'islerim-yenilik.txt'
[IO.File]::WriteAllText($izah, "İşlərim $Versiya`n`n$Yenilik")
Invoke-Git add -A
Invoke-Git commit --allow-empty -F $izah
Invoke-Git tag -a "v$Versiya" -F $izah
Remove-Item $izah
Invoke-Git push --atomic origin main "v$Versiya"

$unvan = "https://github.com/NGoyjali/islerim/releases/download/v$Versiya"
Write-Host 'Kod göndərildi. GitHub proqramı yığır, bu bir neçə dəqiqə çəkir...'
$melumat = $null
for ($i = 0; $i -lt 60 -and -not $melumat; $i++) {
    Start-Sleep 15
    try { $melumat = Invoke-RestMethod "$unvan/surum.json" } catch { $melumat = $null }
}
if (-not $melumat) { throw 'GitHub vaxtında yığmadı. Səbəbi github.com/NGoyjali/islerim/actions səhifəsində baxın.' }

New-Item -ItemType Directory $qovluq | Out-Null
$zip = Join-Path $qovluq 'Islerim.zip'
Invoke-WebRequest "$unvan/Islerim.zip" -OutFile $zip -UseBasicParsing
Invoke-WebRequest "$unvan/surum.json" -OutFile (Join-Path $qovluq 'surum.json') -UseBasicParsing
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $melumat.sha256) { throw 'Endirilən fayl düz gəlmir.' }
Expand-Archive $zip $qovluq

Write-Host "Hazırdır: v$Versiya yayımlandı, nüsxəsi $qovluq qovluğundadır."
