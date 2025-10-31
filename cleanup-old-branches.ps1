# Branch Cleanup Script
# This script identifies old feature branches that have been merged and can be deleted
# Review the list before executing the delete commands

param(
    [switch]$Execute = $false,
    [switch]$Force,
    [int]$DaysOld = 90
)

Write-Host "=== Git Branch Cleanup Tool ===" -ForegroundColor Cyan
Write-Host ""

if (!$Execute) {
    Write-Host "Running in DRY RUN mode - no branches will be deleted" -ForegroundColor Yellow
    Write-Host "Use -Execute to actually delete branches" -ForegroundColor Yellow
    Write-Host ""
}

# Fetch latest from remote
Write-Host "Fetching latest from remote..." -ForegroundColor White
git fetch --prune

# Get all remote branches
$remoteBranches = git branch -r | Where-Object { $_ -notmatch "HEAD" } | ForEach-Object { $_.Trim() }

# Protected branches (never delete these)
$protectedBranches = @(
    "origin/main",
    "origin/develop",
    "origin/kiosk-main"
)

# Branches to review for deletion
$branchesToReview = @()

Write-Host "Analyzing branches..." -ForegroundColor White
Write-Host ""

foreach ($branch in $remoteBranches) {
    if ($protectedBranches -contains $branch) {
        continue
    }

    # Get branch name without origin/
    $branchName = $branch -replace "origin/", ""
    
    # Check if it's a feature/bugfix/hotfix branch
    if ($branchName -match "^(feature|bugfix|hotfix)/") {
        
        # Get last commit date
        $lastCommitDate = git log -1 --format="%ci" $branch 2>$null
        
        if ($lastCommitDate) {
            $commitDate = [DateTime]::Parse($lastCommitDate)
            $daysOld = ([DateTime]::Now - $commitDate).Days
            
            # Check if merged into main or develop
            $mergedToMain = git branch -r --merged origin/main | Select-String -Pattern $branch -Quiet
            $mergedToDevelop = git branch -r --merged origin/develop | Select-String -Pattern $branch -Quiet
            $mergedToKiosk = git branch -r --merged origin/kiosk-main | Select-String -Pattern $branch -Quiet
            
            $status = if ($mergedToMain -or $mergedToDevelop -or $mergedToKiosk) { 
                "MERGED" 
            } else { 
                "NOT MERGED" 
            }
            
            $branchesToReview += [PSCustomObject]@{
                Branch = $branch
                BranchName = $branchName
                LastCommit = $commitDate.ToString("yyyy-MM-dd")
                DaysOld = $daysOld
                Status = $status
                Merged = ($mergedToMain -or $mergedToDevelop -or $mergedToKiosk)
            }
        }
    }
}

# Sort by days old
$branchesToReview = $branchesToReview | Sort-Object -Property DaysOld -Descending

# Display results
Write-Host "=== Branch Analysis ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Total remote branches: $($remoteBranches.Count)" -ForegroundColor White
Write-Host "Protected branches: $($protectedBranches.Count)" -ForegroundColor Green
Write-Host "Branches to review: $($branchesToReview.Count)" -ForegroundColor Yellow
Write-Host ""

# Categorize branches
$mergedOldBranches = $branchesToReview | Where-Object { $_.Merged -and $_.DaysOld -gt $DaysOld }
$mergedRecentBranches = $branchesToReview | Where-Object { $_.Merged -and $_.DaysOld -le $DaysOld }
$unmergedOldBranches = $branchesToReview | Where-Object { -not $_.Merged -and $_.DaysOld -gt $DaysOld }
$unmergedRecentBranches = $branchesToReview | Where-Object { -not $_.Merged -and $_.DaysOld -le $DaysOld }

# Show merged old branches (safe to delete)
if ($mergedOldBranches.Count -gt 0) {
    Write-Host "=== MERGED AND OLD (>$DaysOld days) - SAFE TO DELETE ===" -ForegroundColor Green
    $mergedOldBranches | Format-Table Branch, LastCommit, DaysOld -AutoSize
    Write-Host ""
}

# Show merged recent branches (probably safe to delete)
if ($mergedRecentBranches.Count -gt 0) {
    Write-Host "=== MERGED AND RECENT (<=$DaysOld days) - REVIEW BEFORE DELETE ===" -ForegroundColor Yellow
    $mergedRecentBranches | Format-Table Branch, LastCommit, DaysOld -AutoSize
    Write-Host ""
}

# Show unmerged old branches (WARNING - check before deleting)
if ($unmergedOldBranches.Count -gt 0) {
    Write-Host "=== NOT MERGED AND OLD - REVIEW CAREFULLY ===" -ForegroundColor Red
    $unmergedOldBranches | Format-Table Branch, LastCommit, DaysOld -AutoSize
    Write-Host ""
}

# Show unmerged recent branches (probably keep these)
if ($unmergedRecentBranches.Count -gt 0) {
    Write-Host "=== NOT MERGED AND RECENT - PROBABLY KEEP ===" -ForegroundColor Cyan
    $unmergedRecentBranches | Format-Table Branch, LastCommit, DaysOld -AutoSize
    Write-Host ""
}

# Generate delete commands
Write-Host "=== Recommended Actions ===" -ForegroundColor Cyan
Write-Host ""

if ($Execute) {
    if ($mergedOldBranches.Count -gt 0) {
        Write-Host "Deleting merged old branches..." -ForegroundColor Yellow
        
        foreach ($branch in $mergedOldBranches) {
            $branchName = $branch.BranchName
            Write-Host "  Deleting: $branchName" -ForegroundColor White
            
            if ($Force) {
                git push origin --delete $branchName
                if ($LASTEXITCODE -eq 0) {
                    Write-Host "    Deleted successfully" -ForegroundColor Green
                } else {
                    Write-Host "    Failed to delete" -ForegroundColor Red
                }
            } else {
                Write-Host "    (Use -Force to actually delete)" -ForegroundColor Gray
            }
        }
    }
} else {
    Write-Host "To delete MERGED AND OLD branches, run:" -ForegroundColor White
    Write-Host "  .\cleanup-old-branches.ps1 -Execute -Force" -ForegroundColor Cyan
    Write-Host ""
    
    if ($mergedOldBranches.Count -gt 0) {
        Write-Host "Or manually delete branches with these commands:" -ForegroundColor White
        foreach ($branch in $mergedOldBranches) {
            Write-Host "  git push origin --delete $($branch.BranchName)" -ForegroundColor Gray
        }
        Write-Host ""
    }
}

Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "  Safe to delete (merged and old): $($mergedOldBranches.Count)" -ForegroundColor Green
Write-Host "  Review before delete (merged and recent): $($mergedRecentBranches.Count)" -ForegroundColor Yellow
Write-Host "  Needs investigation (unmerged and old): $($unmergedOldBranches.Count)" -ForegroundColor Red
Write-Host "  Keep (unmerged and recent): $($unmergedRecentBranches.Count)" -ForegroundColor Cyan
Write-Host ""

if ($mergedOldBranches.Count -gt 0) {
    Write-Host "Tip: Start by deleting the merged old branches, they are safe to remove." -ForegroundColor White
}

exit 0
