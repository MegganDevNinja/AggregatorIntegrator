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

# Function to request production certificate
function Request-Certificate {
    param (
        [string]$domain,
        [string]$authHookPath,
        [string]$cleanupHookPath,
        [string]$email
    )

    Write-Output "Requesting production certificate for $domain..."
    certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n

    $exitCode = $LASTEXITCODE
    if ($exitCode -eq 0) {
        Write-Output "Certificate request successful."
    } else {
        Write-Error "Certificate request failed with exit code $exitCode."
        exit 1
    }
}

# Check if certificate exists and get expiration
Write-Output "Checking if certificate exists..."
$certbotPath = "C:\Certbot\live\$domain"

if (-Not (Test-Path $certbotPath)) {
    Write-Output "Certbot directory not found at $certbotPath."
    New-Item -ItemType Directory -Path $certbotPath -Force | Out-Null
    Write-Output "Created directory $certbotPath"

    Write-Output "Retrieving certificate from Azure Key Vault..."

    $certSecret = Get-AzKeyVaultSecret -VaultName $keyVaultName -Name $certFileName
    $certBytes = [Convert]::FromBase64String($certSecret.SecretValueText)
    [System.IO.File]::WriteAllBytes("$certbotPath\$certFileName.pfx", $certBytes)

    Write-Output "Certificate downloaded to $certbotPath"
}

cd $certbotPath

# Assuming you're already in $certbotPath and have the .pfx file

# Variables
$pfxPath = "$certbotPath\$certFileName.pfx"
$localPassword = New-Guid

# Extract fullchain.pem (certificate) and privkey.pem (private key) from the .pfx
Write-Output "Extracting fullchain.pem and privkey.pem from $pfxPath..."

# Extract the certificate
openssl pkcs12 -in "C:\Certbot\live\$domain\$certFileName.pfx" -clcerts -nokeys -out fullchain.pem -passin pass:$localPassword

# Extract the private key
openssl pkcs12 -in "C:\Certbot\live\$domain\$certFileName.pfx" -nocerts -nodes -out privkey.pem -passin pass:$localPassword

# Validate extraction
if (Test-Path "$certbotPath\fullchain.pem" -and Test-Path "$certbotPath\privkey.pem") {
    Write-Output "Successfully extracted fullchain.pem and privkey.pem"
} else {
    Write-Error "Failed to extract fullchain.pem and privkey.pem"
}

# List all files in the certbot directory
Write-Output "Listing files in $certbotPath..."
Get-ChildItem -Path $certbotPath | ForEach-Object { Write-Output $_.FullName }

$localPassword = New-Guid

# Convert certificate to .pfx
$exportedPfx = "$certFileName.pfx"
openssl pkcs12 -export -out $exportedPfx -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

Write-Output "Getting certificate expiry date..."
# Get certificate expiration date
$certExpiryRaw = & openssl x509 -in fullchain.pem -noout -enddate | ForEach-Object { $_.Split('=')[1].Trim() }
$certExpiry = Get-Date $certExpiryRaw

Write-Output "Certificate expiration date: $certExpiry"

if ($certExpiry -ne $null) {
    $daysLeft = ($certExpiry - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Certificate is expiring soon or already expired. Renewing..."
        certbot renew --quiet

        # After renewal, convert to .pfx again
        openssl pkcs12 -export -out $exportedPfx -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

        # Upload the renewed certificate to Azure Key Vault
        $securePassword = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
        Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath $exportedPfx -Password $securePassword

        Write-Output "Renewed certificate uploaded to Azure Key Vault: $keyVaultName"

    } else {
        Write-Output "Certificate is still valid. No renewal needed."
        exit 0
    }
} else {
    Write-Output "Requesting a new certificate..."
    # Call the function to request certificate in production
    Request-Certificate -domain $domain -authHookPath $authHookPath -cleanupHookPath $cleanupHookPath -email $email
    
    cd $certbotPath
    
    # After requesting new cert, upload it to Azure Key Vault
    openssl pkcs12 -export -out $exportedPfx -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword
    $securePassword = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
    Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath $exportedPfx -Password $securePassword

    Write-Output "New certificate uploaded to Azure Key Vault: $keyVaultName"
}

Write-Output "Script execution complete."