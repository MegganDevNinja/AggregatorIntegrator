param storageName string
param systemName string
param defaultLocation string = resourceGroup().location

resource storageAccount 'Microsoft.Storage/storageAccounts@2021-06-01' = {
  name: storageName
  location: defaultLocation
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
}

resource tableService 'Microsoft.Storage/storageAccounts/tableServices@2021-06-01' = {
  name: 'default'
  parent: storageAccount
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2022-09-01' = {
  name: 'default'
  parent: storageAccount
}

resource queueService 'Microsoft.Storage/storageAccounts/queueServices@2021-06-01' = {
  name: 'default'
  parent: storageAccount
}

var tables = [
  'nservicebus'
  'orders'
  'oheicsstores'
  'storehours'
  'nOrders'
  'subscriptions'
  'orderprocessordelay'
  'apidelay'
  'mrdprocessordelay'
  'ubereatsprocessordelays'
  'tracingprocessordelay'
]

var queues = [
  '${systemName}-tracing'
  '${systemName}-error'
  '${systemName}-audit'
  'orderprocessor'
  'mrdprocessor'
  'ubereatsprocessor'
  'poisonqueue'
  'tracingprocessor'
]

var containers = [
  'mrdprocessordelay'
  'apidelay'
  'ubereatsprocessordelays'
  'tracingprocessordelay'
  'orderprocessordelay'
]

resource tableResources 'Microsoft.Storage/storageAccounts/tableServices/tables@2021-06-01' = [for table in tables: {
  name: table
  parent: tableService
}]

resource queueResources 'Microsoft.Storage/storageAccounts/queueServices/queues@2021-06-01' = [for queue in queues: {
  name: queue
  parent: queueService
}]

resource containerResources 'Microsoft.Storage/storageAccounts/blobServices/containers@2022-09-01' = [for container in containers: {
  name: container
  parent: blobService
}]
