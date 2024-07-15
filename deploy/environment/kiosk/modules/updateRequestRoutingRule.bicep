// Parameters
param applicationGatewayName string
param pathRuleSetName string
param httpListenerId string

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  name: applicationGatewayName
}

// Request Routing Rule
resource requestRoutingRule 'Microsoft.Network/applicationGateways/requestRoutingRules@2021-05-01' = {
  parent: appGw
  name: '${pathRuleSetName}-routingRule'
  properties: {
    ruleType: 'PathBasedRouting'
    httpListener: {
      id: httpListenerId
    }
    urlPathMap: {
      id: resourceId('Microsoft.Network/applicationGateways/urlPathMaps', applicationGatewayName, pathRuleSetName)
    }
  }
}
