// Parameters
param applicationGatewayName string
param backendPoolName string
param newBackendAddress string
param existingBackendAddresses array

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-08-01' existing = {
  name: applicationGatewayName
}

// Concatenate the new backend address to the existing addresses
resource updatedBackendPool 'Microsoft.Network/applicationGateways/backendAddressPools@2021-08-01' = {
  parent: appGw
  name: backendPoolName
  properties: {
    backendAddresses: union(existingBackendAddresses, [
      {
        fqdn: newBackendAddress
      }
    ])
  }
}
