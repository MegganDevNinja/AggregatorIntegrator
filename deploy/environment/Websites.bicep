param siteName string
param serverFarmId string
var addIpRestriction = true
param connectionStrings object = {
  AppInsights: ''
  AppConfiguration: ''
}
param siteSecurity object = {
  accessibleVnetId: ''
  vnetName: ''
}
param defaultLocation string = resourceGroup().location

resource appGateway 'Microsoft.Network/applicationGateways@2021-08-01' existing = {
  name: 'agw-aggint-dev'
  scope: resourceGroup('aggint-dev')
}

var publicIpResourceId = appGateway.properties.frontendIPConfigurations[0].properties.publicIPAddress.id

// Get the Public IP address associated with the Application Gateway
resource publicIp 'Microsoft.Network/publicIPAddresses@2021-08-01' existing = {
  name: appGateway.properties.frontendIPConfigurations[0].properties.publicIPAddress.id
  scope: resourceGroup('aggint-dev')
}


resource webSite 'Microsoft.Web/sites@2021-02-01' = {
  name: siteName
  location: defaultLocation
  identity:{
    type: 'SystemAssigned'
  }
  properties:{
    serverFarmId: serverFarmId
    clientAffinityEnabled:false
    siteConfig:{
      alwaysOn:true
      ftpsState:'Disabled'
      http20Enabled:true
      use32BitWorkerProcess:false
      netFrameworkVersion: 'v5.0'
      healthCheckPath: '/health'
      numberOfWorkers: 1
      ipSecurityRestrictions: concat([
        {
          ipAddress: 'Any'
          action: 'Deny'
          priority: 2147483647
          name: 'Deny al'
          description: 'Deny all access'
        }
        {
          ipAddress: 'ApplicationInsightsAvailability'
          action: 'Allow'
          tag: 'ServiceTag'
          priority: 301
          name: 'ApplicationInsightsAvailability'
        }
        {
          ipAddress: 'AzureMonitor'
          action: 'Allow'
          tag: 'ServiceTag'
          priority: 302
          name: 'Monitor'
          description: 'EnableMonitoring'
          
        }
        {
          action: 'Allow'
          tag: 'Default'
          priority: 303
          name: siteSecurity.vnetName
          vnetSubnetResourceId:siteSecurity.accessibleVnetId
        }
        {
          action: 'Deny'
          tag: 'Default'
          priority: 2147483647
          name: 'Deny All'
          ipAddress: 'Any'
        }
      ], addIpRestriction ? [
        {
          ipAddress: publicIp.properties.ipAddress
          action: 'Allow'
          tag: 'Default'
          priority: 100
          name: 'AllowAppGateway'
        }
      ] : [])
    }
  }
}


resource workflowHostSiteConfig 'Microsoft.Web/sites/config@2022-03-01' = {
  name:'${webSite.name}/appsettings'
  properties: {
    APPLICATIONINSIGHTS_CONNECTION_STRING: connectionStrings.AppInsights
    AppConfigurationConnectionString: connectionStrings.AppConfiguration
  }
}
