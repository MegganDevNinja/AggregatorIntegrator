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

resource applicationGateway 'Microsoft.Network/applicationGateways@2021-05-01' = {
  name: exisitngAppGatewayName
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    sku: existingAppGateway.properties.sku
    enableHttp2: existingAppGateway.properties.enableHttp2
    frontendIPConfigurations: existingAppGateway.properties.frontendIPConfigurations
    frontendPorts: existingAppGateway.properties.frontendPorts
    gatewayIPConfigurations: existingAppGateway.properties.gatewayIPConfigurations
    backendAddressPools: union(existingBackendPool.properties.backendAddresses, [
      {
        fqdn: 'wa-kioskint-api-dev.azurewebsites.net'
      }
    ])
    probes: existingAppGateway.properties.probes
    backendHttpSettingsCollection: concat(existingAppGateway.properties.backendHttpSettingsCollection, [
      {
        name: 'https_kiosk_internal'
        properties: {
          port: 443
          protocol: 'Https'
          cookieBasedAffinity: 'Disabled'
          pickHostNameFromBackendAddress: true
          requestTimeout: 90
          probe: {
            id: '${applicationGatewayId}/probes/apigw-be-kiosk-probe'
          }
        }
      }
    ])
    sslCertificates: existingAppGateway.properties.sslCertificates
    httpListeners: concat(existingAppGateway.properties.httpListeners, [
      {
        name: 'HttpsKioskListner'
        properties: {
          frontendIPConfiguration: {
            id: frontendIpConfiguration.id
          }
          frontendPort: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/frontendPorts', exisitngAppGatewayName, 'port_443')
          }
          protocol: 'Https'
          sslCertificate: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/sslCertificates', '${exisitngAppGatewayName}', 'cert-aggint-dev-agw')
          }
        }
      }
    ])
    urlPathMaps: [
      {
        name: 'urlPathMap'
        properties: {
          defaultBackendAddressPool: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendAddressPools', '${exisitngAppGatewayName}', 'bp-api-${envName}')
          }
          defaultBackendHttpSettings: {
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendHttpSettingsCollection', '${exisitngAppGatewayName}', 'https_internal')
          }
          pathRules: [
            {
              name: 'pathRule1'
              properties: {
                paths: [
                  '/*'
                ]
                backendAddressPool: {
                  id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendAddressPools', '${exisitngAppGatewayName}', 'bp-api-${envName}')
                }
                backendHttpSettings: {
                  id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/backendHttpSettingsCollection', '${exisitngAppGatewayName}', 'https_internal')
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
                  id: '${applicationGatewayId}/backendAddressPools/bp-api-kiosk-${envName}'
                }
                backendHttpSettings: {
                  id: '${applicationGatewayId}/backendHttpSettingsCollection/https_kiosk_internal'
                }
              }
            }
          ]
        }
      }
    ]
    requestRoutingRules: concat(existingAppGateway.properties.requestRoutingRules, [
      {
        name: 'HttpsListnerKiosk'
        properties: {
          priority: 110
          ruleType: 'PathBasedRouting'
          httpListener: {
            id: '${applicationGatewayId}/httpListeners/HttpsKioskListner'
          }
          backendAddressPool: {
            id: '${applicationGatewayId}/backendAddressPools/bp-api-kiosk-${envName}'
          }
          backendHttpSettings: {
            id: '${applicationGatewayId}/backendHttpSettingsCollection/https_kiosk_internal'
          }
          urlPathMap: {
            id: '${applicationGatewayId}/urlPathMaps/urlPathMap'
          }
        }
      }
    ])
    webApplicationFirewallConfiguration: existingAppGateway.properties.webApplicationFirewallConfiguration
    forceFirewallPolicyAssociation: existingAppGateway.properties.forceFirewallPolicyAssociation
    firewallPolicy: existingAppGateway.properties.firewallPolicy
  }
  dependsOn: [
    existingAppGateway
  ]
}
