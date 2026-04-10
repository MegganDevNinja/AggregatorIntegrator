param managedIdentity object
param apiCreatedSite object
param workflowHostCreatedSite object
param mrDHostCreatedSite object
param uberEatsHostCreatedSite object
param tracingHostCreatedSite object
param automationFunctionApps object
param devopsServicePrincipalId string
param stefanObjectId string
param megganObjectId string
param mickyleObjectId string
param prodFunctionAppObjectId string
param aggregatorIntegratorAppObjectId string


output  DevAccessPolicies array = [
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
    objectId: stefanObjectId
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
    objectId: megganObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
    objectId: mickyleObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
    objectId: prodFunctionAppObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
        'list'
      ]
    }
  }
  {
    objectId: aggregatorIntegratorAppObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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


output  ProdAccessPolicies array = [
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
    objectId: automationFunctionApps.identity.principalId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
    objectId: stefanObjectId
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
    objectId: megganObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
    objectId: mickyleObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
    objectId: aggregatorIntegratorAppObjectId
    tenantId: subscription().tenantId
    permissions: {
      secrets: [
        'get'
        'set'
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
