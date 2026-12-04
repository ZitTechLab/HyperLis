$files = Get-ChildItem -Path "e:\GGAI\Design" -Include *.cs -Recurse | Where-Object { $_.FullName -notmatch '\\bin\\' -and $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\Warehouse\\' }

foreach ($file in $files) {
    $lines = Get-Content $file.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        if ($line -match 'File\.(WriteAllText|AppendAllText|WriteAllLines|AppendAllLines|CreateText)|new StreamWriter') {
            # Check if it doesn't contain Encoding.UTF8
            if ($line -notmatch 'Encoding\.') {
                Write-Output "$($file.FullName):$($i+1): $line"
            }
        }
    }
}
