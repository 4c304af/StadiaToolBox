// StadiaToolBox - SPDX-License-Identifier: GPL-3.0
// Copyright (C) 2026 StadiaToolBox contributors
// Portions based on minysito/StadiaLink (GPL-3.0).

using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Reflection;

[assembly:AssemblyTitle("StadiaToolBox")]
[assembly:AssemblyDescription("Native Stadia controller settings")]
[assembly:AssemblyCompany("StadiaToolBox")]
[assembly:AssemblyProduct("StadiaToolBox")]
[assembly:AssemblyVersion("1.0.2.0")]
[assembly:AssemblyFileVersion("1.0.2.0")]

namespace StadiaStudio {
    public static class Entry {
        [STAThread] public static int Main(string[] args) {
            try {
                if(args.Length==1 && args[0]=="--register-app") {bool startup=InstallerActions.StartWithWindows,notices=InstallerActions.Notifications;InstallerActions.RegisterApp();InstallerActions.SavePreferences(startup,notices);return 0;}
                if(args.Length==2 && args[0]=="--diagnose") {Diagnose(args[1],false);return 0;}
                if(args.Length==2 && args[0]=="--verify-device") {Diagnose(args[1],true);return 0;}
                if(args.Length==2 && args[0]=="--verify-rumble") {VerifyRumble(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--verify-preview") {VerifyPreview(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--self-test") {SelfTest(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--axis-probe") {AxisProbe(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--locale-probe") {LocaleProbe(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--input-probe") {InputProbe(args[1]);return 0;}
                if(args.Length==2 && args[0]=="--report-rate") {ReportRate(args[1]);return 0;}
                if(args.Length==4 && args[0]=="--flash-dump") {FlashDump(args[1],args[2],args[3]);return 0;}
                using(Mutex mutex=new Mutex(false,@"Local\StadiaStudio.App")) {
                    bool acquired=false;try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
                    if(!acquired){if(!args.Contains("--tray"))MessageBox.Show(I18n.T("StadiaToolBox ya está abierto."),"StadiaToolBox");return 0;}
                    Application app=new Application();app.DispatcherUnhandledException+=(s,e)=>{string log=Log(e.Exception);MessageBox.Show(I18n.T("Se produjo un error. Detalles en ")+log,"StadiaLink");e.Handled=true;};
                    MainWindow window=new MainWindow();
                    if(args.Length==2&&args[0]=="--motor-live-test")window.Loaded+=async(s,e)=>{try{await window.VerifyLiveMotorGains(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};
                    if(args.Length==2&&args[0]=="--responsive-test")window.Loaded+=async(s,e)=>{try{await window.VerifyResponsive(args[1]);}catch(Exception ex){Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};
                    if(args.Length==2&&args[0]=="--continuous-test")window.Loaded+=(s,e)=>{DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};test.Tick+=async(a,b)=>{test.Stop();try{await window.VerifyContinuous(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    if(args.Length==2&&args[0]=="--startup-setting-test")window.Loaded+=(s,e)=>{try{window.VerifyStartupSetting(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};
                    if(args.Length==2&&args[0]=="--shortcut-smoke")window.Loaded+=(s,e)=>{try{window.VerifyShortcutDialog(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}window.Close();};
                    if(args.Length==2&&args[0]=="--firmware-dialog-test")window.Loaded+=(s,e)=>{try{window.VerifyFirmwareDialog(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}window.Close();};
                    window.SuppressNotifications=args.Length>0&&!args.Contains("--tray");
                    if(args.Length==2&&args[0]=="--languages-test")window.Loaded+=(s,e)=>{DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};test.Tick+=async(a,b)=>{test.Stop();try{await window.VerifyLanguages(args[1]);}catch(Exception ex){Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    if(args.Length==2&&args[0]=="--features-test")window.Loaded+=(s,e)=>{DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};test.Tick+=(a,b)=>{test.Stop();try{TestNewFeatures(args[1]);window.VerifyExtras(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    if(args.Contains("--tray"))window.Loaded+=(s,e)=>{window.WindowState=WindowState.Minimized;};
                    if(args.Length==3&&args[1]=="--startup-test")window.Loaded+=(s,e)=>{window.SuppressNotifications=true;DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};test.Tick+=(a,b)=>{test.Stop();try{window.VerifyStartupState(args[2]);}catch(Exception ex){File.WriteAllText(args[2]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    if(args.Length==2 && args[0]=="--visual-test") {window.Loaded+=(s,e)=>{try{new ControllerVisual().VerifyMotion();window.VerifyAnalogPreview();File.WriteAllText(args[1],"PASS: independent Stadia stick travel, pressed-button feedback, neutral reset on disconnect.");}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}window.Close();};}
                    if(args.Length==2 && args[0]=="--performance-test") {window.Loaded+=(s,e)=>{DispatcherTimer measure=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};measure.Tick+=(a,b)=>{measure.Stop();window.PerformanceReport(args[1]);window.Close();};measure.Start();};}
                    if(args.Length==2 && args[0]=="--smoke") {
                        window.Loaded+=(s,e)=>{DispatcherTimer shot=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};shot.Tick+=(a,b)=>{shot.Stop();string dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);foreach(string route in new[]{"Mando","Sticks y gatillos","Vibración","Perfiles","Ajustes","Mando","Ajustes","Mando"}){window.SetPageForTest(route);window.ExportSnapshot(Path.Combine(dir,route.Replace(" ","-")+".png"));}window.Close();};shot.Start();};
                    }
                    if(args.Length==2 && args[0]=="--ui-test") {
                        window.Loaded+=(s,e)=>{DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};test.Tick+=async(a,b)=>{test.Stop();try{await window.VerifyInterface(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    }
                    if(args.Length==2 && args[0]=="--draft-test") {
                        window.Loaded+=(s,e)=>{DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};test.Tick+=(a,b)=>{test.Stop();try{window.VerifyDraftBehavior(args[1]);}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.ExitCode=1;}finally{window.Close();}};test.Start();};
                    }
                    app.Run(window);mutex.ReleaseMutex();return Environment.ExitCode;
                }
            }catch(Exception e){string log="";try{log=Log(e);}catch{}if(args.Length>0){if(args.Length==2)File.WriteAllText(args[1]+".error.txt",e.ToString());else{try{File.WriteAllText(Path.Combine(Environment.CurrentDirectory,"stadialink-cli-error.txt"),e.ToString());}catch{}}return 1;}MessageBox.Show(I18n.Error(e)+Environment.NewLine+I18n.T("Registro: ")+log,"StadiaLink");return 1;}
        }
        public static string Log(Exception e){try{string dir=Path.Combine(ProfileLibrary.DirectoryPath,"logs");Directory.CreateDirectory(dir);string file=Path.Combine(dir,"app.log");File.AppendAllText(file,DateTime.Now.ToString("s")+" "+e+Environment.NewLine);return file;}catch{return "";}}
        static void Diagnose(string file,bool verify) {
            System.Text.StringBuilder report=new System.Text.StringBuilder();var pads=Controller.Find();report.AppendLine("Stadia devices: "+pads.Count);
            foreach(PadInfo info in pads)using(Controller pad=new Controller(info.Path)) {
                PadStatus status=pad.Read();report.AppendLine(info.Label+" config="+status.ConfigVersion+" GATT=0x"+status.OpenError.ToString("X8")+" writes="+status.Writes+" stops="+status.Stops);
                Profile original=pad.Configuration();report.AppendLine("Configuration: "+original.ToJson());
                if(verify) {Profile changed=original.Clone();changed.LeftDeadzone=original.LeftDeadzone==17?18:17;try{pad.Apply(changed);report.AppendLine("Write/read configuration: PASS");}finally{pad.Apply(original);}report.AppendLine("Restore original configuration: PASS");}
            }
            File.WriteAllText(file,report.ToString());if(pads.Count==0)throw new InvalidOperationException("No Stadia controller found.");
        }
        static void AxisProbe(string file) {
            var pads=Controller.Find();if(pads.Count==0)throw new InvalidOperationException("No Stadia controller found.");
            string[] names={"Left X","Left Y","Right X","Right Y","L2","R2"};
            using(Controller pad=new Controller(pads[0].Path)) {
                int[][] values=new int[6][];for(int i=0;i<6;i++)values[i]=new int[256];
                int[] min={255,255,255,255,255,255},max=new int[6];
                int[][] hist=new int[6][];for(int i=0;i<6;i++)hist[i]=new int[16];
                int samples=0,rawLength=0;DateTime end=DateTime.Now.AddSeconds(150);
                while(DateTime.Now<end){PadStatus s=pad.Read();rawLength=s.RawLength;samples++;for(int i=0;i<6;i++){int v=s.Raw[4+i];if(v<min[i])min[i]=v;if(v>max[i])max[i]=v;values[i][v]++;}Thread.Sleep(12);}
                System.Text.StringBuilder sb=new System.Text.StringBuilder();
                sb.AppendLine("Transport: "+pads[0].Label);
                sb.AppendLine("Raw report length: "+rawLength+"  samples/axis: "+samples);
                sb.AppendLine("Expected full range: sticks 0..255, triggers 0..255 (stick default 128, trigger default 0).");
                for(int i=0;i<6;i++){
                    int mode=0;for(int v=1;v<256;v++)if(values[i][v]>values[i][mode])mode=v;
                    for(int v=0;v<256;v++){int d=Math.Abs(v-mode);int bucket=d>=128?15:d*16/128;hist[i][bucket]+=values[i][v];}
                    sb.Append(names[i]+": rest(mode)="+mode+" min="+min[i]+" max="+max[i]+" range="+(max[i]-min[i])+" buckets(0..127 step8):");
                    for(int h=0;h<16;h++)sb.Append(" "+hist[i][h]);
                    sb.AppendLine();
                }
                File.WriteAllText(file,sb.ToString());
            }
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct XInputGamepad {public ushort wButtons;public byte bLeftTrigger,bRightTrigger;public short sThumbLX,sThumbLY,sThumbRX,sThumbRY;}
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct XInputState {public uint dwPacketNumber;public XInputGamepad Gamepad;}
        [System.Runtime.InteropServices.DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index,out XInputState state);
        static void ReportRate(string file) {
            var pads=Controller.Find();if(pads.Count==0)throw new InvalidOperationException("No Stadia controller found.");
            using(Controller pad=new Controller(pads[0].Path)) {
                byte[] last=new byte[10];bool has=false;
                int changes=0,reads=0;DateTime start=DateTime.Now;DateTime end=start.AddSeconds(10);
                while(DateTime.Now<end){PadStatus s=pad.Read();reads++;if(!has){Buffer.BlockCopy(s.Raw,0,last,0,10);has=true;}else{for(int i=0;i<10;i++)if(s.Raw[i]!=last[i]){changes++;break;}Buffer.BlockCopy(s.Raw,0,last,0,10);}Thread.Sleep(1);}
                double elapsed=(DateTime.Now-start).TotalSeconds;
                System.Text.StringBuilder sb=new System.Text.StringBuilder();
                sb.AppendLine("Transport: "+pads[0].Label);
                sb.AppendLine("Status reads: "+reads+"  raw changes: "+changes+"  elapsed: "+elapsed.ToString("F2")+" s");
                sb.AppendLine("Status read rate: "+(reads/elapsed).ToString("F1")+" Hz (feature transfer limited)");
                sb.AppendLine("Raw change rate: "+(changes/elapsed).ToString("F1")+" Hz (upper bound = status read rate)");
                // XInput packet-number polling at ~1kHz for a true report-rate estimate
                int packets=0,lastPacket=0,firstPacket=0;bool got=false;int errors=0;
                DateTime xs=DateTime.Now;DateTime xe=xs.AddSeconds(8);
                while(DateTime.Now<xe){
                    XInputState st;uint r=XInputGetState(0,out st);
                    if(r!=0){errors++;Thread.Sleep(1);continue;}
                    int pn=(int)st.dwPacketNumber;
                    if(!got){firstPacket=pn;lastPacket=pn;got=true;}
                    else if(pn!=lastPacket){packets++;lastPacket=pn;}
                    Thread.Sleep(0);
                }
                double xe2=(DateTime.Now-xs).TotalSeconds;
                sb.AppendLine("XInput: packets="+packets+" elapsed="+xe2.ToString("F2")+" s errors="+errors);
                sb.AppendLine("XInput change rate: "+(packets/xe2).ToString("F1")+" Hz  (packet=first "+firstPacket+", last "+lastPacket+")");
                File.WriteAllText(file,sb.ToString());
            }
        }
        static void InputProbe(string file) {
            var pads=Controller.Find();if(pads.Count==0)throw new InvalidOperationException("No Stadia controller found.");
            int[] rawMin=new int[16],rawMax=new int[16];int[][] rawValues=new int[16][];
            for(int i=0;i<16;i++){rawMin[i]=255;rawValues[i]=new int[256];}
            int[] lengthHist=new int[64];
            int[] axisMin=new int[6],axisMax=new int[6];int[][] axisValues=new int[6][];
            for(int i=0;i<6;i++){axisMin[i]=i<4?32767:255;axisMax[i]=i<4?-32768:0;axisValues[i]=new int[256];}
            int[] steady=new int[6],steadyCount=new int[6],motionSamples=new int[6];
            int[][] pauseValue=new int[6][],pauseCount=new int[6][];int[] pauseNext=new int[6];
            for(int i=0;i<6;i++){steady[i]=-1;pauseValue[i]=new int[64];pauseCount[i]=new int[64];}
            int buttonsSeen=0,samples=0,noInput=0,xinputErrors=0;
            using(Controller pad=new Controller(pads[0].Path)) {
                DateTime end=DateTime.Now.AddSeconds(600);
                while(DateTime.Now<end){
                    PadStatus s=pad.Read();samples++;Thread.Sleep(2);
                    if(s.RawLength<=0){noInput++;continue;}
                    if(s.RawLength<64)lengthHist[s.RawLength]++;
                    for(int i=0;i<16;i++){int v=s.Raw[i];if(v<rawMin[i])rawMin[i]=v;if(v>rawMax[i])rawMax[i]=v;rawValues[i][v]++;}
                    for(int a=0;a<6;a++){
                        int v=s.Raw[4+a];int neutral=a<4?128:0;
                        if(v!=neutral)motionSamples[a]++;
                        if(v==steady[a]){steadyCount[a]++;}
                        else{
                            if(steady[a]>=0&&steadyCount[a]>=200&&pauseNext[a]<64){pauseValue[a][pauseNext[a]]=steady[a];pauseCount[a][pauseNext[a]]=steadyCount[a];pauseNext[a]++;}
                            steady[a]=v;steadyCount[a]=1;
                        }
                    }
                    XInputState state;uint result=XInputGetState(0,out state);
                    if(result!=0){xinputErrors++;continue;}
                    buttonsSeen|=state.Gamepad.wButtons;
                    int[] values={state.Gamepad.sThumbLX,state.Gamepad.sThumbLY,state.Gamepad.sThumbRX,state.Gamepad.sThumbRY,state.Gamepad.bLeftTrigger,state.Gamepad.bRightTrigger};
                    for(int i=0;i<6;i++){int v=values[i];if(v<axisMin[i])axisMin[i]=v;if(v>axisMax[i])axisMax[i]=v;int bucket=i<4?(int)(((long)v+32768)*255/65535):v;axisValues[i][bucket]++;}
                }
            }
            System.Text.StringBuilder sb=new System.Text.StringBuilder();
            string[] names={"Left X","Left Y","Right X","Right Y","L2","R2"};
            sb.AppendLine("Transport: "+pads[0].Label+"  samples: "+samples+"  empty reports: "+noInput+"  xinput failures: "+xinputErrors);
            int? firmwareBuild=FirmwareFlasher.ReadBuild();
            sb.AppendLine("Serial: "+FirmwareFlasher.ReadSerial()+"  firmware build: "+(firmwareBuild.HasValue?firmwareBuild.Value+(firmwareBuild.Value>=320480?" bruce/Bluetooth":" gotham/Wi-Fi"):"unknown"));
            sb.Append("Raw report length histogram:");for(int i=0;i<64;i++)if(lengthHist[i]>0)sb.Append(" "+i+":"+lengthHist[i]);sb.AppendLine();
            sb.AppendLine("Raw bytes (report id should be 3 at Raw[0]):");
            for(int i=0;i<16;i++){
                int mode=0,distinct=0;for(int v=0;v<256;v++){if(rawValues[i][v]>0)distinct++;if(rawValues[i][v]>rawValues[i][mode])mode=v;}
                sb.AppendLine("Raw["+i+"]: mode="+mode+" min="+rawMin[i]+" max="+rawMax[i]+" distinct="+distinct);
            }
            sb.AppendLine("Axes: motion samples and value distribution (floor = samples/2000):");
            int floor=Math.Max(2,samples/2000);
            for(int a=0;a<6;a++){
                sb.Append(names[a]+": motion="+motionSamples[a]+" values:");
                for(int v=0;v<256;v++)if(rawValues[4+a][v]>=floor)sb.Append(" "+v+":"+rawValues[4+a][v]);
                sb.AppendLine();
            }
            sb.AppendLine("Pauses: value x consecutive samples (>=200 samples ~ 0.4 s):");
            for(int a=0;a<6;a++){
                sb.Append("  "+names[a]+":");
                for(int p=0;p<pauseNext[a];p++)sb.Append(" "+pauseValue[a][p]+"x"+pauseCount[a][p]);
                sb.AppendLine();
            }
            sb.AppendLine("XInput (index 0):");
            for(int i=0;i<6;i++){
                int mode=0,distinct=0;for(int v=0;v<256;v++){if(axisValues[i][v]>0)distinct++;if(axisValues[i][v]>axisValues[i][mode])mode=v;}
                int modeValue=i<4?(int)((long)mode*65535/255)-32768:mode;
                sb.AppendLine(names[i]+": mode="+modeValue+" min="+axisMin[i]+" max="+axisMax[i]+" distinct="+distinct);
            }
            sb.AppendLine("XInput buttons seen mask: 0x"+buttonsSeen.ToString("X4"));
            File.WriteAllText(file,sb.ToString());
        }
        static void FlashDump(string file,string startHex,string lengthHex) {
            uint start=Convert.ToUInt32(startHex,16),length=Convert.ToUInt32(lengthHex,16);
            if(length==0||length>0x400000)throw new InvalidOperationException("length out of range");
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"firmware");
            if(!Directory.Exists(dir))throw new DirectoryNotFoundException("firmware folder not found: "+dir);
            byte[] loader=File.ReadAllBytes(Path.Combine(dir,"restricted_ivt_flashloader.bin"));
            var paths=FirmwareFlasher.FindPaths(FirmwareFlasher.LoaderVid,FirmwareFlasher.LoaderPid);
            if(paths.Count==0){
                FirmwareFlasher.UploadFlashloader(loader,null);
                DateTime deadline=DateTime.Now.AddSeconds(25);
                paths=FirmwareFlasher.FindPaths(FirmwareFlasher.LoaderVid,FirmwareFlasher.LoaderPid);
                while(paths.Count==0 && DateTime.Now<deadline){Thread.Sleep(300);paths=FirmwareFlasher.FindPaths(FirmwareFlasher.LoaderVid,FirmwareFlasher.LoaderPid);}
            }
            if(paths.Count==0)throw new IOException("Flashloader did not enumerate.");
            FirmwareFlasher.DumpFlash(start,length,file,dir);
            File.WriteAllText(file+".info.txt","start=0x"+start.ToString("X8")+" length=0x"+length.ToString("X8")+" bytes="+new FileInfo(file).Length);
        }
        static void LocaleProbe(string file) {
            System.Text.StringBuilder sb=new System.Text.StringBuilder();string original=I18n.Code;
            try{foreach(string code in new string[]{"es","en","fr","de","zh"}){I18n.Set(code);sb.AppendLine(code+": ProfileName=["+I18n.ProfileName("Estándar")+"]  T="+"["+I18n.T("Estándar")+"]  SaveApply=["+I18n.T("Guardar y aplicar")+"]");}}
            finally{I18n.Set(original);}
            File.WriteAllText(file,sb.ToString());
        }
        static void Assert(bool value,string name){if(!value)throw new Exception("FAILED: "+name);}
        static void VerifyRumble(string file) {
            var pads=Controller.Find();if(pads.Count!=1)throw new InvalidOperationException("Expected exactly one Stadia controller.");
            using(Controller pad=new Controller(pads[0].Path)) {
                PadStatus before=pad.Read();try {pad.Test(60,60);Thread.Sleep(700);PadStatus after=pad.Read();
                    Assert(after.WriteError==0 && !after.RumbleFailed,"GATT write success");Assert(after.Writes>=before.Writes+2,"pulse and autonomous stop");Assert(after.Stops>=before.Stops+1,"driver watchdog stop");
                    File.WriteAllText(file,"PASS: exact Stadia HID identified; pulse and autonomous driver stop confirmed. Writes="+after.Writes+" stops="+after.Stops+".");
                }finally{pad.Test(0,0);}
            }
        }
        static void VerifyPreview(string file) {
            var pads=Controller.Find();Assert(pads.Count==1,"exactly one Stadia");
            using(Controller pad=new Controller(pads[0].Path)) {
                byte[] configuration=pad.Configuration().ToReport();PadStatus before=pad.Read();
                Assert(before.RawMotorPreview,"updated driver preview capability");
                try {pad.Preview(45,55);Thread.Sleep(700);PadStatus after=pad.Read();
                    Assert(after.WriteError==0&&!after.RumbleFailed,"preview GATT write");
                    Assert(after.Writes>=before.Writes+2&&after.Stops>=before.Stops+1,"preview autonomous stop");
                    Assert(configuration.SequenceEqual(pad.Configuration().ToReport()),"preview does not save configuration");
                    File.WriteAllText(file,"PASS: unsaved motor preview, successful Bluetooth writes, autonomous stop, configuration unchanged.");
                }finally{pad.Preview(0,0);}
            }
        }
        static void TestNewFeatures(string file){
            string originalLanguage=I18n.Code;object savedLanguage=null;using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\StadiaStudio")){if(key!=null)savedLanguage=key.GetValue("Language");}try{I18n.Set("fr");Assert(I18n.T("Guardar y aplicar")=="Enregistrer et appliquer"&&I18n.T("Batería: 58 %")=="Batterie : 58 %","French static and dynamic text");I18n.Save();Assert(I18n.Saved=="fr","language persisted");I18n.Set("en");Assert(I18n.T("Batería baja")=="Low battery","English notification text");Assert(I18n.ProfileName("Estándar")=="Standard","standard profile name translated in English");I18n.Set("de");Assert(I18n.T("Salir")=="Beenden","German tray text");Assert(I18n.ProfileName("Estándar")=="Standard","standard profile name translated in German");}finally{using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\StadiaStudio")){if(savedLanguage==null)key.DeleteValue("Language",false);else key.SetValue("Language",savedLanguage);}I18n.Set(originalLanguage);}
            const string runPath=@"Software\Microsoft\Windows\CurrentVersion\Run",prefsPath=@"Software\StadiaStudio";object originalRun=null,originalNotice=null;
            using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runPath)){if(key!=null)originalRun=key.GetValue("StadiaStudio");}using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(prefsPath)){if(key!=null)originalNotice=key.GetValue("Notifications");}
            try{InstallerActions.SavePreferences(true,false);Assert(InstallerActions.StartWithWindows&&!InstallerActions.Notifications,"startup and notification preferences written");using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runPath)){Assert((string)key.GetValue("StadiaStudio")=="\""+Path.Combine(InstallerActions.InstallDirectory,"StadiaToolBox.exe")+"\" --tray","quoted startup command");}InstallerActions.SavePreferences(false,true);Assert(!InstallerActions.StartWithWindows&&InstallerActions.Notifications,"startup can be disabled");}
            finally{using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(runPath)){if(originalRun==null)key.DeleteValue("StadiaStudio",false);else key.SetValue("StadiaStudio",originalRun);}using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(prefsPath)){if(originalNotice==null)key.DeleteValue("Notifications",false);else key.SetValue("Notifications",originalNotice);}}
            DeviceNotifications alerts=new DeviceNotifications();DateTime time=DateTime.UtcNow;
            Assert(alerts.Observe(false,null,time).Count==0,"no disconnected alert at startup");
            Assert(alerts.Observe(true,50,time.AddSeconds(1)).Count==0,"connection debounce");
            Assert(alerts.Observe(true,50,time.AddSeconds(2)).Count==1,"connected notification");
            Assert(alerts.Observe(true,15,time.AddSeconds(3)).Count==1,"low battery notification");
            Assert(alerts.Observe(true,14,time.AddSeconds(4)).Count==0,"low battery not repeated");
            Assert(alerts.Observe(true,null,time.AddSeconds(5)).Count==0,"unknown battery not full");
            alerts.Observe(true,99,time.AddSeconds(6));Assert(alerts.Observe(true,100,time.AddSeconds(7)).Count==1,"full battery notification");
            Assert(alerts.Observe(true,100,time.AddSeconds(8)).Count==0,"full battery not repeated");
            alerts.Observe(true,99,time.AddSeconds(8));Assert(alerts.Observe(true,100,time.AddSeconds(8)).Count==0,"full battery hysteresis");
            alerts.Observe(false,null,time.AddSeconds(9));Assert(alerts.Observe(false,null,time.AddSeconds(10)).Count==1,"disconnected notification");
            Profile p=new Profile();p.EnsureActions();p.Map[0]=0;p.Actions[0]=14;p.Keys[0]=121;p.Modifiers[0]=3;Assert(Profile.FromJson(p.ToJson()).Actions[0]==14,"tap shortcut JSON");
            var emitted=new System.Collections.Generic.List<string>();using(DesktopActions engine=new DesktopActions()){engine.Send=(k,up)=>emitted.Add(k+":"+up);PadStatus s=new PadStatus{HasInput=true};s.Raw[1]=8;engine.Update(s,p);s.Raw[3]=64;engine.Update(s,p);Assert(emitted.Count==6&&emitted.Last()=="17:True","tap keys released immediately");engine.Update(s,p);Assert(emitted.Count==6,"tap not repeated while held");s.Raw[3]=0;engine.Update(s,p);s.Raw[3]=64;engine.Update(s,p);Assert(emitted.Count==12,"second press repeats shortcut");}
            string preview=file+".png";using(var sheet=new System.Drawing.Bitmap(480,144))using(var g=System.Drawing.Graphics.FromImage(sheet)){g.Clear(System.Drawing.Color.FromArgb(26,34,37));g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;int[] values={0,9,15,58,99,100};for(int i=0;i<values.Length;i++)using(var icon=BatteryTray.DrawBadge(values[i])){Assert(icon.Width==16&&icon.Height==16,"native tray icon size");g.DrawImage(icon,new System.Drawing.Rectangle(i*80,0,64,64));g.DrawImageUnscaled(icon,i*80+24,90);}sheet.Save(preview,System.Drawing.Imaging.ImageFormat.Png);}
            File.WriteAllText(file,"PASS: connection debounce; one low-battery alert; unknown battery handling; full-battery crossing; disconnect; tap shortcut serialization and edge behavior; native-size badge preview. No global keys or notifications sent.");
        }
        static void SelfTest(string file) {
            Assert(Profile.AxisValue(128,0,200,false)==0,"neutral at high sensitivity");
            Assert(Profile.AxisValue(136,10,200,false)==0,"deadzone before sensitivity");
            Assert(Profile.AxisValue(136,0,100,false)>0,"zero deadzone preserves small travel");
            Assert(Profile.AxisValue(150,0,200,false)>Profile.AxisValue(150,0,100,false),"sensitivity affects partial travel");
            Assert(Profile.AxisValue(150,0,50,false)<Profile.AxisValue(150,0,100,false),"lower sensitivity reduces travel");
            Assert(Profile.AxisValue(255,0,200,false)==1&&Profile.AxisValue(0,0,100,false)==-1,"axis endpoints and saturation");
            Assert(Profile.AxisValue(150,0,100,true)==-Profile.AxisValue(150,0,100,false),"preview inversion");
            Profile p=new Profile();Assert(p.ToReport().Length==64,"report size");Assert(Profile.FromReport(p.ToReport()).ToJson()==p.ToJson(),"report roundtrip");
            UpdateChecker.Verify();Assert(MainWindow.MotorOutputPercent(127,0)==0&&MainWindow.MotorOutputPercent(127,100)==50&&MainWindow.MotorOutputPercent(127,200)==100&&MainWindow.MotorOutputPercent(255,200)==100,"test gain matches bounded motor output");
            Assert(MainWindow.TestPower(255,100)==255&&MainWindow.TestPower(255,0)==0&&MainWindow.TestPower(255,50)==127,"full-range motor preview");
            Profile amplified=new Profile{StrongScale=200,WeakScale=150};Assert(Profile.FromReport(amplified.ToReport()).StrongScale==200&&Profile.FromJson(amplified.ToJson()).WeakScale==150,"amplified profiles roundtrip");
            p.Name="Perfil ñ";p.Flags=63;p.Map[0]=2;p.LeftDeadzone=23;p.StrongScale=38;Assert(Profile.FromJson(p.ToJson()).ToJson()==p.ToJson(),"JSON roundtrip");
            byte[] corrupt=p.ToReport();corrupt[4]^=1;bool rejected=false;try{Profile.FromReport(corrupt);}catch(InvalidDataException){rejected=true;}Assert(rejected,"checksum rejection");
            p.Map[0]=200;rejected=false;try{p.ToReport();}catch(InvalidDataException){rejected=true;}Assert(rejected,"invalid mapping rejection");
            rejected=false;try{Profile.FromJson("{\"Version\":1,\"Name\":\"Bad\",\"LeftSensitivity\":100,\"RightSensitivity\":100,\"StrongScale\":100,\"WeakScale\":100,\"TriggerThreshold\":50,\"Map\":[1]}");}catch(InvalidDataException){rejected=true;}Assert(rejected,"truncated mapping rejection");
            Profile action=new Profile();action.EnsureActions();action.Map[0]=0;action.Map[1]=0;action.Actions[0]=action.Actions[1]=13;action.Keys[0]=65;action.Keys[1]=66;action.Modifiers[0]=action.Modifiers[1]=1;
            Assert(Profile.FromJson(action.ToJson()).Actions[0]==13,"shortcut JSON roundtrip");
            var emitted=new System.Collections.Generic.List<string>();using(DesktopActions engine=new DesktopActions()) {
                engine.Send=(k,up)=>emitted.Add(k+":"+up);PadStatus state=new PadStatus{HasInput=true};state.Raw[1]=8;engine.Update(state,action);
                state.Raw[3]=64;engine.Update(state,action);engine.Update(state,action);Assert(emitted.Count==2,"one press without repeats");
                state.Raw[3]=96;engine.Update(state,action);Assert(emitted.Count==3,"shared modifier not pressed twice");
                state.Raw[3]=32;engine.Update(state,action);Assert(emitted.Count==4&&emitted[3]=="65:True","first key released while modifier held");
                engine.Update(null,action);Assert(emitted.Contains("17:True")&&emitted.Contains("66:True"),"all held keys released on disconnect");
            }
            FirmwareFlasher.SelfTest();
            File.WriteAllText(file,"PASS: configuration and JSON roundtrips, checksum and profile validation, shortcut serialization, rising-edge actions, shared modifiers, key release on disconnect, SDP and flashloader framing, firmware image parsing. No system keys injected during tests.");
        }
    }
}






