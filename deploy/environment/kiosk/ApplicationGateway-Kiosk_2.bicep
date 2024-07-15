// Parameters
param applicationGatewayName string
param resourceGroupName string
param backendPoolName string
param backendHttpSettingsName string
param frontendPortName string
param httpListenerName string
param pathRuleSetName string
param pathRuleName string
param routingPath string

var existingSubscriptionId = subscription().subscriptionId

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  name: applicationGatewayName
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
}

// Fetch existing Backend Address Pool
resource existingBackendPool 'Microsoft.Network/applicationGateways/backendAddressPools@2021-05-01' existing = {
  parent: appGw
  name: backendPoolName
}

// Concatenate the new backend address to the existing addresses
// Module to update the backend pool
module updateBackendPool 'modules/updateBackendPool.bicep' = {
  name: 'updateBackendPool'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: applicationGatewayName
    backendPoolName: backendPoolName
    newBackendAddress: 'wa-kioskint-api-dev.azurewebsites.net'
    existingBackendAddresses: existingBackendPool.properties.backendAddresses
  }
}

// Module to update HTTP settings
module updateHttpSettings 'modules/updateHttpSettings.bicep' = {
  name: 'updateHttpSettings'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: applicationGatewayName
    backendHttpSettingsName: 'https_internal'
  }
}

// Module to update HTTP listener
module updateHttpListener 'modules/updateHttpListener.bicep' = {
  name: 'updateHttpListener'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: applicationGatewayName
    httpListenerName: httpListenerName
    frontendIpConfigurationId: resourceId('Microsoft.Network/applicationGateways/frontendIpConfigurations', applicationGatewayName, httpListenerName)
    frontendPortName: frontendPortName
  }
}

// Module to update URL path map
module updateUrlPathMap 'modules/updateUrlPathMap.bicep' = {
  name: 'updateUrlPathMap'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: applicationGatewayName
    pathRuleName: pathRuleName
    backendPoolId: existingBackendPool.id
    httpSettingsId: resourceId('Microsoft.Network/applicationGateways/backendHttpSettingsCollection', applicationGatewayName, backendHttpSettingsName)
    routingPath: routingPath
    existingSubscriptionId : existingSubscriptionId
  }
}

// Module to update request routing rule
module updateRequestRoutingRule 'modules/updateRequestRoutingRule.bicep' = {
  name: 'updateRequestRoutingRule'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: applicationGatewayName
    pathRuleSetName: pathRuleSetName
    httpListenerId: resourceId('Microsoft.Network/applicationGateways/httpListeners', applicationGatewayName, httpListenerName)
  }
}
