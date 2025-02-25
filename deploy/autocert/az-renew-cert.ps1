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
    # Variables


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
    if (20 -le 30) {
        Write-Output "Certificate expires in $daysLeft days. Renewing certificate..."
        certbot renew --quiet
    } else {
        Write-Output "Certificate is valid for another $daysLeft days. Skipping renewal."
        exit 0
    }



    # Write-Output "Certificate Name: $certName"
    # Write-Output "Expiration Date: $expiryDate"

    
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
# cd "C:\Certbot\live\$domain"

# # List all files in the certbot directory
# Write-Output "Listing files in C:\Certbot\live\$domain..."
# Get-ChildItem -Path "C:\Certbot\live\$domain" | ForEach-Object { Write-Output $_.FullName }

# Convert certificate to .pfx
# $localPassword = New-Guid
# openssl pkcs12 -export -out "$certFileName.pfx" -inkey privkey.pem -in fullchain.pem -passout pass:$localPassword

# # Import certificate to KeyVault
# $password = ConvertTo-SecureString -String $localPassword -AsPlainText -Force
# Import-AzKeyVaultCertificate -VaultName $keyVaultName -Name $certFileName -FilePath "$certFileName.pfx" -Password $password

# Write-Output "Certificate process completed and uploaded to Azure Key Vault."