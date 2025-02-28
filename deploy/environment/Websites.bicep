param siteName string
param serverFarmId string
param addIpRuleForKiosk bool
param connectionStrings object = {
  AppInsights: ''
  AppConfiguration: ''
}
param siteSecurity object = {
  accessibleVnetId: ''
  vnetName: ''
  aggintVnetId: ''
}
param defaultLocation string = resourceGroup().location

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
      netFrameworkVersion: 'v8.0'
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
      ], addIpRuleForKiosk ? [
        {
          name: 'aggint-${siteSecurity.vnetName}'
          vnetSubnetResourceId:siteSecurity.aggintVnetId
          action: 'Allow'
          tag: 'Default'
          priority: 304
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
