$storagContext = New-AzureStorageContext -Local
New-AzureStorageContainer -Name 'menu' -Context $storagContext
New-AzureStorageContainer -Name 'lookup' -Context $storagContext
New-AzureStorageContainer -Name 'images' -Context $storagContext
New-AzureStorageContainer -Name 'exportmenus' -Context $storagContext
New-AzureStorageQueue -name 'default' -Context $storagContext
New-AzureStorageQueue -name 'aggint-monitoring' -Context $storagContext
New-AzureStorageQueue -name 'aggint-error' -Context $storagContext
New-AzureStorageQueue -name 'aggint-audit' -Context $storagContext
New-AzureStorageQueue -name 'orderprocessor' -Context $storagContext
New-AzureStorageTable -Name 'default' -Context $storagContext
New-AzureStorageTable -Name 'nservicebus' -Context $storagContext
New-AzureStorageTable -Name 'orders' -Context $storagContext
New-AzureStorageTable -Name 'norders' -Context $storagContext
New-AzureStorageTable -Name 'subscriptions' -Context $storagContext