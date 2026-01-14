#
# az-auth.ps1
#
# Description: This script runs as the hook for the certbot certificate creation. It adds a TXT record with the challenge value to the Azure DNS Zone.
# 
# Authors:
# - Nicholas Briglio
# - Jack Wen

Write-Output "[AUTH-HOOK] Starting DNS challenge authentication"
Write-Output "[AUTH-HOOK] TXT Name: $env:TXT_NAME"
Write-Output "[AUTH-HOOK] Domain: $env:CERTBOT_DOMAIN"
Write-Output "[AUTH-HOOK] Validation: $env:CERTBOT_VALIDATION"
Write-Output "[AUTH-HOOK] Resource Group: $env:AZ_DNS_RG_NAME"

# Use environment variable for resource group
$resourceGroup = $env:AZ_DNS_RG_NAME

if ([string]::IsNullOrEmpty($resourceGroup)) {
    Write-Error "[AUTH-HOOK] Resource group (AZ_DNS_RG_NAME) is not set"
    exit 1
}

# Check if TXT record already exists and remove it
try {
    $existingRecord = Get-AzDnsRecordSet -Name $env:TXT_NAME -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $resourceGroup -ErrorAction SilentlyContinue
    if ($existingRecord) {
        Write-Output "[AUTH-HOOK] Removing existing TXT record"
        Remove-AzDnsRecordSet -Name $env:TXT_NAME -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $resourceGroup -Confirm:$false
        Start-Sleep -Seconds 10
    }
} catch {
    Write-Output "[AUTH-HOOK] No existing TXT record found (this is normal)"
}

# Create the TXT record in the Azure DNS Zone
try {
    Write-Output "[AUTH-HOOK] Creating TXT record..."
    New-AzDnsRecordSet -Name $env:TXT_NAME -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $resourceGroup -Ttl 3600 -DnsRecords (New-AzDnsRecordConfig -Value $env:CERTBOT_VALIDATION) -ErrorAction Stop
    Write-Output "[AUTH-HOOK] TXT record created successfully"
} catch {
    Write-Error "[AUTH-HOOK] Failed to create TXT record: $_"
    exit 1
}

Write-Output "[AUTH-HOOK] Waiting 120 seconds for DNS propagation..."
Start-Sleep -Seconds 120
Write-Output "[AUTH-HOOK] DNS authentication complete"