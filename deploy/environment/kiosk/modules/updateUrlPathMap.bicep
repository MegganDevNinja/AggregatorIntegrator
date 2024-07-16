// Parameters
param applicationGatewayName string
param pathRuleName string
param backendPoolId string
param httpSettingsId string
param existingSubscriptionId string

// Resource for Application Gateway
resource appGw 'Microsoft.Network/applicationGateways@2021-05-01' existing = {
  name: applicationGatewayName
}

// URL Path Map
resource urlPathMap 'Microsoft.Network/applicationGateways/urlPathMaps@2021-05-01' = {
  parent: appGw
  name: 'urlPathMap'
  properties: {
    defaultBackendAddressPool: {
      id: backendPoolId
    }
    defaultBackendHttpSettings: {
      id: httpSettingsId
    }
    pathRules: concat(appGw.properties.backendHttpSettingsCollection,[
      {
        name: 'pathRule1'
        properties: {
          paths: [
            '/*'
          ]
          backendAddressPool: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendAddressPools', '${applicationGatewayName}', 'bp-api-dev')
          }
          backendHttpSettings: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendHttpSettingsCollection', '${applicationGatewayName}', 'https_internal')
          }
        }
      }
      {
        name: 'pathRule2'
        properties: {
          paths: [
            '/Kiosk*'
          ]
          backendAddressPool: {
            id: '${applicationGatewayName}/backendAddressPools/bp-api-kiosk-dev'
          }
          backendHttpSettings: {
            id: '${applicationGatewayName}/backendHttpSettingsCollection/https_kiosk_internal'
          }
        }
      }
    ])
  }
}
