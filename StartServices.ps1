$services = @(
    "OracleServiceORCL"
    "OracleOraDB21Home2TNSListener"
    "MSSQLSERVER"
    "Splunkd"
)

foreach ($service in $services) {
    Write-Host "Starting $service..."
    Start-Service -Name $service
}

Get-Service $services |
    Select-Object Name, Status |
    Format-Table -AutoSize

Read-Host "Press Enter to close"