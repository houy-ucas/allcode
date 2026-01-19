$paths = @("C:\Program Files", "C:\Program Files (x86)", "D:\Program Files", "E:\Program Files")
foreach ($p in $paths) {
    if (Test-Path $p) {
        Get-ChildItem -Path $p -Filter "SEPreview.ocx" -Recurse -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "FOUND: $($_.FullName)" }
    }
}
