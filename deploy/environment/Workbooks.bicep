
param location string = resourceGroup().location
param workspaceId string
param storageAccountName string
param baseTime string = utcNow('u')

@secure()
@metadata(
  {
    key: 'key for accessing function'
    url: 'full url to function including api and trailing forward slash'
  }
)
param automation object 

param workbookOperationsId string = '6ec91979-1bf5-4c5c-b766-541a4cd1fb64'
param workbookMenusId string = '65b3ecfa-7668-41b9-8034-614824d06cd9'

resource storageAccount 'Microsoft.Storage/storageAccounts@2021-09-01' existing = {
   name: storageAccountName
}

var sasConfig = {
  canonicalizedResource: '/blob/${storageAccount.name}/lookup'
  signedResource: 'c'
  signedPermission: 'r'
  signedExpiry: dateTimeAdd(baseTime,'P3Y')
}

var sasToken = storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken
var newLine = '\r\n'

var busiestStoreQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@\"{0}lookup/stores.csv?{1}\"] with (format=\"csv\");
AppEvents
| extend state = tostring(Properties[\'State\'])
| extend isSuccess = tostring(iff([\'state\'] == \'Complete\', true, false))
| extend orderId = tostring(Properties[\'Id\'])
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| summarize max(TimeGenerated),  aggSuccess=arg_max(isSuccess,*), aggStoreId = arg_max(storeId,*)  by orderId
| where aggSuccess == true
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| summarize Orders = count() by name
| project ['Store'] = name, Orders
'''

var busiestStoreQueryWithSasToken = format(busiestStoreQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken)

var workbookContentOperations = {
  version: 'Notebook/1.0'
  items: [
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: 'let orderDetails = AppEvents \n| where Name contains \'Order tracking\'\n| extend orderId = tostring(Properties[\'Id\'])\n| extend data = Properties[\'Data\']\n| extend items = todynamic(tostring(data.Items))\n| extend item = todynamic(tostring(items[0]))\n| extend sku = tostring(item.Sku)\n| where sku <> \'\' ;\n AppEvents\n| where Name contains \'Order tracking\'\n| extend state = tostring(Properties[\'State\'])\n| extend orderId = tostring(Properties[\'Id\'])\n| extend Aggregator = tostring(Properties[\'Aggregator\'])\n| extend isSuccess = iff([\'state\'] == \'Complete\', true, false)\n| extend isFailed = iff([\'state\'] == \'Complete\', false, true)\n| join kind=leftouter(orderDetails)\non $left.orderId == $right.orderId\n| summarize arg_max(TimeGenerated, isSuccess) by orderId, Aggregator \n| summarize Total = countif(isSuccess == true or isSuccess == false),\n            Success = countif(isSuccess == true),\n            Failed = countif(isSuccess == false) by Aggregator'
        size: 1
        title: 'Order by Aggregator'
        noDataMessage: 'No Data for time peroid'
        timeContext: {
          durationMs: 86400000
        }
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
      }
      name: 'Orders by Aggregator'
    }
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: 'AppEvents${newLine}| extend state = tostring(Properties[\'State\'])${newLine}| extend orderId = tostring(Properties[\'Id\'])${newLine}| extend isSuccess = tostring(iff([\'state\'] == \'Complete\', true, false))${newLine}| extend isFailed = iff([\'state\'] == \'Complete\', false, true)${newLine}| extend success = iff([\'state\'] == \'Complete\', \'Success\', \'Failure\')${newLine}| summarize arg_max(TimeGenerated, success) by orderId${newLine}| summarize count() by success${newLine}| render piechart'
        size: 0
        title: 'Success and Failure Overview'
        noDataMessage: 'No Orders for time peroid'
        timeContext: {
          durationMs: 86400000
        }
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
      }
      name: 'Success and Failure Overview'
    }
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: 'AppEvents${newLine}| extend state = tostring(Properties[\'State\'])${newLine}| extend orderId = tostring(Properties[\'Id\'])${newLine}| extend isSuccess = tostring(iff([\'state\'] == \'Complete\', true, false))${newLine}| extend isFailed = iff([\'state\'] == \'Complete\', false, true)${newLine}| extend success = iff([\'state\'] == \'Complete\', 1, 0)${newLine}| summarize arg_max(TimeGenerated, success) by orderId${newLine}| summarize Success = countif(success == 1), ${newLine}            Failed = countif(success == 0) by bin(TimeGenerated, 5m)${newLine}| render timechart  '
        size: 0
        title: 'Success and Failure over time'
        noDataMessage: 'No Orders for time peroid'
        timeContext: {
          durationMs: 86400000
        }
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
      }
      name: 'Success and Failure over time'
    }
    {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'let storeNames = externaldata(storeId:string, name:string) [@${'"'}${storageAccount.properties.primaryEndpoints.blob}lookup/stores.csv?${sasToken}${'"'}] with (format=${'"'}csv${'"'});${newLine}AppEvents${newLine}| extend state = tostring(Properties[\'State\'])${newLine}| extend orderId = tostring(Properties[\'Id\'])${newLine}| extend isSuccess = tostring(iff([\'state\'] == \'Complete\', true, false))${newLine}| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)${newLine}| summarize arg_max(TimeGenerated, [\'state\'], isSuccess, storeId) by orderId${newLine}| where isSuccess == false${newLine}| summarize FailedOrders = count() by storeId, [\'state\']${newLine}| join kind=leftouter(storeNames) on $left.storeId == $right.storeId${newLine}| project Store = iff(isempty(storeId1), storeId, name), [\'Failed Orders\'] = FailedOrders, [\'Reason\'] = state'
          size: 0
          title: 'Order Failure by Store'
          noDataMessage: 'No failed orders for time peroid'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Order Failure by Store'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'let storeNames = externaldata(storeId:string, name:string) [@${'"'}${storageAccount.properties.primaryEndpoints.blob}lookup/stores.csv?${sasToken}${'"'}] with (format=${'"'}csv${'"'});${newLine}AppEvents| extend state = tostring(Properties[\'State\'])${newLine}| extend isSuccess = tostring(iff([\'state\'] == \'Complete\', true, false))${newLine}| extend orderId = tostring(Properties[\'Id\'])${newLine}| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)${newLine}| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)${newLine}| summarize arg_max(TimeGenerated, [\'state\'], isSuccess, storeId, aggregatorId) by orderId${newLine}| where isSuccess == false${newLine}| join kind=leftouter(storeNames) on $left.storeId == $right.storeId${newLine}| project DateAndTime = TimeGenerated, [\'Order No\'] = orderId, Store = iff(isempty(storeId1), storeId, name), Aggregator = aggregatorId, [\'Reason\'] = [\'state\']'
          size: 0
          title: 'Failed order Details'
          noDataMessage: 'No failed orders for time peroid'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Failed order Details'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: busiestStoreQueryWithSasToken
          size: 0
          title: 'Busiest Stores'
          noDataMessage: 'No orders for time peroid'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Busiest Stores'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'let storeNames = externaldata(storeId:string, name:string) [@${'"'}${storageAccount.properties.primaryEndpoints.blob}lookup/stores.csv?${sasToken}${'"'}] with (format=${'"'}csv${'"'});${newLine}let itemNames = externaldata(sku:string, name:string) [@${'"'}${storageAccount.properties.primaryEndpoints.blob}lookup/items.csv?${sasToken}${'"'}] with (format="csv");${newLine}AppEvents${newLine}| extend data = parse_json(tostring(Properties.Data)).Items${newLine}| extend storeId = parse_json(tostring(Properties.Data)).StoreId${newLine}| extend statusId = tostring(Properties[\'State\'])${newLine}| extend OrderData = parse_json([\'data\'])${newLine}| mv-expand OrderData${newLine}| summarize count() by tostring(OrderData.Sku), tostring(storeId), tostring(statusId)${newLine}|  join kind=inner itemNames on $left.OrderData_Sku == $right.sku${newLine}| join kind=inner storeNames on $left.storeId == $right.storeId${newLine}| project Store = name1, ItemName = iif(isempty(name), OrderData_Sku, name), Total=count_, Status = statusId${newLine}| where Status == "Complete"${newLine}| project-away Status'
          size: 0
          title: 'Trending Items'
          noDataMessage: 'No items for time peroid'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Trending Items'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'let storeNames = externaldata(storeId:string, name:string) [@${'"'}${storageAccount.properties.primaryEndpoints.blob}lookup/items.csv?${sasToken}${'"'}] with (format=${'"'}csv${'"'});${newLine}AppEvents${newLine}| extend state = tostring(Properties[\'State\'])${newLine}| extend isSuccess = tostring(iff([\'state\'] == "Complete", true, false))${newLine}| extend orderId = tostring(Properties[\'Id\'])${newLine}| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)${newLine}| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)${newLine}| summarize arg_max(TimeGenerated, [\'state\'], isSuccess, storeId, aggregatorId) by orderId${newLine}| where isSuccess == false${newLine}| join kind=leftouter(storeNames) on $left.storeId == $right.storeId${newLine}| project DateAndTime = TimeGenerated, [\'Order No\'] = orderId, Store = iff(isempty(storeId1), storeId, name), Aggregator = aggregatorId, [\'Reason\'] = [\'state\']' 
          size: 0
          title: 'Latest Orders'
          noDataMessage: 'No items for time peroid'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Latest Orders'
      }
    ]
    isLocked: false
    fallbackResourceIds: [
      workspaceId
    ]
}

var workbookContentMenus ={
  version: 'Notebook/1.0'
  items: [
      {
        type: 11
        content:{
          version: 'LinkItem/1.0'
          style:'bullets'
          links:[
            {
            id:''
            cellValue:'${automation.url}GenerateMenus?code=${automation.key}'
            linkTarget:'Url'
            linkLabel:'Update Menus'
            preText:''
            style:'link'
            }
          ]
        }
        name: 'Manual processes'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'AppTraces${newLine}| where OperationName == ${'"'}GenerateMenus${'"'}${newLine}| where Message !contains ${'"'}Menu type${'"'}${newLine}| project TimeGenerated, Message'
          size: 0
          title: 'Menu generations logs'
          noDataMessage: 'No messages for time period'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Menu Generation Logs'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: 'AppTraces${newLine}| where OperationName == ${'"'}GenerateMenus${'"'}${newLine}| where Message contains ${'"'}Menu type${'"'}${newLine}| project TimeGenerated, Message'
          size: 0
          title: 'Menu Generated Ids'
          noDataMessage: 'No menus generated'
          timeContext: {
            durationMs: 86400000
          }
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
        }
        name: 'Menu Generated Ids'
      }
    ]
    isLocked: false
    fallbackResourceIds: [
      workspaceId
    ]
}

resource workbookOperations 'Microsoft.Insights/workbooks@2021-08-01' = {
  name: workbookOperationsId
  location: location
  kind: 'shared'
  
  properties:{
    displayName:'Operational Dashboard Queries'
    serializedData: string(workbookContentOperations)
    sourceId: workspaceId
    category: 'workbook'
  }
}

resource workbookMenus 'Microsoft.Insights/workbooks@2021-08-01' = {
  name: workbookMenusId
  location: location
  kind: 'shared'
  properties:{
    displayName:'Menu operations'
    serializedData: string(workbookContentMenus)
    sourceId: workspaceId
    category: 'workbook'
  }
}

output sasToken string = sasToken

