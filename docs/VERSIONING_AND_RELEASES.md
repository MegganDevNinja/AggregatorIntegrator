# Versioning and Release Strategy

## Overview

This document outlines our versioning strategy using Git tags as the primary version control mechanism, with optional release branches for specific scenarios.

## Branch Structure

- **`main`** - Production branch (always deployable, protected)
- **`develop`** - Development integration branch (protected)
- **`kiosk-main`** - Kiosk production branch (protected)
- **`feature/*`** - Feature development branches
- **`bugfix/*`** - Bug fix branches
- **`hotfix/*`** - Production hotfix branches
- **`release/*`** - Optional release preparation branches (see below)

## Versioning with Git Tags

### Primary Release Process

**We use Git tags to mark production releases.** This approach:
- ✅ Provides clear version history
- ✅ Enables easy rollback to specific versions
- ✅ Simplifies deployment workflows
- ✅ Reduces branch management overhead

### Tag Naming Convention

Use [Semantic Versioning](https://semver.org/) format: `v{MAJOR}.{MINOR}.{PATCH}`

- **MAJOR** - Breaking changes or major feature releases (v2.0.0)
- **MINOR** - New features, backwards compatible (v1.5.0)
- **PATCH** - Bug fixes, backwards compatible (v1.5.1)

Examples:
- `v1.0.0` - Initial production release
- `v1.1.0` - New menu generation feature
- `v1.1.1` - Hotfix for menu bug
- `v2.0.0` - Breaking API changes

### Standard Release Workflow

#### Step 1: Prepare for Release
```bash
# Ensure develop is up to date
git checkout develop
git pull origin develop

# Verify all tests pass and code is ready for production
dotnet test
```

#### Step 2: Create Pull Request to Main
```bash
# Create PR from develop to main
# PR should include:
# - Summary of changes since last release
# - Breaking changes (if any)
# - Migration steps (if needed)
# - Version number in PR title (e.g., "Release v1.5.0")
```

#### Step 3: Review and Merge
- Code review by at least 2 team members
- All CI checks must pass
- Merge PR to main using **squash merge** or **merge commit**

#### Step 4: Tag the Release
```bash
# Checkout main and pull the merged changes
git checkout main
git pull origin main

# Create annotated tag with release notes
git tag -a v1.5.0 -m "Release v1.5.0

Features:
- New menu generation refactor
- Enhanced order routing logic

Bug Fixes:
- Fixed payment processing timeout
- Corrected menu pricing calculation

Breaking Changes:
- None
"

# Push tag to remote
git push origin v1.5.0
```

#### Step 5: Deploy to Production
```bash
# Deploy using the tag (adjust based on your deployment process)
# Option A: Azure DevOps pipeline triggered by tag
# Option B: Manual deployment specifying tag
az webapp deployment source config --name <app-name> --resource-group <rg> --manual-integration --repo-url <repo> --branch v1.5.0
```

### Hotfix Workflow

When a critical bug is found in production:

#### Step 1: Create Hotfix Branch from Main
```bash
git checkout main
git pull origin main
git checkout -b hotfix/critical-payment-fix
```

#### Step 2: Fix the Issue
```bash
# Make necessary changes
# Add tests to verify fix
dotnet test
```

#### Step 3: Create PR to Main
```bash
# Create PR from hotfix branch to main
# Fast-track review for critical issues
```

#### Step 4: Tag the Hotfix Release
```bash
git checkout main
git pull origin main

# Increment PATCH version
git tag -a v1.5.2 -m "Hotfix v1.5.2 - Critical payment processing fix"
git push origin v1.5.2
```

#### Step 5: Backport to Develop
```bash
# Merge hotfix back to develop to keep branches in sync
git checkout develop
git merge main
git push origin develop
```

### Listing and Managing Tags

```bash
# List all tags
git tag

# List tags with pattern
git tag -l "v1.*"

# Show tag details
git show v1.5.0

# Delete local tag
git tag -d v1.5.0

# Delete remote tag
git push origin --delete v1.5.0

# Checkout specific version
git checkout v1.5.0
```

### Rollback to Previous Version

If a deployment fails or causes issues:

```bash
# Find the last working version
git tag -l "v*" --sort=-v:refname | head -n 5

# Deploy previous version
# (adjust based on your deployment process)
git checkout v1.4.0
# Trigger deployment pipeline or manual deploy
```

## When to Use Release Branches

**Release branches are optional** and should only be used in specific scenarios. Most releases should follow the tag-based workflow above.

### Use Release Branches When:

#### Scenario 1: Coordinating Multiple Features for Single Release

**Problem:** You want to release features A, B, and C together, but they're in different feature branches at different stages of completion.

**Solution:**
```bash
# Create release branch from develop
git checkout develop
git checkout -b release/v2.0.0

# Merge feature branches as they're ready
git merge feature/menu-generation-refactor
git merge feature/payment-improvements
git merge feature/order-tracking

# Test the combined changes in dev environment
# Deploy release/v2.0.0 to dev for integration testing

# When ready, create PR from release/v2.0.0 to main
# Tag after merge: git tag v2.0.0
```

#### Scenario 2: Preparing Release While Develop Continues

**Problem:** You want to freeze features for v1.5.0 release, but develop needs to continue accepting new v1.6.0 features.

**Solution:**
```bash
# Create release branch to freeze feature set
git checkout develop
git checkout -b release/v1.5.0

# Only bug fixes go to release/v1.5.0
# New features continue to develop

# Bug fix workflow:
git checkout -b bugfix/release-prep-fix release/v1.5.0
# Fix bug, create PR to release/v1.5.0
# After merge, also merge to develop

# When release/v1.5.0 is stable:
# Create PR to main, merge, tag v1.5.0
```

#### Scenario 3: Extended Testing Period

**Problem:** You need a week of focused testing before production deployment, but don't want to block develop.

**Solution:**
```bash
# Create release branch for testing
git checkout develop
git checkout -b release/v1.8.0

# QA team tests release/v1.8.0 branch
# Deploy to dev environment for testing
# Bug fixes go to release branch, then back to develop

# After testing complete:
# Create PR to main, merge, tag v1.8.0
```

#### Scenario 4: Release Documentation and Changelog Preparation

**Problem:** You need time to prepare migration guides, update documentation, and write detailed changelog before releasing.

**Solution:**
```bash
# Create release branch
git checkout develop
git checkout -b release/v3.0.0

# Add documentation, changelog, migration guides
# Update version numbers in files
# Prepare release notes

# When documentation is complete:
# Create PR to main, merge, tag v3.0.0
```

### Release Branch Workflow

When using a release branch:

#### Step 1: Create Release Branch
```bash
git checkout develop
git pull origin develop
git checkout -b release/v1.5.0
git push origin release/v1.5.0
```

#### Step 2: Apply Bug Fixes (If Needed)
```bash
# Create bugfix branch from release branch
git checkout -b bugfix/menu-display release/v1.5.0

# Fix bug and create PR to release branch
# After merging to release branch, also merge to develop
git checkout develop
git merge bugfix/menu-display
```

#### Step 3: Deploy for Testing
```bash
# Deploy release branch to dev environment for final testing
# (Your dev environment can temporarily point to release branch)
```

#### Step 4: Merge to Main and Tag
```bash
# Create PR from release/v1.5.0 to main
# After merge:
git checkout main
git pull origin main
git tag -a v1.5.0 -m "Release v1.5.0"
git push origin v1.5.0
```

#### Step 5: Merge Back to Develop
```bash
# Ensure develop has any fixes made in release branch
git checkout develop
git merge main
git push origin develop
```

#### Step 6: Delete Release Branch (Optional)
```bash
# After successful deployment, delete release branch
git branch -d release/v1.5.0
git push origin --delete release/v1.5.0

# The tag (v1.5.0) preserves the version history
```

## When NOT to Use Release Branches

❌ **Don't use release branches for:**

- **Simple feature releases** - Just PR from develop to main and tag
- **Single bug fixes** - Use hotfix workflow directly to main
- **Every release** - Only use when you have one of the specific scenarios above
- **Long-lived branches** - Release branches should be short-lived (days, not weeks)

## Version History and Changelog

### Maintaining CHANGELOG.md

Keep a `CHANGELOG.md` file in the repository root following [Keep a Changelog](https://keepachangelog.com/) format:

```markdown
# Changelog

All notable changes to this project will be documented in this file.

## [Unreleased]

### Added
- Feature X in development

## [1.5.0] - 2025-10-25

### Added
- Menu generation refactor for improved performance
- Order routing enhancements

### Fixed
- Payment processing timeout issues
- Menu pricing calculation errors

### Changed
- Updated to .NET 8.0
- Upgraded NServiceBus to v9.0.0

## [1.4.0] - 2025-09-15
...
```

### Viewing Release History

```bash
# See all releases with dates
git tag -l "v*" --sort=-v:refname --format='%(refname:short)%09%(creatordate:short)%09%(subject)'

# See changes between versions
git log v1.4.0..v1.5.0 --oneline

# See detailed changes with files
git log v1.4.0..v1.5.0 --stat
```

## CI/CD Integration

### Azure DevOps Pipeline Configuration

Update your pipelines to support tag-based deployments:

**Option 1: Trigger on Tag Push**
```yaml
trigger:
  tags:
    include:
    - v*
  branches:
    include:
    - main
    - develop
```

**Option 2: Manual Trigger with Tag Parameter**
```yaml
parameters:
- name: deployVersion
  displayName: 'Version to Deploy (tag name or branch)'
  type: string
  default: 'main'

steps:
- checkout: self
  ref: $(deployVersion)
```

## Best Practices

### Do's ✅

- **Always tag releases** - Every production deployment should have a tag
- **Use annotated tags** - Include release notes: `git tag -a v1.0.0 -m "Release notes"`
- **Follow semantic versioning** - MAJOR.MINOR.PATCH format
- **Update CHANGELOG.md** - Keep version history documented
- **Test before tagging** - Tag only after successful merge to main
- **Keep tags immutable** - Never delete/recreate tags; create new version instead
- **Merge release branches back to develop** - Keep branches in sync

### Don'ts ❌

- **Don't tag develop branch** - Tags should only be on main (production)
- **Don't reuse version numbers** - Each release gets a unique version
- **Don't create release branches by default** - Use only when needed (see scenarios above)
- **Don't keep release branches long-term** - Delete after merging and tagging
- **Don't skip documentation** - Always update CHANGELOG.md
- **Don't deploy without tags** - Tags provide rollback safety

## Summary

### Typical Release Flow (90% of releases)
```
feature/X → develop → PR → main → tag v1.5.0 → deploy
```

### Release Branch Flow (10% of releases - special cases only)
```
feature/X → develop → release/v1.5.0 → PR → main → tag v1.5.0 → deploy
                                ↓
                            bug fixes
                                ↓
                            develop (backport)
```

### Hotfix Flow
```
hotfix/X → main → tag v1.5.1 → deploy → backport to develop
```

## Additional Resources

- [Semantic Versioning](https://semver.org/)
- [Keep a Changelog](https://keepachangelog.com/)
- [Git Tagging Documentation](https://git-scm.com/book/en/v2/Git-Basics-Tagging)
- [Branch Policies Documentation](./BRANCH_POLICIES.md)
- [Deployment Guide](../deploy/README.md)
