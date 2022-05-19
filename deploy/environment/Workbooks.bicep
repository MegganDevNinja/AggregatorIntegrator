
param location string = resourceGroup().location
param workspaceId string

var workbookOrdersByAggregator = {
    'version': 'Notebook/1.0'
    'items': [
      {
        'type': 1
        'content': {
          'json': '## Operation Dashboard\n---\n\nOperational dashboard to monitor success and failure orders'
        }
        'name': 'text - 2'
      }
      {
        'type': 3
        'content': {
          'version': 'KqlItem/1.0'
          'query': 'let orderDetails = AppTraces \n| where Message contains \'Order tracking\'\n| extend orderId = tostring(Properties[\'Id\'])\n| extend data = Properties[\'Data\']\n| extend items = todynamic(tostring(data.Items))\n| extend item = todynamic(tostring(items[0]))\n| extend sku = tostring(item.Sku)\n| where sku <> \'\';\nAppTraces\n| where Message contains \'Order tracking\'\n| extend state = tostring(Properties[\'State\'])\n| extend orderId = tostring(Properties[\'Id\'])\n| extend Aggregator = tostring(Properties[\'Aggregator\'])\n| extend isSuccess = iff([\'state\'] == \'Complete\', true, false)\n| extend isFailed = iff([\'state\'] == \'Complete\', false, true)\n| join kind=leftouter(orderDetails)\non $left.orderId == $right.orderId\n| summarize arg_max(TimeGenerated, isSuccess) by orderId, Aggregator \n| summarize Total = countif(isSuccess == true or isSuccess == false),\n            Success = countif(isSuccess == true),\n            Failed = countif(isSuccess == false) by Aggregator'
          'size': 1
          'timeContext': {
            'durationMs': 86400000
          }
          'queryType': 0
          'resourceType': 'microsoft.operationalinsights/workspaces'
        }
        'name': 'Orders by Aggregator'
      }
    ]
    'isLocked': false
    'fallbackResourceIds': [
      workspaceId
    ]
}

resource workbook 'Microsoft.Insights/workbooks@2021-08-01' = {
  name: '6ec91979-1bf5-4c5c-b766-541a4cd1fb64'
  location: location
  kind: 'shared'
  properties:{
    displayName:'Operational Dashboard'
    serializedData: string(workbookOrdersByAggregator)
    sourceId: workspaceId
    category: 'workbook'
  }
}


