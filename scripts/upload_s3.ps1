<#
upload_s3.ps1
PowerShell 版本的上传脚本：生成 checksums，上传 Addressables 目录到 S3，并上传 latest.json；可选 CloudFront invalidation。
依赖：AWS CLI 已配置（凭证/region），PowerShell 5+ 或 PowerShell Core。
用法： .\upload_s3.ps1 -LocalDir "AddressablesData" -Bucket "my-bucket" -Prefix "addressables" -Version "20250911" -CloudFrontId "DISTRIBUTIONID"
#>
param(
    [string]$LocalDir = "AddressablesData",
    [Parameter(Mandatory=$true)][string]$Bucket,
    [string]$Prefix = "addressables",
    [string]$Version = (Get-Date -UFormat "%Y%m%d%H%M%S"),
    [string]$CloudFrontId = "",
    [string]$Region = $(if ($env:AWS_REGION) { $env:AWS_REGION } else { 'us-east-1' })
)

if (-not (Test-Path $LocalDir)) { Write-Error "Local dir not found: $LocalDir"; exit 1 }

Write-Host "Generating checksums..."
$checksumFile = "checksums_$Version.sha256"
Push-Location $LocalDir
Get-ChildItem -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring((Get-Location).Path.Length + 1) -replace '\\','/'
    $hash = (Get-FileHash -Algorithm SHA256 -Path $_.FullName).Hash
    "$hash *$rel" | Out-File -FilePath "../$checksumFile" -Encoding utf8 -Append
}
Pop-Location

Write-Host "Uploading files to s3://$Bucket/$Prefix/$Version/ ..."
aws s3 sync $LocalDir "s3://$Bucket/$Prefix/$Version/" --acl public-read --delete --region $Region --cache-control "max-age=31536000,immutable"

Write-Host "Uploading checksums file..."
aws s3 cp $checksumFile "s3://$Bucket/$Prefix/$Version/checksums.sha256" --acl public-read --content-type text/plain --region $Region

$latest = @{ version = $Version; uploaded_at = (Get-Date).ToUniversalTime().ToString("o") } | ConvertTo-Json -Compress
$latestFile = "latest.json"
$latest | Out-File -FilePath $latestFile -Encoding utf8
aws s3 cp $latestFile "s3://$Bucket/$Prefix/latest.json" --acl public-read --content-type application/json --region $Region

if ($CloudFrontId -ne "") {
    Write-Host "Creating CloudFront invalidation for /$Prefix/latest.json ..."
    aws cloudfront create-invalidation --distribution-id $CloudFrontId --paths "/$Prefix/latest.json"
}

Write-Host "Upload complete. Remote path: s3://$Bucket/$Prefix/$Version/"

# cleanup
Remove-Item -Force $checksumFile, $latestFile -ErrorAction SilentlyContinue

Exit 0

