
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
var newLine = '\r\n'
var sasToken = storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken

var busiestStoreQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents
| extend state = tostring(Properties['State'])
| extend isSuccess = tostring(iff(['state'] == 'Complete', true, false))
| extend orderId = tostring(Properties['Id'])
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| where TimeGenerated {2}
| summarize max(TimeGenerated),  aggSuccess=arg_max(isSuccess,*), aggStoreId = arg_max(storeId,*)  by orderId
| where aggSuccess == true
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| summarize Orders = count() by name
| project ['Store'] = name, Orders
'''

var orderByAggregatorQuery = '''
let orderDetails = AppEvents 
| where Name contains 'Order tracking'
| extend orderId = tostring(Properties['Id'])
| extend data = Properties['Data']
| extend items = todynamic(tostring(data.Items))
| extend item = todynamic(tostring(items[0]))
| extend sku = tostring(item.Sku)
| where sku <> '' ;
 AppEvents
| where Name contains 'Order tracking'
| extend state = tostring(Properties['State'])
| extend orderId = tostring(Properties['Id'])
| extend Aggregator = tostring(Properties['Aggregator'])
| extend isSuccess = iff(['state'] == 'Complete', true, false)
| extend isFailed = iff(['state'] == 'Complete', false, true)
| join kind=leftouter(orderDetails)
on $left.orderId == $right.orderId
| where TimeGenerated {timeRange}
| summarize max(TimeGenerated), aggSuccess=arg_max(isSuccess,*), aggAggregator=arg_max(Aggregator,*) by orderId
| summarize Total = countif(aggSuccess == true or aggSuccess == false),
            Success = countif(aggSuccess == true),
            Failed = countif(aggSuccess == false) by aggAggregator
'''

var successAndFailureOverviewQuery = '''
AppEvents
| extend state = tostring(Properties['State'])
| extend orderId = tostring(Properties['Id'])
| extend isSuccess = tostring(iff(['state'] == 'Complete', true, false))
| where TimeGenerated {timeRange}
| summarize max(TimeGenerated), aggSuccess=arg_max(isSuccess,*) by orderId
| summarize count() by aggSuccess
| render piechart
'''

var successAndFailureOverTimeQuery = '''
AppEvents
| extend state = tostring(Properties['State'])
| extend orderId = tostring(Properties['Id'])
| extend isSuccess = tostring(iff(['state'] == 'Complete', true, false))
| where TimeGenerated {timeRange}
| summarize max(TimeGenerated), aggSuccess=arg_max(isSuccess,*) by orderId
| summarize Success = countif(aggSuccess == true), 
            Failed = countif(aggSuccess == false) by bin(TimeGenerated, 5m)
| render timechart  
'''

var orderFailureByStoreQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents
| extend state = tostring(Properties['State'])
| extend orderId = tostring(Properties['Id'])
| extend isSuccess = tostring(iff(['state'] == 'Complete', true, false))
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| where TimeGenerated {2}
| summarize max(TimeGenerated),  aggSuccess=arg_max(isSuccess,*), aggStoreId = arg_max(storeId,*) by orderId
| where aggSuccess == false
| summarize FailedOrders = count() by aggStoreId, ['state']
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| project Store = iff(isempty(storeId), storeId, name), ['Failed Orders'] = FailedOrders, ['Reason'] = state
'''

var failedOrderDetailsQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents| extend state = tostring(Properties['State'])
| extend isSuccess = tostring(iff(['state'] == 'Complete', true, false))
| extend orderId = tostring(Properties['Id'])
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)
| where TimeGenerated {2}
| summarize max(TimeGenerated),  aggSuccess=arg_max(isSuccess,*), aggStoreId = arg_max(storeId,*), aggAggregator = arg_max(aggregatorId, *) by orderId
| where aggSuccess == false
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| project DateAndTime = TimeGenerated, ['Order No'] = orderId, Store = iff(isempty(storeId2), aggStoreId, name), Aggregator = aggregatorId, ['Reason'] = ['state']
'''
var latestOrdersQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/items.csv?{1}"] with (format="csv");
AppEvents
| extend state = tostring(Properties[\'State\'])
| extend isSuccess = tostring(iff([\'state\'] == "Complete", true, false))
| extend orderId = tostring(Properties[\'Id\'])
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)
| where TimeGenerated {2}
| summarize arg_max(TimeGenerated, [\'state\'], isSuccess, storeId, aggregatorId) by orderId
| where isSuccess == false
| join kind=leftouter(storeNames) on $left.storeId == $right.storeId
| project DateAndTime = TimeGenerated, [\'Order No\'] = orderId, Store = iff(isempty(storeId1), storeId, name), Aggregator = aggregatorId, [\'Reason\'] = [\'state\']' 
'''

var workbookContentOperations = {
  version: 'Notebook/1.0'
  items: [
    {
      type: 9
      content: {
        version: 'KqlParameterItem/1.0'
        parameters: [
          {
            version: 'KqlParameterItem/1.0'
            name: 'timeRange'
            type: 4
            typeSettings: {
              selectableValues: [
                {
                  durationMs: 300000
                }
                {
                  durationMs: 900000
                }
                {
                  durationMs: 1800000
                }
                {
                  durationMs: 3600000
                }
                {
                  durationMs: 14400000
                }
                {
                  durationMs: 43200000
                }
                {
                  durationMs: 86400000
                }
                {
                  durationMs: 172800000
                }
                {
                  durationMs: 259200000
                }
                {
                  durationMs: 604800000
                }
                {
                  durationMs: 1209600000
                }
                {
                  durationMs: 2419200000
                }
                {
                  durationMs: 2592000000
                }
                {
                  durationMs: 5184000000
                }
                {
                  durationMs: 7776000000
                }
              ]
            }
            timeContext: {
              durationMs: 86400000
            }
            value: {
              durationMs: 86400000
            }
          }
        ]
        style: 'above'
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
      }
      name: 'time range'
    }
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: orderByAggregatorQuery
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
        query: successAndFailureOverviewQuery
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
        query: successAndFailureOverTimeQuery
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
          query: format(orderFailureByStoreQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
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
          query: format(failedOrderDetailsQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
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
          query: format(busiestStoreQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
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
          query: format(latestOrdersQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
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

