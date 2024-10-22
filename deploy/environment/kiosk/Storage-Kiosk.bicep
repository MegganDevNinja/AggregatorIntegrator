param storageName string
param systemName string
param defaultLocation string = resourceGroup().location

resource storageAccount 'Microsoft.Storage/storageAccounts@2021-06-01' ={
  name: storageName
  location: defaultLocation
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
}

resource storageAccountTables 'Microsoft.Storage/storageAccounts/tableServices@2021-06-01' ={
  name: 'default'
  parent: storageAccount
}

resource storageAccountBlobService 'Microsoft.Storage/storageAccounts/blobServices@2022-09-01' = {
  name: 'default'
  parent: storageAccount
}

resource storageAccountTableNServiceBus 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' ={
  name: 'nservicebus'
  parent: storageAccountTables
}

resource cloudTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = {
  name: 'orders'
  parent: storageAccountTables
}

resource storesCloudTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = {
  name: 'oheicsstores'
  parent: storageAccountTables
}

resource storeHoursCloudTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = {
  name: 'storehours'
  parent: storageAccountTables
}

resource nOrdersCloudTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = {
  name: 'nOrders'
  parent: storageAccountTables
}

resource subscriptionsTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = {
  name: 'subscriptions'
  parent: storageAccountTables
}

resource storageAccountQueues 'Microsoft.Storage/storageAccounts/queueServices@2021-06-01' =  {
  name: 'default'
  parent: storageAccount
}

resource storageAccountQueuesTracing 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: '${systemName}-tracing'
  parent: storageAccountQueues
}

resource storageAccountQueuesMonitoring 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: '${systemName}-monitoring'
  parent: storageAccountQueues
}

resource storageAccountQueuesError 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: '${systemName}-error'
  parent: storageAccountQueues
}

resource storageAccountQueuesAudit 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: '${systemName}-audit'
  parent: storageAccountQueues
}

resource orderProcessor 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: 'orderprocessor'
  parent: storageAccountQueues
}

resource kioskProcessor 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: 'kioskprocessor'
  parent: storageAccountQueues
}

resource PoisonQueue 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: 'poisonqueue'
  parent: storageAccountQueues
}

resource tracingProcessor 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = {
  name: 'tracingprocessor'
  parent: storageAccountQueues
}

resource senderEndpoint 'Microsoft.Storage/storageAccounts/blobServices/containers@2022-09-01' = {
  name: 'apidelay'
  parent: storageAccountBlobService
}

resource kioskProcessorDelaysBlob 'Microsoft.Storage/storageAccounts/blobServices/containers@2022-09-01' = {
  name: 'kioskprocessordelay'
  parent: storageAccountBlobService
}

resource tracingProcessorDelayBlob 'Microsoft.Storage/storageAccounts/blobServices/containers@2022-09-01' = {
  name: 'tracingprocessordelay'
  parent: storageAccountBlobService
}

resource orderProcessorDelayBlob 'Microsoft.Storage/storageAccounts/blobServices/containers@2022-09-01' = {
  name: 'orderprocessordelay'
  parent: storageAccountBlobService
}

resource orderProcessorDelayTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2022-09-01' = {
  name: 'orderprocessordelay'
  parent: storageAccountTables
}

resource apiDelayTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2022-09-01' = {
  name: 'apidelay'
  parent: storageAccountTables
}

resource kioskProcessorDelayTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2022-09-01' = {
  name: 'kioskprocessordelay'
  parent: storageAccountTables
}

resource tracingOrderProcessorDelayTable 'Microsoft.Storage/storageAccounts/tableServices/tables@2022-09-01' = {
  name: 'tracingprocessordelay'
  parent: storageAccountTables
}

resource generatedMenus 'Microsoft.Storage/storageAccounts/tableServices/tables@2023-01-01' = {
  name: 'generatedmenus'
  parent: storageAccountTables
}




