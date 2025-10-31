# Aggregator Integrator - Documentation Index

Welcome to the Aggregator Integrator documentation! This guide will help you find the information you need.

## 📚 Table of Contents

- [Getting Started](#getting-started)
- [Development](#development)
- [Deployment](#deployment)
- [Processes & Workflows](#processes--workflows)
- [Architecture](#architecture)
- [Additional Resources](#additional-resources)

---

## 🚀 Getting Started

### New Developers Start Here!

**[Developer Getting Started Guide](./DEVELOPER_GETTING_STARTED.md)** ⭐  
Complete guide for setting up your development environment, building the solution, and making your first contribution.

**Contents:**
- Prerequisites and tools installation
- Cloning and initial setup
- Building and running the application
- Testing strategies
- Coding standards and conventions
- Common tasks and troubleshooting

---

## 💻 Development

### Branch Policies & Git Workflow

**[Branch Policies](./BRANCH_POLICIES.md)**  
Comprehensive guide to our branching strategy, PR requirements, and code review process.

**Contents:**
- Branching strategy (Git Flow)
- Branch naming conventions
- Pull request guidelines
- Code review checklist
- Merge policies
- Protected branch rules

### Coding Standards

See the **[Developer Getting Started Guide](./DEVELOPER_GETTING_STARTED.md)** for:
- EditorConfig rules
- Roslyn analyzer settings
- SOLID principles
- Dependency injection patterns
- Async/await best practices

---

## 🚀 Deployment

### Deployment Overview

**[Automated Processes & CI/CD](./AUTOMATED_PROCESSES.md)**  
Complete documentation of our CI/CD pipeline, automated testing, and deployment procedures.

**Contents:**
- CI/CD pipeline architecture
- Build process
- Testing strategy (unit, integration, E2E)
- Deployment process (Dev → Staging → Production)
- Automated quality gates
- Monitoring & alerts
- Rollback procedures

### Deployment Guides

Located in `/deploy/` folder:

**[Quick Start Guide](../deploy/QUICK_START.md)**  
Fast-track deployment for experienced users.

**[Testing Guide](../deploy/TESTING_GUIDE.md)**  
How to test deployments and validate releases.

**[Optimization Guide](../deploy/OPTIMIZATION_GUIDE.md)**  
Performance optimization tips for Azure resources.

**[Infrastructure README](../deploy/README-OPTIMIZATION.md)**  
Additional infrastructure optimization notes.

---

## 🔄 Processes & Workflows

### Automated Processes

**[Automated Processes Documentation](./AUTOMATED_PROCESSES.md)**  
Detailed breakdown of all automated processes:
- Menu generation (UberEats, Mr D, Kiosk)
- Order processing workflows
- Auto-scaling
- Password resets
- Price updates

### Manual Processes

Located in `/manual/` folder:
- Test orders (Postman collections)
- Azurite local development setup
- Log Analytics queries
- Menu samples

---

## 🏗️ Architecture

### Architecture Decisions

**Architecture Decision Records (ADRs):**

Located in `/adr/` folder:

1. **[NServiceBus for Managing Sagas](../adr/001.NServiceBusForManagingSagas.md)**  
   Why we chose NServiceBus for saga orchestration

2. **[Function Apps for Manual Backend Processes](../adr/002.FunctionAppsForManualBackendProcess.md)**  
   Decision to use Azure Functions for background tasks

### Implementation Summary

**[Implementation Summary](./IMPLEMENTATION_SUMMARY.md)**  
Overview of the current implementation and system architecture.

### Central Package Management

**[CPM Migration Summary](./CPM_MIGRATION_SUMMARY.md)**  
Details about our migration to Central Package Management and benefits.

---

## 📖 Additional Resources

### Recent Initiatives

**[Completed Tasks Summary](../COMPLETED_TASKS_SUMMARY.md)**  
Latest improvements and technical debt resolutions.

### Project Structure

```
AggregatorIntegrator/
├── src/                          # Source code
│   ├── API/                      # REST API
│   ├── WorkflowHost/             # Workflow orchestration
│   ├── Automation/               # Azure Functions (background jobs)
│   ├── *Host/                    # Service hosts (UberEats, MrD, Kiosk, Tracing)
│   ├── *.Contracts/              # Shared contracts
│   └── Utilities/                # Shared utilities
├── deploy/                       # Deployment scripts and configs
│   ├── environment/              # Bicep infrastructure templates
│   └── settings/                 # Environment-specific settings
├── docs/                         # Documentation (you are here!)
├── adr/                          # Architecture Decision Records
└── manual/                       # Manual testing resources
```

---

## 🔗 Quick Links

### For New Developers
1. Read [Developer Getting Started Guide](./DEVELOPER_GETTING_STARTED.md)
2. Review [Branch Policies](./BRANCH_POLICIES.md)
3. Check [Automated Processes](./AUTOMATED_PROCESSES.md) for CI/CD info

### For DevOps/Infrastructure
1. Check `/deploy/` folder for deployment scripts
2. Read [Automated Processes](./AUTOMATED_PROCESSES.md) for pipeline details
3. Review [Optimization Guide](../deploy/OPTIMIZATION_GUIDE.md)

### For Product/Project Management
1. Review [Implementation Summary](./IMPLEMENTATION_SUMMARY.md)
2. Check [ADRs](../adr/) for architectural decisions
3. See [Automated Processes](./AUTOMATED_PROCESSES.md) for workflow details

---

## 🆘 Need Help?

### Common Questions

**Q: How do I set up my development environment?**  
A: Follow the [Developer Getting Started Guide](./DEVELOPER_GETTING_STARTED.md)

**Q: How do I create a feature branch?**  
A: See [Branch Policies](./BRANCH_POLICIES.md#branch-naming-conventions)

**Q: Where are the deployment scripts?**  
A: Check the `/deploy/` folder and [Automated Processes](./AUTOMATED_PROCESSES.md)

**Q: How does the CI/CD pipeline work?**  
A: Read [Automated Processes - CI/CD Pipeline](./AUTOMATED_PROCESSES.md#cicd-pipeline-architecture)

**Q: What's the release process?**  
A: See [Automated Processes - Deployment Process](./AUTOMATED_PROCESSES.md#deployment-process)

### Contact

- **Slack**: #dev-aggregator-integrator
- **Teams**: Aggregator Dev Team
- **JIRA**: [Project Board Link]

---

## 📝 Contributing to Documentation

Found an issue or want to improve the docs?

1. Create a branch: `docs/update-documentation`
2. Make your changes
3. Submit a PR with the label `documentation`

---

**Last Updated:** October 31, 2025  
**Maintained By:** Development Team
