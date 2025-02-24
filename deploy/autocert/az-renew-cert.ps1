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

function Get-CertExpiration {
    param([string]$certFile)

    # Navigate to the directory containing the certificate
    cd "C:\Certbot\live\$domain"

    $localPassword = New-Guid
    # Convert certificate to .pfx
    openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

    $exportedCertPath = "$certFileName.pfx"

    if (Test-Path $exportedCertPath) {
        # Use OpenSSL to get the expiration date from the exported certificate
        $certExpiryRaw = & openssl pkcs12 -in $exportedCertPath -nokeys -passin pass:$localPassword | openssl x509 -noout -enddate | ForEach-Object { $_.Split('=')[1].Trim() }
        
        if ($certExpiryRaw) {
            $certExpiry = [datetime]::ParseExact($certExpiryRaw, "MMM d HH:mm:ss yyyy GMT", [System.Globalization.CultureInfo]::InvariantCulture)
            Write-Output "Exported certificate expiration date: $certExpiry"
            return $certExpiry
        } else {
            Write-Error "Failed to extract expiration date from exported certificate."
            return $null
        }
    } else {
        Write-Error "Exported certificate file not found at path: $exportedCertPath"
        return $null
    }
}

# Check if certificate exists and is near expiration
$expirationDate = Get-CertExpiration -certFile $certPath

if ($expirationDate -ne $null) {
    Write-Output "Current expiration date: $expirationDate"
    $daysLeft = ($expirationDate - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -le 30) {
        Write-Output "Certificate is expiring soon or already expired. Running Certbot to renew..."
        certbot renew --quiet
    } else {
        Write-Output "Certificate is still valid. No renewal needed. Exiting..."
        exit 0
    }
} else {
    Write-Output "No valid certificate found. Requesting a new certificate..."
    Request-Certificate -domain $domain -authHookPath $authHookPath -cleanupHookPath $cleanupHookPath -email $email
}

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

# Verify renewed certificate
if (Test-Path $certPath) {
    Write-Output "Renewed certificate found at $certPath. Verifying..."

    # Extract and display the new expiration date
    $certExpiry = & openssl x509 -in $certPath -noout -enddate | ForEach-Object { $_.Split('=')[1] }
    Write-Output "New certificate expiration date: $certExpiry"
} else {
    Write-Error "No certificate found at $certPath after renewal."
    exit 1
}

# Upload the certificate to Azure Key Vault
$securePassword = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $securePassword

Write-Output "Certificate uploaded to Azure Key Vault: $keyVaultName"

Write-Output "Script execution complete."