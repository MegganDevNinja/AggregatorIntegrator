#
# cleanup.ps1
#
# Description: This script removes the TXT record that was added from the auth-hook script after the certificate has been created.
# 
# Authors:
# - Nicholas Briglio
# - Jack Wen

Write-Output "[CLEANUP-HOOK] Starting DNS record cleanup"
Write-Output "[CLEANUP-HOOK] TXT Name: $env:TXT_NAME"
Write-Output "[CLEANUP-HOOK] Domain: $env:CERTBOT_DOMAIN"
Write-Output "[CLEANUP-HOOK] Resource Group: $env:AZ_DNS_RG_NAME"

# Remove the _acme-challenge TXT record after the domain has been verified and certificate has been generated
try {
    $existingRecord = Get-AzDnsRecordSet -Name $env:TXT_NAME -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $env:AZ_DNS_RG_NAME -ErrorAction SilentlyContinue
    if ($existingRecord) {
        Write-Output "[CLEANUP-HOOK] Removing TXT record..."
        Remove-AzDnsRecordSet -Name $env:TXT_NAME -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $env:AZ_DNS_RG_NAME -Confirm:$false -ErrorAction Stop
        Write-Output "[CLEANUP-HOOK] TXT record removed successfully"
    } else {
        Write-Output "[CLEANUP-HOOK] TXT record not found (may have been already removed)"
    }
} catch {
    Write-Warning "[CLEANUP-HOOK] Failed to remove TXT record: $_"
    # Don't exit with error as cleanup failures shouldn't block the process
}

Write-Output "[CLEANUP-HOOK] Cleanup complete"