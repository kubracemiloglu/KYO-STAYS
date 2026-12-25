# Windows PowerShell 5.1+ veya PowerShell 7. SDK ve MongoDB hizmeti kullanıcı tarafından sağlanır.
# Proje kökünden çalıştırma: ./tools/Initialize-Local.ps1
# Gizli değerler için Visual Studio User Secrets veya ortam değişkenleri kullanın.
# Bu betik veritabanına bağlanmaz, kullanıcı oluşturmaz ve demo verisi eklemez.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK gerekli.' }
    if (-not (dotnet --list-runtimes | Select-String '^Microsoft.AspNetCore.App 9\.')) {
        throw 'Projenin mevcut sürümü ASP.NET Core 9 çalışma zamanı gerektirir.'
    }
    $template = 'Stayholm/appsettings.Example.json'
    $destination = 'Stayholm/appsettings.json'
    if (-not (Test-Path -LiteralPath $destination)) {
        $data = Get-Content -Raw -LiteralPath $template | ConvertFrom-Json
        if ($data.Hana.ApiKey -or $data.Hana.FreeProjectConfirmed -or $data.Smtp.Enabled -or
            $data.Smtp.Password -or $data.Smtp.User -or $data.Smtp.Host -or $data.Smtp.From -or
            $data.DatabaseSettingsKey.ConnectionString -ne 'mongodb://localhost:27017' -or
            $data.DatabaseSettingsKey.DatabaseName -ne 'AirbnbDb') { throw 'Örnek ayarları kontrol edin.' }
        [IO.File]::Copy((Resolve-Path $template).Path, (Join-Path $PWD.Path $destination), $false)
    }
    dotnet restore Stayholm.sln --configfile tools/NuGet.Config -p:NuGetAuditMode=all
    if ($LASTEXITCODE -ne 0) { throw 'Paket yüklemesi başarısız.' }
    dotnet build Stayholm.sln --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız.' }
    Write-Host 'Yerel MongoDB ve AirbnbDb ayarlarını kontrol ettikten sonra çalıştırın.'
    Write-Host 'dotnet run --project Stayholm --launch-profile http --no-build'
    Write-Host 'İsteğe bağlı demo verileri için dotnet run --project Stayholm --no-build -- --seed-kyoto'
    Write-Host 'İlk yönetici için ./tools/Bootstrap-Admin.ps1'
    Write-Host 'PDF üretimi Windows üzerinde Google Chrome gerektirir.'
} finally { Pop-Location }
