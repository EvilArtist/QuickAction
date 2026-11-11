using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using QuickAction.Core;

internal static class ReadinessChecks
{
    [DllImport("user32.dll")] private static extern bool EnableWindow(nint window,bool enable);
    public static int Host(string mode,string marker)
    {
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        var window=new Window { Title="QuickAction readiness check",Width=240,Height=100,Content="Readiness test" };
        var timeout=new DispatcherTimer { Interval=TimeSpan.FromSeconds(12) };
        timeout.Tick+=(_,_)=>app.Shutdown(); timeout.Start();
        app.Startup+=async (_,_)=>
        {
            // Let the process become input-idle before any visible window exists.
            await Task.Delay(600);
            if(mode=="exit") { app.Shutdown(); return; }
            if(mode=="hidden") return;
            window.Show(); var hwnd=new WindowInteropHelper(window).Handle;
            if(mode=="busy") { Thread.Sleep(3000); return; }
            EnableWindow(hwnd,false);
            await Task.Delay(600);
            EnableWindow(hwnd,true);
            // Input-idle was already signalled, but the UI is currently busy.
            Thread.Sleep(600);
            File.WriteAllText(marker,"ready");
        };
        app.Run(); return 0;
    }
    public static int Run()
    {
        var root=Path.Combine(Path.GetTempPath(),"QuickAction-ready-"+Guid.NewGuid()); Directory.CreateDirectory(root);
        try
        {
            foreach(var mode in new[]{"ready","hidden","busy","exit"})
            {
                var marker=Path.Combine(root,mode);
                var start=new ProcessStartInfo(Path.ChangeExtension(Assembly.GetExecutingAssembly().Location,".exe")) { UseShellExecute=false,CreateNoWindow=true };
                start.ArgumentList.Add("--readiness-host"); start.ArgumentList.Add(mode); start.ArgumentList.Add(marker);
                using var child=Process.Start(start)!;
                using var tracked=new GroupProcess(child,TimeSpan.FromSeconds(mode=="ready"?10:2));
                try
                {
                    Exception? failure=null;
                    try { tracked.WaitForInputIdleAsync().GetAwaiter().GetResult(); } catch(Exception e) { failure=e; }
                    if(mode=="ready" && failure!=null)
                    {
                        child.Refresh(); Console.WriteLine($"Readiness diagnostic: marker={File.Exists(marker)}, window={child.MainWindowHandle}, exited={child.HasExited}");
                        try { Console.WriteLine("Input idle: "+child.WaitForInputIdle(0)); } catch(Exception e) { Console.WriteLine(e.Message); }
                    }
                    if(mode=="ready" && (failure!=null || !File.Exists(marker))) throw new Exception("Released before visible/enabled/responsive UI",failure);
                    if((mode=="hidden" || mode=="busy") && failure is not TimeoutException) throw new Exception("Hidden or blocked UI must time out",failure);
                    if(mode=="exit" && failure is not InvalidOperationException) throw new Exception("Exited process must not be ready",failure);
                    Console.WriteLine("PASS real-process readiness: "+mode);
                }
                finally { if(!child.HasExited) { child.Kill(); child.WaitForExit(); } }
            }
            return 0;
        }
        finally { Directory.Delete(root,true); }
    }
}
