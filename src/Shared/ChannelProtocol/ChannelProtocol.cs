#nullable enable
namespace FolderVerse.ChannelLink;
using System;
using System.IO;
using System.Text.Json;

public sealed record ChannelStatus(int Protocol,int ProcessId,string State,string Mode,int Turn,string Version,string Message,DateTimeOffset Time);
public sealed record ChannelCommand(int Protocol,string Action);
public static class ChannelProtocol
{
    public const int Version=1,UpdateExitCode=20,ResumeFailedExitCode=21;
    public static void Write<T>(string path,T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(temporary,JsonSerializer.Serialize(value));
            if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    public static T? Read<T>(string path) where T:class
    {
        try{
            if(!File.Exists(path))return null;
            using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            return JsonSerializer.Deserialize<T>(input);
        }
        catch(IOException){return null;}catch(JsonException){return null;}catch(UnauthorizedAccessException){return null;}
    }
}
