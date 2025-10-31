# Developer Getting Started Guide

Welcome to the Aggregator Integrator project! This guide will help you set up your development environment and get you productive quickly.

## Table of Contents
- [Prerequisites](#prerequisites)
- [Initial Setup](#initial-setup)
- [Development Environment](#development-environment)
- [Building the Solution](#building-the-solution)
- [Running the Application](#running-the-application)
- [Testing](#testing)
- [Development Workflow](#development-workflow)
- [Coding Standards](#coding-standards)
- [Common Tasks](#common-tasks)
- [Troubleshooting](#troubleshooting)
- [Resources](#resources)

## Prerequisites

### Required Software

#### 1. **Visual Studio 2022** (Recommended)
- **Version**: 17.8 or later
- **Edition**: Professional or Enterprise (Community works too)
- **Workloads**:
  - ASP.NET and web development
  - Azure development
  - .NET desktop development
- **Download**: [Visual Studio](https://visualstudio.microsoft.com/)

#### 2. **.NET SDK**
- **Version**: .NET 8.0
- **Download**: [.NET SDK](https://dotnet.microsoft.com/download)
- Verify installation:
  ```powershell
  dotnet --version
  # Should show 8.0.x
  ```

#### 3. **Git**
- **Version**: 2.30 or later
- **Download**: [Git for Windows](https://git-scm.com/download/win)
- Configure:
  ```powershell
  git config --global user.name "Your Name"
  git config --global user.email "your.email@company.com"
  ```

#### 4. **Azure CLI** (for Azure resources)
- **Download**: [Azure CLI](https://docs.microsoft.com/cli/azure/install-azure-cli)
- Verify:
  ```powershell
  az --version
  ```

#### 5. **SQL Server** (Local Development)
- **Option A**: SQL Server LocalDB (comes with Visual Studio)
- **Option B**: SQL Server Express
- **Option C**: Docker SQL Server
  ```powershell
  docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Password" `
    -p 1433:1433 --name sql-server `
    -d mcr.microsoft.com/mssql/server:2022-latest
  ```

### Optional Tools

#### **Visual Studio Code** (Alternative IDE)
- Great for quick edits and documentation
- Install Extensions:
  - C# Dev Kit
  - GitLens
  - Azure Tools
  - EditorConfig
  - Mermaid Preview

#### **Docker Desktop**
- For running dependencies locally
- **Download**: [Docker Desktop](https://www.docker.com/products/docker-desktop)

#### **Postman** or **REST Client**
- For API testing
- **Postman**: [Download](https://www.postman.com/downloads/)
- **VS Code REST Client**: Extension

#### **Azure Storage Explorer**
- For browsing Azure Storage accounts
- **Download**: [Storage Explorer](https://azure.microsoft.com/features/storage-explorer/)

## Initial Setup

### 1. Clone the Repository

```powershell
# Clone the repository
git clone https://dev.azure.com/your-org/AggregatorIntegrator/_git/AggregatorIntegrator
cd AggregatorIntegrator

# Create your feature branch
git checkout -b feature/your-name-setup
```

### 2. Install Dependencies

```powershell
# Restore NuGet packages
dotnet restore

# If using npm/node (for any front-end assets)
npm install
```

### 3. Set Up Local Database

#### Option A: Using LocalDB
```powershell
# Create database
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB

# Run migrations
cd src/Persistence
dotnet ef database update
```

#### Option B: Using Docker
```powershell
# Start SQL Server container
docker-compose up -d sql-server

# Run migrations
cd src/Persistence
dotnet ef database update --connection "Server=localhost,1433;Database=AggregatorIntegrator;User Id=sa;Password=YourStrong@Password;TrustServerCertificate=True"
```

### 4. Configure User Secrets

User secrets store sensitive configuration locally without committing to source control.

```powershell
cd src/API

# Initialize user secrets
dotnet user-secrets init

# Add secrets
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\mssqllocaldb;Database=AggregatorIntegrator;Trusted_Connection=True;MultipleActiveResultSets=true"
dotnet user-secrets set "Azure:KeyVault:VaultUri" "https://your-keyvault.vault.azure.net/"
dotnet user-secrets set "UberEats:ApiKey" "your-test-api-key"
dotnet user-secrets set "MrD:ApiKey" "your-test-api-key"
```

### 5. Verify Setup

```powershell
# Build solution
dotnet build

# Run tests
dotnet test

# Should see all tests passing ✓
```

## Development Environment

### Visual Studio Setup

#### Extensions to Install
1. **ReSharper** (optional, but highly recommended)
   - Code analysis and refactoring tools
2. **CodeMaid**
   - Code cleanup and organization
3. **GitFlow**
   - Git workflow integration
4. **Productivity Power Tools**
   - Enhanced IDE features

#### Recommended Settings

**Tools → Options**:
- **Text Editor → C# → Advanced**
  - Enable "Place 'System' directives first when sorting usings"
  - Enable "Separate using directive groups"
- **Text Editor → C# → Code Style → Formatting**
  - Use settings from .editorconfig (already configured)
- **Debugging → General**
  - Disable "Enable Just My Code"
  - Enable "Enable .NET Framework source stepping"

### VS Code Setup

#### Required Extensions
```json
{
  "recommendations": [
    "ms-dotnettools.csdevkit",
    "ms-dotnettools.csharp",
    "ms-azuretools.vscode-azurefunctions",
    "eamodio.gitlens",
    "editorconfig.editorconfig",
    "bierner.markdown-mermaid",
    "ms-vscode.azure-account"
  ]
}
```

#### Settings
```json
{
  "editor.formatOnSave": true,
  "editor.codeActionsOnSave": {
    "source.organizeImports": true
  },
  "omnisharp.enableEditorConfigSupport": true,
  "dotnet.defaultSolution": "AggregatorIntegrator.sln"
}
```

## Building the Solution

### Command Line

```powershell
# Restore packages
dotnet restore

# Build (Debug)
dotnet build

# Build (Release)
dotnet build --configuration Release

# Clean
dotnet clean

# Rebuild
dotnet clean && dotnet build
```

### Visual Studio
- **Build Solution**: `Ctrl + Shift + B`
- **Rebuild Solution**: Right-click solution → Rebuild
- **Clean Solution**: Right-click solution → Clean

### Build Output
```
src/
├── API/bin/Debug/net8.0/
├── Utilities/bin/Debug/net8.0/
└── [other projects]/bin/Debug/net8.0/
```

## Running the Application

### API Project

#### Visual Studio
1. Set `API` as startup project
2. Press `F5` to run with debugging
3. Or `Ctrl + F5` to run without debugging

#### Command Line
```powershell
cd src/API
dotnet run

# With watch (auto-rebuild on changes)
dotnet watch run
```

Access:
- API: `https://localhost:7001`
- Swagger UI: `https://localhost:7001/swagger`

### Azure Functions (Automation Project)

```powershell
cd src/Automation
func start

# Or with VS Code
# Press F5 with Automation project selected
```

### Host Projects

```powershell
# UberEats Host
cd src/UberEatsHost
dotnet run

# Mr D Host
cd src/MrDHost
dotnet run

# Kiosk Host
cd src/KioskHost
dotnet run
```

### Docker Compose (All Services)

```powershell
# Start all services
docker-compose up

# Start in background
docker-compose up -d

# Stop all services
docker-compose down

# View logs
docker-compose logs -f api
```

## Testing

### Running Tests

#### All Tests
```powershell
dotnet test
```

#### Specific Project
```powershell
dotnet test src/AggregatorIntegrator.Tests/AggregatorIntegrator.Tests.csproj
```

#### With Code Coverage
```powershell
dotnet test --collect:"XPlat Code Coverage"

# Generate HTML report
reportgenerator -reports:"**/coverage.cobertura.xml" `
  -targetdir:"coverage-report" `
  -reporttypes:Html
```

#### In Visual Studio
- **Test Explorer**: `Test → Test Explorer`
- **Run All Tests**: `Ctrl + R, A`
- **Run Tests in Current File**: `Ctrl + R, T`
- **Debug Test**: Right-click → Debug Test

### Test Organization

```
Tests/
├── Unit Tests (*.Tests)
│   ├── Fast execution
│   ├── No external dependencies
│   └── 80%+ coverage target
│
└── Integration Tests (IntegrationTests)
    ├── Test component integration
    ├── Use test database
    └── Mock external APIs
```

### Writing Tests

#### Unit Test Example
```csharp
public class TransactionServicesMenuGeneratorTests
{
    private readonly Mock<IRepository> _mockRepository;
    private readonly TransactionServicesMenuGenerator _generator;

    public TransactionServicesMenuGeneratorTests()
    {
        _mockRepository = new Mock<IRepository>();
        _generator = new TransactionServicesMenuGenerator(
            Mock.Of<ILogger>(),
            _mockRepository.Object,
            // ... other dependencies
        );
    }

    [Fact]
    public async Task CreateUberEatsMenu_WithValidStores_ReturnsMenus()
    {
        // Arrange
        var stores = new List<OheicsStore> { /* test data */ };
        _mockRepository.Setup(r => r.GetStores())
            .ReturnsAsync(stores);

        // Act
        var result = await _generator.CreateUberEatsMenu();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCountGreaterThan(0);
    }
}
```

## Development Workflow

### Daily Workflow

```powershell
# 1. Start your day
git checkout develop
git pull origin develop

# 2. Create feature branch
git checkout -b feature/JIRA-123-add-new-feature

# 3. Make changes
# ... code, code, code ...

# 4. Commit frequently
git add .
git commit -m "feat: add new feature component"

# 5. Push to remote
git push origin feature/JIRA-123-add-new-feature

# 6. Create Pull Request
# Go to Azure DevOps/GitHub and create PR

# 7. Address review comments
# Make changes, commit, push

# 8. After merge, delete branch
git checkout develop
git pull origin develop
git branch -d feature/JIRA-123-add-new-feature
```

### Git Best Practices

#### Commit Messages
Follow [Conventional Commits](https://www.conventionalcommits.org/):
```
type(scope): subject

feat(menu): add UberEats menu variant builder
fix(order): handle null reference in order processor
docs(readme): update setup instructions
test(menu): add unit tests for variant strategies
refactor(api): simplify controller dependencies
```

#### Types:
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation
- `style`: Formatting
- `refactor`: Code restructure
- `test`: Tests
- `chore`: Build/tools

## Coding Standards

### Code Style

Our project uses:
- **EditorConfig** for formatting (`.editorconfig`)
- **StyleCop** for C# conventions
- **Roslyn Analyzers** for code quality

#### Key Rules:
- Use `var` for obvious types
- Use `_camelCase` for private fields
- Use `PascalCase` for public members
- Async methods must end with `Async`
- Maximum line length: 120 characters
- Use tabs for indentation
- Place braces on new lines

### SOLID Principles

```csharp
// ✅ Good: Single Responsibility
public class MenuGenerator
{
    public Menu Generate(Store store) { }
}

public class MenuUploader
{
    public Task Upload(Menu menu) { }
}

// ❌ Bad: Multiple Responsibilities
public class MenuService
{
    public Menu Generate() { }
    public Task Upload() { }
    public Task Notify() { }
}
```

### Dependency Injection

```csharp
// ✅ Good: Constructor injection
public class MenuGenerator
{
    private readonly IRepository _repository;
    private readonly ILogger _logger;

    public MenuGenerator(IRepository repository, ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }
}

// ❌ Bad: Service locator pattern
public class MenuGenerator
{
    public void Generate()
    {
        var repository = ServiceLocator.Get<IRepository>();
    }
}
```

### Async/Await

```csharp
// ✅ Good
public async Task<Menu> GetMenuAsync()
{
    var data = await _repository.GetDataAsync();
    return Process(data);
}

// ❌ Bad: Blocking
public Menu GetMenu()
{
    var data = _repository.GetDataAsync().Result; // DON'T!
    return Process(data);
}
```

## Common Tasks

### Adding a New API Endpoint

1. **Create DTO models** in `API/Models`
2. **Create controller** in `API/Controllers`
3. **Add service implementation** in appropriate project
4. **Register service** in `Program.cs` or `Startup.cs`
5. **Add unit tests**
6. **Update Swagger documentation**

### Adding a New Database Entity

1. **Create entity** in `Persistence/Entities`
2. **Add DbSet** to `ApplicationDbContext`
3. **Create migration**:
   ```powershell
   cd src/Persistence
   dotnet ef migrations add AddNewEntity
   ```
4. **Review migration** (SQL scripts)
5. **Update database**:
   ```powershell
   dotnet ef database update
   ```

### Adding a New NuGet Package

```powershell
# 1. Add to Directory.Packages.props
# <PackageVersion Include="PackageName" Version="1.0.0" />

# 2. Reference in project
cd src/YourProject
dotnet add package PackageName
```

### Updating Configuration

#### appsettings.json
```json
{
  "Feature": {
    "NewFeature": true
  }
}
```

#### Configuration class
```csharp
public class FeatureSettings
{
    public bool NewFeature { get; set; }
}

// Register in Program.cs
services.Configure<FeatureSettings>(
    configuration.GetSection("Feature"));
```

## Troubleshooting

### Build Errors

#### "Package restore failed"
```powershell
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore again
dotnet restore
```

#### "Reference assembly not found"
```powershell
# Clean and rebuild
dotnet clean
dotnet build
```

### Runtime Errors

#### "Cannot connect to database"
- Check connection string in user secrets
- Verify SQL Server is running
- Run migrations: `dotnet ef database update`

#### "Azure Key Vault access denied"
- Login to Azure: `az login`
- Check your Azure permissions
- Verify Key Vault URI in configuration

### Test Failures

#### "Database not in expected state"
```powershell
# Reset test database
cd src/IntegrationTests
dotnet ef database update --context TestDbContext
```

#### "Mock setup incorrect"
- Verify mock expectations
- Check method signatures match
- Use `.Verifiable()` and `.Verify()`

### Performance Issues

#### Slow builds
- Close other applications
- Use `dotnet build` instead of MSBuild
- Disable antivirus scanning of build folders
- Use SSD for source code

## Resources

### Documentation
- [Architecture Overview](../src/Utilities/Docs/README.md)
- [Branch Policies](./BRANCH_POLICIES.md)
- [Automated Processes](./AUTOMATED_PROCESSES.md)
- [API Documentation](./API_DOCUMENTATION.md)

### Internal
- **Wiki**: [Confluence/Wiki Link]
- **JIRA**: [JIRA Board Link]
- **Slack**: #dev-aggregator-integrator
- **Teams**: Aggregator Dev Team

### External
- [.NET Documentation](https://docs.microsoft.com/dotnet/)
- [Azure Documentation](https://docs.microsoft.com/azure/)
- [C# Coding Conventions](https://docs.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [xUnit Documentation](https://xunit.net/)

### Training
- **Pluralsight**: ASP.NET Core Path
- **Microsoft Learn**: Azure Developer Path
- **Internal Training**: Contact team lead

## Getting Help

### Quick Questions
- Slack: #dev-aggregator-integrator
- Teams: Post in team channel

### Code Reviews
- Tag specific team member in PR
- Ask for review in team channel

### Architecture Decisions
- Schedule meeting with tech lead
- Post in #architecture channel

### Escalation
1. Team Lead: [Name]
2. Engineering Manager: [Name]
3. CTO: [Name]

## Next Steps

Now that you're set up:
1. ✅ Clone repository
2. ✅ Build solution
3. ✅ Run tests
4. ✅ Start API locally
5. 📋 Pick your first ticket from JIRA
6. 💻 Create feature branch
7. 🚀 Submit your first PR!

**Welcome to the team! Happy coding! 🎉**
