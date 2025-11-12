# Extract all package versions from backup .csproj files to populate Directory.Packages.props

Write-Host "=== Extracting Package Versions from Backups ===" -ForegroundColor Cyan
Write-Host ""

# Find all backup files
$backupFiles = Get-ChildItem -Path "." -Filter "*.csproj.backup" -Recurse | Where-Object {
    $_.FullName -notmatch "\\bin\\" -and $_.FullName -notmatch "\\obj\\"
}

Write-Host "Found $($backupFiles.Count) backup files" -ForegroundColor Green
Write-Host ""

$packages = @{}

foreach ($backup in $backupFiles) {
    $content = Get-Content $backup.FullName -Raw
    
    # Match PackageReference with Version attribute
    $pattern = '<PackageReference\s+Include="([^"]+)"\s+Version="([^"]+)"'
    $matches = [regex]::Matches($content, $pattern)
    
    foreach ($match in $matches) {
        $packageName = $match.Groups[1].Value
        $version = $match.Groups[2].Value
        
        if ($packages.ContainsKey($packageName)) {
            # If version is different, keep the higher version
            $existingVersion = [Version]::Parse(($packages[$packageName] -replace '[^0-9.]', '.0.0.0').Substring(0, [Math]::Min(20, ($packages[$packageName] -replace '[^0-9.]', '.0.0.0').Length)))
            $newVersion = [Version]::Parse(($version -replace '[^0-9.]', '.0.0.0').Substring(0, [Math]::Min(20, ($version -replace '[^0-9.]', '.0.0.0').Length)))
            
            if ($newVersion -gt $existingVersion) {
                Write-Host "  Updating $packageName from $($packages[$packageName]) to $version" -ForegroundColor Yellow
                $packages[$packageName] = $version
            }
        } else {
            $packages[$packageName] = $version
            Write-Host "  Found $packageName = $version" -ForegroundColor DarkGray
        }
    }
}

Write-Host ""
Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "Total unique packages found: $($packages.Count)" -ForegroundColor Green
Write-Host ""
Write-Host "Package versions (sorted):" -ForegroundColor White
$packages.GetEnumerator() | Sort-Object Name | ForEach-Object {
    Write-Host "  $($_.Key) = $($_.Value)" -ForegroundColor Gray
}
