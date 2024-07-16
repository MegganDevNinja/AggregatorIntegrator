@description('Name of the Application Gateway')
param applicationGatewayName string

@description('Frontend IP configuration ID')
param frontendIPConfigurationId string

@description('Backend pool ID')
param backendPoolId string

@description('Backend HTTP settings ID')
param backendHttpSettingsId string

@description('HTTP listener ID')
param httpListenerId string

resource appGw 'Microsoft.Network/applicationGateways@2022-05-01' existing = {
  name: applicationGatewayName
}

resource appGwPathRuleSet 'Microsoft.Network/applicationGateways/urlPathMaps@2022-05-01' = {
  name: 'urlPathMap1'
  parent: appGw
  properties: {
    defaultBackendAddressPool: {
      id: backendPoolId
    }
    defaultBackendHttpSettings: {
      id: backendHttpSettingsId
    }
    pathRules: [
      {
        name: 'rule1'
        paths: [
          '/*'
        ]
        backendAddressPool: {
          id: backendPoolId
        }
        backendHttpSettings: {
          id: backendHttpSettingsId
        }
      }
      {
        name: 'rule2'
        paths: [
          '/Kiosk*'
        ]
        backendAddressPool: {
          id: backendPoolId
        }
        backendHttpSettings: {
          id: backendHttpSettingsId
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
      id: httpListenerId
    }
    urlPathMap: {
      id: appGwPathRuleSet.id
    }
  }
}
