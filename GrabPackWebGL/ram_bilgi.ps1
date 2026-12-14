$os = Get-CimInstance Win32_OperatingSystem
"Toplam RAM : {0:N0} MB" -f ($os.TotalVisibleMemorySize / 1024)
"Bos RAM   : {0:N0} MB" -f ($os.FreePhysicalMemory / 1024)
""
Get-Process | Sort-Object WorkingSet64 -Descending |
    Select-Object -First 10 Name, @{n = 'MB'; e = { [int]($_.WorkingSet64 / 1MB) } } |
    Format-Table -AutoSize
