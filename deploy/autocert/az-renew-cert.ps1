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

# Install dependencies
choco install openssl --no-progress

# Check if Python is already installed and working
$pythonPath = Get-Command python -ErrorAction SilentlyContinue
$pipPath = Get-Command pip -ErrorAction SilentlyContinue
if ($pythonPath -and $pipPath) {
    $currentVersion = python --version | ForEach-Object { $_.Split(" ")[1] }
    Write-Output "Python is already installed. Current version: $currentVersion"
} else {
    Write-Output "Python is not properly installed. Proceeding with installation..."
    # Install latest Python version
    choco install python --no-progress -y
}

# Verify Python installation
python --version
pip --version

# Install Certbot with error handling
try {
    pip install certbot
    Write-Output "Certbot installed successfully."
} catch {
    Write-Error "Certbot installation failed: $_"
    exit 1
}

certbot --version

# # Function to request production certificate
# function Request-Certificate {
#     param (
#         [string]$domain,
#         [string]$authHookPath,
#         [string]$cleanupHookPath,
#         [string]$email
#     )

#     Write-Output "Requesting production certificate for $domain..."
#     certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n

#     $exitCode = $LASTEXITCODE
#     if ($exitCode -eq 0) {
#         Write-Output "Certificate request successful."
#     } else {
#         Write-Error "Certificate request failed with exit code $exitCode."
#         exit 1
#     }
# }

# Check if existing certificate is valid
# $certPath = "C:\Certbot\live\$domain\fullchain.pem"

# if (Test-Path $certPath) {
#     $certExpiry = & openssl x509 -in $certPath -noout -enddate | ForEach-Object { $_.Split('=')[1].Trim() }
#     $expiryDate = Get-Date $certExpiry
#     $daysLeft = ($expiryDate - (Get-Date)).Days

#     if ($daysLeft -gt 30) {
#         Write-Output "Existing certificate is valid for $daysLeft more days. Skipping renewal."
#         exit 0
#     } else {
#         Write-Output "Certificate expiring in $daysLeft days. Proceeding with renewal."
#         certbot renew --quiet
#     }
# } else {
#     Write-Output "No local certificate found. Checking Azure Key Vault..."

    # Attempt to retrieve .pfx certificate from Azure Key Vault
    try {
        # Retrieve the certificate as a secret from Azure Key Vault
        $certSecret = Get-AzKeyVaultSecret -VaultName $keyVaultName -Name $certFileName -ErrorAction Stop
    
        if ($certSecret -eq $null) {
            throw "Certificate $certFileName not found in Key Vault $keyVaultName"
        }

        $localPassword = New-Guid

        # Decode Base64 encoded PFX content
        $certBytes = [System.Convert]::FromBase64String($certSecret.SecretValueText)
        $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2Collection
        $cert.Import($certBytes, $null, [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::Exportable)
        $protectedCertBytes = $cert.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pkcs12, $localPassword)
    
        # Define local path for saving the PFX
        $pfxPath = "C:\Certbot\live\$domain\$certFileName.pfx"
        [System.IO.File]::WriteAllBytes($pfxPath, $protectedCertBytes);
        Write-Output "Certificate successfully retrieved and stored"
    
        # Ensure the directory exists
        # $certDir = Split-Path $pfxPath
        # if (-not (Test-Path $certDir)) {
        #     New-Item -ItemType Directory -Path $certDir -Force | Out-Null
        # }
    
        # # Save the PFX file locally
        # [System.IO.File]::WriteAllBytes($pfxPath, $pfxBytes)
        # Write-Output "PFX certificate downloaded to $pfxPath"
    
        # # Optional: Verify the PFX file
        # $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2
        # $cert.Import($pfxPath, $null, [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::Exportable)
        # Write-Output "Certificate Subject: $($cert.Subject)"
        # Write-Output "Certificate Expiry: $($cert.NotAfter)"
    }
    catch {
        Write-Error "Failed to retrieve certificate: $_"
        Write-Output "No valid certificate found. Generating a new one..."
        # Uncomment to generate new cert
        # Request-Certificate -domain $domain -authHookPath $authHookPath -cleanupHookPath $cleanupHookPath -email $email
    }
    



# Ensure Certbot created the expected directory
cd "C:\Certbot\live\$domain"

# List all files in the certbot directory
Write-Output "Listing files in C:\Certbot\live\$domain..."
Get-ChildItem -Path "C:\Certbot\live\$domain" | ForEach-Object { Write-Output $_.FullName }

# Convert certificate to .pfx
# $localPassword = New-Guid
# openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# # Import certificate to KeyVault
# $password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
# Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password

# Write-Output "Certificate process completed and uploaded to Azure Key Vault."