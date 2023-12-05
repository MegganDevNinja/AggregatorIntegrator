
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
| extend state = tostring(Properties.Status)
| extend isSuccess = tostring(iff(state == 'Complete', true, false))
| extend orderId = tostring(Properties.OrderId)
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| where TimeGenerated {2}
| summarize max(TimeGenerated),  aggSuccess=arg_max(isSuccess,*), aggStoreId = arg_max(storeId,*)  by orderId
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| summarize Orders = count() by name
| where name != ""
| project ['Store'] = name, Orders
| sort by Orders desc
'''

var orderByAggregatorQuery = '''
let orderDetails = AppEvents
| where Name contains 'Order tracking'
| extend orderId = tostring(Properties.OrderId)
| extend data = Properties['Data']
| extend items = todynamic(tostring(data.Items))
| extend item = todynamic(tostring(items[0]))
| extend sku = tostring(item.Sku)
| where sku <> '' 
| distinct orderId;
 AppEvents
| where Name contains 'Order tracking'
| extend state = tostring(Properties.Status)
| extend orderId = tostring(Properties.OrderId)
| extend Aggregator = tostring(Properties['Aggregator'])
| extend isSuccess = iff(state == 'Declined' or state contains "failed", false, true)
| extend isComplete = iff(state == 'Complete', true, false)
| join kind=leftouter(orderDetails)
on $left.orderId == $right.orderId
| where TimeGenerated {timeRange} and Aggregator != ""
| distinct orderId, isSuccess, isComplete, Aggregator
| summarize Total = countif(isSuccess == false or isComplete == true),
            Success = countif(isComplete == true),
            Failed = countif(isSuccess == false) by Aggregator
| extend ['Success Rate'] = strcat(round(todouble(Success) * 100.0 / todouble(Total), 2), "%")
| extend ['Failure Rate'] = strcat(round(todouble(Failed) * 100.0 / todouble(Total), 2), "%")
| sort by Aggregator asc
'''

var successAndFailureOverviewQuery = '''
AppEvents
| extend state = tostring(Properties.Status)
| extend orderId = tostring(Properties.OrderId)
| extend isSuccess = tostring(iff(state == 'Complete', true, false))
| extend Aggregator = tostring(Properties['Aggregator'])
| where TimeGenerated {timeRange} and state == "Complete" or state contains "Failed" or state == "Declined"
| summarize max(TimeGenerated), aggSuccess=arg_max(isSuccess,*) by orderId
| summarize count() by aggSuccess
| render piechart
'''

var successAndFailureOverTimeQuery = '''
AppEvents
| extend state = tostring(Properties.Status)
| extend orderId = tostring(Properties.OrderId)
| extend isSuccess = tostring(iff(state == 'Complete', true, false))
| extend Aggregator = tostring(Properties.Aggregator)
| where TimeGenerated {timeRange} and state == "Complete" or state contains "Failed" or state == "Declined"
| summarize max(TimeGenerated), aggSuccess=arg_max(isSuccess,*) by orderId
| summarize ['Successful orders'] = countif(aggSuccess == true),
            ['Failed orders'] = countif(aggSuccess == false),
            ['Successful orders - {aggregator}'] = countif(aggSuccess == true and Aggregator == "{aggregator}"),
            ['Failed orders - {aggregator}'] = countif(aggSuccess == false and Aggregator == "{aggregator}")
            by bin(TimeGenerated, 5m)
| render timechart
'''

var orderFailureByStoreQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents
| extend state = tostring(Properties.Status)
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| extend error = tostring(parse_json(tostring(Properties.Data)).Error)
| extend reason = tostring(Properties.State)  
| extend orderId = tostring(Properties.OrderId)
| where state == "FailedSentToPoS" or state == "ConfirmationFailed" or state == "DeclineFailed" or state == "TimedOut"
| distinct orderId, state, storeId
| summarize Count = count() by storeId, state
| join kind=leftouter(storeNames) on $left.storeId == $right.storeId
| project Store = iff(isempty(name), storeId, name), ['Failed Orders'] = Count, Status = state
| sort by ['Failed Orders'] desc
'''

var failedOrderDetailsQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents
| extend orderId = tostring(Properties.OrderId)
| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)
| extend reason = tostring(Properties.Status)
| extend error = tostring(parse_json(tostring(Properties.Data)).Error)
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| extend Aggregator = tostring(Properties['Aggregator'])
| where reason == "Declined" or reason == "TimedOut" or reason contains "failed" or error != ""
| summarize Reasons = makelist(reason), arg_max(error, *), aggStoreId = arg_max(storeId,*) by orderId
| join kind=leftouter(storeNames) on $left.aggStoreId == $right.storeId
| project DateAndTime = TimeGenerated, Aggregator = Aggregator, ['Order No.'] = orderId, Store = iff(isempty(storeId), aggStoreId, name), Status = Reasons, Error = error
| sort by DateAndTime desc 
'''
var latestOrdersQuery = '''
let storeNames = externaldata(storeId:string, name:string) [@"{0}lookup/stores.csv?{1}"] with (format="csv");
AppEvents
| extend state = tostring(Properties.Status)
| extend isSuccess = tostring(iff(state == "Complete", true, false))
| extend orderId = tostring(Properties.OrderId)
| extend storeId = tostring(parse_json(tostring(Properties.Data)).StoreId)
| extend aggregatorId = tostring(parse_json(tostring(Properties)).Aggregator)
| where TimeGenerated {2} and state == "Complete"
| summarize arg_max(TimeGenerated, state, isSuccess, storeId, aggregatorId) by orderId
| join kind=leftouter(storeNames) on $left.storeId == $right.storeId
| project DateAndTime = TimeGenerated, Aggregator = aggregatorId, ['Order No'] = orderId, Store = iff(isempty(storeId1), storeId, name), ['Status'] = state
| sort by DateAndTime desc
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
            label: 'Time Range'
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
          {
            version: 'KqlParameterItem/1.0'
            name: 'aggregator'
            label: 'Aggregator (Graph only)'
            type: 2
            query: 'AppEvents${newLine}| extend Aggregator = tostring(Properties[\'Aggregator\']) ${newLine}| where  Aggregator == \'UberEats\' or Aggregator == \'MrD\'${newLine}| distinct Aggregator'
            typeSettings: {
              additionalResourceOptions: []
              showDefault: true
              selectableValues: [
                {
                  value: 'MrD'
                  label: 'MrD'
                }
                {
                  value: 'UberEats'
                  label: 'UberEats'
                }
              ]
            }
            timeContext: {
              durationMs: 0
            }
            timeContextFromParameter: 'timeRange'
            queryType: 0
            resourceType: 'microsoft.operationalinsights/workspaces'
            value: 'null'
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
        title: 'Order Breakdown by Aggregator'
        timeContextFromParameter: 'timeRange'
        noDataMessage: 'No Data for time period'
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
      }
      name: 'Order Breakdown by Aggregator'
    }
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: successAndFailureOverviewQuery
        size: 0
        title: 'Order Overview By Count'
        timeContextFromParameter: 'timeRange'
        noDataMessage: 'No Orders for time period'
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
        chartSettings: {
          seriesLabelSettings: [
            {
              seriesName: 'True'
              label: 'Successful orders'
            }
            {
              seriesName: 'False'
              label: 'Failed orders'
            }
          ]
        }
      }
      name: 'Order Overview By Count'
    }
    {
      type: 3
      content: {
        version: 'KqlItem/1.0'
        query: successAndFailureOverTimeQuery
        size: 0
        title: 'Order Overview By Time'
        timeContextFromParameter: 'timeRange'
        noDataMessage: 'No Orders for time period'
        queryType: 0
        resourceType: 'microsoft.operationalinsights/workspaces'
        chartSettings: {
          seriesLabelSettings: [
            {
              seriesName: 'Success'
              label: 'Successful orders'
            }
            {
              seriesName: 'Failed'
              label: 'Failed orders'
            }
          ]
        }
      }
      name: 'Order Overview By Time'
    }
    {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: format(orderFailureByStoreQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
          size: 0
          title: 'Order Failure by Store'
          timeContextFromParameter: 'timeRange'
          noDataMessage: 'No failed orders for time period'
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
          title: 'Failed Order Details'
          timeContextFromParameter: 'timeRange'
          noDataMessage: 'No failed orders for time period'
          showExportToExcel: true
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
          gridSettings: {
            filter: true
          }
        }
        name: 'Failed Order Details'
      }
      {
        type: 3
        content: {
          version: 'KqlItem/1.0'
          query: format(busiestStoreQuery,storageAccount.properties.primaryEndpoints.blob,storageAccount.listServiceSas(storageAccount.apiVersion, sasConfig).serviceSasToken,'{timeRange}')
          size: 0
          title: 'Busiest Stores'
          timeContextFromParameter: 'timeRange'
          noDataMessage: 'No orders for time period'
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
          timeContextFromParameter: 'timeRange'
          noDataMessage: 'No items for time period'
          showExportToExcel: true
          queryType: 0
          resourceType: 'microsoft.operationalinsights/workspaces'
          gridSettings: {
            filter: true
            sortBy: [
              {
                itemKey: 'DateAndTime'
                sortOrder: 2
              }
            ]
          }
          sortBy: [
            {
              itemKey: 'DateAndTime'
              sortOrder: 2
            }
          ]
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
      {
        type: 11
        content:{
          version: 'LinkItem/1.0'
          style:'bullets'
          links:[
            {
            id:''
            cellValue:'${automation.url}GenerateUberEatsMenus?code=${automation.key}'
            linkTarget:'Url'
            linkLabel:'Update Uber Menus'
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
          query: 'AppTraces${newLine}| where OperationName == ${'"'}GenerateUberEatsMenus${'"'}${newLine}| project TimeGenerated, Message'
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

