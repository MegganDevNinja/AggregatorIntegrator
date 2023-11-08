param defaultLocation string = resourceGroup().location
param EnvName string = 'dev'
param AppServicePlan string = 'B1'
param WorkflowAppServicePlan string = 'B1'
param DeployWorkflowAppServicePlan bool
var SystemName = 'aggint'
var hostingPlanName = 'plan-${SystemName}-${EnvName}'
var workflowHostingPlanName = 'plan-${SystemName}-workflowhost-${EnvName}'
var WorkflowHostSiteSettings = {
  name: 'wa-${SystemName}-workflowhost-${EnvName}'
}
var apiSiteSettings = {
  name: 'wa-${SystemName}-api-${EnvName}'
}
var mrDHost = {
  name: 'wa-${SystemName}-MrD-${EnvName}'
}
var uberEatsHost = {
  name: 'wa-${SystemName}-UberEats-${EnvName}'
}
var tracingHost = {
  name: 'wa-${SystemName}-Tracing-${EnvName}'
}
var kioskHost = {
  name: 'wa-${SystemName}-Kiosk-${EnvName}'
}
var storageSettings = {
  name: 'st${SystemName}${EnvName}'
}
var keyvaultSettings = {
  name: 'kv-${SystemName}-${EnvName}'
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
var devopsServicePrincipalId = 'efab129c-2a62-45fc-a235-a4c14a79860e'
var stefObjectId = 'a751cec4-4e4c-46ee-b1ac-ce884f2eaada'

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
              locations: [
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
              locations: [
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

resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' = {
  name: 'mi-${SystemName}-${EnvName}'
  location: defaultLocation
}

resource hostingPlan 'Microsoft.Web/serverfarms@2021-02-01' = {
  name: hostingPlanName
  location: webAppsLocation.location
  sku: {
    name: AppServicePlan
    capacity: 1
  }
}

resource workflowHostingPlan 'Microsoft.Web/serverfarms@2021-02-01' = if(DeployWorkflowAppServicePlan) {
  name: workflowHostingPlanName
  location: webAppsLocation.location
  sku: {
    name: WorkflowAppServicePlan
    capacity: 1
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

resource storageAccount 'Microsoft.Storage/storageAccounts@2021-06-01' existing = {
  name: storageSettings.name
}

resource automationFunctionApps 'Microsoft.Web/sites@2021-02-01' = {
  name: functionAppSettings.name
  location: webAppsLocation.location
  kind: 'functionapp'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: hostingPlan.id
    httpsOnly: true
    siteConfig: {
      minTlsVersion: '1.2'
      alwaysOn: true
      ftpsState: 'Disabled'
      netFrameworkVersion: 'v6.0'
      appSettings: [
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: AppInsights.properties.ConnectionString
        }
        {
          name: 'AppConfigurationConnectionString'
          value: appConfigurationStore.listKeys().value[0].connectionString
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name:'FUNCTIONS_WORKER_RUNTIME'
          value:'dotnet'
        }
        {
          name: 'AzureWebJobsStorage'
          value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${listKeys(storageAccount.id, storageAccount.apiVersion).keys[0].value}'
        }
      ]
    }
  }
}

module apiSite 'Websites.bicep' = {
  name:apiSiteSettings.name
  params:{
    serverFarmId:hostingPlan.id
    siteName:apiSiteSettings.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: externalSubnet.id
      vnetName: externalSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

module workflowHostSite 'Websites.bicep' = {
  name:WorkflowHostSiteSettings.name
  params:{
    serverFarmId: DeployWorkflowAppServicePlan ? workflowHostingPlan.id : hostingPlan.id
    siteName:WorkflowHostSiteSettings.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

module mrDHostSite 'Websites.bicep' = {
  name:mrDHost.name
  params:{
    serverFarmId:hostingPlan.id
    siteName:mrDHost.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

module uberEatsHostSite 'Websites.bicep' = {
  name:uberEatsHost.name
  params:{
    serverFarmId:hostingPlan.id
    siteName:uberEatsHost.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

module tracingHostSite 'Websites.bicep' = {
  name:tracingHost.name
  params:{
    serverFarmId:hostingPlan.id
    siteName:tracingHost.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

module kioskHostSite 'Websites.bicep' = {
  name:kioskHost.name
  params:{
    serverFarmId:hostingPlan.id
    siteName:kioskHost.name
    defaultLocation: webAppsLocation.location
    siteSecurity:{
      accessibleVnetId: managementSubnet.id
      vnetName: managementSubnet.name
    }
    connectionStrings:{
      AppInsights: AppInsights.properties.ConnectionString
      AppConfiguration: appConfigurationStore.listKeys().value[0].connectionString
    }
  }
}

resource apiCreatedSite 'Microsoft.Web/sites@2022-03-01' existing = {
  name: apiSite.name
}

resource workflowHostCreatedSite 'Microsoft.Web/sites@2022-03-01' existing = {
  name: workflowHostSite.name
}

resource mrDHostCreatedSite  'Microsoft.Web/sites@2022-03-01' existing = {
  name: mrDHost.name
}

resource uberEatsHostCreatedSite  'Microsoft.Web/sites@2022-03-01' existing = {
  name: uberEatsHost.name
}

resource tracingHostCreatedSite  'Microsoft.Web/sites@2022-03-01' existing = {
  name: tracingHost.name
}

resource kioskHostCreatedSite  'Microsoft.Web/sites@2022-03-01' existing = {
  name: kioskHost.name
}

module applicationGateway 'ApplicationGateway.bicep' = {
  name: 'applicationGateway'
  params: {
    envName: EnvName
    systemName: SystemName
    apiHostName: apiCreatedSite.properties.defaultHostName
    location: webAppsLocation.location
    identityId: managedIdentity.id
    keyvaultUri: keyvault.properties.vaultUri
  }
}

resource appConfigurationStore 'Microsoft.AppConfiguration/configurationStores@2022-05-01' = {
  name: appConfigurationStoreSettings.name
  location: defaultLocation
  sku: {
    name: appConfigurationStoreSettings.skuName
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
          certificates: [
            'get'
            'list'
          ]
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: apiCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: workflowHostCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: mrDHostCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: uberEatsHostCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: tracingHostCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: kioskHostCreatedSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: automationFunctionApps.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: devopsServicePrincipalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
          certificates: [
            'get'
            'list'
            'update'
            'create'
            'import'
          ]
        }
      }
      {
        objectId: stefObjectId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
          certificates: [
            'get'
            'list'
            'update'
            'create'
            'import'
          ]
        }
      }
    ]
  }
}

resource logAnalyticalWorkspace 'Microsoft.OperationalInsights/workspaces@2021-06-01' = {
  name: 'la-${SystemName}-${EnvName}'
  location: defaultLocation
  properties: {
    retentionInDays: 30
    sku: {
      name: 'PerGB2018'
    }
    workspaceCapping: {
      dailyQuotaGb: 2
    }
  }
}

resource criticalActionGroup 'Microsoft.Insights/actionGroups@2022-04-01' = {
  name: 'ag-critical-alerts'
  location: 'global'
  properties: {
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

resource alertLoggingCapReached 'Microsoft.Insights/scheduledQueryRules@2021-08-01' = {
  name: 'LoggingCapReached'
  location: defaultLocation
  properties: {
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
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
  }

}

resource AppInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'ai-${SystemName}-${EnvName}'
  location: defaultLocation
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticalWorkspace.id

  }
}

module workbooks 'Workbooks.bicep' = {
  name: 'workbooks'
  params: {
    workspaceId: logAnalyticalWorkspace.id
    location: defaultLocation
    storageAccountName: storageSettings.name
    automation:{
      key: listKeys('${automationFunctionApps.id}/host/default',automationFunctionApps.apiVersion).functionKeys.default
      url: 'https://${automationFunctionApps.properties.defaultHostName}/api/'
    }
  }
}

output apiName string = apiSite.name
output workflowHostName string = workflowHostSite.name
output mrDHostName string = mrDHostSite.name
output uberEatsHostName string = uberEatsHostSite.name
output tracingHostName string = tracingHostSite.name
output kioskHostName string = kioskHostSite.name
output automationName string = functionAppSettings.name
output publicIpAddress string = applicationGateway.outputs.publicIpAddress
output sasToken string = workbooks.outputs.sasToken
output hostname string = automationFunctionApps.properties.defaultHostName
