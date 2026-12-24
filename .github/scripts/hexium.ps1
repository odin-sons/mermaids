param([Parameter(Mandatory)][string]$ZipPath)
$ErrorActionPreference = 'Stop'
if (!$env:HEXIUM_API_TOKEN) { throw 'Missing HEXIUM_API_TOKEN' }
$base = "https://hexium.gg/api/experimental"
$headers = @{ Authorization = "Bearer $env:HEXIUM_API_TOKEN" }

function Invoke-HexiumApi($Method, $Uri, $Body) {
  try {
    $json = $Body | ConvertTo-Json -Depth 10
    return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -ContentType "application/json" -Body $json
  } catch {
    $detail = $_.ErrorDetails.Message
    $message = "Hexium API call to $Uri failed: $($_.Exception.Message)"
    if ($detail) { $message = "$message`n$detail" }
    throw $message
  }
}

$fileBytes = [System.IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $zipPath).Path)
$fileName = Split-Path $zipPath -Leaf

$initiate = Invoke-HexiumApi -Method Post -Uri "$base/usermedia/initiate-upload/" -Body @{
  filename         = $fileName
  file_size_bytes  = $fileBytes.Length
}

$uploadUuid = $initiate.user_media.uuid
if (-not $uploadUuid -or !$initiate.upload_urls) {
  throw "Hexium initiate-upload did not return upload details"
}

$completedParts = @()
foreach ($part in $initiate.upload_urls) {
  # PowerShell's $array[$a..$b] range-index isn't guaranteed to
  # stay a [byte[]] (can decay to a generic object[]), which
  # silently corrupts the upload — Array.Copy has no such ambiguity
  $chunk = New-Object byte[] ([int]$part.length)
  [Array]::Copy($fileBytes, [int]$part.offset, $chunk, 0, [int]$part.length)
  $putResponse = Invoke-WebRequest -Method Put -Uri $part.url -Body $chunk -ContentType "application/octet-stream"
  $etag = $putResponse.Headers['ETag']
  if ($etag -is [array]) { $etag = $etag[0] }
  if (!$etag) { throw "Missing ETag for part $($part.part_number)" }
  $completedParts += @{ ETag = $etag; PartNumber = $part.part_number }
}

Invoke-HexiumApi -Method Post -Uri "$base/usermedia/$uploadUuid/finish-upload/" -Body @{ parts = $completedParts } | Out-Null

Invoke-HexiumApi -Method Post -Uri "$base/submission/submit/" -Body @{
  author_name           = "Odin_Sons"
  categories            = @()
  communities           = @("valheim")
  has_nsfw_content      = $false
  upload_uuid           = $uploadUuid
  community_categories  = @{ valheim = @() }
} | Out-Null
