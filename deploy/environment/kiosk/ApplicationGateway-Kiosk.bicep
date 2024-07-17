param systemName string
param envName string
param apiKioskHostName string
param location string = resourceGroup().location
param identityId string
param keyvaultUri string
param exisitngAppGatewayName string

var existingSubscriptionId = subscription().subscriptionId

resource existingAppGateway 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  name: exisitngAppGatewayName
}

// Fetch existing Backend Address Pool
resource existingBackendPool 'Microsoft.Network/applicationGateways/backendAddressPools@2021-05-01' existing = {
  parent: existingAppGateway
  name: 'bp-api-${envName}'
}

// Fetch existing Frontend IP Configuration
resource frontendIpConfiguration 'Microsoft.Network/applicationGateways/frontendIPConfigurations@2021-05-01' existing = {
  parent: existingAppGateway
  name: 'fe-ip-${envName}'
}

module updateAppGw 'modules/updateAppGw.bicep' = {
  name: 'updateAppGwModule'
  scope: resourceGroup('aggint-dev')
  params: {
    applicationGatewayName: exisitngAppGatewayName
    frontendIPConfigurationId: frontendIpConfiguration.id
    backendPoolId: existingBackendPool .id
    backendHttpSettingsId: resourceId('Microsoft.Network/applicationGateways/backendHttpSettingsCollection', exisitngAppGatewayName, 'https_internal')
    httpListenerId: resourceId('Microsoft.Network/applicationGateways/httpListeners', exisitngAppGatewayName, 'HttpsListner')
  }
}



