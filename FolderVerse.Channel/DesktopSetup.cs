namespace FolderVerse.Channel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

public static class DesktopSetup
{
    public const string Name="フォルダーバース・チャンネル";
    public static string CreateShortcut(string executable,string? desktop=null)
    {
        executable=Path.GetFullPath(executable);
        if(!File.Exists(executable))throw new FileNotFoundException("チャンネルの実行ファイルがありません。",executable);
        desktop??=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if(string.IsNullOrWhiteSpace(desktop))throw new IOException("デスクトップの場所を取得できません。");
        Directory.CreateDirectory(desktop);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")??throw new PlatformNotSupportedException("Windowsのショートカット機能を利用できません。"))!;
        try{
            for(int i=0;i<100;i++){
                string path=Path.Combine(desktop,Name+(i==0?"":$" ({i+1})")+".lnk");
                dynamic link=shell.CreateShortcut(path);
                try{
                    if(File.Exists(path) && (string)link.Description!=Name)continue;
                    link.TargetPath=executable;link.WorkingDirectory=Path.GetDirectoryName(executable);
                    link.IconLocation=executable+",0";link.Description=Name;link.WindowStyle=1;link.Arguments="";link.Save();return path;
                }finally{Marshal.FinalReleaseComObject((object)link);}
            }
            throw new IOException("ショートカット名を確保できません。");
        }finally{Marshal.FinalReleaseComObject((object)shell);}
    }
    public static string Install(string source,string? programs=null,string? desktop=null)
    {
        source=Path.GetFullPath(source);
        string dll=Path.Combine(source,"FolderVerse.Channel.dll");
        string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dll)))[..12];
        string version=typeof(DesktopSetup).Assembly.GetName().Version!.ToString(3);
        programs??=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","FolderVerse.Channel");
        string target=Path.Combine(Path.GetFullPath(programs),version+"-"+hash);
        if(!source.Equals(target,StringComparison.OrdinalIgnoreCase)){
            foreach(string file in Directory.EnumerateFileSystemEntries(source,"*",SearchOption.AllDirectories)){
                if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException("リンクを含む配布物はセットアップできません。");
                string destination=Path.Combine(target,Path.GetRelativePath(source,file));
                if(Directory.Exists(file)){Directory.CreateDirectory(destination);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if(File.Exists(destination)){
                    if(!SHA256.HashData(File.ReadAllBytes(file)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(destination))))throw new IOException("既存のインストールと内容が違います。上書きせず停止しました。");
                }else File.Copy(file,destination);
            }
        }
        string exe=Path.Combine(target,"FolderVerse.Channel.exe");CreateShortcut(exe,desktop);return exe;
    }
}
