$drives = Get-PSDrive -PSProvider FileSystem
foreach ($d in $drives) {
    try {
        $files = Get-ChildItem -Path "$($d.Root)Program Files\Siemens" -Filter "SEPreview.ocx" -Recurse -ErrorAction SilentlyContinue
        if ($files) {
            foreach ($f in $files) {
                Write-Host "FOUND: $($f.FullName)"
            }
        }
    } catch {}
}
