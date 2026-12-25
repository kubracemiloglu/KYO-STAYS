$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$oldEmail=$env:KYO_BOOTSTRAP_EMAIL
$oldPassword=$env:KYO_BOOTSTRAP_PASSWORD
Push-Location -LiteralPath $root
try {
    dotnet restore tools/Stayholm.Diagnostics/Stayholm.Diagnostics.csproj --configfile tools/NuGet.Config -v quiet
    if($LASTEXITCODE -ne 0){throw 'Tanılama aracı bağımlılıkları yüklenemedi.'}
    $env:KYO_BOOTSTRAP_EMAIL=Read-Host 'İlk KYO STAYS yönetici e-postası'
    $secret=Read-Host 'Parola (en az 12 karakter)' -AsSecureString
    $env:KYO_BOOTSTRAP_PASSWORD=[System.Net.NetworkCredential]::new('', $secret).Password
    dotnet run --no-restore --project tools/Stayholm.Diagnostics/Stayholm.Diagnostics.csproj -- --bootstrap-admin
    if($LASTEXITCODE -ne 0){throw 'Yönetici oluşturulamadı. Tanılama çıktısını kontrol edin.'}
} finally {
    $env:KYO_BOOTSTRAP_EMAIL=$oldEmail
    $env:KYO_BOOTSTRAP_PASSWORD=$oldPassword
    if($null -ne $secret){$secret.Dispose()}
    Pop-Location
}
