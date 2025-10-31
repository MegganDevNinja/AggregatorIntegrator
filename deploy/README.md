# Deployment Documentation

This folder contains all deployment configurations, scripts, and pipelines for the Aggregator Integrator system.

## 📁 Folder Structure

```
deploy/
├── README.md                      # This file
├── Release.yaml                   # Main release pipeline (triggers on main branch)
├── Release-Kiosk.yaml             # Kiosk-specific release pipeline (triggers on kiosk-main)
├── CreateCertificates.yml         # SSL certificate management pipeline
├── Environment.yml                # Main environment deployment template
├── Environment-Kiosk.yml          # Kiosk environment deployment template
├── environment/                   # Infrastructure as Code (Bicep templates)
│   ├── Infrastructure.bicep       # Core infrastructure
│   ├── ApplicationGateway.bicep   # Application Gateway configuration
│   ├── Storage.bicep              # Azure Storage resources
│   ├── Websites.bicep             # App Services and Function Apps
│   ├── Workbooks.bicep            # Azure Monitor Workbooks
│   ├── Readme.md                  # Local development instructions
│   ├── BicepVariables/            # Bicep variable files per environment
│   └── kiosk/                     # Kiosk-specific infrastructure
├── settings/                      # Environment-specific settings
│   ├── dev.yaml                   # Development environment settings
│   └── prod.yaml                  # Production environment settings
└── autocert/                      # Automated certificate renewal
    ├── az-auth.ps1                # Azure authentication script
    ├── az-renew-cert.ps1          # Certificate renewal script
    └── cleanup.ps1                # Certificate cleanup script
```

---

## 🚀 Quick Start

### Prerequisites
- Azure CLI installed and authenticated
- Appropriate Azure subscription access
- PowerShell 7+ (for scripts)

### Deploy to Development

1. **Login to Azure:**
   ```powershell
   az login
   az account set --subscription 'BK Dev/Test'
   ```

2. **Deploy Infrastructure:**
   ```powershell
   cd deploy/environment
   az deployment group create `
     --resource-group aggint-dev `
     --template-file .\Infrastructure.bicep
   ```

3. **Deploy Application:**
   - Push to `main` branch to trigger Release.yaml pipeline
   - Or manually run the Release pipeline in Azure DevOps

### Deploy to Production

1. **Use Release Pipeline:**
   - Deployments to production are automated via Azure DevOps pipelines
   - Triggered automatically on merge to `main` branch
   - Requires approval gates

2. **Manual Override (Emergency Only):**
   ```powershell
   az deployment group create `
     --resource-group aggint-prod `
     --template-file .\Infrastructure.bicep
   ```

---

## 📋 Deployment Pipelines

### Main Release Pipeline (`Release.yaml`)

**Triggers:** Commits to `main` branch

**Stages:**
1. **Build** - Compiles all projects and creates artifacts
   - API
   - WorkflowHost
   - MrDHost
   - UberEatsHost
   - TracingHost
   - Automation (Azure Functions)

2. **Dev** - Deploys to development environment
   - Uses `settings/dev.yaml`
   - App Service Plan: B1
   - Auto-deploys on successful build

3. **Prod** - Deploys to production environment
   - Uses `settings/prod.yaml`
   - App Service Plan: B3
   - Requires Dev stage success
   - Manual approval gate (recommended)

### Kiosk Release Pipeline (`Release-Kiosk.yaml`)

**Triggers:** Commits to `kiosk-main` branch

**Deploys:**
- API
- WorkflowHost
- KioskHost
- TracingHost
- Automation

**Note:** Separate pipeline for kiosk-specific deployments to isolate kiosk changes from main application.

### Certificate Management (`CreateCertificates.yml`)

**Purpose:** Automated SSL certificate provisioning and renewal

**Uses:**
- `autocert/az-auth.ps1` - Azure authentication
- `autocert/az-renew-cert.ps1` - Certificate renewal logic
- `autocert/cleanup.ps1` - Old certificate cleanup

---

## 🏗️ Infrastructure as Code

### Bicep Templates (`environment/`)

All infrastructure is defined using Azure Bicep templates for reproducibility and version control.

#### Main Templates

**Infrastructure.bicep**
- Core resource group setup
- Networking
- Key Vault
- Application Insights
- Service Bus

**ApplicationGateway.bicep**
- Application Gateway configuration
- WAF rules
- SSL certificates
- Backend pools

**Storage.bicep**
- Storage accounts
- Blob containers
- Queues
- Tables

**Websites.bicep**
- App Service Plans
- App Services (API, WorkflowHost, etc.)
- Function Apps (Automation)
- Configuration and connection strings

**Workbooks.bicep**
- Azure Monitor Workbooks
- Custom dashboards and queries

#### Local Development

See [environment/Readme.md](./environment/Readme.md) for local Bicep deployment instructions.

---

## ⚙️ Environment Settings

### Development (`settings/dev.yaml`)

- Lower-tier resources (B1 App Service Plans)
- Development-specific feature flags
- Test API endpoints
- Reduced scaling limits

### Production (`settings/prod.yaml`)

- Production-tier resources (B3 App Service Plans)
- Production feature flags
- Live API endpoints
- Full scaling capabilities
- Enhanced monitoring

---

## 🔐 Certificate Management

### Automated Renewal

The `autocert/` folder contains PowerShell scripts for automated SSL certificate management:

**Process:**
1. **Authentication** (`az-auth.ps1`) - Authenticates with Azure using managed identity or service principal
2. **Renewal** (`az-renew-cert.ps1`) - Renews certificates before expiration
3. **Cleanup** (`cleanup.ps1`) - Removes expired certificates

**Scheduling:**
- Configured as an Azure Function or scheduled pipeline
- Runs weekly to check certificate expiration
- Auto-renews certificates expiring within 30 days

---

## 🎯 Deployment Environments

### Development (aggint-dev)
- **Purpose:** Feature testing and integration
- **Access:** All developers
- **Data:** Test/synthetic data only
- **Deployment:** Automatic on merge to `main`

### Staging (if applicable)
- **Purpose:** Pre-production validation
- **Access:** QA team and leads
- **Data:** Anonymized production data
- **Deployment:** Manual trigger or automatic from dev

### Production (aggint-prod)
- **Purpose:** Live customer-facing environment
- **Access:** Limited (leads only)
- **Data:** Real customer data
- **Deployment:** Automatic with approval gates

---

## 🔍 Troubleshooting

### Common Issues

#### Deployment Fails with "Resource Not Found"
```powershell
# Ensure resource group exists
az group create --name aggint-dev --location southafricanorth

# Verify you're using correct subscription
az account show
```

#### Bicep Validation Errors
```powershell
# Validate template before deployment
az deployment group validate `
  --resource-group aggint-dev `
  --template-file .\Infrastructure.bicep
```

#### Pipeline Fails on Build Step
- Check CI/CD logs in Azure DevOps
- Verify all project files are committed
- Ensure NuGet packages restore successfully

#### Certificate Renewal Fails
- Check Azure Key Vault permissions
- Verify managed identity has certificate permissions
- Review `az-renew-cert.ps1` logs

---

## 📚 Related Documentation

- **[Automated Processes](../docs/AUTOMATED_PROCESSES.md)** - CI/CD pipeline details
- **[Developer Getting Started](../docs/DEVELOPER_GETTING_STARTED.md)** - Local development setup
- **[Branch Policies](../docs/BRANCH_POLICIES.md)** - Git workflow and branching strategy

---

## 🛠️ Advanced Topics

### Manual Infrastructure Updates

To update specific resources without full redeployment:

```powershell
# Update only Application Gateway
az deployment group create `
  --resource-group aggint-prod `
  --template-file .\ApplicationGateway.bicep `
  --mode Incremental

# Update only Storage
az deployment group create `
  --resource-group aggint-prod `
  --template-file .\Storage.bicep `
  --mode Incremental
```

### Rollback Procedure

If a deployment causes issues:

1. **Via Pipeline:**
   - Revert the commit in source control
   - Pipeline will auto-deploy previous version

2. **Manual Rollback:**
   ```powershell
   # Swap deployment slots
   az webapp deployment slot swap `
     --resource-group aggint-prod `
     --name app-aggregator-prod `
     --slot staging `
     --target-slot production
   ```

### Scale Configuration

App Service Plans can be scaled manually:

```powershell
# Scale up (change tier)
az appservice plan update `
  --name plan-aggint-prod `
  --resource-group aggint-prod `
  --sku B3

# Scale out (increase instances)
az appservice plan update `
  --name plan-aggint-prod `
  --resource-group aggint-prod `
  --number-of-workers 3
```

---

## 📞 Support

For deployment issues:
- **Slack:** #devops-support
- **Azure DevOps:** Create a work item
- **On-call:** Check rotation schedule

---

## 🔄 Maintenance

### Regular Tasks
- **Weekly:** Review pipeline failures
- **Monthly:** Certificate expiration check
- **Quarterly:** Infrastructure cost optimization review

---

**Last Updated:** October 31, 2025  
**Maintained By:** DevOps Team
