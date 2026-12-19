namespace FolderVerse;
using System;

// Turn zero is the first morning. Analysis budgets (such as 400 turns) are independent.
public static class GameCalendar
{
    public const int LastDisplayedDay=999;
    public const int DecisionDay=1000;
    public static long Day(int turn)=>(long)Math.Max(0,turn)+1;
    public static bool DecisionDue(int turn)=>Day(turn)>=DecisionDay;
    public static int DisplayDay(int turn)=>(int)Math.Min(LastDisplayedDay,Day(turn));
}
