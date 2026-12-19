namespace FolderVerse;
using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public partial class Game1
{
    private Texture2D _dayCalendarFrame,_dayCalendarDigits;
    private Rectangle _dayCalendarFrameSource;
    private readonly Rectangle[] _dayCalendarGlyphs=new Rectangle[11];
    private static readonly Rectangle DayCalendarBounds=new(1250,8,188,136);
    private void DrawDayCalendar()
    {
        if(_setup.Cells.Length==0 || _setup.LandPending || _setup.Robots.Nodes.Length==0)return;
        if(_dayCalendarFrame==null){
            _dayCalendarFrame=LoadUiTexture("day-calendar-frame-v001.png");
            _dayCalendarFrameSource=UiArtInkBounds(_dayCalendarFrame,_dayCalendarFrame.Bounds);
            _dayCalendarDigits=LoadUiTexture("day-calendar-digits-v001.png");
            for(int i=0;i<11;i++){
                int column=i<5?i:i-5,row=i<5?0:1;
                var cell=new Rectangle(column*_dayCalendarDigits.Width/6,row*_dayCalendarDigits.Height/2,
                    _dayCalendarDigits.Width/6,_dayCalendarDigits.Height/2);
                _dayCalendarGlyphs[i]=UiArtInkBounds(_dayCalendarDigits,cell);
            }
        }
        _spriteBatch.Draw(_dayCalendarFrame,DayCalendarBounds,_dayCalendarFrameSource,Color.White);
        string number=GameCalendar.DisplayDay(_setup.Population.Turn).ToString(CultureInfo.InvariantCulture);
        // The approved illustrated typeface is a bitmap atlas, not a replacement system font.
        int start=DayCalendarBounds.X+30+(3-number.Length)*30;
        foreach(char digit in number){
            var source=_dayCalendarGlyphs[digit-'0'];
            int width=Math.Min(29,(int)MathF.Round(source.Width*46f/source.Height));
            _spriteBatch.Draw(_dayCalendarDigits,new Rectangle(start+(29-width)/2,DayCalendarBounds.Y+63,width,46),source,Color.White);
            start+=30;
        }
        _spriteBatch.Draw(_dayCalendarDigits,new Rectangle(DayCalendarBounds.X+123,DayCalendarBounds.Y+83,22,27),_dayCalendarGlyphs[10],Color.White);
    }
    private void DisposeDayCalendar()
    {
        _dayCalendarFrame?.Dispose();_dayCalendarDigits?.Dispose();
        _dayCalendarFrame=_dayCalendarDigits=null;
    }
}
