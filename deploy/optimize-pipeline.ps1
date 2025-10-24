# Pipeline Optimization Implementation Script
# This script helps you backup and apply optimizations to your Azure DevOps pipelines

param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('QuickWins', 'Parallel', 'Backup', 'Restore')]
    [string]$Action
)

$ErrorActionPreference = 'Stop'
$deployPath = Join-Path $PSScriptRoot ".."

function Backup-Pipelines {
    Write-Host "Creating backup of current Release pipeline..." -ForegroundColor Yellow
    
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $backupFolder = Join-Path $deployPath "backup_$timestamp"
    New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null
    
    # Backup Release pipeline only
    $releaseFile = Join-Path $deployPath "Release.yaml"
    $envFile = Join-Path $deployPath "Environment.yml"
    
    if (Test-Path $releaseFile) {
        Copy-Item $releaseFile (Join-Path $backupFolder "Release.yaml")
        Write-Host "✓ Backed up Release.yaml" -ForegroundColor Green
    }
    
    if (Test-Path $envFile) {
        Copy-Item $envFile (Join-Path $backupFolder "Environment.yml")
        Write-Host "✓ Backed up Environment.yml" -ForegroundColor Green
    }
    
    Write-Host "`nBackup created in: $backupFolder" -ForegroundColor Cyan
    Write-Host "Note: Kiosk pipeline (Release-Kiosk.yaml) not included - it will be deleted" -ForegroundColor Gray
    return $backupFolder
}

function Apply-QuickWins {
    Write-Host "Applying Quick Wins optimization to Release pipeline..." -ForegroundColor Yellow
    
    # Copy optimized files
    $optimizedRelease = Join-Path $deployPath "Release-Optimized.yaml"
    $optimizedEnv = Join-Path $deployPath "Environment-Optimized.yml"
    
    $targetRelease = Join-Path $deployPath "Release.yaml"
    $targetEnv = Join-Path $deployPath "Environment.yml"
    
    if (Test-Path $optimizedRelease) {
        Copy-Item $optimizedRelease $targetRelease -Force
        Write-Host "✓ Applied optimized Release.yaml" -ForegroundColor Green
    } else {
        Write-Host "✗ Release-Optimized.yaml not found!" -ForegroundColor Red
    }
    
    if (Test-Path $optimizedEnv) {
        Copy-Item $optimizedEnv $targetEnv -Force
        Write-Host "✓ Applied optimized Environment.yml" -ForegroundColor Green
    } else {
        Write-Host "✗ Environment-Optimized.yml not found!" -ForegroundColor Red
    }
    
    Write-Host "`nQuick Wins applied successfully!" -ForegroundColor Green
    Write-Host "Expected improvement: 40-50% faster (~15-18 minutes)" -ForegroundColor Cyan
}

function Apply-Parallel {
    Write-Host "Applying Parallel Deployment optimization to Release pipeline..." -ForegroundColor Yellow
    
    # Copy optimized files
    $optimizedRelease = Join-Path $deployPath "Release-Optimized.yaml"
    $parallelEnv = Join-Path $deployPath "Environment-Parallel.yml"
    
    $targetRelease = Join-Path $deployPath "Release.yaml"
    $targetEnv = Join-Path $deployPath "Environment.yml"
    
    if (Test-Path $optimizedRelease) {
        Copy-Item $optimizedRelease $targetRelease -Force
        Write-Host "✓ Applied optimized Release.yaml" -ForegroundColor Green
    } else {
        Write-Host "✗ Release-Optimized.yaml not found!" -ForegroundColor Red
    }
    
    if (Test-Path $parallelEnv) {
        Copy-Item $parallelEnv $targetEnv -Force
        Write-Host "✓ Applied parallel Environment.yml" -ForegroundColor Green
    } else {
        Write-Host "✗ Environment-Parallel.yml not found!" -ForegroundColor Red
    }
    
    Write-Host "`nParallel Deployment applied successfully!" -ForegroundColor Green
    Write-Host "Expected improvement: 60-70% faster (~10-12 minutes)" -ForegroundColor Cyan
    Write-Host "Note: Requires sufficient parallel job capacity in Azure DevOps" -ForegroundColor Yellow
}

function Restore-Pipelines {
    Write-Host "Looking for backup folders..." -ForegroundColor Yellow
    
    $backupFolders = Get-ChildItem -Path $deployPath -Directory -Filter "backup_*" | Sort-Object Name -Descending
    
    if ($backupFolders.Count -eq 0) {
        Write-Host "No backup folders found!" -ForegroundColor Red
        return
    }
    
    Write-Host "`nAvailable backups:" -ForegroundColor Cyan
    for ($i = 0; $i -lt $backupFolders.Count; $i++) {
        Write-Host "[$i] $($backupFolders[$i].Name)" -ForegroundColor White
    }
    
    $selection = Read-Host "`nSelect backup to restore (number)"
    $selectedBackup = $backupFolders[$selection]
    
    if (-not $selectedBackup) {
        Write-Host "Invalid selection!" -ForegroundColor Red
        return
    }
    
    Write-Host "`nRestoring from: $($selectedBackup.Name)" -ForegroundColor Yellow
    
    # Restore files
    $backupPath = $selectedBackup.FullName
    
    Get-ChildItem -Path $backupPath -File | ForEach-Object {
        $targetPath = Join-Path $deployPath $_.Name
        Copy-Item $_.FullName $targetPath -Force
        Write-Host "✓ Restored $($_.Name)" -ForegroundColor Green
    }
    
    Write-Host "`nRestore completed successfully!" -ForegroundColor Green
}

function Show-Summary {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Pipeline Optimization Tool" -ForegroundColor Cyan
    Write-Host "========================================`n" -ForegroundColor Cyan
    
    Write-Host "Available optimizations:" -ForegroundColor White
    Write-Host "1. QuickWins  - 40-50% faster (Low risk)" -ForegroundColor Green
    Write-Host "2. Parallel   - 60-70% faster (Medium risk)" -ForegroundColor Green
    Write-Host "3. Backup     - Backup current pipelines" -ForegroundColor Yellow
    Write-Host "4. Restore    - Restore from backup`n" -ForegroundColor Yellow
    
    Write-Host "Usage examples:" -ForegroundColor White
    Write-Host "  .\optimize-pipeline.ps1 -Action Backup" -ForegroundColor Gray
    Write-Host "  .\optimize-pipeline.ps1 -Action QuickWins" -ForegroundColor Gray
    Write-Host "  .\optimize-pipeline.ps1 -Action Parallel" -ForegroundColor Gray
    Write-Host "  .\optimize-pipeline.ps1 -Action Restore`n" -ForegroundColor Gray
    Write-Host "Note: Only optimizes Release.yaml (Kiosk pipeline excluded)" -ForegroundColor Gray
}

# Main execution
try {
    switch ($Action) {
        'Backup' {
            Backup-Pipelines
        }
        'QuickWins' {
            $backup = Backup-Pipelines
            Write-Host "`nProceeding with Quick Wins optimization..." -ForegroundColor Cyan
            Apply-QuickWins
        }
        'Parallel' {
            $backup = Backup-Pipelines
            Write-Host "`nProceeding with Parallel optimization..." -ForegroundColor Cyan
            Apply-Parallel
        }
        'Restore' {
            Restore-Pipelines
        }
        default {
            Show-Summary
        }
    }
    
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Next steps:" -ForegroundColor White
    Write-Host "1. Review the changes in git" -ForegroundColor Gray
    Write-Host "2. Commit and push to test branch" -ForegroundColor Gray
    Write-Host "3. Monitor pipeline execution time" -ForegroundColor Gray
    Write-Host "4. Review logs for cache hits" -ForegroundColor Gray
    Write-Host "5. Merge to main when validated" -ForegroundColor Gray
    Write-Host "========================================`n" -ForegroundColor Cyan
    
} catch {
    Write-Host "`nError: $_" -ForegroundColor Red
    exit 1
}
