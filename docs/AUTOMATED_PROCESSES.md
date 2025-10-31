# Automated Processes & CI/CD Documentation

## Table of Contents
- [Overview](#overview)
- [CI/CD Pipeline Architecture](#cicd-pipeline-architecture)
- [Build Process](#build-process)
- [Testing Strategy](#testing-strategy)
- [Deployment Process](#deployment-process)
- [Automated Quality Gates](#automated-quality-gates)
- [Monitoring & Alerts](#monitoring--alerts)
- [Rollback Procedures](#rollback-procedures)

## Overview

Our CI/CD pipeline automates the software delivery process from code commit to production deployment, ensuring consistent quality and rapid feedback cycles.

### Key Principles
- **Continuous Integration**: Every commit triggers automated builds and tests
- **Continuous Deployment**: Successful builds automatically deploy to appropriate environments
- **Fail Fast**: Quick feedback on failures
- **Automated Quality Gates**: No manual quality checks before deployment
- **Infrastructure as Code**: All infrastructure defined in code

### Pipeline Tools
- **CI/CD Platform**: Azure DevOps Pipelines / GitHub Actions
- **Build Tool**: MSBuild / .NET CLI
- **Test Framework**: xUnit
- **Code Coverage**: Coverlet
- **Code Quality**: SonarQube
- **Security Scanning**: WhiteSource/Snyk
- **Container Registry**: Azure Container Registry
- **Deployment Target**: Azure App Services, Azure Functions

## CI/CD Pipeline Architecture

```
┌─────────────┐
│  Developer  │
│   Commits   │
└──────┬──────┘
       │
       ├─────────────────────────────────────┐
       │                                     │
       ▼                                     ▼
┌──────────────┐                    ┌─────────────────┐
│  Pull Request│                    │  Main/Develop   │
│   Pipeline   │                    │     Pipeline    │
└──────┬───────┘                    └────────┬────────┘
       │                                     │
       ▼                                     │
┌──────────────┐                            │
│ Build & Test │◄───────────────────────────┘
│   Validate   │
└──────┬───────┘
       │
       ├──► Code Quality Check (SonarQube)
       ├──► Security Scan (Snyk)
       ├──► Unit Tests
       ├──► Integration Tests
       └──► Code Coverage Check
       │
       ▼
┌──────────────┐
│  Artifacts   │
│  Published   │
└──────┬───────┘
       │
       ▼
┌──────────────┐
│   Deploy to  │
│   Staging    │
└──────┬───────┘
       │
       ├──► Smoke Tests
       ├──► Health Checks
       └──► Integration Tests
       │
       ▼
┌──────────────┐
│ Manual Gate  │ (Production only)
│  Approval    │
└──────┬───────┘
       │
       ▼
┌──────────────┐
│   Deploy to  │
│  Production  │
└──────┬───────┘
       │
       ├──► Blue-Green Deployment
       ├──► Smoke Tests
       ├──► Health Checks
       └──► Monitor Metrics
       │
       ▼
┌──────────────┐
│   Complete   │
└──────────────┘
```

## Build Process

### Trigger Events
- **PR Creation/Update**: Triggers validation pipeline
- **Merge to develop**: Triggers build and deploy to staging
- **Merge to main**: Triggers build and deploy to production
- **Scheduled**: Nightly builds for performance testing

### Build Steps

#### 1. **Environment Setup**
```yaml
- Checkout code
- Setup .NET SDK (version from global.json)
- Restore NuGet packages
- Setup Node.js (if needed)
```

#### 2. **Code Quality Pre-Check**
```yaml
- Run EditorConfig validation
- Check for formatting violations
- Verify no TODO/HACK comments in PR
```

#### 3. **Build**
```yaml
- Build solution in Release configuration
- Treat warnings as errors
- Enable nullable reference types
- Run Roslyn analyzers
```

#### 4. **Unit Tests**
```yaml
- Run all unit tests with code coverage
- Generate coverage reports
- Fail if coverage < 80%
- Publish test results
```

#### 5. **Integration Tests**
```yaml
- Start test dependencies (SQL, Redis, etc.)
- Run integration test suite
- Clean up test resources
- Publish results
```

#### 6. **Code Analysis**
```yaml
- Run SonarQube analysis
- Check quality gate status
- Fail on critical/blocker issues
- Generate reports
```

#### 7. **Security Scan**
```yaml
- Scan dependencies for vulnerabilities
- Check for secrets in code
- Validate OWASP compliance
- Fail on high/critical vulnerabilities
```

#### 8. **Package & Publish**
```yaml
- Create deployment package
- Tag with build number and commit SHA
- Push Docker images to registry
- Publish artifacts to pipeline
```

### Build Configuration

**azure-pipelines.yml** (example):
```yaml
trigger:
  branches:
    include:
      - main
      - develop
      - feature/*
  paths:
    exclude:
      - docs/**
      - README.md

pool:
  vmImage: 'windows-latest'

variables:
  buildConfiguration: 'Release'
  dotnetSdkVersion: '8.x'

stages:
- stage: Build
  displayName: 'Build and Test'
  jobs:
  - job: BuildJob
    displayName: 'Build'
    steps:
    - task: UseDotNet@2
      displayName: 'Use .NET SDK'
      inputs:
        packageType: 'sdk'
        version: $(dotnetSdkVersion)
    
    - task: DotNetCoreCLI@2
      displayName: 'Restore'
      inputs:
        command: 'restore'
        projects: '**/*.csproj'
    
    - task: DotNetCoreCLI@2
      displayName: 'Build'
      inputs:
        command: 'build'
        projects: '**/*.csproj'
        arguments: '--configuration $(buildConfiguration) --no-restore'
    
    - task: DotNetCoreCLI@2
      displayName: 'Test'
      inputs:
        command: 'test'
        projects: '**/*Tests.csproj'
        arguments: '--configuration $(buildConfiguration) --collect:"XPlat Code Coverage" --logger trx'
        publishTestResults: true
    
    - task: PublishCodeCoverageResults@1
      displayName: 'Publish Code Coverage'
      inputs:
        codeCoverageTool: 'Cobertura'
        summaryFileLocation: '$(Agent.TempDirectory)/**/*coverage.cobertura.xml'
```

## Testing Strategy

### Test Pyramid

```
        ┌───────────┐
       /   Manual   \     10%
      /   & E2E      \
     /_________________\
    /                   \
   /   Integration Tests \   20%
  /                       \
 /_________________________\
/                           \
/       Unit Tests           \   70%
/_____________________________\
```

### Test Types

#### Unit Tests
- **Purpose**: Test individual methods/classes in isolation
- **Location**: `*.Tests` projects
- **Framework**: xUnit
- **Coverage Target**: >= 80%
- **Execution**: Every build

**Example**:
```csharp
[Fact]
public async Task CreateUberEatsMenu_WithValidData_ReturnsSuccessResponse()
{
    // Arrange
    var mockRepository = new Mock<Repository>();
    var generator = new TransactionServicesMenuGenerator(
        /*dependencies*/);
    
    // Act
    var result = await generator.CreateUberEatsMenu();
    
    // Assert
    result.Should().NotBeNull();
    result.Should().AllSatisfy(r => r.Error.Should().BeNullOrEmpty());
}
```

#### Integration Tests
- **Purpose**: Test component interactions
- **Location**: `IntegrationTests` project
- **Framework**: xUnit + WebApplicationFactory
- **Execution**: Every build, after unit tests

**Example**:
```csharp
[Fact]
public async Task MenuEndpoint_ReturnsValidMenu()
{
    // Arrange
    var client = _factory.CreateClient();
    
    // Act
    var response = await client.GetAsync("/api/menu/ubereats");
    
    // Assert
    response.EnsureSuccessStatusCode();
    var content = await response.Content.ReadAsStringAsync();
    content.Should().Contain("\"menus\":");
}
```

#### End-to-End Tests
- **Purpose**: Test complete user workflows
- **Execution**: Nightly builds, pre-production
- **Tools**: Selenium, Playwright

### Test Data Management
- Use test databases (reset between test runs)
- Mock external services (UberEats API, Mr D API)
- Use Docker containers for dependencies
- Clean up test data in teardown

## Deployment Process

### Environments

#### Development (Local)
- **Purpose**: Developer workstations
- **Deployment**: Manual
- **Database**: LocalDB / Docker SQL Server

#### Staging
- **Purpose**: Pre-production testing
- **Deployment**: Automatic on merge to `develop`
- **Database**: Staging SQL Server
- **URL**: `https://staging.aggregatorintegrator.com`

#### Production
- **Purpose**: Live environment
- **Deployment**: Automatic on merge to `main` (with approval)
- **Database**: Production SQL Server (replicated)
- **URL**: `https://aggregatorintegrator.com`

### Deployment Steps

#### 1. **Pre-Deployment**
```yaml
- Backup current production database
- Take snapshot of current deployment
- Notify team of pending deployment
- Check service health
```

#### 2. **Deployment**
```yaml
- Deploy to staging slot (Blue-Green)
- Run database migrations
- Warm up application
- Run smoke tests on staging slot
```

#### 3. **Validation**
```yaml
- Health check endpoints
- Smoke test critical paths
- Verify database connectivity
- Check external API connectivity
```

#### 4. **Traffic Switching**
```yaml
- Swap staging slot to production
- Monitor error rates
- Check performance metrics
- Verify no errors in logs
```

#### 5. **Post-Deployment**
```yaml
- Monitor application for 15 minutes
- Check Application Insights
- Verify key metrics
- Update deployment log
- Auto-rollback if issues detected
```

### Deployment Scripts

**Deploy to Azure App Service**:
```powershell
# deploy.ps1
param(
    [string]$Environment,
    [string]$Version
)

Write-Host "Deploying version $Version to $Environment"

# Deploy to staging slot
az webapp deployment source config-zip `
    --resource-group "rg-aggregator-$Environment" `
    --name "app-aggregator-$Environment" `
    --src "./artifacts/release-$Version.zip" `
    --slot staging

# Run smoke tests
Invoke-RestMethod "https://app-aggregator-$Environment-staging.azurewebsites.net/health"

# Swap slots
az webapp deployment slot swap `
    --resource-group "rg-aggregator-$Environment" `
    --name "app-aggregator-$Environment" `
    --slot staging `
    --target-slot production

Write-Host "Deployment complete"
```

## Automated Quality Gates

### Quality Gate Criteria

#### Code Coverage
```yaml
Threshold: >= 80% line coverage
Action on failure: Block merge
Exceptions: Generated code, migrations
```

#### Code Quality (SonarQube)
```yaml
Quality Gate:
  - Reliability Rating: A
  - Security Rating: A
  - Maintainability Rating: A
  - Coverage: >= 80%
  - Duplications: < 3%
  - Code Smells: < 50
  
Blocker Issues: 0
Critical Issues: 0
Action on failure: Block merge
```

#### Security Scan
```yaml
Vulnerability Threshold:
  - Critical: 0
  - High: 0
  - Medium: < 5 (requires justification)
  - Low: No limit
  
Action on failure: Block merge for Critical/High
```

#### Performance Tests
```yaml
Thresholds:
  - API Response Time: < 500ms (95th percentile)
  - Database Queries: < 100ms average
  - Memory Usage: < 2GB
  - CPU Usage: < 70% average
  
Action on failure: Warning (no block)
```

## Monitoring & Alerts

### Application Insights

#### Tracked Metrics
- Request rate and response times
- Failure rates and exceptions
- Dependency call performance
- Custom events (menu uploads, order processing)

#### Alerts Configuration
```yaml
Alerts:
  - Name: "High Error Rate"
    Condition: Error rate > 5% for 5 minutes
    Action: Email team, create incident
  
  - Name: "Slow Response Time"
    Condition: Average response time > 1s for 10 minutes
    Action: Email team
  
  - Name: "Failed Dependencies"
    Condition: Dependency failure rate > 10%
    Action: Page on-call engineer
  
  - Name: "High Memory Usage"
    Condition: Memory > 90% for 5 minutes
    Action: Auto-scale, email team
```

### Health Checks

```csharp
// Implement health checks
services.AddHealthChecks()
    .AddSqlServer(connectionString)
    .AddAzureServiceBusQueue(serviceBusConnection)
    .AddCheck<UberEatsApiHealthCheck>("ubereats-api")
    .AddCheck<MrDApiHealthCheck>("mrd-api");

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

### Log Aggregation

#### Serilog Configuration
```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.Console()
    .WriteTo.ApplicationInsights(TelemetryConfiguration.Active, 
        TelemetryConverter.Traces)
    .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
```

## Rollback Procedures

### Automatic Rollback

Triggers:
- Error rate > 10% within 5 minutes of deployment
- Critical exception detected
- Health check failure
- Dependency failure > 50%

Process:
```yaml
1. Detect failure condition
2. Stop new traffic to deployed version
3. Swap back to previous slot
4. Notify team
5. Create incident report
6. Log rollback event
```

### Manual Rollback

```powershell
# rollback.ps1
param([string]$Environment)

# Swap back to previous version
az webapp deployment slot swap `
    --resource-group "rg-aggregator-$Environment" `
    --name "app-aggregator-$Environment" `
    --slot production `
    --target-slot staging

# Verify health
Invoke-RestMethod "https://app-aggregator-$Environment.azurewebsites.net/health"
```

## Pipeline Maintenance

### Regular Tasks
- **Weekly**: Review failed builds, update dependencies
- **Monthly**: Pipeline performance review, update tools
- **Quarterly**: Security audit, infrastructure review

### Pipeline Metrics
Track and improve:
- Build duration
- Test execution time
- Deployment frequency
- Lead time for changes
- Mean time to recovery (MTTR)

## Troubleshooting

### Common Issues

#### Build Failures
```yaml
Issue: NuGet restore fails
Solution: Check Directory.Packages.props, clear package cache

Issue: Tests timeout
Solution: Check for hanging tests, increase timeout, parallelize

Issue: Code coverage below threshold
Solution: Add unit tests, check coverage exclusions
```

#### Deployment Failures
```yaml
Issue: Health check fails after deployment
Solution: Check logs, verify database connectivity, rollback if needed

Issue: Slot swap fails
Solution: Check for active connections, verify app settings, retry

Issue: Database migration fails
Solution: Review migration scripts, manual intervention may be needed
```

## Best Practices

1. **Keep Pipelines Fast**: Target < 10 minute build time
2. **Fail Fast**: Run quick checks first
3. **Parallel Execution**: Run independent jobs in parallel
4. **Cache Dependencies**: Cache NuGet packages, Docker layers
5. **Idempotent Deployments**: Safe to run multiple times
6. **Monitor Everything**: Comprehensive logging and metrics
7. **Automated Tests**: No manual testing gates
8. **Blue-Green Deployments**: Zero-downtime deployments
9. **Feature Flags**: Deploy features disabled, enable gradually
10. **Document Everything**: Keep pipeline docs up-to-date

## Related Documentation
- [Branch Policies](./BRANCH_POLICIES.md)
- [Developer Getting Started](./DEVELOPER_GETTING_STARTED.md)
- [Architecture Overview](../src/Utilities/Docs/README.md)
