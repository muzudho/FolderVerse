namespace FolderVerse;
using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

public partial class Game1
{
    internal bool FitWindowOnStartup {get;init;}
    internal string WindowPlacementPath {get;init;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolderVerse","window-placement.json");
    private WindowPlacement _lastWindowPlacement,_savedWindowPlacement;
    private double _windowPlacementAge;

    protected override void Initialize()
    {
        if(FitWindowOnStartup && OperatingSystem.IsWindows()){
            if(!RestoreWindowPlacement())FitStartupWindow();
            Exiting+=(_,_)=>{TrackWindowPlacement(0);SaveWindowPlacement();};
        }
        base.Initialize();
    }

    private bool RestoreWindowPlacement()
    {
        WindowPlacement saved;
        try{saved=JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(WindowPlacementPath));}
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or JsonException){return false;}
        if(saved==null || !saved.Valid)return false;
        int display=SDL_GetWindowDisplayIndex(Window.Handle),bestArea=0;
        var old=new Rectangle(saved.X,saved.Y,saved.Width,saved.Height);
        for(int i=0;i<SDL_GetNumVideoDisplays();i++){
            if(SDL_GetDisplayUsableBounds(i,out var bounds)!=0)continue;
            var overlap=Rectangle.Intersect(old,new(bounds.X,bounds.Y,bounds.Width,bounds.Height));
            int area=overlap.Width*overlap.Height;if(area>bestArea){bestArea=area;display=i;}
        }
        if(display<0 || SDL_GetDisplayUsableBounds(display,out var work)!=0)return false;
        if(SDL_GetWindowBordersSize(Window.Handle,out int top,out int left,out int bottom,out int right)!=0){top=48;left=12;bottom=12;right=12;}
        var placement=saved.Fit(new(work.X+left,work.Y+top,Math.Max(1,work.Width-left-right),Math.Max(1,work.Height-top-bottom)));
        _graphics.PreferredBackBufferWidth=placement.Width;_graphics.PreferredBackBufferHeight=placement.Height;_graphics.ApplyChanges();
        Window.Position=new(placement.X,placement.Y);
        _lastWindowPlacement=placement;_savedWindowPlacement=saved;
        if(placement.Maximized)SDL_MaximizeWindow(Window.Handle);
        return true;
    }

    private void TrackWindowPlacement(double elapsed)
    {
        if(!FitWindowOnStartup || !OperatingSystem.IsWindows() || _graphics.IsFullScreen)return;
        uint flags=SDL_GetWindowFlags(Window.Handle);
        if((flags&0x40)!=0)return; // SDL_WINDOW_MINIMIZED; never remember minimized dimensions.
        WindowPlacement current;
        if((flags&0x80)!=0){ // SDL_WINDOW_MAXIMIZED
            if(_lastWindowPlacement==null)return;
            current=_lastWindowPlacement with{Maximized=true};
        }else{
            SDL_GetWindowPosition(Window.Handle,out int x,out int y);SDL_GetWindowSize(Window.Handle,out int width,out int height);
            current=new(x,y,width,height,false);
        }
        if(!current.Valid)return;
        if(current!=_lastWindowPlacement){_lastWindowPlacement=current;_windowPlacementAge=0;}
        else _windowPlacementAge+=elapsed;
        if(_windowPlacementAge>=1 && current!=_savedWindowPlacement)SaveWindowPlacement();
    }
    private void SaveWindowPlacement()
    {
        if(_lastWindowPlacement==null || _lastWindowPlacement==_savedWindowPlacement)return;
        try{
            var folder=Path.GetDirectoryName(WindowPlacementPath);Directory.CreateDirectory(folder);
            string temporary=WindowPlacementPath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temporary,JsonSerializer.Serialize(_lastWindowPlacement));
                if(File.Exists(WindowPlacementPath))File.Replace(temporary,WindowPlacementPath,null);else File.Move(temporary,WindowPlacementPath);
            }finally{if(File.Exists(temporary))File.Delete(temporary);}
            _savedWindowPlacement=_lastWindowPlacement;
        }catch(Exception error) when(error is IOException or UnauthorizedAccessException){System.Diagnostics.Debug.WriteLine(error);}
    }

    private void FitStartupWindow()
    {
        int display=SDL_GetWindowDisplayIndex(Window.Handle);
        if(display<0 || SDL_GetDisplayUsableBounds(display,out var area)!=0)return;

        if(SDL_GetWindowBordersSize(Window.Handle,out int top,out int left,out int bottom,out int right)!=0)
        {
            // SDL may not know the native frame size until it shows the window.
            top=48;left=12;bottom=12;right=12;
        }
        int availableWidth=area.Width-left-right,availableHeight=area.Height-top-bottom;
        if(availableWidth<1 || availableHeight<1)return;
        double scale=Math.Min(1,Math.Min(availableWidth/1920d,availableHeight/1080d));
        int width=Math.Max(1,(int)(1920*scale)),height=Math.Max(1,(int)(1080*scale));
        _graphics.PreferredBackBufferWidth=width;
        _graphics.PreferredBackBufferHeight=height;
        _graphics.ApplyChanges();
        // SDL positions the client origin, so include the frame offset.
        Window.Position=new Point(area.X+left+(availableWidth-width)/2,area.Y+top+(availableHeight-height)/2);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SdlRect {public int X,Y,Width,Height;}
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowDisplayIndex(IntPtr window);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayUsableBounds(int display,out SdlRect bounds);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowBordersSize(IntPtr window,out int top,out int left,out int bottom,out int right);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)] private static extern int SDL_GetNumVideoDisplays();
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)] private static extern uint SDL_GetWindowFlags(IntPtr window);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)] private static extern void SDL_GetWindowPosition(IntPtr window,out int x,out int y);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)] private static extern void SDL_GetWindowSize(IntPtr window,out int width,out int height);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)] private static extern void SDL_MaximizeWindow(IntPtr window);
}
