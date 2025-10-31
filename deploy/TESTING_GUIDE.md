# Testing Optimized Pipeline - Dev Only Deployment

## Overview
This guide shows you how to safely test the optimized pipeline by deploying only to the Dev environment from a feature branch.

## Option 1: Test on Feature Branch (Recommended)

### Step 1: Create Test Branch
```powershell
# From your main branch
git checkout main
git pull

# Create test branch
git checkout -b optimize-pipeline
```

### Step 2: Apply Optimizations
```powershell
cd deploy
.\optimize-pipeline.ps1 -Action QuickWins
```

This will:
- Backup your current files
- Copy `Release-Optimized.yaml` → `Release.yaml`
- Copy `Environment-Optimized.yml` → `Environment.yml`

### Step 3: Update Pipeline to Deploy Only to Dev

Edit `deploy/Release.yaml` and comment out the Prod stage:

```yaml
# Around line 95-106, comment out the Prod stage:
    # - stage: Prod
    #   dependsOn: [Dev,prodSettings]
    #   jobs:
    #     - template: Environment-Optimized.yml
    #       parameters:
    #         environment_name: 'prod'
    #         service_connection: 'sc-bk-prod'
    #         service_connection_id: 'efab129c-2a62-45fc-a235-a4c14a79860e'
    #         static_settings: $[convertToJson(stageDependencies.prodSettings.LoadSettings.outputs)]
    #         app_service_plan: 'B3'
    #         workflowhost_app_service_plan: 'B3'
    #         deploy_workflow_appservice_plan: true
```

Also comment out the prod settings template (around line 10):
```yaml
stages:
    - template: settings/dev.yaml
    # - template: settings/prod.yaml  # Comment this out for testing
```

### Step 4: Update Trigger to Your Branch

Edit the trigger section in `deploy/Release.yaml`:
```yaml
trigger: 
 branches:
   include:
     - optimize-pipeline  # Your test branch
     # - main  # Comment out main for now
```

### Step 5: Commit and Push
```bash
git add deploy/
git commit -m "Test: Pipeline optimization - dev only deployment"
git push origin optimize-pipeline
```

### Step 6: Monitor Pipeline
1. Go to Azure DevOps Pipelines
2. Find your pipeline run (should auto-trigger)
3. Watch the execution and check:
   - ✅ NuGet cache hit rate
   - ✅ Playwright cache working
   - ✅ Build time improvements
   - ✅ Deployment succeeds to Dev
   - ✅ Prod stage is skipped

### Step 7: Verify Timing
Compare the pipeline execution time:
- **Before**: ~30 minutes
- **Expected Now**: ~15-18 minutes (Quick Wins)

---

## Option 2: Use Pre-Made Test Pipeline (Easiest)

I've created `Release-Test-DevOnly.yaml` that's already configured for testing.

### Step 1: Create Test Pipeline in Azure DevOps

1. Go to Azure DevOps → Pipelines
2. Click **New Pipeline**
3. Select **Azure Repos Git**
4. Choose your repository
5. Select **Existing Azure Pipelines YAML file**
6. Select branch: `optimize-pipeline` (or your branch)
7. Path: `/deploy/Release-Test-DevOnly.yaml`
8. Save (don't run yet)

### Step 2: Create Branch and Push
```powershell
git checkout -b optimize-pipeline

# Copy the optimized files
cd deploy
Copy-Item Release-Optimized.yaml Release.yaml -Force
Copy-Item Environment-Optimized.yml Environment.yml -Force

# Commit
git add .
git commit -m "Test: Add optimized pipeline for dev deployment"
git push origin optimize-pipeline
```

### Step 3: Run the Test Pipeline
1. Go to the test pipeline you created
2. Click **Run Pipeline**
3. Select branch: `optimize-pipeline`
4. Run

---

## Option 3: Manual Trigger (No Auto-Deploy)

If you want to test without auto-triggering:

### Update Release.yaml
```yaml
# Change trigger to none
trigger: none

# Add manual trigger with branch parameter
parameters:
  - name: deployToProd
    displayName: 'Deploy to Production'
    type: boolean
    default: false

stages:
    - template: settings/dev.yaml
    - ${{ if eq(parameters.deployToProd, true) }}:
      - template: settings/prod.yaml
    
    # ... build stage ...
    
    - stage: Dev
      # ... dev deployment ...
    
    - ${{ if eq(parameters.deployToProd, true) }}:
      - stage: Prod
        # ... prod deployment ...
```

Then manually trigger the pipeline from Azure DevOps UI and uncheck "Deploy to Production".

---

## What to Check During Test

### ✅ Build Stage
- [ ] NuGet restore shows cache hit (check logs)
- [ ] Build time reduced
- [ ] Playwright cache working (should say "restoring from cache")
- [ ] All 6 projects build successfully

### ✅ Deploy Stage
- [ ] Infrastructure deployment completes
- [ ] All 6 apps deploy to Dev successfully
- [ ] Apps start correctly after deployment
- [ ] No errors in Application Insights

### ✅ Timing Comparison

Create a spreadsheet to track:

| Run | Branch | Build Time | Deploy Time | Total | Notes |
|-----|--------|------------|-------------|-------|-------|
| Baseline | main | ___ min | ___ min | ~30 min | Before optimization |
| Test 1 | optimize-pipeline | ___ min | ___ min | ___ min | First run (no cache) |
| Test 2 | optimize-pipeline | ___ min | ___ min | ___ min | Second run (with cache) |

---

## After Successful Test

Once you've validated the optimization works in Dev:

### Option A: Merge and Deploy to Prod
```bash
# Restore prod stage in Release.yaml
# Update trigger back to main branch
git add deploy/Release.yaml
git commit -m "Enable prod deployment after successful dev test"

# Merge to main
git checkout main
git merge optimize-pipeline
git push origin main
```

### Option B: Test Parallel Deployment Next
```powershell
# On your test branch
cd deploy
.\optimize-pipeline.ps1 -Action Parallel

git add .
git commit -m "Test: Upgrade to parallel deployment"
git push
```

---

## Rollback if Issues

If something goes wrong:

```powershell
# Restore from backup
cd deploy
.\optimize-pipeline.ps1 -Action Restore

# Or use git
git checkout main deploy/Release.yaml deploy/Environment.yml
```

---

## Common Testing Scenarios

### Scenario 1: Want to test on Dev but keep main pipeline running
- Create a **separate test pipeline** in Azure DevOps
- Point it to `Release-Test-DevOnly.yaml`
- Your main pipeline continues working on `main` branch

### Scenario 2: Want to A/B test performance
- Run current pipeline on `main` branch → Note timing
- Run optimized pipeline on `optimize-pipeline` branch → Note timing
- Compare results

### Scenario 3: Want to test parallel deployments
- First validate Quick Wins works
- Then apply Parallel version
- Monitor that all 6 apps deploy successfully in parallel

---

## Quick Command Reference

```powershell
# Create test branch
git checkout -b optimize-pipeline

# Apply optimization
cd deploy
.\optimize-pipeline.ps1 -Action QuickWins

# Edit Release.yaml to comment out Prod stage
code Release.yaml

# Commit and push
git add .
git commit -m "Test optimized pipeline - dev only"
git push origin optimize-pipeline

# After validation, merge to main
git checkout main
git merge optimize-pipeline
git push
```

---

## Questions?

- **Q: Will this affect my production environment?**  
  A: No, if you comment out the Prod stage, it only deploys to Dev.

- **Q: Can I run this alongside my existing pipeline?**  
  A: Yes, create a new pipeline in Azure DevOps pointing to `Release-Test-DevOnly.yaml`.

- **Q: What if the optimization breaks something?**  
  A: Use `.\optimize-pipeline.ps1 -Action Restore` to revert, or `git checkout main deploy/Release.yaml`.

- **Q: Do I need to update branch policies?**  
  A: Not for testing. You can test on a feature branch without affecting main.
