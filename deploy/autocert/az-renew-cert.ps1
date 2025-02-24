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

# Navigate to Certbot directory
$certbotPath = "C:\Certbot\live\$domain\"
if (-Not (Test-Path $certbotPath)) {
    Write-Output "Certbot directory not found at $certbotPath. Exiting..."
    exit 1
}
cd $certbotPath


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
Write-Output "Checking if certificate exists..."
$certbotPath = "C:\Certbot\live\$domain"

if (-Not (Test-Path $certbotPath)) {
    Write-Output "Certbot directory not found at $certbotPath. Exiting..."
    exit 1
}

Write-Output "Certicate successfully retrieved..."

cd $certbotPath

# Convert certificate to .pfx
$localPassword = New-Guid
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

Write-Output "Getting certification expiry date..."
# Get certificate expiration date
$certExpiry = & openssl x509 -in fullchain.pem -noout -enddate | ForEach-Object { $_.Split('=')[1].Trim() }
Write-Output "Certificate expiration date: $certExpiry"

if ($certExpiry -ne $null) {
    $daysLeft = ($certExpiry - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Certificate is expiring soon or already expired. Renewing..."
        certbot renew --quiet
    } else {
        Write-Output "Certificate is still valid. No renewal needed."
        exit 0
    }
} else {
    Write-Output "Requesting a new certificate..."
    # Call the function to request certificate in production
    Request-Certificate -domain $domain -authHookPath $authHookPath -cleanupHookPath $cleanupHookPath -email $email
}

# Convert certificate to .pfx
cd $certDir
$localPassword = New-Guid
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Import certificate to KeyVault
$password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password