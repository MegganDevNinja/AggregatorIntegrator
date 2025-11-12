# Check for Vulnerable NuGet Packages
# Run this script to identify and report vulnerable packages in the solution

param(
    [switch]$Fix,
    [switch]$Detailed
)

Write-Host "=== NuGet Security Audit ===" -ForegroundColor Cyan
Write-Host ""

# Check if dotnet list package --vulnerable is available
$dotnetVersion = dotnet --version
Write-Host "Using .NET SDK version: $dotnetVersion" -ForegroundColor Green
Write-Host ""

# Find all .csproj files
$projectFiles = Get-ChildItem -Path "." -Filter "*.csproj" -Recurse

Write-Host "Found $($projectFiles.Count) projects to scan" -ForegroundColor Yellow
Write-Host ""

$vulnerablePackages = @()
$totalVulnerabilities = 0

foreach ($project in $projectFiles) {
    Write-Host "Scanning: $($project.Name)" -ForegroundColor White
    
    # Check for vulnerable packages
    $output = dotnet list "$($project.FullName)" package --vulnerable --include-transitive 2>&1
    
    if ($output -match "has the following vulnerable packages") {
        Write-Host "  ⚠️  Vulnerabilities found!" -ForegroundColor Red
        $vulnerablePackages += $project
        $totalVulnerabilities++
        
        if ($Detailed) {
            Write-Host "  Details:" -ForegroundColor Gray
            $output | Write-Host
        }
    } else {
        Write-Host "  ✅ No vulnerabilities" -ForegroundColor Green
    }
    Write-Host ""
}

# Summary
Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "Total projects scanned: $($projectFiles.Count)" -ForegroundColor White
Write-Host "Projects with vulnerabilities: $totalVulnerabilities" -ForegroundColor $(if ($totalVulnerabilities -gt 0) { "Red" } else { "Green" })
Write-Host ""

if ($totalVulnerabilities -gt 0) {
    Write-Host "⚠️  VULNERABILITIES DETECTED ⚠️" -ForegroundColor Red
    Write-Host ""
    Write-Host "Affected projects:" -ForegroundColor Yellow
    foreach ($project in $vulnerablePackages) {
        Write-Host "  - $($project.Name)" -ForegroundColor Red
    }
    Write-Host ""
    
    if ($Fix) {
        Write-Host "Attempting to upgrade packages..." -ForegroundColor Yellow
        foreach ($project in $vulnerablePackages) {
            Write-Host "Updating packages in: $($project.Name)" -ForegroundColor White
            dotnet add "$($project.FullName)" package --upgrade
        }
        Write-Host ""
        Write-Host "✅ Package updates complete. Please test thoroughly!" -ForegroundColor Green
    } else {
        Write-Host "To attempt automatic fix, run: .\check-vulnerabilities.ps1 -Fix" -ForegroundColor Cyan
        Write-Host "To see detailed output, run: .\check-vulnerabilities.ps1 -Detailed" -ForegroundColor Cyan
    }
    
    Write-Host ""
    Write-Host "Manual Review Required:" -ForegroundColor Yellow
    Write-Host "1. Review the vulnerability details above" -ForegroundColor White
    Write-Host "2. Check release notes for breaking changes" -ForegroundColor White
    Write-Host "3. Update Directory.Packages.props with new versions" -ForegroundColor White
    Write-Host "4. Test thoroughly before merging" -ForegroundColor White
    
    exit 1
} else {
    Write-Host "✅ No vulnerabilities detected! Great job!" -ForegroundColor Green
    exit 0
}
