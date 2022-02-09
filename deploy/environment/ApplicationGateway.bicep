param systemName string
param envName string
param apiHostName string
var applicationGatewayId = resourceId('Microsoft.Network/applicationGateways', 'agw-${systemName}-${envName}')

resource pipApplicationGateway 'Microsoft.Network/publicIPAddresses@2021-05-01' = {
  name: 'pip-${systemName}-agw-${envName}'
  location: resourceGroup().location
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
  location: resourceGroup().location

  properties:{
    sku: {
      name: 'WAF_v2'
      tier:  'WAF_v2'
      capacity:2
    }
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
    ]
    probes: [
      {
        name: 'apigw-be-probe'
        properties:{
          protocol: 'Http'
          host: apiHostName
          path: '/health'
          pickHostNameFromBackendHttpSettings: false
          timeout: 30
          interval: 30
          unhealthyThreshold: 3
        }
      }
    ]
    
    backendHttpSettingsCollection: [
      {
        name: 'http_internal'
        properties:{
          port: 80
          protocol:'Http'
          cookieBasedAffinity: 'Disabled'
          pickHostNameFromBackendAddress: true
          probe: {
            id: '${applicationGatewayId}/probes/apigw-be-probe'
          }
        }
      }
    ]
    sslCertificates: [
      {
        name: 'RihanTest'
        properties:{
          data:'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'
          password:'asJKoo00'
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
            id:'${applicationGatewayId}/sslCertificates/RihanTest'
          }
        }
      }
    ]
    requestRoutingRules:[
      {
        name:'HttpsListner'
        properties:{
          ruleType:'Basic'
          httpListener:{
            id:'${applicationGatewayId}/httpListeners/Https'
          }
          backendAddressPool:{
            id:'${applicationGatewayId}/backendAddressPools/bp-api-${envName}'
          }
          backendHttpSettings:{
            id:'${applicationGatewayId}/backendHttpSettingsCollection/http_internal'
          }
        }
      }
    ]
    webApplicationFirewallConfiguration:{
      enabled:true
      firewallMode:'Detection'
      ruleSetType: 'OWASP'
      ruleSetVersion: '3.2'
      requestBodyCheck: true
      maxRequestBodySizeInKb: 10
      fileUploadLimitInMb:1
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
          days: 90
          enabled:true
        }
      }
      {
        category: 'ApplicationGatewayPerformanceLog'
        enabled: true
        retentionPolicy:{
          days: 90
          enabled:true
        }
      }
      {
        category: 'ApplicationGatewayFirewallLog'
        enabled: true
        retentionPolicy:{
          days: 90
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
