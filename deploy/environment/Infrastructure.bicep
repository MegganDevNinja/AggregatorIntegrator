param ServiceConnectionObjectId string = 'NotProvided'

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
    name: 'B1'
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
    siteConfig: {
      alwaysOn: true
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

resource apiSite 'Microsoft.Web/sites@2021-02-01' = {
  name: apiSiteSettings.name
  location: webAppsLocation.location
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: hostingPlan.id
    clientAffinityEnabled: false
    httpsOnly: false
    siteConfig: {
      alwaysOn: true
      ftpsState: 'Disabled'
      http20Enabled: true
      use32BitWorkerProcess: false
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
          name: externalSubnet.name
          vnetSubnetResourceId: externalSubnet.id
        }
      ]
    }
  }
}

resource apiSiteConfig 'Microsoft.Web/sites/config@2022-03-01' = {
  name: 'appsettings'
  parent: apiSite
  properties: {
    APPLICATIONINSIGHTS_CONNECTION_STRING: AppInsights.properties.ConnectionString
    AppConfigurationConnectionString: appConfigurationStore.listKeys().value[0].connectionString
  }
}

resource workflowHostSite 'Microsoft.Web/sites@2021-02-01' = {
  name: WorkflowHostSiteSettings.name
  location: webAppsLocation.location
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: hostingPlan.id
    clientAffinityEnabled: false
    httpsOnly: true
    siteConfig: {
      alwaysOn: true
      ftpsState: 'Disabled'
      http20Enabled: true
      use32BitWorkerProcess: false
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
          name: managementSubnet.name
          vnetSubnetResourceId: managementSubnet.id
        }
      ]
    }
  }
}

resource workflowHostSiteConfig 'Microsoft.Web/sites/config@2022-03-01' = {
  name: 'appsettings'
  parent: workflowHostSite
  properties: {
    APPLICATIONINSIGHTS_CONNECTION_STRING: AppInsights.properties.ConnectionString
    AppConfigurationConnectionString: appConfigurationStore.listKeys().value[0].connectionString
  }
}

module applicationGateway 'ApplicationGateway.bicep' = {
  name: 'applicationGateway'
  params: {
    envName: EnvName
    systemName: SystemName
    apiHostName: apiSite.properties.defaultHostName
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
        objectId: apiSite.identity.principalId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
            'get'
            'list'
          ]
        }
      }
      {
        objectId: workflowHostSite.identity.principalId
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
        objectId: ServiceConnectionObjectId
        tenantId: subscription().tenantId
        permissions: {
          secrets: [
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

resource loadTestService 'Microsoft.LoadTestService/loadTests@2021-12-01-preview' = {
  name: loadTestingSettings.name
  location: loadTestingSettings.location
}

module workbooks 'Workbooks.bicep' = {
  name: 'workbooks'
  params: {
    workspaceId: logAnalyticalWorkspace.id
    location: defaultLocation
    storageAccountName: storageSettings.name
    automation:{
      key: 'automationFunctionApps.listKeys().functionKeys.default'
      url: 'https://automationFunctionApps.properties.defaultHostName/api/'
    }
  }
}

output apiName string = apiSite.name
output workflowHostName string = workflowHostSite.name
output automationName string = functionAppSettings.name
output publicIpAddress string = applicationGateway.outputs.publicIpAddress
output sasToken string = workbooks.outputs.sasToken
output hostname string = automationFunctionApps.properties.defaultHostName
//output functionApp object = automationFunctionApps.listKeys()
output test2 string = listKeys(automationFunctionApps.id,automationFunctionApps.apiVersion)
