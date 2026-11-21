using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using QuickAction;
using QuickAction.Core;

internal static class DragChecks
{
    public static void Run(DockWindow dock,MainViewModel vm)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        for(var i=0;i<20;i++) vm.Items.Add(new Shortcut { Name=$"App {i}",Path="test.exe",PinOrder=i==0?0:null });
        dock.OpenAll();
        typeof(DockWindow).GetMethod("ApplyTransition",flags)!.Invoke(dock,new object[]{1.0});
        dock.UpdateLayout();
        var pending=typeof(DockWindow).GetField("dragStart",flags)!;
        var dragId=typeof(DockWindow).GetField("dragId",flags)!;
        void Press(UIElement target)
        {
            // PreviewMouseLeftButtonDown is re-raised directly by WPF for each
            // element. Exercise the window handler with the original hit target.
            var e=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                { RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent,Source=target };
            typeof(DockWindow).GetMethod("StartDrag",flags)!.Invoke(dock,new object[]{dock,e});
        }
        var nodes=Descendants(dock).ToArray();
        var scrollbar=nodes.OfType<ScrollBar>().First(s=>s.Orientation==Orientation.Vertical && s.IsVisible && Descendants(s).OfType<Thumb>().Any());
        var thumb=Descendants(scrollbar).OfType<Thumb>().Single();
        var thumbSurface=Descendants(thumb).OfType<Border>().First();
        var search=nodes.OfType<TextBox>().Single();
        search.Text="App 19";
        dock.UpdateLayout();
        var rows=(ItemsControl)typeof(DockWindow).GetField("rows",flags)!.GetValue(dock)!;
        if(rows.Items.Count!=1) throw new Exception("XAML search did not filter the app list.");
        var admin=Descendants(rows).OfType<Button>().Single(b=>Equals(b.Content,"♢ Admin"));
        admin.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!vm.Items[19].Admin) throw new Exception("XAML Admin action did not update the shortcut.");
        search.Text="no matching shortcut";
        dock.UpdateLayout();
        if(rows.Items.Count!=0 || !Descendants(dock).OfType<TextBlock>().Any(t=>t.IsVisible && t.Text.Contains("Chưa có shortcut phù hợp")))
            throw new Exception("XAML empty-search message is missing.");
        search.Clear(); dock.UpdateLayout();
        nodes=Descendants(dock).ToArray();
        Console.WriteLine("PASS XAML search, empty state and Admin action bindings");
        var ordinaryButton=nodes.OfType<Button>().First(b=>b.Tag is not Guid);
        foreach(var target in new UIElement[]{scrollbar,thumb,thumbSurface,search,ordinaryButton})
        {
            pending.SetValue(dock,new Point(10,10));
            Press(target);
            if(pending.GetValue(dock)!=null || dragId.GetValue(dock)!=null)
                throw new Exception($"{target.GetType().Name} armed a dock drag.");
        }
        var dockApps=nodes.OfType<Button>().Where(b=>b.Tag is Guid && b.Content is StackPanel).ToArray();
        if(dockApps.Length!=5 || !dockApps.Select(b=>(Guid)b.Tag).SequenceEqual(vm.Items.Take(5).Select(i=>i.Id))) throw new Exception("Dock buttons do not match first five apps");
        var handle=nodes.OfType<Button>().First(b=>b.Tag is Guid && b.Width==28);
        Press(handle);
        if(!Equals(dragId.GetValue(dock),handle.Tag)) throw new Exception("All Apps reorder handle did not arm shortcut drag");
        var pin=dockApps[0];
        Press(pin);
        if(pending.GetValue(dock)==null || !Equals(dragId.GetValue(dock),pin.Tag)) throw new Exception("Pinned shortcut drag was blocked.");
        Press((UIElement)dock.Content);
        if(pending.GetValue(dock)==null || dragId.GetValue(dock)!=null) throw new Exception("Background dock drag was blocked.");
        Console.WriteLine("PASS scrollbar, thumb, thumb content and controls cannot start dock movement; pin and background dragging remain available");
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var child=VisualTreeHelper.GetChild(parent,i); yield return child;
            foreach(var nested in Descendants(child)) yield return nested;
        }
    }
}
