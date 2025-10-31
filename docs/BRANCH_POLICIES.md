# Branch Policies and Git Workflow

## Table of Contents
- [Branching Strategy](#branching-strategy)
- [Branch Naming Conventions](#branch-naming-conventions)
- [Pull Request Guidelines](#pull-request-guidelines)
- [Code Review Process](#code-review-process)
- [Merge Policies](#merge-policies)
- [Protected Branches](#protected-branches)

## Branching Strategy

We follow a **Git Flow** inspired branching model with the following main branches:

### Main Branches

#### `main` (Production)
- **Purpose**: Production-ready code
- **Protection**: Fully protected
- **Deployment**: Auto-deploys to production
- **Rules**:
  - No direct commits
  - Requires PR approval from 2+ reviewers
  - All CI/CD checks must pass
  - Must be up-to-date with base branch

#### `develop` (Integration)
- **Purpose**: Integration branch for features
- **Protection**: Protected
- **Deployment**: Auto-deploys to staging
- **Rules**:
  - No direct commits
  - Requires PR approval from 1+ reviewer
  - All CI/CD checks must pass

### Supporting Branches

#### `feature/*` - Feature Development
- **Purpose**: New features and enhancements
- **Branched from**: `develop`
- **Merges back to**: `develop`
- **Naming**: `feature/TICKET-123-short-description`
- **Lifetime**: Deleted after merge

#### `bugfix/*` - Bug Fixes
- **Purpose**: Bug fixes for develop branch
- **Branched from**: `develop`
- **Merges back to**: `develop`
- **Naming**: `bugfix/TICKET-123-short-description`
- **Lifetime**: Deleted after merge

#### `hotfix/*` - Production Hotfixes
- **Purpose**: Critical production fixes
- **Branched from**: `main`
- **Merges back to**: `main` AND `develop`
- **Naming**: `hotfix/TICKET-123-short-description`
- **Lifetime**: Deleted after merge
- **Special**: Requires emergency approval process

#### `release/*` - Release Preparation
- **Purpose**: Release preparation and versioning
- **Branched from**: `develop`
- **Merges back to**: `main` AND `develop`
- **Naming**: `release/v1.2.3`
- **Lifetime**: Deleted after merge

## Branch Naming Conventions

### Format
```
<type>/<ticket-number>-<short-description>
```

### Types
- `feature` - New feature or enhancement
- `bugfix` - Bug fix
- `hotfix` - Critical production fix
- `release` - Release preparation
- `refactor` - Code refactoring
- `docs` - Documentation only changes
- `test` - Test additions or changes
- `chore` - Build process or auxiliary tool changes

### Examples
```
feature/JIRA-1234-add-uber-eats-menu-generation
bugfix/JIRA-5678-fix-null-reference-in-order-processor
hotfix/JIRA-9999-fix-payment-processing-error
release/v2.1.0
refactor/JIRA-1111-improve-variant-strategy-pattern
docs/JIRA-2222-update-api-documentation
```

### Rules
- Use lowercase letters
- Use hyphens (`-`) to separate words
- Keep descriptions short but meaningful (max 50 characters)
- Always include ticket number when applicable

## Pull Request Guidelines

### PR Title Format
```
[TYPE] Ticket-123: Short description
```

Examples:
```
[FEATURE] JIRA-1234: Add UberEats menu generation
[BUGFIX] JIRA-5678: Fix null reference in order processor
[HOTFIX] JIRA-9999: Fix critical payment processing error
```

### PR Description Template
```markdown
## Description
Brief description of what this PR does

## Related Ticket
- Ticket: [JIRA-1234](link-to-ticket)

## Type of Change
- [ ] Feature (new functionality)
- [ ] Bug fix (fixes an issue)
- [ ] Hotfix (critical production fix)
- [ ] Refactor (code improvement without behavior change)
- [ ] Documentation
- [ ] Test
- [ ] Chore (build, dependencies, etc.)

## Changes Made
- Change 1
- Change 2
- Change 3

## Testing
- [ ] Unit tests added/updated
- [ ] Integration tests added/updated
- [ ] Manual testing completed
- [ ] All tests passing locally

## Screenshots (if applicable)
Add screenshots here

## Checklist
- [ ] Code follows project coding standards
- [ ] Self-review completed
- [ ] Comments added for complex logic
- [ ] Documentation updated
- [ ] No new warnings introduced
- [ ] Dependent changes merged

## Deployment Notes
Any special deployment considerations
```

### PR Size Guidelines
- **Small**: < 200 lines changed ✅ Ideal
- **Medium**: 200-500 lines changed ⚠️ Acceptable
- **Large**: > 500 lines changed ❌ Break into smaller PRs

Large PRs should be avoided. If necessary, discuss with the team first.

## Code Review Process

### Review Requirements

#### For `develop` branch:
- **Minimum**: 1 approval required
- **Recommended**: 2 approvals for major features
- **Who can approve**: Any senior developer or tech lead

#### For `main` branch:
- **Minimum**: 2 approvals required
- **Who can approve**: Tech leads or designated approvers only

### Review Checklist

#### Code Quality
- [ ] Code is readable and maintainable
- [ ] Follows C# coding conventions
- [ ] No code smells or anti-patterns
- [ ] Proper error handling
- [ ] No hardcoded values
- [ ] Logging appropriately implemented

#### Architecture
- [ ] Follows project architecture patterns
- [ ] Dependencies properly injected
- [ ] Separation of concerns maintained
- [ ] SOLID principles followed

#### Testing
- [ ] Unit tests included
- [ ] Tests cover edge cases
- [ ] Tests are meaningful (not just for coverage)
- [ ] Integration tests if needed

#### Security
- [ ] No sensitive data exposed
- [ ] Input validation present
- [ ] SQL injection prevention
- [ ] Authentication/authorization checked

#### Performance
- [ ] No obvious performance issues
- [ ] Database queries optimized
- [ ] Async/await used properly
- [ ] Resource disposal handled

#### Documentation
- [ ] XML comments on public APIs
- [ ] README updated if needed
- [ ] API documentation updated

### Review Response Time
- **Regular PRs**: Within 1 business day
- **Hotfixes**: Within 2 hours
- **Blockers**: Immediate (escalate to tech lead)

### Addressing Review Comments
- Respond to all comments
- Mark resolved comments as resolved
- Re-request review after making changes
- Don't mark conversations as resolved yourself (let reviewer do it)

## Merge Policies

### Merge Strategy
- **Default**: Squash and merge
- **Exceptions**: 
  - Release branches: Merge commit (preserves history)
  - Hotfixes: Merge commit (for traceability)

### Pre-Merge Requirements

#### All Branches
- [ ] All CI/CD checks pass
- [ ] Build succeeds
- [ ] All unit tests pass
- [ ] Code coverage threshold met (>= 80%)
- [ ] No merge conflicts
- [ ] Branch up-to-date with target

#### `develop` Branch
- [ ] 1+ approval
- [ ] All automated tests pass
- [ ] Staging deployment successful

#### `main` Branch
- [ ] 2+ approvals
- [ ] All automated tests pass
- [ ] Staging validation completed
- [ ] Release notes prepared
- [ ] Rollback plan documented

### Post-Merge Actions
1. Delete source branch (automatic)
2. Verify deployment (automatic)
3. Update ticket status
4. Notify team in appropriate channel
5. Monitor production metrics (for main branch)

## Protected Branches

### `main` Branch Protection
```yaml
Protection Rules:
  - Require pull request before merging
  - Require 2 approvals
  - Dismiss stale reviews when new commits pushed
  - Require review from code owners
  - Require status checks to pass:
    - Build
    - Unit Tests
    - Integration Tests
    - Code Coverage (80%+)
    - Security Scan
    - Code Quality (SonarQube)
  - Require branches to be up to date
  - Require conversation resolution
  - Require signed commits
  - Include administrators (no bypass)
  - Restrict push access
  - Allow force pushes: No
  - Allow deletions: No
```

### `develop` Branch Protection
```yaml
Protection Rules:
  - Require pull request before merging
  - Require 1 approval
  - Dismiss stale reviews when new commits pushed
  - Require status checks to pass:
    - Build
    - Unit Tests
    - Code Coverage (70%+)
  - Require branches to be up to date
  - Require conversation resolution
  - Allow force pushes: No
  - Allow deletions: No
```

## Emergency Procedures

### Hotfix Process
1. **Create hotfix branch** from `main`
   ```bash
   git checkout main
   git pull origin main
   git checkout -b hotfix/TICKET-123-critical-issue
   ```

2. **Fix the issue** with minimal changes
3. **Test thoroughly** in isolated environment
4. **Create PR** with `[HOTFIX]` tag
5. **Fast-track review** (2 hour SLA)
6. **Merge to main** after approval
7. **Cherry-pick to develop**
   ```bash
   git checkout develop
   git cherry-pick <commit-hash>
   ```
8. **Monitor production** closely

### Rollback Procedure
If a deployment causes issues:
1. **Immediate**: Revert merge commit
2. **Create rollback PR** from previous stable commit
3. **Fast-track approval**
4. **Deploy previous version**
5. **Document incident**
6. **Post-mortem meeting**

## Best Practices

### Commit Messages
Follow conventional commits format:
```
type(scope): subject

body (optional)

footer (optional)
```

Example:
```
feat(menu): add UberEats menu generation

- Implement menu generator for UberEats platform
- Add variant strategies for different meal types
- Include 24-hour store configuration

Closes JIRA-1234
```

### Keeping Branches Up-to-Date
```bash
# Update your feature branch with latest develop
git checkout develop
git pull origin develop
git checkout feature/my-branch
git rebase develop
```

### Resolving Conflicts
1. Update your branch with target branch
2. Resolve conflicts locally
3. Test thoroughly after resolution
4. Push resolved changes
5. Request re-review if significant changes

## Tools and Automation

### Branch Protection
- Configured in Azure DevOps / GitHub
- Enforced by CI/CD pipelines
- Cannot be bypassed

### PR Templates
- Auto-populated when creating PR
- Located in `.github/pull_request_template.md`

### Status Checks
- Build verification
- Unit test execution
- Code coverage analysis
- Security scanning
- Code quality analysis (SonarQube)
- Dependency vulnerability check

## Questions?
Contact the development team lead or refer to the [Developer Getting Started Guide](./DEVELOPER_GETTING_STARTED.md).
