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

# Download existing certificate from Azure Key Vault
$certDownloadPath = "C:\Certbot\live\$domain"
New-Item -ItemType Directory -Force -Path $certDownloadPath

try {
    $certSecret = Get-AzKeyVaultSecret -VaultName $keyVaultName -Name $certFileName
    $certBytes = [System.Convert]::FromBase64String($certSecret.SecretValueText)
    [System.IO.File]::WriteAllBytes("$certDownloadPath\cert.pem", $certBytes)
    Write-Output "Downloaded existing certificate to $certDownloadPath\cert.pem"
} catch {
    Write-Output "No existing certificate found in Azure Key Vault. Proceeding without local certificate."
}

# Function to check certificate expiration
function Get-CertExpiration {
    param([string]$certFile)

    if (Test-Path $certFile) {
        try {
            $certContent = Get-Content -Path $certFile -Raw
            $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2
            $cert.Import([System.Text.Encoding]::UTF8.GetBytes($certContent))
            return $cert.NotAfter
        } catch {
            Write-Error "Failed to import certificate from $certFile: $_"
            return $null
        }
    } else {
        Write-Output "No existing certificate found at $certFile."
        return $null
    }
}

# Check if certificate exists and is near expiration
$expirationDate = Get-CertExpiration -certFile $certPath

if ($expirationDate -ne $null) {
    Write-Output "Current expiration date: $expirationDate"
    $daysLeft = ($expirationDate - (Get-Date)).Days
    Write-Output "Certificate for $domain expires in $daysLeft days."

    if ($daysLeft -gt 30) {
        Write-Output "Certificate is still valid for $daysLeft days. Exiting..."
        exit 0
    } else {
        Write-Output "Certificate is expiring soon or already expired. Requesting a new certificate..."
    }
} else {
    Write-Output "No valid certificate found. Requesting a new certificate..."
}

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

# Call the function to request certificate only if needed
Request-Certificate -domain $domain -authHookPath $authHookPath -cleanupHookPath $cleanupHookPath -email $email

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