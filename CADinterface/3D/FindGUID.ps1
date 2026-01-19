
$searchTerms = @("SEPreview", "Solid Edge Preview")
$found = $false

Write-Host "Searching HKCR for SEPreview..."
$keys = Get-ChildItem "HKCR:\CLSID" -ErrorAction SilentlyContinue
foreach ($key in $keys) {
    $default = (Get-ItemProperty $key.PSPath).'(default)'
    if ($default -match "SEPreview") {
        Write-Host "Found CLSID: $($key.PSChildName) -> $default"
        
        # Try to find TypeLib
        $typeLib = (Get-ItemProperty "$($key.PSPath)\TypeLib" -ErrorAction SilentlyContinue).'(default)'
        if ($typeLib) {
            Write-Host "   TypeLib GUID: $typeLib"
            $found = $true
        }
    }
}

if (-not $found) {
    Write-Host "Searching HKCR\TypeLib..."
    Get-ChildItem "HKCR:\TypeLib" -Recurse -Depth 2 -ErrorAction SilentlyContinue | ForEach-Object {
        $v = (Get-ItemProperty $_.PSPath).'(default)'
        if ($v -match "Preview") {
            Write-Host "Possible Match: $($_.PSChildName) -> $v"
        }
    }
}
