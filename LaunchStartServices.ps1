Start-Process powershell `
    -Verb RunAs `
    -ArgumentList "-ExecutionPolicy Bypass -File `"$PSScriptRoot\StartServices.ps1`""