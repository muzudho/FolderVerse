param([Parameter(Mandatory=$true)][string]$PublishDirectory,[Parameter(Mandatory=$true)][string]$OutputZip)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($PublishDirectory)
$zip=[IO.Path]::GetFullPath($OutputZip)
if(Test-Path -LiteralPath $zip){throw '既存ZIPは上書きしません。'}
if(!(Test-Path -LiteralPath (Join-Path $root 'FolderVerse.exe')) -or !(Test-Path -LiteralPath (Join-Path $root 'channel-protocol.json'))){throw '実行ファイルと連携マーカーが必要です。'}
$marker=Get-Content -LiteralPath (Join-Path $root 'channel-protocol.json') -Raw|ConvertFrom-Json
if($marker.protocol -ne 1 -or $marker.executable -ne 'FolderVerse.exe'){throw '連携マーカーが違います。'}
# The Channel installer validates the extraction root, not a version-named child.
[IO.Compression.ZipFile]::CreateFromDirectory($root,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try{
 foreach($name in 'FolderVerse.exe','channel-protocol.json'){
  if(@($archive.Entries|Where-Object FullName -eq $name).Count -ne 1){throw "ZIP直下に$nameが必要です。"}
 }
}finally{$archive.Dispose()}
Get-FileHash -LiteralPath $zip -Algorithm SHA256
