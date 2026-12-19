using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

partial class Pet {
    int opacityPercent = 100;
    bool quiet, hideFullscreen, eco, manualHidden, hiddenForFullscreen;
    double nextVisibilityCheck;
    SettingsWindow settings;

    [StructLayout(LayoutKind.Sequential)]
    struct WindowRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle,out WindowRect rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetClassName(IntPtr handle,StringBuilder value,int size);

    // Compare against the entire monitor, not the working area used by maximized apps.
    static bool CoversMonitor(Rectangle window, Rectangle monitor, string kind) {
        if(kind=="Progman" || kind=="WorkerW" || kind=="Shell_TrayWnd" || kind=="Shell_SecondaryTrayWnd")
            return false;
        return window.Contains(monitor);
    }

    bool IsFullscreen() {
        IntPtr handle=GetForegroundWindow();
        if(handle==IntPtr.Zero || handle==Handle || (settings!=null && handle==settings.Handle))
            return false;
        WindowRect r;
        if(!GetWindowRect(handle,out r))return false;
        var name=new StringBuilder(128);
        if(GetClassName(handle,name,name.Capacity)==0)return false;
        var monitor=Screen.FromPoint(new Point(px,py-1)).Bounds;
        return CoversMonitor(Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom),monitor,name.ToString());
    }

    int FrameInterval() {
        if(folded)return 350;
        if(Sliding || Sparkling)return eco?43:25;
        if(DoingDaily && !pendingTap && previousFrame==null)return eco?120:DailyEffects?40:75;
        if(pendingTap || previousFrame!=null || flight>0 || Now<fxEnd || until>0)return 25;
        if(eco && Playing)return 83;
        if(Playing)return 20;
        return form==2?250:90;
    }

    void ApplyVisibility(bool fullscreen) {
        hiddenForFullscreen=hideFullscreen && fullscreen;
        if(manualHidden || hiddenForFullscreen) {
            pendingTap=false;
            DismissBubble();
            if(Visible)Hide();
            timer.Interval=manualHidden?1000:450;
        } else if(!Visible) {
            timer.Interval=FrameInterval();
            Show();
            if(through)SetWindowLong(Handle,-20,GetWindowLong(Handle,-20)|32);
            Repaint();
        }
    }

    void CheckVisibilityControls(){
        hideFullscreen=true;
        SetThrough(true);
        ApplyVisibility(true);
        if(Visible || !hiddenForFullscreen)throw new Exception("fullscreen did not hide pet");
        ApplyVisibility(false);
        if(!Visible || !sleep || (GetWindowLong(Handle,-20)&32)==0)
            throw new Exception("lost sleep or click-through after fullscreen");
        SetManualHidden(true);
        ApplyVisibility(false);
        if(Visible)throw new Exception("manual hide lost");
        Recover();
        if(!Visible || through || sleep || manualHidden || hiddenForFullscreen)
            throw new Exception("tray recovery");
        SetQuiet(true);
        next=Now-1;
        TickPet();
        if(pose!=0 || flight>0)throw new Exception("quiet mode");
        PetHead();
        if(!petting)throw new Exception("quiet mode blocked interaction");
    }

    void CheckVisibility() {
        nextVisibilityCheck=Now+.45;
        if(manualHidden || (!hideFullscreen && !hiddenForFullscreen))return;
        ApplyVisibility(hideFullscreen && IsFullscreen());
    }

    void SetManualHidden(bool value) {
        manualHidden=value;
        if(!value)nextVisibilityCheck=Now+3;
        ApplyVisibility(false);
    }

    void Recover() {
        folded=false;
        DismissBubble();
        SetThrough(false);
        StopMotion();
        ResetHome();
        SetManualHidden(false);
        Repaint();
        SyncPanel();
    }

    void SetQuiet(bool value) {
        quiet=value;
        if(value){DismissBubble();slideLength=0;crystalEnd=0;}
        if(value && autoSleeping)Rest(false);
        if(value && (flight>0 || dailyAuto)){StopMotion();Repaint();}
        next=Now+10+rnd.Next(12);
    }

    void SyncPanel() {
        if(settings!=null && !settings.IsDisposed)settings.RefreshValues();
    }

    void OpenSettings() {
        if(settings==null || settings.IsDisposed){
            settings=new SettingsWindow(this);
            settings.FormClosed+=delegate{settings=null;Save();};
            settings.Show();
        }else{
            settings.WindowState=FormWindowState.Normal;
            settings.Activate();
        }
        settings.ShowCompanion(false);
    }

    void CheckSettings() {
        var saved=Preferences();
        ReadPreferences("1,75,125,100,500,520,0,1,2,1,1");
        if(form!=1 || perc[1]!=125 || opacityPercent!=100 || quiet || eco || hideFullscreen)
            throw new Exception("1.3 preferences");
        ReadPreferences("1,75,125,100,500,520,0,1,3,1,1,5,1,1,1");
        if(opacityPercent!=25 || !quiet || !eco || !hideFullscreen || FrameInterval()!=83)
            throw new Exception("1.4 preferences");
        string roundtrip=Preferences();
        ReadPreferences(saved);
        ReadPreferences(roundtrip);
        if(Preferences()!=roundtrip)throw new Exception("preferences round trip");
        Rectangle screen=new Rectangle(-1920,0,1920,1080);
        if(!CoversMonitor(screen,screen,"Video") || CoversMonitor(screen,screen,"WorkerW") ||
            CoversMonitor(new Rectangle(-1920,0,1920,1040),screen,"App") ||
            CoversMonitor(new Rectangle(0,0,1920,1080),screen,"Game"))
            throw new Exception("monitor bounds");
        ReadPreferences(saved);
        ResetHome();
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();
            panel.TestControls();
            using(var preview=new Bitmap(panel.ClientSize.Width,panel.ClientSize.Height)){
                panel.Surface.DrawToBitmap(preview,panel.ClientRectangle);
                preview.Save("settings-preview.png",ImageFormat.Png);
            }
            panel.TestCompanionPage();
        }
        ReadPreferences(saved);
        ResetHome();
    }
}
