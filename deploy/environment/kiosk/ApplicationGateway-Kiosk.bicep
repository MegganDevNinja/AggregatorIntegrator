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

resource virtualNetwork 'Microsoft.Network/virtualNetworks@2021-05-01' existing = {
  name: 'vnet-${systemName}-${envName}'
}

resource externalSubnet 'Microsoft.Network/virtualNetworks/subnets@2021-05-01' existing = {
  parent: virtualNetwork
  name: 'externalSubnet'
}

resource existingPip 'Microsoft.Network/publicIPAddresses@2021-05-01' existing = {
  name: 'pip-aggint-agw-dev'
  scope: resourceGroup(existingSubscriptionId, 'aggint-dev')
}

resource pipKioskApplicationGateway 'Microsoft.Network/publicIPAddresses@2021-05-01' = {
  name: 'pip-kiosk-${systemName}-agw-${envName}'
  location: location
  sku:{
    name: 'Standard'
    tier: 'Regional'
  }
  properties:{
    publicIPAllocationMethod: 'Static'
  }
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
    frontendIPConfigurations: concat(existingAppGateway.properties.frontendIPConfigurations, [
      {
        name: 'fe-kiosk-ip-${envName}'
        properties: {
          publicIPAddress: {
            id: pipKioskApplicationGateway.id
          }
        }
      }
    ])
    frontendPorts: [
      {
        name: 'port_444'
        properties: {
          port: 444
        }
      }
    ]
    gatewayIPConfigurations: existingAppGateway.properties.gatewayIPConfigurations
    backendAddressPools: concat(existingAppGateway.properties.backendAddressPools, [
      {
        name: 'bp-api-kiosk-${envName}'
        properties: {
          backendAddresses: [
            {
              fqdn: apiKioskHostName
            }
          ]
        }
      }
    ])
    probes: concat(existingAppGateway.properties.probes, [
      {
        name: 'apigw-be-kiosk-probe'
        properties: {
          protocol: 'Https'
          port: 443
          path: '/health'
          pickHostNameFromBackendHttpSettings: true
          timeout: 300
          interval: 300
          unhealthyThreshold: 3
        }
      }
    ])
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
            id: resourceId(existingSubscriptionId, 'aggint-dev', 'Microsoft.Network/applicationGateways/frontendIPConfigurations', exisitngAppGatewayName, 'fe-kiosk-ip-${envName}')
          }
          frontendPort: {
            id: '${applicationGatewayId}/frontendPorts/port_444'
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
    pipKioskApplicationGateway
  ]
}
