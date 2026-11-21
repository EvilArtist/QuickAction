using QuickAction.Core;
using Microsoft.Win32;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace QuickAction;
public sealed partial class DockWindow : Window
{
    private readonly MainViewModel vm;
    private readonly DispatcherTimer hover=new() { Interval=TimeSpan.FromMilliseconds(150) };
    private readonly DispatcherTimer collapse=new();
    private readonly Forms.NotifyIcon tray;
    private readonly System.Drawing.Icon trayIcon;
    private static readonly DependencyProperty TransitionProgressProperty=DependencyProperty.Register(
        "TransitionProgress",typeof(double),typeof(DockWindow),new PropertyMetadata(0d,OnTransitionProgressChanged));
    private readonly CubicEase transitionEase=new() { EasingMode=EasingMode.EaseOut };
    private bool expanded,all,dragging,placing,suppressShortcutClick,mouseInside,transitioning,transitionHideContent,hasRendered;
    private double transitionFromWidth,transitionFromHeight,transitionToWidth,transitionToHeight;
    private double renderedWidth=20,renderedHeight=100;
    private Point? dragStart;
    private Guid? dragId;
    private string search="";
    private SettingsWindow? settings;
    private bool Vertical=>vm.Config.Edge is Edge.Left or Edge.Right;

    public DockWindow(MainViewModel viewModel)
    {
        vm=viewModel; InitializeComponent(); ThemeManager.Apply(vm.Config.Theme,this); DataContext=vm;
        using (var iconStream=Application.GetResourceStream(new Uri("pack://application:,,,/QuickAction;component/Icon/QuickAction.ico")).Stream)
        using (var icon=new System.Drawing.Icon(iconStream)) trayIcon=(System.Drawing.Icon)icon.Clone();
        tray=new Forms.NotifyIcon { Icon=trayIcon,Text="QuickAction",Visible=true };
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add(L10n.T("Hiện / ẩn dock"),null,(_,_)=>Dispatcher.Invoke(()=> { if(IsVisible) Hide(); else { Show(); Render(); } }));
        menu.Items.Add(L10n.T("Settings"),null,(_,_)=>Dispatcher.Invoke(()=>OpenSettings()));
        menu.Items.Add(L10n.T("Thoát"),null,(_,_)=>Dispatcher.Invoke(()=>Application.Current.Shutdown()));
        tray.ContextMenuStrip=menu;
        tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(()=> { Show(); OpenAll(); Activate(); });
        vm.Notification+=Notify; vm.Updated+=Refresh;

        hover.Tick+=(_,_)=> { hover.Stop(); if(!dragging&&!expanded&&mouseInside) ChangeState(true,false); };
        collapse.Tick+=(_,_)=> { collapse.Stop(); if(!dragging&&expanded&&!all&&!mouseInside) { Keyboard.ClearFocus(); ChangeState(false,false); } };
        MouseEnter+=(_,_)=> { mouseInside=true; collapse.Stop(); if(!expanded) hover.Start(); };
        MouseLeave+=(_,_)=> { mouseInside=false; hover.Stop(); ScheduleCollapse(); };
        Deactivated+=(_,_)=> { if(!dragging&&all) { Keyboard.ClearFocus(); ChangeState(true,false); } };
        PreviewKeyDown+=(_,e)=> { if(e.Key==Key.Escape) { Keyboard.ClearFocus(); ChangeState(false,false); e.Handled=true; } };
        PreviewMouseLeftButtonDown+=StartDrag; PreviewMouseMove+=MoveDrag; PreviewMouseLeftButtonUp+=(_,_)=> { dragStart=null; dragId=null; };
        DragOver+=(_,e)=> { e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:e.Data.GetDataPresent(Ui.ShortcutDragFormat)?DragDropEffects.Move:DragDropEffects.None; e.Handled=true; };
        Drop+=(_,e)=> { if(e.Data.GetData(DataFormats.FileDrop) is string[] files) foreach(var f in files.Where(LaunchBuilder.Supported)) OpenSettings(f); e.Handled=true; };
        void InitializeSource()
        {
            var hwnd=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(Hook);
            UpdateBlur();
            Render(); if(vm.Store.RecoveryMessage!=null) Notify(L10n.T(vm.Store.RecoveryMessage));
        }
        if(new WindowInteropHelper(this).Handle!=IntPtr.Zero) InitializeSource();
        else SourceInitialized+=(_,_)=>InitializeSource();
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        SystemEvents.UserPreferenceChanged+=PreferencesChanged;
        IsVisibleChanged+=(_,_)=> { if(!IsVisible) { StopTransition(); mouseInside=false; hover.Stop(); collapse.Stop(); } else Dispatcher.BeginInvoke(Render); };
        Closed+=(_,_)=> { hover.Stop(); collapse.Stop(); tray.Dispose(); trayIcon.Dispose(); vm.Notification-=Notify; vm.Updated-=Refresh; SystemEvents.DisplaySettingsChanged-=DisplayChanged; SystemEvents.UserPreferenceChanged-=PreferencesChanged; };
    }

    private void PreferencesChanged(object sender,UserPreferenceChangedEventArgs e)=>Dispatcher.BeginInvoke(()=> { UpdateBlur(); Render(); });
    private void DisplayChanged(object? sender,EventArgs e)=>Dispatcher.BeginInvoke(()=> { if(!Forms.Screen.AllScreens.Any(s=>s.DeviceName==vm.Config.Monitor)) { vm.Config.Monitor=Forms.Screen.PrimaryScreen!.DeviceName; vm.Guard(vm.Save); } Render(); });
    private IntPtr Hook(IntPtr hwnd,int message,IntPtr w,IntPtr l,ref bool handled)
    {
        if(message==0x02E0&&!placing) Dispatcher.BeginInvoke(Render); // WM_DPICHANGED
        return IntPtr.Zero;
    }
    private void Refresh()
    {
        if(!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(Refresh); return; }
        if(tray.ContextMenuStrip is { } menu)
        {
            menu.Items[0].Text=L10n.T("Hiện / ẩn dock");
            menu.Items[1].Text=L10n.T("Settings");
            menu.Items[2].Text=L10n.T("Thoát");
        }
        Render();
    }
    private void Notify(string message)
    {
        if(!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(()=>Notify(message)); return; }
        tray.BalloonTipTitle="QuickAction"; tray.BalloonTipText=message; tray.ShowBalloonTip(4000);
    }
    private void ScheduleCollapse() { if(!expanded||all||dragging) return; collapse.Stop(); collapse.Interval=TimeSpan.FromMilliseconds(vm.Config.CollapseMilliseconds); collapse.Start(); }
    private void ChangeState(bool expand,bool showAll)
    {
        if(expanded==expand&&all==showAll) return;
        hover.Stop(); collapse.Stop(); expanded=expand; all=showAll; Render();
    }
    public void OpenAll()=>ChangeState(true,true);
    public void OpenSettings(string? file=null)
    {
        if(settings==null) { settings=new SettingsWindow(vm); settings.Closed+=(_,_)=>settings=null; }
        settings.Show(); settings.Activate(); if(file!=null) settings.AddFile(file);
    }
    private void StartDrag(object sender,MouseButtonEventArgs e)
    {
        dragStart=null; dragId=null;
        var source=e.OriginalSource as DependencyObject;
        while(source!=null && source is not ButtonBase && source is not TextBoxBase && source is not ScrollBar && source is not Thumb)
            source=source is Visual || source is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        if(source is Button button && button.Tag is Guid id) { dragId=id; dragStart=e.GetPosition(this); }
        else if(source==null) { dragId=null; dragStart=e.GetPosition(this); }
    }
    private void MoveDrag(object sender,MouseEventArgs e)
    {
        if(e.LeftButton!=MouseButtonState.Pressed||dragStart==null||dragging) return;
        var point=e.GetPosition(this); if((point-dragStart.Value).Length<6) return;
        dragging=true; hover.Stop(); collapse.Stop();
        try
        {
            if(dragId is Guid id) { suppressShortcutClick=true; DragDrop.DoDragDrop(this,new DataObject(Ui.ShortcutDragFormat,id),DragDropEffects.Move); }
            else
            {
                DragMove(); var cursor=WindowsServices.Cursor; var screen=Forms.Screen.FromPoint(new System.Drawing.Point(cursor.X,cursor.Y)); var rect=screen.WorkingArea;
                vm.Config.Monitor=screen.DeviceName; vm.Config.Edge=DockGeometry.Nearest(new(rect.X,rect.Y,rect.Width,rect.Height),cursor.X,cursor.Y);
                vm.Config.Position=Math.Clamp(Vertical?(cursor.Y-rect.Y)/(double)rect.Height:(cursor.X-rect.X)/(double)rect.Width,0,1);
                all=false; expanded=false; vm.Guard(vm.Save);
            }
        }
        finally { dragging=false; dragStart=null; dragId=null; Render(); ScheduleCollapse(); Dispatcher.BeginInvoke(DispatcherPriority.Background,()=>suppressShortcutClick=false); }
    }
    private (double Icon,double Width,double Height,int Characters) AppSize => vm.Config.IconSize switch
    {
        DockIconSize.Medium => (36,80,58,12),
        DockIconSize.Big => (48,96,70,15),
        _ => (26,64,48,9)
    };
    private void Render()
    {
        if(!IsInitialized) return;
        Topmost=vm.Config.Topmost;
        UpdateSurface();
        if(!expanded)
        {
            Place(Vertical?10:100,Vertical?100:10,true);
            return;
        }
        root.Visibility=Visibility.Visible;
        for(int i=0;i<3;i++)
        {
            strip.RowDefinitions[i].Height=Vertical?(i==1?new GridLength(1,GridUnitType.Star):GridLength.Auto):new GridLength(i==0?1:0,GridUnitType.Star);
            strip.ColumnDefinitions[i].Width=!Vertical?(i==1?new GridLength(1,GridUnitType.Star):GridLength.Auto):new GridLength(i==0?1:0,GridUnitType.Star);
        }
        Grid.SetRow(pins,Vertical?1:0); Grid.SetColumn(pins,Vertical?0:1);
        Grid.SetRow(allButton,Vertical?2:0); Grid.SetColumn(allButton,Vertical?0:2);
        pins.Tag=Vertical?Orientation.Vertical:Orientation.Horizontal;
        pins.ItemsSource=vm.DockItems.Select(item=>new DockItem(item,vm,AppSize)).ToArray();
        settingsButton.ToolTip=L10n.T("Settings"); allButton.ToolTip=L10n.T("Tất cả ứng dụng");
        System.Windows.Automation.AutomationProperties.SetName(settingsButton,settingsButton.ToolTip as string);
        System.Windows.Automation.AutomationProperties.SetName(allButton,allButton.ToolTip as string);
        DockPanel.SetDock(strip,vm.Config.Edge switch { Edge.Right=>Dock.Right,Edge.Bottom=>Dock.Bottom,Edge.Top=>Dock.Top,_=>Dock.Left });
        allContent.Visibility=all?Visibility.Visible:Visibility.Collapsed;
        heading.Text=L10n.T("Ứng dụng của bạn")+"   "+vm.Items.Count()+" shortcut";
        searchBox.ToolTip=L10n.T("Tìm theo tên, chương trình hoặc parameters");
        System.Windows.Automation.AutomationProperties.SetName(searchBox,L10n.T("Tìm shortcut"));
        if(all) FillRows();
        var count=vm.DockItems.Count();
        var stripLength=count*((Vertical?AppSize.Height:AppSize.Width)+4)+2*52+10;
        var stripThickness=(Vertical?AppSize.Width:AppSize.Height)+14;
        Place(all?850:Vertical?stripThickness:stripLength,all?Math.Max(560,Vertical?stripLength:560):Vertical?stripLength:stripThickness,false);
    }
    private void UpdateSurface()
    {
        surface.Background=SystemParameters.HighContrast?SystemColors.WindowBrush:
            (Brush?)TryFindResource("Brush.DockSurface")??new SolidColorBrush(Color.FromRgb(248,250,255));
    }
    private void UpdateBlur()
    {
        WindowsServices.EnableBlur(new WindowInteropHelper(this).Handle,
            WindowsServices.TransparencyEnabled&&!SystemParameters.HighContrast);
    }
    private void Place(double width,double height,bool hideContentAfter)
    {
        var screen=WindowsServices.Screen(vm.Config); var scale=WindowsServices.Scale(screen); var work=screen.WorkingArea;
        width=Math.Min(width,work.Width/scale); height=Math.Min(height,work.Height/scale);
        if(!SystemParameters.ClientAreaAnimation||!hasRendered)
        {
            StopTransition();
            PlaceNow(width,height);
            hasRendered=true;
            if(hideContentAfter) root.Visibility=Visibility.Collapsed;
            return;
        }
        if(!transitioning&&Math.Abs(renderedWidth-width)<.5&&Math.Abs(renderedHeight-height)<.5)
        {
            if(hideContentAfter) root.Visibility=Visibility.Collapsed;
            return;
        }
        if(transitioning&&Math.Abs(transitionToWidth-width)<.5&&Math.Abs(transitionToHeight-height)<.5&&transitionHideContent==hideContentAfter) return;
        StopTransition();
        transitionFromWidth=renderedWidth; transitionFromHeight=renderedHeight;
        transitionToWidth=width; transitionToHeight=height; transitionHideContent=hideContentAfter;
        transitioning=true;
        var animation=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(240));
        BeginAnimation(TransitionProgressProperty,animation);
    }
    private static void OnTransitionProgressChanged(DependencyObject sender,DependencyPropertyChangedEventArgs e)
    {
        if(sender is DockWindow dock&&dock.transitioning&&!dock.placing) dock.ApplyTransition((double)e.NewValue);
    }
    private void ApplyTransition(double progress)
    {
        if(!transitioning) return;
        var eased=transitionEase.Ease(progress);
        PlaceNow(
            transitionFromWidth+(transitionToWidth-transitionFromWidth)*eased,
            transitionFromHeight+(transitionToHeight-transitionFromHeight)*eased);
        if(progress>=1)
        {
            PlaceNow(transitionToWidth,transitionToHeight);
            var hide=transitionHideContent;
            StopTransition();
            if(hide&&!expanded) root.Visibility=Visibility.Collapsed;
        }
    }
    private void StopTransition()
    {
        if(!transitioning&&DependencyPropertyHelper.GetValueSource(this,TransitionProgressProperty).IsAnimated==false) return;
        transitioning=false;
        BeginAnimation(TransitionProgressProperty,null);
    }
    private void PlaceNow(double width,double height)
    {
        var screen=WindowsServices.Screen(vm.Config); var scale=WindowsServices.Scale(screen); var work=screen.WorkingArea;
        width=Math.Min(width,work.Width/scale); height=Math.Min(height,work.Height/scale);
        var area=new Area(work.X,work.Y,work.Width,work.Height);
        var (px,py)=DockGeometry.Place(area,vm.Config.Edge,vm.Config.Position,width*scale,height*scale);
        var hwnd=new WindowInteropHelper(this).Handle;
        placing=true;
        try { if(hwnd!=IntPtr.Zero) WindowsServices.SetWindowPos(hwnd,IntPtr.Zero,(int)Math.Round(px),(int)Math.Round(py),(int)Math.Round(width*scale),(int)Math.Round(height*scale),0x0014); }
        finally { placing=false; }
        surface.CornerRadius=new CornerRadius(!all&&vm.Config.IconSize==DockIconSize.Small?Math.Min(width,height)/2:Math.Min(28,Math.Min(width,height)/2));
        renderedWidth=width; renderedHeight=height;
    }
    private void ShowSettings(object sender,RoutedEventArgs e)=>OpenSettings();
    private void ToggleAll(object sender,RoutedEventArgs e) { ChangeState(true,!all); if(all) Activate(); }
    private void RunPin(object sender,RoutedEventArgs e)
    {
        if(!dragging&&!suppressShortcutClick&&((FrameworkElement)sender).DataContext is DockItem item) _=vm.Run(item.Item);
    }
    private void DropPin(object sender,DragEventArgs e)
    {
        if(e.Data.GetData(Ui.ShortcutDragFormat) is Guid source&&((FrameworkElement)sender).DataContext is DockItem item)
        { vm.Reorder(source,item.Item.Id); e.Handled=true; }
    }
    private void SearchChanged(object sender,TextChangedEventArgs e) { search=searchBox.Text; FillRows(); }
    private sealed class DockItem
    {
        public Shortcut Item { get; }
        public FrameworkElement Icon { get; }
        public double Width { get; }
        public double Height { get; }
        public double ContentWidth=>Width-8;
        public double IconSize { get; }
        public string Title { get; }
        public string Hint=>Item.Name+(Item.Admin?" • Admin":"");
        public string Description=>Item.IsGroup?string.Format(L10n.T("Nhóm app · {0} bước"),Item.Steps!.Count):Item.Path;
        public string DragHint=>L10n.T("Kéo để đổi thứ tự");
        public string AdminHint=>L10n.T("Quyền admin mặc định");
        public string RunLabel=>L10n.T("▶ Run");
        public string RunHint=>L10n.T("Chạy ")+Item.Name;
        public DockItem(Shortcut item,MainViewModel vm,(double Icon,double Width,double Height,int Characters) size)
        {
            Item=item; Icon=Ui.Icon(item,vm); Width=size.Width; Height=size.Height; IconSize=size.Icon;
            var title=item.Name.Trim(); var characters=System.Globalization.StringInfo.ParseCombiningCharacters(title);
            Title=characters.Length>size.Characters?title[..characters[size.Characters-1]]+"…":title;
        }
    }
    private void FillRows()
    {
        if(rows==null) return;
        var items=vm.Items.Where(s=>(s.Name+" "+s.Path+" "+s.Arguments).Contains(search,StringComparison.CurrentCultureIgnoreCase))
            .Select(item=>new DockItem(item,vm,AppSize)).ToArray();
        rows.ItemsSource=items;
        emptyMessage.Text=L10n.T("Chưa có shortcut phù hợp. Mở Settings hoặc kéo file vào dock để thêm.");
        emptyMessage.Visibility=items.Length==0?Visibility.Visible:Visibility.Collapsed;
    }
    private void ToggleAdmin(object sender,RoutedEventArgs e)
    {
        if(((FrameworkElement)sender).DataContext is DockItem item) { item.Item.Admin=!item.Item.Admin; vm.Guard(vm.Save); }
    }
    private void RowDragOver(object sender,DragEventArgs e)
    {
        if(!e.Data.GetDataPresent(Ui.ShortcutDragFormat)) return;
        var row=(Border)sender;
        var canMove=e.Data.GetData(Ui.ShortcutDragFormat) is Guid id&&row.DataContext is DockItem item&&id!=item.Item.Id;
        e.Effects=canMove?DragDropEffects.Move:DragDropEffects.None;
        if(canMove) { row.BorderBrush=Brushes.RoyalBlue; row.BorderThickness=e.GetPosition(row).Y<row.ActualHeight/2?new Thickness(1,3,1,1):new Thickness(1,1,1,3); }
        else ResetRow(row);
        e.Handled=true;
    }
    private static void ResetRow(Border row) { row.ClearValue(Border.BorderBrushProperty); row.ClearValue(Border.BorderThicknessProperty); }
    private void RowDragLeave(object sender,DragEventArgs e)=>ResetRow((Border)sender);
    private void RowDrop(object sender,DragEventArgs e)
    {
        var row=(Border)sender; ResetRow(row);
        if(e.Data.GetData(Ui.ShortcutDragFormat) is Guid id&&row.DataContext is DockItem item)
        { vm.Reorder(id,item.Item.Id,e.GetPosition(row).Y>=row.ActualHeight/2); e.Handled=true; }
    }
}
