# Infrastructure Deployment - Local Development

This folder contains Azure Bicep templates for infrastructure deployment.

## 📋 Prerequisites

- Azure CLI installed ([Download](https://docs.microsoft.com/cli/azure/install-azure-cli))
- Azure subscription access
- Appropriate permissions in target resource group

## 🚀 Quick Start - Local Deployment

### 1. Authenticate with Azure

```powershell
az login
```

### 2. Select Subscription

```powershell
# List available subscriptions
az account list --output table

# Set active subscription
az account set --subscription 'BK Dev/Test'

# Verify current subscription
az account show
```

### 3. Deploy Infrastructure

```powershell
# Deploy to development environment
az deployment group create `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep

# Deploy with verbose output (for debugging)
az deployment group create `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep `
  --verbose
```

---

## 📁 Bicep Templates

### Infrastructure.bicep
Main infrastructure template that includes:
- Resource group configuration
- Networking (VNets, Subnets)
- Azure Key Vault
- Application Insights
- Service Bus
- References to other templates

### ApplicationGateway.bicep
- Application Gateway configuration
- WAF policies
- SSL certificates
- Backend pools and health probes

### Storage.bicep
- Storage accounts
- Blob containers (for menu files, logs)
- Queues (for message processing)
- Tables (for saga persistence)

### Websites.bicep
- App Service Plans
- App Services:
  - API
  - WorkflowHost
  - MrDHost
  - UberEatsHost
  - TracingHost
  - KioskHost (kiosk pipeline)
- Function Apps (Automation)
- App configuration and connection strings

### Workbooks.bicep
- Azure Monitor Workbooks
- Custom dashboards
- Log Analytics queries

---

## 🔧 Template Management

### Validate Template

Before deploying, validate the Bicep template:

```powershell
az deployment group validate `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep
```

### What-If Analysis

Preview changes before deployment:

```powershell
az deployment group what-if `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep
```

### Deploy Individual Templates

You can deploy templates individually for targeted updates:

```powershell
# Deploy only storage changes
az deployment group create `
  --resource-group aggint-dev `
  --template-file .\Storage.bicep

# Deploy only website changes
az deployment group create `
  --resource-group aggint-dev `
  --template-file .\Websites.bicep
```

---

## 🌍 Environments

### Development (aggint-dev)
```powershell
az deployment group create `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep
```

### Production (aggint-prod)
```powershell
# Use pipeline for production deployments (recommended)
# Or manually with confirmation:
az deployment group create `
  --resource-group aggint-prod `
  --template-file .\Infrastructure.bicep `
  --confirm-with-what-if
```

---

## 🐛 Troubleshooting

### Common Issues

#### "Resource group not found"
Create the resource group first:
```powershell
az group create --name aggint-dev --location southafricanorth
```

#### "Template validation failed"
Check Bicep syntax:
```powershell
az bicep build --file .\Infrastructure.bicep
```

#### "Insufficient permissions"
Verify you have Contributor or Owner role:
```powershell
az role assignment list --assignee <your-email> --resource-group aggint-dev
```

### View Deployment History

```powershell
# List recent deployments
az deployment group list `
  --resource-group aggint-dev `
  --output table

# Get details of specific deployment
az deployment group show `
  --resource-group aggint-dev `
  --name <deployment-name>
```

### Debug Deployment Failures

```powershell
# Get deployment operation details
az deployment operation group list `
  --resource-group aggint-dev `
  --name <deployment-name>
```

---

## 📚 Learn More

- [Azure Bicep Documentation](https://docs.microsoft.com/azure/azure-resource-manager/bicep/)
- [Azure CLI Reference](https://docs.microsoft.com/cli/azure/)
- [Main Deployment README](../README.md)

---

## 🔐 Security Notes

- Never commit secrets or connection strings to Bicep files
- Use Key Vault references for sensitive configuration
- Use Azure RBAC for access control
- Enable diagnostic logging for security auditing

---

**Last Updated:** October 31, 2025