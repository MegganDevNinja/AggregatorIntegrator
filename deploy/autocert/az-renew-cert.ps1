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
$certPath           = "C:\Certbot\live\$domain\cert.pem"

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

# Always request the existing certificate using staging to avoid rate limits
Write-Output "Requesting existing certificate or creating a new one if missing (using staging)..."
certbot certonly --staging --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n

# Verify if the certificate directory exists
$certDir = "C:\Certbot\live\$domain\"
if (-Not (Test-Path $certDir)) {
    Write-Error "Certificate directory $certDir does not exist. Certificate issuance may have failed."
    exit 1
}
cd $certDir

$localPassword = New-Guid
# Convert certificate to .pfx
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Function to check certificate expiration (Simulated for testing)
function Get-CertExpiration {
    param([string]$certFile)

    # Simulate expired certificate for testing
    Write-Host "Simulating expired certificate for testing purposes."  # Use Write-Host for logging
    $simulatedExpirationDate = (Get-Date).AddDays(-1)  # Return as DateTime object directly
    return $simulatedExpirationDate
}

# Check if certificate exists and is near expiration
$expirationDate = Get-CertExpiration -certFile $certPath
$expirationDate = $expirationDate | Select-Object -First 1  # Flatten if array

try {
    $expirationDate = [datetime]$expirationDate  # Cast to DateTime
} catch {
    Write-Error "Failed to convert expiration date to DateTime: $_"
    exit 1
}

if ($expirationDate -ne $null) {
    Write-Output "Current expiration date: $expirationDate"
    $daysLeft = ($expirationDate - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Certificate is expiring soon or already expired. Running Certbot to renew (using staging)..."
        certbot renew --staging --quiet
    } else {
        Write-Output "Certificate is still valid. No renewal needed."
    }
} else {
    Write-Error "Failed to retrieve certificate expiration date."
    exit 1
}

# Verify renewed certificate
if (Test-Path $certPath) {
    Write-Output "Renewed certificate found at $certPath. Verifying..."

    # Extract and display the new expiration date
    $certExpiry = & openssl x509 -in $certPath -noout -enddate | ForEach-Object { $_.Split('=')[1] }
    Write-Output "New certificate expiration date: $certExpiry"
} else {
    Write-Error "No certificate found at $certPath after renewal."
}

# Skipping PFX conversion and Key Vault upload for testing
Write-Output "Dry-run complete. Skipping PFX conversion and Azure Key Vault upload for this test."