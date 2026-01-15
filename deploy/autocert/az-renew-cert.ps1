param ($environment)

# Change these variables based on your domain info
$domain             = "${environment}.bkzadeliver.online"
$certFileName       = "${environment}bkzadeliveronline"
$email              = "BurgerKing@ilink-systems.com"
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

# Get the certificate from Azure Key Vault
try {

Write-Output "Attempting to retrieve certificate..."
$cert = Get-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName
Write-Output $cert

# Display certificate properties
Write-Output "Certificate Name: $($cert.Name)"
Write-Output "Certificate Expiry: $($cert.Certificate.NotAfter)"

# Assume you have the expiry date from the certificate
$certExpiry = Get-Date $cert.Certificate.NotAfter  # Replace with dynamic expiry from Azure
$currentDate = Get-Date

# Calculate days left
$daysLeft = ($certExpiry - $currentDate).Days

# Output result
Write-Output "Days Until Expiry: $daysLeft"

    # Check if expiry is within 30 days
    if ($daysLeft -le 30) {
        Write-Output "Certificate expires in $daysLeft days. Renewing certificate..."
        # Request a new certificate
        $certbotResult = certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n 
        
        if ($LASTEXITCODE -ne 0) {
            Write-Error "Certbot failed to renew certificate. Exit code: $LASTEXITCODE"
            exit 1
        }
        Write-Output "Certificate successfully renewed."
    } else {
        Write-Output "Certificate is valid for another $daysLeft days. No need to renew."
        exit 0
    }
}
catch {
    Write-Error "Failed to retrieve certificate from Key Vault: $_"
    Write-Output "Requesting new certificate for $domain"
    # Request a new certificate
    $certbotResult = certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Certbot failed to create certificate. Exit code: $LASTEXITCODE"
        exit 1
    }
    Write-Output "Certificate successfully created."
}
    

# Ensure Certbot created the expected directory
if (-not (Test-Path "C:\Certbot\live\$domain")) {
    Write-Error "Certificate directory 'C:\Certbot\live\$domain' does not exist. Certificate creation may have failed."
    exit 1
}

cd "C:\Certbot\live\$domain"

# List all files in the certbot directory
Write-Output "Listing files in C:\Certbot\live\$domain..."
Get-ChildItem -Path "C:\Certbot\live\$domain" | ForEach-Object { Write-Output $_.FullName }

# Convert certificate to .pfx
$localPassword = New-Guid
openssl pkcs12 -export -out "$($cert.Name).pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Import certificate to KeyVault
$password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password

Write-Output "Certificate process completed and uploaded to Azure Key Vault: $keyVaultName"