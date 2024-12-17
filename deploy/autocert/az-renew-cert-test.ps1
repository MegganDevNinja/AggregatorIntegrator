param ($environment)

# Variables
$domain             = "${environment}.bkzadeliver.online"
$certFileName       = "${environment}bkzadeliveronline"
$email              = "rihan@haefelesoftware.com"
$keyVaultName       = "kv-aggint-${environment}"
$authHookPath       = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\az-auth.ps1"
$cleanupHookPath    = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\cleanup.ps1"
$env:AZ_DNS_RG_NAME = "aggint-infra"
$env:TXT_NAME       = "_acme-challenge"

# 1. Install WSL and Ubuntu if not installed
if (-not (wsl --list | Select-String -Pattern "Ubuntu")) {
    Write-Output "Installing WSL and Ubuntu..."
    wsl --install
    Write-Output "Please restart your machine and rerun the script."
    exit 1
}

# 2. Ensure Certbot is installed in WSL
Write-Output "Installing Certbot in WSL..."
wsl bash -c "sudo apt update && sudo apt install -y certbot openssl"

# 3. Generate SSL Certificate using Certbot
Write-Output "Requesting SSL Certificate..."
wsl sudo certbot certonly --manual --preferred-challenges dns --manual-auth-hook $authHookPath --manual-cleanup-hook $cleanupHookPath -d $domain --email $email --agree-tos --manual --no-eff-email --non-interactive

# 4. Convert Certificate to .pfx
Write-Output "Converting certificate to .pfx..."
$certPath = "/etc/letsencrypt/live/$domain"
$localPassword = New-Guid
$certbotOutputPath = "$($env:TEMP)\certs"

# Create temp local directory
if (-Not (Test-Path -Path $certbotOutputPath)) { New-Item -Path $certbotOutputPath -ItemType Directory }

# Copy certificates from WSL
wsl cp $certPath/privkey.pem /mnt/c/temp/certs/privkey.pem
wsl cp $certPath/fullchain.pem /mnt/c/temp/certs/fullchain.pem

# Convert certificates
& "C:\Program Files\OpenSSL\bin\openssl.exe" pkcs12 -export `
    -inkey "$certbotOutputPath\privkey.pem" `
    -in "$certbotOutputPath\fullchain.pem" `
    -out "$certbotOutputPath\$certFileName.pfx" `
    -passout pass:$localPassword

# 5. Import Certificate into Azure Key Vault
Write-Output "Uploading certificate to Azure Key Vault..."
$password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certbotOutputPath\$certFileName.pfx" -Password $password

Write-Output "Certificate uploaded successfully."
