param ($environment)

# Change these variables based on your domain info
$domain             = "${environment}.bkzadeliver.online"
$certFileName       = "${environment}bkzadeliveronline"
$email              = "rihan@haefelesoftware.com"
$keyVaultName       = "kv-aggint-${environment}"
$authHookPath       = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\az-auth.ps1"
$cleanupHookPath    = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\cleanup.ps1"
$env:AZ_DNS_RG_NAME = "aggint-infra"
$env:TXT_NAME       = "_acme-challenge"

# Install OpenSSL
choco install openssl --no-progress

# Install certbot
Invoke-WebRequest -Uri https://dl.eff.org/certbot-beta-installer-win32.exe -OutFile "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\certbot-beta-installer-win32.exe"

cd $($env:SYSTEM_DEFAULTWORKINGDIRECTORY)

Start-Process -Wait -FilePath ".\certbot-beta-installer-win32.exe" -ArgumentList "/S" -PassThru

cd "C:\Program Files (x86)\Certbot\bin"

# Function to get certificate expiration date
function Get-CertExpiration {
    param([string]$certFile)

    if (Test-Path $certFile) {
        $certExpiry = & openssl x509 -in $certFile -noout -enddate | ForEach-Object { $_.Split('=')[1].Trim() }
        Write-Output "Certificate expiration date: $certExpiry"
        return [datetime]$certExpiry
    } else {
        Write-Output "No existing certificate found at $certFile."
        return $null
    }
}

# Check if certificate exists and get expiration
$certDir = "C:\Certbot\live\$domain"
$certFile = "$certDir\fullchain.pem"
$expirationDate = Get-CertExpiration -certFile $certFile

if ($expirationDate -ne $null) {
    $daysLeft = ($expirationDate - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Certificate is expiring soon or already expired. Renewing..."
        .\certbot.exe renew --manual-auth-hook $authHookPath --manual-cleanup-hook $cleanupHookPath --agree-tos -n
    } else {
        Write-Output "Certificate is still valid. No renewal needed."
    }
} else {
    Write-Output "Requesting a new certificate..."
    .\certbot.exe certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n
}

# Convert certificate to .pfx
cd $certDir
$localPassword = New-Guid
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Import certificate to KeyVault
$password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password