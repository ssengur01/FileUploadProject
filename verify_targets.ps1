$data = curl.exe -s http://localhost:9090/api/v1/targets | ConvertFrom-Json
$data.data.activeTargets | Where-Object { $_.labels.job -like '*identity-api*' } | Select-Object -Property health, lastError, scrapeUrl | Format-Table -AutoSize
