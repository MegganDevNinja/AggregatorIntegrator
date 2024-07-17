param systemName string
param envName string
param apiHostName string
param apiKioskHostName string
param location string = resourceGroup().location
param identityId string
param keyvaultUri string
var applicationGatewayId = resourceId('Microsoft.Network/applicationGateways', 'agw-${systemName}-${envName}')

resource wafPolicies 'Microsoft.Network/ApplicationGatewayWebApplicationFirewallPolicies@2021-05-01' = {
  name: 'wafPolicies'
  location: location
  properties: {
    policySettings:{
      mode:'Prevention'
      state:'Enabled'
      fileUploadLimitInMb:1
      maxRequestBodySizeInKb:100
      requestBodyCheck:true
    }
    customRules: [
      {
        name: 'allowMrD'
        priority: 10
        ruleType: 'MatchRule'
        action: 'Allow'
        matchConditions: [
          {
            matchVariables: [
              {
                variableName: 'RequestUri'
              }
            ]
            operator: 'Contains'
            negationConditon: false
            matchValues: [
              'mrd'
            ]
            transforms: [
              'Lowercase'
            ]
          }
        ]
      }
      {
        name: 'allowUber'
        priority: 11
        ruleType: 'MatchRule'
        action: 'Allow'
        matchConditions: [
          {
            matchVariables: [
              {
                variableName: 'RequestUri'
              }
            ]
            operator: 'Contains'
            negationConditon: false
            matchValues: [
              'ubereats'
            ]
            transforms: [
              'Lowercase'
            ]
          }
        ]
      }
      {
        name: 'allowKiosk'
        priority: 12
        ruleType: 'MatchRule'
        action: 'Allow'
        matchConditions: [
          {
            matchVariables: [
              {
                variableName: 'RequestUri'
              }
            ]
            operator: 'Contains'
            negationConditon: false
            matchValues: [
              'kiosk'
            ]
            transforms: [
              'Lowercase'
            ]
          }
        ]
      }
      {
        name: 'BlockAllOthers'
        priority: 50
        ruleType: 'MatchRule'
        action: 'Block'
        matchConditions: [
          {
            matchVariables: [
              {
                variableName: 'RequestUri'
              }
            ]
            operator: 'Contains'
            negationConditon: false
            matchValues: [
              '/'
            ]
            transforms: [
              'Lowercase'
            ]
          }
        ]
      }
    ]
    managedRules: {
      managedRuleSets: [
        {
          ruleSetType: 'OWASP'
          ruleSetVersion: '3.1'
          ruleGroupOverrides: []
        }
      ]
      exclusions: []
    }
  }
}

resource pipApplicationGateway 'Microsoft.Network/publicIPAddresses@2021-05-01' = {
  name: 'pip-${systemName}-agw-${envName}'
  location: location
  sku:{
    name: 'Standard'
    tier: 'Regional'
  }
  properties:{
    publicIPAllocationMethod: 'Static'
  }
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

resource virtualNetwork 'Microsoft.Network/virtualNetworks@2021-05-01' existing = {
  name: 'vnet-${systemName}-${envName}'
}

resource externalSubnet 'Microsoft.Network/virtualNetworks/subnets@2021-05-01' existing = {
  parent: virtualNetwork
  name: 'externalSubnet'
}

resource workspace 'Microsoft.OperationalInsights/workspaces@2021-06-01' existing = {
  name: 'la-${systemName}-${envName}'
}

resource applicationGateway 'Microsoft.Network/applicationGateways@2021-05-01' = {
  name: 'agw-${systemName}-${envName}'
  location: location
  identity:{
    type:'UserAssigned'
    userAssignedIdentities:{
      '${identityId}':{
      }
    }
  }
  properties:{
    sku: {
      name: 'WAF_v2'
      tier:  'WAF_v2'
      capacity: 1
    }
    enableHttp2:true
    frontendIPConfigurations:[
      {
        name:'fe-ip-${envName}'
        properties:{
          privateIPAllocationMethod:'Dynamic'
          publicIPAddress:{
            id:pipApplicationGateway.id
          }
        }
      }
    ]
    frontendPorts:[
      {
        name: 'port_443'
        properties:{
          port:443
        }
      }
    ]
    gatewayIPConfigurations:[
      {
        name: 'agw-ip-config'
        properties:{
          subnet:{
            id:externalSubnet.id
          }
        }
      }
    ]
    backendAddressPools: [
      {
        name:'bp-api-${envName}'
        properties:{
           backendAddresses:[
            {
              fqdn: apiHostName
            }
           ]
        }
      }
      {
        name:'bp-api-kiosk-${envName}'
        properties:{
           backendAddresses:[
            {
              fqdn: apiKioskHostName
            }
           ]
        }
      }
    ]
    probes: [
      {
        name: 'apigw-be-probe'
        properties:{
          protocol: 'Https'
          port: 443
          path: '/health'
          pickHostNameFromBackendHttpSettings: true
          timeout: 300
          interval: 300
          unhealthyThreshold: 3
        }
      }
    ]
    backendHttpSettingsCollection: [
      {
        name: 'https_internal'
        properties:{
          port: 443
          protocol:'Https'
          cookieBasedAffinity: 'Disabled'
          pickHostNameFromBackendAddress: true
          requestTimeout: 90
          probe: {
            id: '${applicationGatewayId}/probes/apigw-be-probe'
          }
        }
      }
    ]
    sslCertificates: [
      {        
        name: 'cert-${systemName}-${envName}-agw'
        properties:{
          keyVaultSecretId: '${keyvaultUri}secrets/${envName}bkzadeliveronline'
        }
      }
    ]
    httpListeners: [
      {
        name: 'Https'
        properties:{
          frontendIPConfiguration:{
            id:'${applicationGatewayId}/frontendIPConfigurations/fe-ip-${envName}'
          }
          frontendPort:{
            id:'${applicationGatewayId}/frontendPorts/port_443'
          }
          protocol:'Https'
          sslCertificate:{
            id:'${applicationGatewayId}/sslCertificates/cert-${systemName}-${envName}-agw'
          }
        }
      }
    ]
    urlPathMaps: [
      {
        name: 'urlPathMap'
        properties: {
          defaultBackendAddressPool: {
            id: resourceId('Microsoft.Network/applicationGateways/backendAddressPools', 'agw-${systemName}-${envName}', 'bp-api-${envName}')
          }
          defaultBackendHttpSettings: {
            id: resourceId('Microsoft.Network/applicationGateways/backendHttpSettingsCollection', 'agw-${systemName}-${envName}', 'https_internal')
          }
          pathRules: [
            {
              name: 'pathRule1'
              properties: {
                paths: [
                  '/*'
                ]
                backendAddressPool: {
                  id: resourceId('Microsoft.Network/applicationGateways/backendAddressPools', 'agw-${systemName}-${envName}', 'bp-api-${envName}')
                }
                backendHttpSettings: {
                  id: resourceId('Microsoft.Network/applicationGateways/backendHttpSettingsCollection', 'agw-${systemName}-${envName}', 'https_internal')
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
                  id: '${applicationGatewayId}/backendHttpSettingsCollection/https_internal'
                }
              }
            }
          ]
        }
      }
    ]
    requestRoutingRules:[
      {
        name:'HttpsListner'
        properties:{
          priority: 100
          ruleType:'PathBasedRouting'
          httpListener:{
            id:'${applicationGatewayId}/httpListeners/Https'
          }
          urlPathMap: {
            id: '${applicationGatewayId}/urlPathMaps/urlPathMap'
          }
        }
      }
    ]
    webApplicationFirewallConfiguration:{
      enabled:true
      firewallMode:'Prevention'
      ruleSetType: 'OWASP'
      ruleSetVersion: '3.2'
      requestBodyCheck: true
      maxRequestBodySizeInKb: 10
      fileUploadLimitInMb:1
      disabledRuleGroups:[
        {
          ruleGroupName: 'REQUEST-931-APPLICATION-ATTACK-RFI'
        }
      ]
    }
    forceFirewallPolicyAssociation: true
    firewallPolicy:{
      id: wafPolicies.id
    }
  }
}

resource diagnosticApplicationGateway 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  name: 'agw-${systemName}-${envName}'
  scope: applicationGateway
  properties:{
    workspaceId: workspace.id
    logs:[
      {
        category: 'ApplicationGatewayAccessLog'
        enabled: true
        retentionPolicy:{
          days: 30
          enabled:true
        }
      }
      {
        category: 'ApplicationGatewayPerformanceLog'
        enabled: true
        retentionPolicy:{
          days: 30
          enabled:true
        }
      }
      {
        category: 'ApplicationGatewayFirewallLog'
        enabled: true
        retentionPolicy:{
          days: 30
          enabled:true
        }
      }
    ]
    metrics: [
      {
        category: 'AllMetrics'
        enabled: true
      }
    ]
  }
}
output publicIpAddress string = pipApplicationGateway.properties.ipAddress
