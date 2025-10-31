<#
.SYNOPSIS
    Removes files that contain only whitespace from the working directory.

.DESCRIPTION
    This script scans the working directory for files that are empty or contain only
    whitespace characters (spaces, tabs, newlines). It's useful for cleaning up PRs
    before submission to ensure no meaningless files are included.

.PARAMETER Path
    The root path to scan. Defaults to current directory.

.PARAMETER Execute
    If specified, actually removes the files. Otherwise, performs a dry-run.

.PARAMETER Force
    If specified with -Execute, removes files without prompting for confirmation.

.PARAMETER ExcludePatterns
    Array of glob patterns to exclude from scanning (e.g., '*.min.js', 'node_modules/*').

.EXAMPLE
    .\remove-whitespace-only-files.ps1
    Performs a dry-run showing which files would be removed.

.EXAMPLE
    .\remove-whitespace-only-files.ps1 -Execute
    Removes whitespace-only files with confirmation prompts.

.EXAMPLE
    .\remove-whitespace-only-files.ps1 -Execute -Force
    Removes whitespace-only files without confirmation.

.EXAMPLE
    .\remove-whitespace-only-files.ps1 -Path "src" -Execute
    Removes whitespace-only files from the src directory only.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [string]$Path = ".",
    
    [Parameter(Mandatory=$false)]
    [switch]$Execute = $false,
    
    [Parameter(Mandatory=$false)]
    [switch]$Force = $false,
    
    [Parameter(Mandatory=$false)]
    [string[]]$ExcludePatterns = @('node_modules/*', '.git/*', 'bin/*', 'obj/*', '.vs/*', 'packages/*')
)

# Ensure we're in a git repository
if (-not (Test-Path ".git" -PathType Container)) {
    Write-Error "Not in a git repository root. Please run this script from the repository root."
    exit 1
}

Write-Host "Scanning for whitespace-only files..." -ForegroundColor Cyan
Write-Host "Root path: $Path" -ForegroundColor Gray
Write-Host ""

# Get all files in the working directory
$allFiles = Get-ChildItem -Path $Path -File -Recurse -ErrorAction SilentlyContinue

# Filter out excluded patterns
$filesToCheck = $allFiles | Where-Object {
    $file = $_
    $relativePath = $file.FullName.Replace((Get-Location).Path, "").TrimStart('\', '/')
    
    $shouldExclude = $false
    foreach ($pattern in $ExcludePatterns) {
        if ($relativePath -like $pattern) {
            $shouldExclude = $true
            break
        }
    }
    
    -not $shouldExclude
}

Write-Host "Checking $($filesToCheck.Count) files..." -ForegroundColor Gray
Write-Host ""

$whitespaceOnlyFiles = @()

foreach ($file in $filesToCheck) {
    try {
        # Read file content
        $content = Get-Content -Path $file.FullName -Raw -ErrorAction SilentlyContinue
        
        # Check if file is empty or contains only whitespace
        if ([string]::IsNullOrWhiteSpace($content)) {
            $whitespaceOnlyFiles += $file
            
            $size = $file.Length
            $relativePath = $file.FullName.Replace((Get-Location).Path, "").TrimStart('\', '/')
            
            Write-Host "[FOUND] $relativePath" -ForegroundColor Yellow
            Write-Host "        Size: $size bytes" -ForegroundColor Gray
        }
    }
    catch {
        Write-Warning "Could not read file: $($file.FullName) - $($_.Exception.Message)"
    }
}

Write-Host ""
Write-Host "Summary:" -ForegroundColor Cyan
Write-Host "--------" -ForegroundColor Cyan
Write-Host "Total files checked: $($filesToCheck.Count)" -ForegroundColor White
Write-Host "Whitespace-only files found: $($whitespaceOnlyFiles.Count)" -ForegroundColor $(if ($whitespaceOnlyFiles.Count -gt 0) { 'Yellow' } else { 'Green' })

if ($whitespaceOnlyFiles.Count -eq 0) {
    Write-Host ""
    Write-Host "No whitespace-only files found. Repository is clean!" -ForegroundColor Green
    exit 0
}

Write-Host ""

if (-not $Execute) {
    Write-Host "DRY-RUN MODE: No files were removed." -ForegroundColor Cyan
    Write-Host "To actually remove these files, run with -Execute parameter:" -ForegroundColor Cyan
    Write-Host "  .\remove-whitespace-only-files.ps1 -Execute" -ForegroundColor White
    Write-Host ""
    Write-Host "To remove without confirmation prompts:" -ForegroundColor Cyan
    Write-Host "  .\remove-whitespace-only-files.ps1 -Execute -Force" -ForegroundColor White
    exit 0
}

# Execute mode - remove files
Write-Host "EXECUTE MODE: Removing whitespace-only files..." -ForegroundColor Yellow
Write-Host ""

$removedCount = 0
$failedCount = 0

foreach ($file in $whitespaceOnlyFiles) {
    $relativePath = $file.FullName.Replace((Get-Location).Path, "").TrimStart('\', '/')
    
    $shouldRemove = $Force
    
    if (-not $Force) {
        $response = Read-Host "Remove '$relativePath'? (y/n)"
        $shouldRemove = $response -eq 'y' -or $response -eq 'Y'
    }
    
    if ($shouldRemove) {
        try {
            Remove-Item -Path $file.FullName -Force
            Write-Host "[REMOVED] $relativePath" -ForegroundColor Green
            $removedCount++
            
            # Also remove from git index if it's tracked
            $gitStatus = git ls-files $relativePath 2>$null
            if ($gitStatus) {
                git rm --cached $relativePath 2>$null | Out-Null
                Write-Host "          Removed from git index" -ForegroundColor Gray
            }
        }
        catch {
            Write-Error "Failed to remove '$relativePath': $($_.Exception.Message)"
            $failedCount++
        }
    }
    else {
        Write-Host "[SKIPPED] $relativePath" -ForegroundColor Gray
    }
}

Write-Host ""
Write-Host "Removal Summary:" -ForegroundColor Cyan
Write-Host "----------------" -ForegroundColor Cyan
Write-Host "Files removed: $removedCount" -ForegroundColor $(if ($removedCount -gt 0) { 'Green' } else { 'White' })
Write-Host "Files failed: $failedCount" -ForegroundColor $(if ($failedCount -gt 0) { 'Red' } else { 'White' })
Write-Host "Files skipped: $($whitespaceOnlyFiles.Count - $removedCount - $failedCount)" -ForegroundColor Gray

if ($removedCount -gt 0) {
    Write-Host ""
    Write-Host "Files have been removed. Don't forget to commit the changes:" -ForegroundColor Cyan
    Write-Host "  git add -A" -ForegroundColor White
    Write-Host "  git commit -m 'chore: remove whitespace-only files'" -ForegroundColor White
}

exit 0
