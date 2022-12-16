#
# az-auth.ps1
#
# Description: This script runs as the hook for the certbot certificate creation. It adds a TXT record with the challenge value to the Azure DNS Zone.
# 
# Authors:
# - Nicholas Briglio
# - Jack Wen

$resourceGroup = 'aggint-infra'

# Create the TXT record in the Azure DNS Zone
#$env:TXT_NAME
#$env:CERTBOT_DOMAIN

New-AzDnsRecordSet -Name $env:TXT_NAME  -RecordType TXT -ZoneName $env:CERTBOT_DOMAIN -ResourceGroupName $resourceGroup -Ttl 3600 -DnsRecords (New-AzDnsRecordConfig -Value $env:CERTBOT_VALIDATION)

Start-Sleep -Seconds 120