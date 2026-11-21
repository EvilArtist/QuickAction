using System.Reflection;
using System.Windows.Media;
using System.Windows.Controls;
using QuickAction;

internal static class OpacityChecks
{
    public static void Run(DockWindow dock,MainViewModel vm)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        if(!dock.AllowsTransparency) throw new Exception("Expected AllowsTransparency=true.");
        var border=(Border)typeof(DockWindow).GetField("surface",flags)!.GetValue(dock)!;
        foreach(var opacity in new[]{.3,.65,1.0,.3})
        {
            vm.Config.Opacity=opacity; vm.Save();
            if(((SolidColorBrush)border.Background).Color.A!=255)
                throw new Exception("Dock background transparency must remain at 0%.");
            if(dock.Opacity!=1) throw new Exception("Background opacity must not fade foreground content.");
        }
        Console.WriteLine("PASS dock background is fully opaque; foreground stays opaque");
    }
}
