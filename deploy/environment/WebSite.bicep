param siteName string
param serverFarmId string


resource webSite 'Microsoft.Web/sites@2021-02-01' = {
  name: siteName
  location: resourceGroup().location
  properties:{
    serverFarmId: serverFarmId
    clientAffinityEnabled:false
    httpsOnly:false
    siteConfig:{
      alwaysOn:true
      ftpsState:'Disabled'
      http20Enabled:true
      use32BitWorkerProcess:false
      netFrameworkVersion: 'v5.0'
      healthCheckPath: '/health'
    }
  }
}
