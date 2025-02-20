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

# Check if Python is already installed
$pythonPath = Get-Command python -ErrorAction SilentlyContinue
if ($pythonPath) {
    $currentVersion = python --version | ForEach-Object { $_.Split(" ")[1] }
    Write-Output "Python is already installed. Current version: $currentVersion"

    # Check if the installed Python is the latest
    $latestVersion = (choco info python --limit-output | Select-String -Pattern "\|" | ForEach-Object { $_.ToString().Split('|')[1] }).Trim()
    Write-Output "Latest Python version available: $latestVersion"

    if ($currentVersion -ne $latestVersion) {
        Write-Output "Upgrading Python to the latest stable version $latestVersion..."
        # Uninstall existing Python using Chocolatey (if installed via Choco)
        choco uninstall python -y

        # Install latest Python version
        choco install python --no-progress -y
    } else {
        Write-Output "Python is already at the latest stable version. Skipping upgrade."
    }
} else {
    Write-Output "Python is not installed. Proceeding with installation..."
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

certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n

cd "C:\Certbot\live\$domain\"

$localPassword = New-Guid
# Convert certificate to .pfx
openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# Function to check certificate expiration
function Get-CertExpiration {
    param([string]$certFile)

    if (Test-Path $certFile) {
        try {
            $certContent = Get-Content -Path $certFile -Raw
            $certBytes = [System.Text.Encoding]::UTF8.GetBytes($certContent)
            $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2
            $cert.Import($certBytes)
            return $cert.NotAfter
        } catch {
            Write-Error "Error importing certificate: $_"
            exit 1
        }
    } else {
        Write-Error "Certificate file not found at path: $certFile"
        return $null
    }
}

# Check if certificate exists and is near expiration
$expirationDate = Get-CertExpiration -certFile $certPath

if ($expirationDate) {
    Write-Output "Current expiration date: $expirationDate"
    $daysLeft = ($expirationDate - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Running Certbot dry-run to simulate renewal..."
        certbot renew --dry-run --quiet --no-self-upgrade
    } else {
        Write-Output "Certificate is still valid. No renewal needed."
    }
} elseif ($expirationDate -eq $null) {
    Write-Output "No existing certificate found or failed to read expiration date."
    Write-Output "Running Certbot dry-run for initial issuance..."
    certbot certonly --manual --preferred-challenges=dns --manual-auth-hook $authHookPath -d $domain --email $email --manual-cleanup-hook $cleanupHookPath --agree-tos -n --dry-run
} else {
    Write-Error "Failed to retrieve certificate expiration date."
    exit 1
}

# Skipping PFX conversion and Key Vault upload for testing
Write-Output "Dry-run complete. Skipping PFX conversion and Azure Key Vault upload for this test."