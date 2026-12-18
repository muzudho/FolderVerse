param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$Version='0.1.0'
)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$output=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $output){throw '新しい出力フォルダーを指定してください。既存の配布物は上書きしません。'}
New-Item -ItemType Directory -Path $output | Out-Null
$app=Join-Path $output 'app'
dotnet publish (Join-Path $repo 'FolderVerse.Channel/FolderVerse.Channel.csproj') --artifacts-path (Join-Path $output 'build') -o $app -r win-x64 --self-contained true "-p:Version=$Version" -v:minimal
if($LASTEXITCODE -ne 0){throw 'チャンネルの発行に失敗しました。'}
$zip=Join-Path $output "FolderVerse.Channel-v$Version-win-x64.zip"
Compress-Archive -Path (Join-Path $app '*') -DestinationPath $zip -CompressionLevel Optimal
Get-FileHash -Algorithm SHA256 -LiteralPath $zip | Format-List
# Upload this small compatibility advertisement alongside a compatible GAME release ZIP.
Copy-Item -LiteralPath (Join-Path $repo 'FolderVerse/channel-protocol.json') -Destination (Join-Path $output 'FolderVerse-channel-protocol-v1.json')
Write-Output "Channel ZIP: $zip"
Write-Output 'GitHubへの公開・常駐起動・Windowsの自動起動登録は行っていません。'
