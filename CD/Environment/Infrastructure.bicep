var Environment = 'dev'
var SystemName = 'blue'
var hostingPlanName = 'plan-${SystemName}-${Environment}'
var managementSite = {
  name: 'app-${SystemName}-management-${Environment}'
}


resource virtualNetwork 'Microsoft.Network/virtualNetworks@2021-05-01' ={
  name: 'vnet-blue-${Environment}'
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

resource managementWebSite 'Microsoft.Web/sites@2021-02-01' = {
  name: managementSite.name
  location: resourceGroup().location
  properties:{
    serverFarmId: hostingPlan.id
    clientAffinityEnabled:false
    httpsOnly:true
    siteConfig:{
      alwaysOn:true
      ftpsState:'Disabled'
      http20Enabled:true
      use32BitWorkerProcess:false
    }
  }
}

resource managementWebSiteConfiguration 'Microsoft.Web/sites/config@2021-02-01' = {
  name: 'appsettings'
  parent: managementWebSite
  properties:{
    key:'APPINSIGHTS_INSTRUMENTATIONKEY'
    value:AppInsights.properties.InstrumentationKey
  }
}

resource managementWebSiteConnectionStrings 'Microsoft.Web/sites/config@2021-02-01' = {
  name: '${managementWebSite.name}/connectionstrings'
  properties:{
    DefaultConnection: {
      value: 'Some time in the near future'
      type: 'SQLAzure'
    }
  }
}

resource logAnalyticalWorkspace 'Microsoft.OperationalInsights/workspaces@2021-06-01' = {
  name: 'la-${SystemName}-${Environment}'
  location: resourceGroup().location
  properties:{
    retentionInDays: 30
    sku: {
      name: 'PerGB2018'
    }
  }
}

resource AppInsights 'Microsoft.Insights/components@2020-02-02' ={
  name: 'ai-${SystemName}-${Environment}'
  location: resourceGroup().location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticalWorkspace.id
  }
}
