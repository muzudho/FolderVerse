namespace FolderVerse;
using System;
using Microsoft.Xna.Framework;

public sealed record WindowPlacement(int X,int Y,int Width,int Height,bool Maximized)
{
    public bool Valid=>Width is >0 and <=32768 && Height is >0 and <=32768 &&
        X is >=-1000000 and <=1000000 && Y is >=-1000000 and <=1000000;
    public WindowPlacement Fit(Rectangle work)
    {
        int width=Math.Min(Width,work.Width),height=Math.Min(Height,work.Height);
        return this with{X=Math.Clamp(X,work.Left,work.Right-width),Y=Math.Clamp(Y,work.Top,work.Bottom-height),Width=width,Height=height};
    }
}
