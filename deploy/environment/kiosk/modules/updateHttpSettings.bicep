// Parameters
param applicationGatewayName string
param backendHttpSettingsName string

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  name: applicationGatewayName
}

// HTTP Settings
resource backendHttpSettings 'Microsoft.Network/applicationGateways/backendHttpSettingsCollection@2021-05-01' = {
  parent: appGw
  name: backendHttpSettingsName
  properties: {
    port: 443
    protocol:'Https'
    cookieBasedAffinity: 'Disabled'
    pickHostNameFromBackendAddress: true
    requestTimeout: 90
  }
}
