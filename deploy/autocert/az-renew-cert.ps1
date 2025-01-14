param ($environment)
#
# az-create-cert.ps1
#
# Description: This script installs certbot, runs the renewal/creation command, converts the certificate to .pfx, then uploads to a key vault.
# 
# Authors:
# - Nicholas Briglio
# - Jack Wen

# Change these variables based on your domain info
$domain             = "${environment}.bkzadeliver.online"
$certFileName       = "${environment}bkzadeliveronline"
$email              = "rihan@haefelesoftware.com"
$keyVaultName       = "kv-aggint-${environment}"
$authHookPath       = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\az-auth.ps1"
$cleanupHookPath    = "$($env:SYSTEM_DEFAULTWORKINGDIRECTORY)\deploy\autocert\cleanup.ps1"
$env:AZ_DNS_RG_NAME = "aggint-infra"
$env:TXT_NAME       = "_acme-challenge"

# install openssl
choco install openssl --no-progress

choco install python

pip install certbot

certbot --version

# Install certbot
#Invoke-WebRequest -Uri https://dl.eff.org/certbot-beta-installer-win32.exe 

#cd $($env:SYSTEM_DEFAULTWORKINGDIRECTORY)

# /D not working
#Start-Process -Wait -FilePath ".\certbot-beta-installer-win32.exe" -ArgumentList "/S" -PassThru

#cd "C:\Program Files (x86)\Certbot\bin"

# Request a new certificate
#.\certbot.exe certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n
certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n

cd "C:\Certbot\live\$domain\"

$localPassword = New-Guid
# Convert certificate to .pfx
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Import certificate to KeyVault
$password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password