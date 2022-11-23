param siteName string
param serverFarmId string
param siteSecurity object = {
  externalFacing: true
  accessibleVnetId: ''
  vnetName: ''
}
param managedIdentityId string
param defaultLocation string = resourceGroup().location

resource webSite 'Microsoft.Web/sites@2021-02-01' = {
  name: siteName
  location: defaultLocation
  identity:{
    type: 'UserAssigned'
    userAssignedIdentities:{
      '${managedIdentityId}': {}
    }
  }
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
      numberOfWorkers: 1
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
        {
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


