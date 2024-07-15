param systemName string
param envName string
param apiKioskHostName string
param location string = resourceGroup().location
param identityId string
param keyvaultUri string
param exisitngAppGatewayName string

var applicationGatewayId = resourceId('Microsoft.Network/applicationGateways', exisitngAppGatewayName)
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


module updateUrlPathMap 'modules/updateUrlPathMap.bicep' = {
  name: 'updateUrlPathMap'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: exisitngAppGatewayName
    pathRuleName: 'Rule1'
    backendPoolId: existingBackendPool.id
    httpSettingsId: resourceId('Microsoft.Network/applicationGateways/backendHttpSettingsCollection', exisitngAppGatewayName, 'https_internal')
    existingSubscriptionId : existingSubscriptionId
  }
}

module updateRequestRoutingRule 'modules/updateRequestRoutingRule.bicep' = {
  name: 'updateRequestRoutingRule'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
  params: {
    applicationGatewayName: exisitngAppGatewayName
    pathRuleSetName: 'RuleSet1'
    httpListenerId: resourceId('Microsoft.Network/applicationGateways/httpListeners', exisitngAppGatewayName, 'HttpsListner')
  }
}




