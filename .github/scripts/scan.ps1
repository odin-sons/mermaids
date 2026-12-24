param([Parameter(Mandatory)][string]$ZipPath)
$ErrorActionPreference = 'Stop'
if (!$env:VIRUSTOTAL_API_KEY) { throw 'Missing VIRUSTOTAL_API_KEY' }
$headers = @{ "x-apikey" = $env:VIRUSTOTAL_API_KEY }

$upload = Invoke-RestMethod -Method Post -Uri "https://www.virustotal.com/api/v3/files" `
  -Headers $headers -Form @{ file = Get-Item $zipPath }
$analysisId = $upload.data.id
if (!$analysisId) { throw 'VirusTotal did not return an analysis ID' }

$stats = $null
$sha256 = $null
for ($i = 0; $i -lt 15; $i++) {
  Start-Sleep -Seconds 20
  $analysis = Invoke-RestMethod -Method Get -Uri "https://www.virustotal.com/api/v3/analyses/$analysisId" -Headers $headers
  if ($analysis.data.attributes.status -eq "completed") {
    $stats = $analysis.data.attributes.stats
    $sha256 = $analysis.meta.file_info.sha256
    break
  }
}
if (!$stats -or $null -eq $stats.malicious -or $null -eq $stats.suspicious) {
  throw "VirusTotal analysis did not complete within 5 minutes (id: $analysisId)"
}

if (!$sha256 -or $sha256 -ne (Get-FileHash $zipPath).Hash) { throw 'VirusTotal digest mismatch' }
$reportUrl = "https://www.virustotal.com/gui/file/$sha256"
Write-Output "VirusTotal stats: $($stats | ConvertTo-Json -Compress)"
Write-Output "Report: $reportUrl"


if ($stats.malicious -ne 0 -or $stats.suspicious -ne 0 -or ($stats.undetected + $stats.harmless) -lt 1) {
  throw "VirusTotal did not confirm a clean scan ($($stats.malicious) malicious, $($stats.suspicious) suspicious) — not publishing. Report: $reportUrl"
}
"report_url=$reportUrl" >> $env:GITHUB_OUTPUT
"sha256=$sha256" >> $env:GITHUB_OUTPUT
