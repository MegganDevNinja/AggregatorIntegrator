# Release Pipeline Optimization

## Overview
This folder contains optimized versions of the Release pipeline to reduce deployment time from ~30 minutes to 10-18 minutes.

**Scope:** Only the main Release pipeline (`Release.yaml` / `Environment.yml`) is optimized. The Kiosk pipeline is excluded as it will be deprecated.

## Files

### Active Pipeline Files (Current - Not Optimized)
- `Release.yaml` - Main build pipeline (current version)
- `Environment.yml` - Deployment template (current version)
- `Release-Kiosk.yaml` - Kiosk pipeline (will be deleted - NOT optimized)
- `Environment-Kiosk.yml` - Kiosk deployment (will be deleted - NOT optimized)

### Optimization Files (New)
- **`Release-Optimized.yaml`** - Optimized build with caching
- **`Environment-Optimized.yml`** - Optimized sequential deployment (~15-18 min)
- **`Environment-Parallel.yml`** - Parallel deployment version (~10-12 min)

### Tools & Documentation
- **`optimize-pipeline.ps1`** - PowerShell script to apply optimizations
- **`QUICK_START.md`** - Quick reference guide
- **`OPTIMIZATION_GUIDE.md`** - Detailed optimization documentation
- **`README-OPTIMIZATION.md`** - This file

## Quick Start

### Step 1: Backup
```powershell
cd deploy
.\optimize-pipeline.ps1 -Action Backup
```

### Step 2: Apply Quick Wins
```powershell
.\optimize-pipeline.ps1 -Action QuickWins
```

### Step 3: Test
```bash
git checkout -b optimize-pipeline
git add deploy/Release.yaml deploy/Environment.yml
git commit -m "Apply pipeline optimizations"
git push
```

### Step 4: Upgrade to Parallel (Optional)
```powershell
.\optimize-pipeline.ps1 -Action Parallel
```

## What Gets Optimized

### Build Stage
✅ Single NuGet restore for all projects  
✅ NuGet package caching (2-5 min savings)  
✅ Playwright browser caching (3-5 min savings)  
✅ `--no-restore` flag on publish commands  
✅ Build performance environment variables  

### Deploy Stage
✅ zipDeploy method for faster uploads  
✅ takeAppOfflineFlag: false for reduced downtime  
✅ Incremental deployment mode  
✅ (Parallel only) All 6 apps deploy simultaneously (5-8 min savings)  

## Expected Results

| Version | Time | Improvement |
|---------|------|-------------|
| Current | ~30 min | - |
| Quick Wins | ~15-18 min | 40-50% faster |
| Parallel | ~10-12 min | 60-70% faster |

## Rollback

If you need to revert:
```powershell
.\optimize-pipeline.ps1 -Action Restore
```

Or use git:
```bash
git checkout main deploy/Release.yaml deploy/Environment.yml
```

## Support

- See `QUICK_START.md` for quick reference
- See `OPTIMIZATION_GUIDE.md` for detailed explanations
- Run `.\optimize-pipeline.ps1` without parameters for help
