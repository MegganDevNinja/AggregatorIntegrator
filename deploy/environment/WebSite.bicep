param siteName string
param serverFarmId string
param siteSecurity object = {
  externalFacing: true
  accessibleVnetId: ''
  vnetName: ''
}

resource webSite 'Microsoft.Web/sites@2021-02-01' = {
  name: siteName
  location: resourceGroup().location
  properties:{
    serverFarmId: serverFarmId
    clientAffinityEnabled:false
    httpsOnly:!siteSecurity.externalFacing
    siteConfig:{
      alwaysOn:true
      ftpsState:'Disabled'
      http20Enabled:true
      use32BitWorkerProcess:false
      netFrameworkVersion: 'v5.0'
      healthCheckPath: '/health'
      ipSecurityRestrictions: [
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
        siteSecurity.externalFacing ? {
          action: 'Allow'
          tag: 'Default'
          priority: 303
          name: siteSecurity.vnetName
          vnetSubnetResourceId:siteSecurity.accessibleVnetId
        } : {
          action: 'Allow'
          tag: 'Default'
          priority: 303
          name: siteSecurity.vnetName
          vnetSubnetResourceId:siteSecurity.accessibleVnetId
        }
      ]
    }
  }
}


