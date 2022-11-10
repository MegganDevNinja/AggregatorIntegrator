param OHEICS object = {
  Client: 'https://TOBEREPLACED.com'
  AccessKey: 'toBeReplaced'
  ApplicationId: 'ToBeReplaced'
  ContactEmail: 'To@BeRepla.ced'
  MrD: {
    ApplicationId: 'ToBeReplaced'
    AccessKey: 'toBeReplaced'
  }
  UberEats: {
    ApplicationId: 'ToBeReplaced'
    AccessKey: 'toBeReplaced'
  }
}

param Uber object = {
  Client:'https://TOBEREPLACED.com'
  Login:'https://TOBEREPLACED.com'
  Id:'ToBeReplaced'
  Secret:'ToBeReplaced'
}

param MrD object = {
  Client: 'https://TOBEREPLACED/pos/'
  Username:'ToBeReplaced'
  Password:'ToBeReplaced'
  ApiPassword:'ToBeReplaced'
}

param ServiceConnectionObjectId string = 'NotProvided'

param ApiKey string = 'TOBEREPLACED'
param defaultLocation string = resourceGroup().location
param EnvName string = 'dev'
var SystemName = 'aggint'
var hostingPlanName = 'plan-${SystemName}-${EnvName}'
var WorkflowHostSiteSettings = {
  name: 'wa-${SystemName}-workflowhost-${EnvName}'
}
var apiSiteSettings = {
  name: 'wa-${SystemName}-api-${EnvName}'
}
var storageSettings = {
  name: 'st${SystemName}${EnvName}'
}
var keyvaultSettings = {
 name: 'kv-${SystemName}-${EnvName}' 
}
var loadTestingSettings = {
  name: 'lt-${SystemName}-${EnvName}'
  location: 'australiaeast'
}
var webAppsLocation = {
  location: EnvName == 'dev' ? 'southafricanorth' : defaultLocation
}
var appConfigurationStoreSettings = {
  name: 'appcs-${SystemName}-${EnvName}'
  skuName: 'standard'
}
var functionAppSettings = {
  name: 'fa-${SystemName}-${EnvName}'
}

resource virtualNetwork 'Microsoft.Network/virtualNetworks@2021-05-01' = {
  name: 'vnet-${SystemName}-${EnvName}'
  location: webAppsLocation.location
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
          serviceEndpoints: [
            {
              service: 'Microsoft.Web'
              locations:[
                '*'
              ]
            }
          ]
        }
      }
      {
        name: 'externalSubnet'
        properties: {
          addressPrefix: '10.0.1.0/24'
          serviceEndpoints: [
            {
              service: 'Microsoft.Web'
              locations:[
                '*'
              ]
            }
          ]
        }
      }
    ]
  }
}

resource managementSubnet 'Microsoft.Network/virtualNetworks/subnets@2021-05-01' existing = {
  parent: virtualNetwork
  name: 'managementSubnet'
}

resource externalSubnet 'Microsoft.Network/virtualNetworks/subnets@2021-05-01' existing = {
  parent: virtualNetwork
  name: 'externalSubnet'
}

resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' ={
  name: 'mi-${SystemName}-${EnvName}'
  location:defaultLocation 
}

resource hostingPlan 'Microsoft.Web/serverfarms@2021-02-01' = {
  name: hostingPlanName
  location: webAppsLocation.location
  sku: {
    name: 'B1'
    capacity: 1
  }
}

resource automationFunctionApps 'Microsoft.Web/sites@2021-02-01' =  {
  name: functionAppSettings.name
  location: webAppsLocation.location
  kind: 'functionapp'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities:{
      '${managedIdentity.id}':{}
    }
  }
  properties:{
    serverFarmId: hostingPlan.id
    siteConfig:{
      appSettings:[
        {
          name:'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: AppInsights.properties.ConnectionString
        }
        {
          name: 'AppConfigurationConnectionString'
          value: appConfigurationStore.listKeys().value[0].connectionString
        }
      ]
   }
  }
}

module createWorkflowHostWebSite 'WebSite.bicep' = {
  name: 'managmentWebSite'
  params: {
    serverFarmId: hostingPlan.id
    defaultLocation: webAppsLocation.location
    siteName: WorkflowHostSiteSettings.name
    siteSecurity:{
      externalFacing: false
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
  }
}

module createApiWebSite 'WebSite.bicep' = {
  name: 'apiWebSite'
  params: {
    serverFarmId: hostingPlan.id
    siteName: apiSiteSettings.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      externalFacing: true
      accessibleVnetId: externalSubnet.id
      vnetName: externalSubnet.name
    }
  }
}

module applicationGateway 'ApplicationGateway.bicep' = {
  name: 'applicationGateway'
  params: {
    envName: EnvName
    systemName: SystemName
    apiHostName: apiWebSite.properties.defaultHostName
    location: webAppsLocation.location
    identityId:managedIdentity.id
    keyvaultUri:keyvault.properties.vaultUri
  }
}

resource workflowHostWebSite 'Microsoft.Web/sites@2021-02-01'  existing = {
  name: WorkflowHostSiteSettings.name
}

resource apiWebSite 'Microsoft.Web/sites@2021-02-01' existing = {
  name: apiSiteSettings.name
}

resource storageAccount 'Microsoft.Storage/storageAccounts@2021-06-01' existing = {
  name: storageSettings.name
}

resource appConfigurationStore 'Microsoft.AppConfiguration/configurationStores@2022-05-01' =  {
  name: appConfigurationStoreSettings.name
  location: defaultLocation
  sku: {
    name: appConfigurationStoreSettings.skuName
  }
}

resource workflowHostWebSiteConfiguration 'Microsoft.Web/sites/config@2021-02-01' = {
  name: 'appsettings'
  parent: workflowHostWebSite
  properties:{
    APPLICATIONINSIGHTS_CONNECTION_STRING: AppInsights.properties.ConnectionString
    'Settings:StorageConnectionString': 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${listKeys(storageAccount.id, storageAccount.apiVersion).keys[0].value}'
    'Settings:OHEICSAccessKey': OHEICS.AccessKey
    'Settings:OHEICSApplicationId': OHEICS.ApplicationId
    'Settings:OHEICSMrDAccessKey': OHEICS.MrDAccessKey
    'Settings:OHEICSMrDApplicationId': OHEICS.MrDApplicationId
    'Settings:OHEICSUberAccessKey': OHEICS.UberEatsAccessKey
    'Settings:OHEICSUberApplicationId': OHEICS.UberEatsApplicationId
    'Settings:OHEICSClient' : OHEICS.Client
    'Settings:OHEICSContactEmail' : OHEICS.ContactEmail
    'Settings:MrDClient' : MrD.Client
    'Settings:MrDPassword': MrD.Password
    'Settings:MrDUserName': MrD.Username
    'Settings:UberEatsLogin': Uber.Login
    'Settings:UberEatsClient': Uber.Client
    'Settings:UberClientId': Uber.Id
    'Settings:UberClientSecret': Uber.Secret
  }
}

resource apiWebSiteConfiguration 'Microsoft.Web/sites/config@2021-02-01' = {
  name: 'appsettings'
  parent: apiWebSite
  properties:{
    APPLICATIONINSIGHTS_CONNECTION_STRING: AppInsights.properties.ConnectionString
    'Settings:StorageConnectionString': 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${listKeys(storageAccount.id, storageAccount.apiVersion).keys[0].value}'
    'Settings:ApiKey': ApiKey
    'Settings:UsernamePasswords:MrD' : MrD.ApiPassword
    'Settings:UberClientSecret': Uber.Secret
  }
}

module storage 'Storage.bicep' = {
  name: 'StorageModule'
  params: {
    storageName: storageSettings.name
    systemName: SystemName
    defaultLocation: webAppsLocation.location
  }
}

resource keyvault 'Microsoft.KeyVault/vaults@2021-06-01-preview' = {
  name: keyvaultSettings.name
  location: defaultLocation
  properties: {
    sku: {
      family: 'A'
      name: 'standard'
    }
    tenantId: subscription().tenantId
    accessPolicies: [
        {
          objectId: managedIdentity.properties.principalId
          tenantId: subscription().tenantId
          permissions: {
            certificates:[
              'get'
              'list'
            ]
            secrets:[
              'get'
            ]
          }
        }
        {
          objectId: ServiceConnectionObjectId
          tenantId: subscription().tenantId
          permissions: {
            secrets:[
              'get'
              'list'
            ]
          }
        }
    ]
  }
}

resource logAnalyticalWorkspace 'Microsoft.OperationalInsights/workspaces@2021-06-01' = {
  name: 'la-${SystemName}-${EnvName}'
  location: defaultLocation
  properties:{
    retentionInDays: 30
    sku: {
      name: 'PerGB2018'
    }
    workspaceCapping:{
      dailyQuotaGb: 2
    }
  }
}

resource criticalActionGroup 'Microsoft.Insights/actionGroups@2022-04-01' = {
  name: 'ag-critical-alerts'
  location: 'global'
  properties:{
    enabled: true
    groupShortName: 'Critical'
    emailReceivers: [
      {
        name: 'Dirk Koekemoer'
        emailAddress: 'dirkk@whopper.co.za'
      }
    ]
  }
}

resource alertLoggingCapReached 'Microsoft.Insights/scheduledQueryRules@2021-08-01'= {
  name: 'LoggingCapReached'
  location: defaultLocation
  properties:{
    actions: {
      actionGroups: [
        criticalActionGroup.id
      ]
    }
    scopes: [
      logAnalyticalWorkspace.id
    ]
    severity: 0
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    criteria: {
      allOf: [
        {
          query: '_LogOperation | where Operation =~ "Data collection stopped" | where Detail contains "OverQuota"\n'
          timeAggregation: 'Count'
          resourceIdColumn: '_ResourceId'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods:{
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
  }
    
}

resource AppInsights 'Microsoft.Insights/components@2020-02-02' ={
  name: 'ai-${SystemName}-${EnvName}'
  location: defaultLocation
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticalWorkspace.id

  }
}

resource loadTestService 'Microsoft.LoadTestService/loadTests@2021-12-01-preview' = {
  name: loadTestingSettings.name
  location: loadTestingSettings.location
}

module workbooks 'Workbooks.bicep' = {
  name: 'workbooks'
  params: {
    workspaceId: logAnalyticalWorkspace.id
    location:defaultLocation
    storageAccountName: storageSettings.name
  }
}

output apiName string = apiWebSite.name
output workflowHostName string = workflowHostWebSite.name
output publicIpAddress string = applicationGateway.outputs.publicIpAddress
output sasToken string = workbooks.outputs.sasToken
