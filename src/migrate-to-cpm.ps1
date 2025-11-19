# Migrate all .csproj files to Central Package Management (CPM)
# This script removes Version attributes from PackageReference elements

param(
    [switch]$WhatIf,
    [switch]$NoBackup
)

Write-Host "=== Migrating to Central Package Management ===" -ForegroundColor Cyan
Write-Host ""

if ($WhatIf) {
    Write-Host "Running in WhatIf mode - no changes will be made" -ForegroundColor Yellow
    Write-Host ""
}

# Find all .csproj files
$projectFiles = Get-ChildItem -Path "." -Filter "*.csproj" -Recurse | Where-Object {
    $_.FullName -notmatch "\\bin\\" -and $_.FullName -notmatch "\\obj\\"
}

Write-Host "Found $($projectFiles.Count) project files to process" -ForegroundColor Green
Write-Host ""

$totalChanges = 0

foreach ($project in $projectFiles) {
    Write-Host "Processing: $($project.Name)" -ForegroundColor White
    
    # Create backup if requested
    if (-not $NoBackup -and -not $WhatIf) {
        $backupPath = "$($project.FullName).backup"
        Copy-Item $project.FullName $backupPath -Force
        Write-Host "  Backup created: $($project.Name).backup" -ForegroundColor Gray
    }
    
    # Read the file
    $content = Get-Content $project.FullName -Raw
    $originalContent = $content
    
    # Remove Version attribute from PackageReference elements
    # Pattern matches: <PackageReference Include="PackageName" Version="x.x.x" />
    # or: <PackageReference Include="PackageName" Version="x.x.x">
    $pattern = '(<PackageReference\s+Include="[^"]+"\s+)Version="[^"]+"\s*'
    $replacement = '$1'
    
    $content = $content -replace $pattern, $replacement
    
    # Count changes
    $changes = ([regex]::Matches($originalContent, $pattern)).Count
    
    if ($changes -gt 0) {
        Write-Host "  Found $changes package references with versions" -ForegroundColor Yellow
        $totalChanges += $changes
        
        if (-not $WhatIf) {
            # Save the modified content
            Set-Content -Path $project.FullName -Value $content -NoNewline
            Write-Host "  Updated successfully" -ForegroundColor Green
        } else {
            Write-Host "  Would update $changes references" -ForegroundColor Cyan
        }
    } else {
        Write-Host "  No changes needed" -ForegroundColor DarkGray
    }
    Write-Host ""
}

Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "Total projects processed: $($projectFiles.Count)" -ForegroundColor White
Write-Host "Total package references updated: $totalChanges" -ForegroundColor $(if ($totalChanges -gt 0) { "Green" } else { "White" })

if ($WhatIf) {
    Write-Host ""
    Write-Host "This was a dry run. To apply changes, run:" -ForegroundColor Yellow
    Write-Host "  .\migrate-to-cpm.ps1" -ForegroundColor Cyan
} else {
    Write-Host ""
    Write-Host "Migration complete!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Build the solution: dotnet build" -ForegroundColor White
    Write-Host "2. If there are any errors, check Directory.Packages.props" -ForegroundColor White
    Write-Host "3. Add missing packages to Directory.Packages.props if needed" -ForegroundColor White
}
