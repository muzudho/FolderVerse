namespace FolderVerse.Channel;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

public sealed record ReleaseAsset(long Id,string Name,string Url,long Size,string Digest);
public sealed record ChannelRelease(long Id,string Tag,DateTimeOffset Published,ReleaseAsset Asset);
public sealed record InstalledRelease(long Id,string Tag,string Directory);
public sealed class ReleaseInstaller(HttpClient http,string root)
{
    public const string Repository="muzudho/FolderVerse";
    public static ChannelRelease? Select(string json,bool prerelease)
    {
        using var doc=JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray().Where(r=>!r.GetProperty("draft").GetBoolean() && (prerelease || !r.GetProperty("prerelease").GetBoolean()))
            .Select(r=>{
                string tag=r.GetProperty("tag_name").GetString()!;
                if(!r.GetProperty("assets").EnumerateArray().Any(a=>a.GetProperty("name").GetString()=="FolderVerse-channel-protocol-v1.json"))return null;
                var assets=r.GetProperty("assets").EnumerateArray().Where(a=>a.GetProperty("name").GetString()==$"FolderVerse-{tag}-win-x64.zip").ToArray();
                if(assets.Length!=1)return null;
                var a=assets[0];return new ChannelRelease(r.GetProperty("id").GetInt64(),tag,r.GetProperty("published_at").GetDateTimeOffset(),
                    new(a.GetProperty("id").GetInt64(),a.GetProperty("name").GetString()!,a.GetProperty("browser_download_url").GetString()!,a.GetProperty("size").GetInt64(),a.TryGetProperty("digest",out var d)?d.GetString()??"":""));
            }).Where(r=>r!=null).OrderByDescending(r=>r!.Published).FirstOrDefault();
    }
    public async Task<ChannelRelease?> Latest(bool prerelease,CancellationToken cancel)
    {
        using var response=await http.GetAsync($"https://api.github.com/repos/{Repository}/releases?per_page=100",cancel);
        response.EnsureSuccessStatusCode();return Select(await response.Content.ReadAsStringAsync(cancel),prerelease);
    }
    public async Task<InstalledRelease> Install(ChannelRelease release,CancellationToken cancel)
    {
        if(!Regex.IsMatch(release.Tag,@"^v\d+\.\d+\.\d+(?:[-.][A-Za-z0-9.-]+)?$"))throw new InvalidDataException("リリース名の形式が不正です。");
        if(!Uri.TryCreate(release.Asset.Url,UriKind.Absolute,out var url) || url.Scheme!="https" || url.Host!="github.com" || !url.AbsolutePath.StartsWith($"/{Repository}/releases/download/",StringComparison.Ordinal))throw new InvalidDataException("配布URLが違います。");
        if(!Regex.IsMatch(release.Asset.Digest,@"^sha256:[a-fA-F0-9]{64}$"))throw new InvalidDataException("SHA-256付きのリリースを待っています。");
        if(release.Asset.Size<=0 || release.Asset.Size>8L*1024*1024*1024)throw new InvalidDataException("配布サイズが範囲外です。");
        string destination=Path.Combine(root,"versions",release.Id.ToString());
        if(File.Exists(Path.Combine(destination,"installed.json"))){ValidatePackage(destination);return new(release.Id,release.Tag,destination);}
        string staging=Path.Combine(root,"downloads",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
        string zip=Path.Combine(staging,"download.zip"),unpacked=Path.Combine(staging,"unpacked");
        using(var response=await http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,cancel)){
            response.EnsureSuccessStatusCode();await using var input=await response.Content.ReadAsStreamAsync(cancel);await using var output=File.Create(zip);
            byte[] buffer=new byte[81920];long received=0;int count;
            while((count=await input.ReadAsync(buffer,cancel))>0){if((received+=count)>release.Asset.Size)throw new InvalidDataException("配布サイズを超えました。");await output.WriteAsync(buffer.AsMemory(0,count),cancel);}
        }
        await using(var input=File.OpenRead(zip)){
            if(input.Length!=release.Asset.Size)throw new InvalidDataException("ダウンロードのサイズが一致しません。");
            string hash=Convert.ToHexString(await SHA256.HashDataAsync(input,cancel));
            if(!hash.Equals(release.Asset.Digest[7..],StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("ダウンロードのSHA-256が一致しません。");
        }
        await Task.Run(()=>{Extract(zip,unpacked);ValidatePackage(unpacked);},cancel);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if(Directory.Exists(destination))throw new IOException("同じリリースの展開先が既にあります。別フォルダーを上書きしません。");
        Directory.Move(unpacked,destination);
        var installed=new InstalledRelease(release.Id,release.Tag,destination);
        ChannelLink.ChannelProtocol.Write(Path.Combine(destination,"installed.json"),installed);
        File.Delete(zip);Directory.Delete(staging);return installed;
    }
    public static void Extract(string zip,string destination)
    {
        Directory.CreateDirectory(destination);string prefix=Path.GetFullPath(destination)+Path.DirectorySeparatorChar;
        using var archive=ZipFile.OpenRead(zip);long total=0;
        foreach(var entry in archive.Entries){
            total=checked(total+entry.Length);if(total>8L*1024*1024*1024)throw new InvalidDataException("展開サイズが上限を超えました。");
            string name=entry.FullName.Replace('\\','/');
            if(name.Contains(':') || name.Split('/').Any(p=>p is ".." or ".") || (entry.ExternalAttributes>>16 & 0xF000)==0xA000)throw new InvalidDataException("安全でないZIP項目です。");
            string path=Path.GetFullPath(Path.Combine(destination,name));
            if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("展開先の外を参照しています。");
            if(name.EndsWith('/')){Directory.CreateDirectory(path);continue;}
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);entry.ExtractToFile(path,false);
        }
    }
    public static void ValidatePackage(string directory)
    {
        string marker=Path.Combine(directory,"channel-protocol.json");
        if(!File.Exists(marker) || !File.Exists(Path.Combine(directory,"FolderVerse.exe")))throw new InvalidDataException("チャンネル連携対応版が必要です。");
        JsonDocument document;
        try{document=JsonDocument.Parse(File.ReadAllText(marker));}catch(JsonException error){throw new InvalidDataException("連携マーカーを読み取れません。",error);}
        using var doc=document;
        if(doc.RootElement.GetProperty("protocol").GetInt32()!=ChannelLink.ChannelProtocol.Version || doc.RootElement.GetProperty("executable").GetString()!="FolderVerse.exe" || !File.Exists(Path.Combine(directory,"FolderVerse.exe")))
            throw new InvalidDataException("チャンネル連携対応版が必要です。");
    }
}
