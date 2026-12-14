# Clean-BinObj.ps1
# Deletes all "bin" and "obj" folders (and their contents) beneath the folder
# where this script resides. Nothing outside this folder is touched.

$ErrorActionPreference = 'Stop'

try {
    # Use the folder the script lives in (not the current working directory)
    $root = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($root)) {
        throw "Could not determine the script's folder. Please run this from a saved .ps1 file."
    }

    Write-Host ""
    Write-Host "============================================" -ForegroundColor Cyan
    Write-Host "  Clean bin / obj folders" -ForegroundColor Cyan
    Write-Host "============================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Script folder: $root" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "This script will DELETE every folder named 'bin' or 'obj'"
    Write-Host "(including all of their contents and subfolders) found in the"
    Write-Host "folder above and all folders beneath it."
    Write-Host "Folders inside 'node_modules' and '.git' are ignored."
    Write-Host ""

    # Find all bin/obj folders, ignoring node_modules and .git
    $matches = Get-ChildItem -Path $root -Directory -Recurse -Force |
        Where-Object {
            $_.Name -in @('bin', 'obj') -and
            $_.FullName -notmatch '[\\/](node_modules|\.git)[\\/]'
        } |
        Sort-Object FullName

    # Keep only top-most matches (e.g. skip obj\Debug\bin if obj is already listed)
    $targets = @()
    foreach ($dir in $matches) {
        $isNested = $false
        foreach ($t in $targets) {
            if ($dir.FullName.StartsWith($t.FullName + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
                $isNested = $true
                break
            }
        }
        if (-not $isNested) { $targets += $dir }
    }

    if ($targets.Count -eq 0) {
        Write-Host "No 'bin' or 'obj' folders were found. Nothing to do." -ForegroundColor Green
    }
    else {
        Write-Host "The following $($targets.Count) folder(s) will be deleted:" -ForegroundColor Yellow
        Write-Host ""
        foreach ($t in $targets) {
            Write-Host "  $($t.FullName)"
        }
        Write-Host ""

        $answer = Read-Host "Type 'Y' to proceed with deletion, or anything else to cancel"

        if ($answer -ieq 'Y') {
            Write-Host ""
            $deleted = 0
            $failed  = 0
            foreach ($t in $targets) {
                try {
                    Remove-Item -LiteralPath $t.FullName -Recurse -Force
                    Write-Host "Deleted: $($t.FullName)" -ForegroundColor Green
                    $deleted++
                }
                catch {
                    Write-Host "FAILED:  $($t.FullName)" -ForegroundColor Red
                    Write-Host "         $($_.Exception.Message)" -ForegroundColor Red
                    $failed++
                }
            }
            Write-Host ""
            Write-Host "Done. Deleted: $deleted   Failed: $failed" -ForegroundColor Cyan
        }
        else {
            Write-Host ""
            Write-Host "Cancelled. No folders were deleted." -ForegroundColor Yellow
        }
    }
}
catch {
    Write-Host ""
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
}
finally {
    Write-Host ""
    Read-Host "Press Enter to close this window"
}
