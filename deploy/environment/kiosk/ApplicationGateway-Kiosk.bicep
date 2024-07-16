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

resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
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

resource appGwPathRuleSet 'Microsoft.Network/applicationGateways/urlPathMaps@2022-05-01' = {
  name: 'urlPathMap1'
  parent: appGw
  properties: {
    defaultBackendAddressPool: {
      id: existingBackendPool.id
    }
    defaultBackendHttpSettings: {
      id: resourceId(existingSubscriptionId,'aggint-dev','Microsoft.Network/applicationGateways/httpListeners', exisitngAppGatewayName, 'HttpsListner')
    }
    pathRules: [
      {
        name: 'rule1'
        paths: [
          '/path1/*'
        ]
        backendAddressPool: {
          id: existingBackendPool.id
        }
        backendHttpSettings: {
          id: resourceId(existingSubscriptionId,'aggint-dev','Microsoft.Network/applicationGateways/backendHttpSettingsCollection', exisitngAppGatewayName, 'https_internal')
        }
      }
      {
        name: 'rule2'
        paths: [
          '/path2/*'
        ]
        backendAddressPool: {
          id: existingBackendPool.id
        }
        backendHttpSettings: {
          id: resourceId(existingSubscriptionId,'aggint-dev','Microsoft.Network/applicationGateways/backendHttpSettingsCollection', exisitngAppGatewayName, 'https_internal')
        }
      }
    ]
  }
}

resource appGwRoutingRule 'Microsoft.Network/applicationGateways/requestRoutingRules@2022-05-01' = {
  name: 'routingRule1'
  parent: appGw
  properties: {
    ruleType: 'PathBasedRouting'
    httpListener: {
      id: resourceId(existingSubscriptionId,'aggint-dev','Microsoft.Network/applicationGateways/httpListeners', exisitngAppGatewayName, 'HttpsListner')
    }
    urlPathMap: {
      id: appGwPathRuleSet.id
    }
  }
}




