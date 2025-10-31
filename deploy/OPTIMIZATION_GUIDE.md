# Pipeline Performance Optimization Guide

> **Scope:** This guide optimizes the main Release pipeline (`Release.yaml` and `Environment.yml`). The Kiosk pipeline is excluded as it will be deprecated.

## Current Issues (30+ minutes deployment time)

### 1. **Sequential .NET Builds** ⏱️ ~10-15 minutes
- 6-7 projects building one after another
- No package caching
- Repeated NuGet restore for each project

### 2. **Sequential Azure Deployments** ⏱️ ~8-12 minutes
- 5-6 web apps deploying sequentially
- Each deployment waits for the previous to complete

### 3. **Bicep Upgrade Check** ⏱️ ~10-30 seconds
- Smart check, but still adds overhead
- Minor optimization (kept in optimized version for compatibility)

### 4. **Playwright Installation** ⏱️ ~3-5 minutes
- Downloads Chromium with deps on every build
- No caching of browser binaries

### 5. **No Build Optimizations**
- Missing `--no-restore` flag
- No configuration flags to skip telemetry
- No artifact caching

---

## Optimization Strategies

### ✅ **Option 1: Quick Wins (Minimal Changes)** 
**Expected time savings: 40-50% (down to ~15-18 minutes)**

Use `Release-Optimized.yaml` + `Environment-Optimized.yml`

**Changes:**
1. ✅ Single NuGet restore for all projects
2. ✅ Add `--no-restore` to all publish commands
2. ✅ Cache NuGet packages
3. ✅ Cache Playwright binaries
4. ✅ Add build configuration flags
7. ✅ Use `zipDeploy` method with `takeAppOfflineFlag: false`

**To Implement:**
```bash
# Rename your current Release.yaml
mv deploy/Release.yaml deploy/Release.yaml.backup

# Use the optimized version
mv deploy/Release-Optimized.yaml deploy/Release.yaml
mv deploy/Environment-Optimized.yml deploy/Environment.yml
```

---

### ✅✅ **Option 2: Maximum Performance (Parallel Deployments)**
**Expected time savings: 60-70% (down to ~10-12 minutes)**

Use `Release-Optimized.yaml` + `Environment-Parallel.yml`

**Changes (includes all from Option 1, plus):**
1. ✅ Deploy all 6 web apps in parallel
2. ✅ Separate infrastructure deployment from app deployment
3. ✅ Each app deployment runs independently

**To Implement:**
```bash
# Use the parallel deployment version
mv deploy/Release-Optimized.yaml deploy/Release.yaml
mv deploy/Environment-Parallel.yml deploy/Environment.yml
```

---

## Additional Optimizations (Advanced)

### 3. **Use Self-Hosted Agents**
**Time savings: Additional 20-30%**

- Pre-install .NET SDK, Bicep, Playwright
- Persistent caching between runs
- Faster disk I/O
- No cold start time

### 4. **Multi-Stage Build with Conditional Stages**
**Time savings: Skip unnecessary stages**

```yaml
# Only deploy to prod if dev succeeds and it's a tagged release
- stage: Prod
  condition: and(succeeded(), startsWith(variables['Build.SourceBranch'], 'refs/tags/'))
  dependsOn: [Dev, prodSettings]
```

### 5. **Optimize .csproj Files**
Add to `Directory.Build.props`:

```xml
<PropertyGroup>
  <!-- Speed up builds -->
  <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  <DisableImplicitNuGetFallbackFolder>true</DisableImplicitNuGetFallbackFolder>
  
  <!-- Optimize output -->
  <DebugType>portable</DebugType>
  <DebugSymbols>false</DebugSymbols>
  
  <!-- Reduce telemetry -->
  <DOTNET_SKIP_FIRST_TIME_EXPERIENCE>1</DOTNET_SKIP_FIRST_TIME_EXPERIENCE>
  <DOTNET_CLI_TELEMETRY_OPTOUT>1</DOTNET_CLI_TELEMETRY_OPTOUT>
</PropertyGroup>
```

### 6. **Use ReadyToRun (R2R) Compilation**
Faster startup times in production:

```yaml
arguments: '--configuration Release --output $(Build.ArtifactStagingDirectory)/Api/ --no-restore /p:PublishReadyToRun=true'
```

### 7. **Conditional Deployments**
Only deploy changed apps:

```yaml
# Check if API code changed
- script: |
    if git diff HEAD~1 --name-only | grep -q "src/API/"; then
      echo "##vso[task.setvariable variable=DeployAPI]true"
    fi
  displayName: 'Detect API changes'

# Deploy only if changed
- task: AzureRmWebAppDeployment@4
  condition: eq(variables['DeployAPI'], 'true')
```

---

## Comparison Table

| Optimization Level | Expected Time | Complexity | Recommended For |
|-------------------|---------------|------------|-----------------|
| **Current (No optimization)** | ~30 mins | - | Not recommended |
| **Option 1: Quick Wins** | ~15-18 mins | Low | Immediate improvement |
| **Option 2: Parallel Deploy** | ~10-12 mins | Medium | Best balance |
| **Option 2 + Self-hosted** | ~7-9 mins | High | Maximum performance |

---

## Implementation Steps

### Step 1: Test Optimized Pipeline (Recommended)

1. Create a new branch:
   ```bash
   git checkout -b optimize-pipeline
   ```

2. Copy optimized files:
   ```bash
   # For Option 1 (Quick Wins)
   cp deploy/Release-Optimized.yaml deploy/Release.yaml
   cp deploy/Environment-Optimized.yml deploy/Environment.yml
   
   # OR for Option 2 (Parallel)
   cp deploy/Release-Optimized.yaml deploy/Release.yaml
   cp deploy/Environment-Parallel.yml deploy/Environment.yml
   ```

3. Commit and push:
   ```bash
   git add deploy/
   git commit -m "Optimize CI/CD pipeline performance"
   git push origin optimize-pipeline
   ```

4. Test the pipeline on your branch

5. Merge to main when validated

### Step 2: Monitor and Measure

After implementing, check:
- Build time in Azure DevOps pipeline logs
- NuGet cache hit rate
- Playwright cache effectiveness
- Deployment duration per app

### Step 3: Fine-tune

Based on logs, adjust:
- Cache keys if cache miss rate is high
- Timeout values if jobs fail
- Parallel job count based on Azure DevOps plan limits

---

## Troubleshooting

### Cache not working?
- Check if `NUGET_PACKAGES` variable is set
- Verify `Directory.Packages.props` hasn't changed
- Review cache key in task logs

### Parallel deployments failing?
- Check Azure DevOps parallel job limits
- Verify output variables are correctly set
- Ensure all artifact names match

### Playwright still slow?
- Set `PLAYWRIGHT_BROWSERS_PATH` environment variable
- Use `--no-deps` flag if dependencies already installed
- Consider removing if not used in builds

---

## Recommendations Priority

1. ✅ **START HERE**: Use Option 1 (Quick Wins) - Safe and effective
2. ⏱️ **Monitor results** for 2-3 deployments
3. 🚀 **Then upgrade** to Option 2 (Parallel) if comfortable
4. 💡 **Consider** self-hosted agents for maximum speed

---

## Questions?

- **Q: Will parallel deployments cause conflicts?**
  A: No, each app deploys to its own App Service independently.

- **Q: Is it safe to remove Bicep upgrade?**
  A: Yes, Microsoft-hosted agents have recent Bicep versions pre-installed.

- **Q: What if a parallel deployment fails?**
  A: Only that specific app deployment fails; others continue.

- **Q: Can I deploy to dev and prod in parallel?**
  A: Not recommended - best to validate dev before prod deployment.
