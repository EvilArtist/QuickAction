using QuickAction.Core;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace QuickAction;
internal static class ThemeManager
{
    public static void Apply(AppTheme theme,Window? window=null)
    {
        if(Application.Current is not { } app) return;
        var colors=theme==AppTheme.Dark
            ?new Dictionary<string,Color>
            {
                ["Brush.Bg"]="#171A22".Color(),
                ["Brush.Surface"]="#222630".Color(),
                ["Brush.Border"]="#3A404E".Color(),
                ["Brush.Text"]="#F4F6FB".Color(),
                ["Brush.TextMuted"]="#A8B0C2".Color(),
                ["Brush.AccentSoft"]="#303A63".Color(),
                ["Brush.Segment"]="#2A2F3A".Color(),
                ["Brush.SegmentHover"]="#343A47".Color(),
                ["Brush.SegmentSelected"]="#424957".Color(),
                ["Brush.SegmentText"]="#C8CEDB".Color(),
                ["Brush.DockSurface"]="#222630".Color(),
                ["Brush.DockRow"]="#3822262F".Color()
            }
            :new Dictionary<string,Color>
            {
                ["Brush.Bg"]="#F4F5F8".Color(),
                ["Brush.Surface"]="#FFFFFF".Color(),
                ["Brush.Border"]="#E1E4EC".Color(),
                ["Brush.Text"]="#1A1F2E".Color(),
                ["Brush.TextMuted"]="#6A7186".Color(),
                ["Brush.AccentSoft"]="#E9EEFE".Color(),
                ["Brush.Segment"]="#EDEFF5".Color(),
                ["Brush.SegmentHover"]="#E3E7F0".Color(),
                ["Brush.SegmentSelected"]="#FFFFFF".Color(),
                ["Brush.SegmentText"]="#414D63".Color(),
                ["Brush.DockSurface"]="#F8FAFF".Color(),
                ["Brush.DockRow"]="#48F8FAFF".Color()
            };
        colors["Brush.Accent"]="#2F54EB".Color();
        colors["Brush.AccentHover"]="#2445CC".Color();
        colors["Brush.Danger"]="#D1344B".Color();
        colors["Brush.DangerSoft"]=theme==AppTheme.Dark?"#48272E".Color():"#FCEBEE".Color();
        Update(app.Resources,colors);
        foreach(Window open in app.Windows) Update(open.Resources,colors);
        if(window!=null) Update(window.Resources,colors);
    }
    private static void Update(ResourceDictionary resources,IReadOnlyDictionary<string,Color> colors)
    {
        foreach(var (key,color) in colors) resources[key]=new SolidColorBrush(color);
    }
    private static Color Color(this string value)=>(Color)ColorConverter.ConvertFromString(value);
}
