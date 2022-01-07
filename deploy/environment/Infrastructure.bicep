var envName = 'dev'
var SystemName = 'blue'
var hostingPlanName = 'plan-${SystemName}-${envName}'
var managementSiteSettings = {
  name: 'app-${SystemName}-management-${envName}'
}
var apiSiteSettings = {
  name: 'app-${SystemName}-api-${envName}'
}


resource virtualNetwork 'Microsoft.Network/virtualNetworks@2021-05-01' ={
  name: 'vnet-blue-${envName}'
  location: resourceGroup().location
  properties: {
    addressSpace: {
      addressPrefixes: [
        '10.0.0.0/16'
      ]
    }
    subnets: [
      {
        name: 'managementSubnet'
        properties: {
          addressPrefix: '10.0.0.0/24'
        }
      }
      {
        name: 'externalSubnet'
        properties: {
          addressPrefix: '10.0.1.0/24'
        }
      }
    ]
  }
}

resource hostingPlan 'Microsoft.Web/serverfarms@2021-02-01' ={
  name: hostingPlanName
  location: resourceGroup().location
  sku: {
    name: 'B1'
    capacity: 1
  }
}

module managmentWebSite 'WebSite.bicep' = {
  name: 'managmentWebSite'
  params: {
    serverFarmId: hostingPlan.id
    siteName: managementSiteSettings.name
  }
}

module apiWebSite 'WebSite.bicep' = {
  name: 'apiWebSite'
  params: {
    serverFarmId: hostingPlan.id
    siteName: apiSiteSettings.name
  }
}

resource logAnalyticalWorkspace 'Microsoft.OperationalInsights/workspaces@2021-06-01' = {
  name: 'la-${SystemName}-${envName}'
  location: resourceGroup().location
  properties:{
    retentionInDays: 30
    sku: {
      name: 'PerGB2018'
    }
  }
}

resource AppInsights 'Microsoft.Insights/components@2020-02-02' ={
  name: 'ai-${SystemName}-${envName}'
  location: resourceGroup().location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticalWorkspace.id
  }
}
