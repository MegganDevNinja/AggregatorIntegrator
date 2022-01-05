var Environment = 'dev'
var SystemName = 'Blue'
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
  }
}



