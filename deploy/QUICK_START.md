# 🚀 Pipeline Optimization Quick Reference

> **Note:** This optimization applies to `Release.yaml` only. The Kiosk pipeline (`Release-Kiosk.yaml`) is not included as it will be deprecated.

## Current Performance: ~30 minutes ⏱️

## Target Performance:
- **Option 1 (Quick Wins)**: ~15-18 minutes (40-50% faster) ✅
- **Option 2 (Parallel)**: ~10-12 minutes (60-70% faster) ✅✅

---

## Quick Start

### 1️⃣ Backup Current Pipelines
```powershell
cd deploy
.\optimize-pipeline.ps1 -Action Backup
```

### 2️⃣ Apply Quick Wins (Recommended First)
```powershell
.\optimize-pipeline.ps1 -Action QuickWins
```

### 3️⃣ Test & Monitor
```bash
git checkout -b optimize-pipeline
git add .
git commit -m "Optimize pipeline performance"
git push origin optimize-pipeline
```

### 4️⃣ After Validation, Upgrade to Parallel (Optional)
```powershell
.\optimize-pipeline.ps1 -Action Parallel
```

---

## Key Optimizations Applied

### ✅ Build Stage
| Optimization | Time Saved | Risk |
|-------------|-----------|------|
| Single NuGet restore | 2-3 min | Low |
| NuGet package caching | 2-5 min | Low |
| Playwright caching | 3-5 min | Low |
| Add --no-restore flag | 1-2 min | Low |

### ✅ Deploy Stage
| Optimization | Time Saved | Risk |
|-------------|-----------|------|
| ZipDeploy method | 1-2 min | Low |
| Parallel deployments | 5-8 min | Medium |
| Incremental mode | 1-2 min | Low |
| takeAppOfflineFlag: false | 30-60 sec | Low |

---

## File Changes

### Quick Wins Version:
- `Release-Optimized.yaml` → replaces `Release.yaml`
- `Environment-Optimized.yml` → replaces `Environment.yml`

### Parallel Version:
- `Release-Optimized.yaml` → replaces `Release.yaml`
- `Environment-Parallel.yml` → replaces `Environment.yml`

---

## Monitoring Checklist

After deployment, check:
- [ ] Build duration decreased
- [ ] NuGet cache hit rate > 80%
- [ ] Playwright cache working
- [ ] All deployments succeeded
- [ ] No new errors in logs

---

## Rollback

If issues occur:
```powershell
.\optimize-pipeline.ps1 -Action Restore
```

Or manually:
```bash
git checkout main deploy/Release.yaml deploy/Environment.yml
```

---

## Common Issues & Solutions

### ❌ "Cache not found"
**Solution**: First run won't have cache. Second run should be faster.

### ❌ "Parallel jobs limit exceeded"
**Solution**: Check Azure DevOps plan limits. Use Quick Wins version instead.

### ❌ "Variable not set in parallel job"
**Solution**: Check output variable syntax in Infrastructure job.

### ❌ "Build still slow"
**Solution**: Check if agent is downloading .NET SDK. Consider self-hosted agents.

---

## Support Files

- 📖 `OPTIMIZATION_GUIDE.md` - Detailed documentation
- 🔧 `optimize-pipeline.ps1` - Automation script
- 🏗️ `Release-Optimized.yaml` - Optimized build pipeline
- 🚀 `Environment-Optimized.yml` - Optimized sequential deployment
- ⚡ `Environment-Parallel.yml` - Parallel deployment version

---

## Performance Expectations

### Before Optimization:
```
Build: 10-15 min
Deploy: 8-12 min
Infrastructure: 5-8 min
Total: ~30 min
```

### After Quick Wins:
```
Build: 5-7 min (cached)
Deploy: 6-8 min
Infrastructure: 3-5 min
Total: ~15-18 min
```

### After Parallel:
```
Build: 5-7 min (cached)
Infrastructure: 3-5 min
Deploy (parallel): 2-3 min
Total: ~10-12 min
```

---

## Next Steps

1. ✅ Apply Quick Wins optimization
2. ⏱️ Monitor 2-3 deployments
3. 📊 Measure improvements
4. 🚀 Upgrade to Parallel if comfortable
5. 💡 Consider self-hosted agents for max speed

---

## Questions?

See `OPTIMIZATION_GUIDE.md` for detailed explanations and troubleshooting.
