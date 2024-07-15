// Parameters
param applicationGatewayName string
param httpListenerName string
param frontendIpConfigurationId string
param frontendPortName string

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  name: applicationGatewayName
}

// HTTP Listener
resource httpListener 'Microsoft.Network/applicationGateways/httpListeners@2021-05-01' = {
  parent: appGw
  name: httpListenerName
  properties: {
    frontendIPConfiguration: {
      id: frontendIpConfigurationId
    }
    frontendPort: {
      id: resourceId('Microsoft.Network/applicationGateways/frontendPorts', applicationGatewayName, frontendPortName)
    }
    protocol: 'Http'
  }
}
