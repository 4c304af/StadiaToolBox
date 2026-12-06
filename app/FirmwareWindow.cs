// StadiaToolBox - SPDX-License-Identifier: GPL-3.0
// Copyright (C) 2026 StadiaToolBox contributors
// Portions based on minysito/StadiaLink (GPL-3.0).

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// Guided Bluetooth firmware flashing dialog. Walks the user into the
// controller's SDP bootloader and programs the official Google image.
namespace StadiaStudio {
    public sealed class FirmwareWindow:Window {
        readonly TextBlock deviceInfo=Ui.T("Buscando mando",12,Ui.Muted);
        readonly TextBlock fileInfo=Ui.T("",11,Ui.Muted);
        readonly TextBlock status=Ui.T("Sigue los pasos para instalar el firmware.",12,Ui.Muted);
        readonly TextBlock doneHint=Ui.T("",12,Ui.Lime);
        readonly TextBlock percent=Ui.T("0 %",12,Ui.Lime);
        readonly Border fill=new Border{Height=6,Background=Ui.Lime,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left,Width=0};
        readonly Border track=new Border{Height=6,Background=Ui.Inset,BorderBrush=Ui.Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(3)};
        readonly DispatcherTimer deviceTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        Button start,retry;
        bool busy,writing,closed;
        int percentValue;
        byte[] customFirmware;string customName;

        public FirmwareWindow() {
            Title=I18n.T("Instalar firmware Bluetooth");Width=560;Height=620;MinWidth=480;MinHeight=520;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=Ui.Background;Foreground=Ui.Text;
            FontFamily=new FontFamily("Segoe UI");
            Ui.Styles(Resources);
            StackPanel body=new StackPanel();
            StackPanel head=new StackPanel();
            head.Children.Add(Ui.T("FIRMWARE",10,Ui.Lime,true));head.Children.Add(Ui.Gap(10));
            head.Children.Add(Ui.T("Instalar firmware Bluetooth",23,null,true));head.Children.Add(Ui.Gap(7));
            head.Children.Add(Ui.T("No desenchufes el mando durante el proceso.",12,Ui.Muted));head.Children.Add(Ui.Gap(20));
            body.Children.Add(Ui.Card(head));body.Children.Add(Ui.Gap(16));

            StackPanel steps=new StackPanel();
            steps.Children.Add(Ui.T("1. Desenchufa el mando.",13,Ui.Text,true));steps.Children.Add(Ui.Gap(12));
            steps.Children.Add(Ui.T("2. Mantén pulsado el botón Menú mientras conectas el USB.",13,Ui.Text,true));steps.Children.Add(Ui.Gap(8));
            steps.Children.Add(Ui.T("La luz de estado debe permanecer apagada. Si se enciende, desenchufa y repite.",11,Ui.Muted));steps.Children.Add(Ui.Gap(12));
            steps.Children.Add(Ui.T("3. Pulsa a la vez Menú + Asistente + A + Y.",13,Ui.Text,true));steps.Children.Add(Ui.Gap(8));
            steps.Children.Add(Ui.T("No habrá ninguna reacción visible.",11,Ui.Muted));
            body.Children.Add(Ui.Card(steps));body.Children.Add(Ui.Gap(16));

            StackPanel state=new StackPanel();
            state.Children.Add(deviceInfo);state.Children.Add(Ui.Gap(8));
            state.Children.Add(Ui.T("Esta operación puede dejar el mando inutilizable si se interrumpe.",11,Ui.Coral));
            fileInfo.Visibility=Visibility.Collapsed;state.Children.Add(fileInfo);
            body.Children.Add(Ui.Card(state));body.Children.Add(Ui.Gap(16));

            StackPanel progress=new StackPanel();
            progress.Children.Add(status);progress.Children.Add(Ui.Gap(14));
            Grid bar=new Grid();bar.Children.Add(track);bar.Children.Add(fill);
            bar.SizeChanged+=(s,e)=>{fill.Width=track.ActualWidth*percentValue/100.0;};progress.Children.Add(bar);
            progress.Children.Add(Ui.Gap(10));progress.Children.Add(percent);
            progress.Children.Add(Ui.Gap(10));doneHint.Visibility=Visibility.Collapsed;progress.Children.Add(doneHint);
            body.Children.Add(Ui.Card(progress));body.Children.Add(Ui.Gap(20));

            WrapPanel buttons=new WrapPanel();
            start=Ui.Button("Iniciar instalación",()=>Start(),true);start.MinHeight=36;start.Margin=new Thickness(0,0,10,10);buttons.Children.Add(start);
            retry=Ui.Button("Reintentar",()=>Start());retry.MinHeight=36;retry.Margin=new Thickness(0,0,10,10);retry.Visibility=Visibility.Collapsed;buttons.Children.Add(retry);
            Button local=Ui.Button("Seleccionar firmware local…",()=>PickLocal());local.MinHeight=36;local.Margin=new Thickness(0,0,10,10);buttons.Children.Add(local);
            Button folder=Ui.Button("Abrir carpeta de firmware",()=>{try{Directory.CreateDirectory(FirmwareFiles.Folder);Process.Start(FirmwareFiles.Folder);}catch(Exception e){I18n.SetText(status,I18n.Error(e));}});folder.MinHeight=36;folder.Margin=new Thickness(0,0,10,10);buttons.Children.Add(folder);
            Button close=Ui.Button("Cerrar",Close);close.MinHeight=36;close.Margin=new Thickness(0,0,0,10);buttons.Children.Add(close);
            body.Children.Add(buttons);

            ScrollViewer scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(24,20,24,18)};
            Content=scroll;I18n.TranslateTree(scroll);
            deviceTimer.Tick+=(s,e)=>UpdateDevice();
            deviceTimer.Start();UpdateDevice();
        }
        void UpdateDevice() {
            if(busy)return;
            string text;
            if(FirmwareFlasher.Present(FirmwareFlasher.LoaderVid,FirmwareFlasher.LoaderPid))text=I18n.T("Modo de actualización");
            else if(FirmwareFlasher.Present(FirmwareFlasher.SdpVid,FirmwareFlasher.SdpPid))text=I18n.T("Modo de carga");
            else {
                string serial=FirmwareFlasher.ReadSerial();int? build=FirmwareFlasher.ReadBuild();
                if(serial==null&&build==null)text=I18n.T("Buscando mando");
                else {
                    string detail=build.HasValue?(build.Value<320480?"Wi-Fi":"Bluetooth")+" · build "+build.Value:I18n.T("Conectado por USB");
                    text=I18n.T("Mando detectado · ")+detail;
                }
            }
            I18n.SetText(deviceInfo,text);
        }
        void SetPercent(int value) {
            percentValue=Math.Max(0,Math.Min(100,value));fill.Width=track.ActualWidth*percentValue/100.0;
            I18n.SetText(percent,percentValue+" %");
        }
        void Report(string text,int value) {
            Dispatcher.BeginInvoke(new Action(()=>{I18n.SetText(status,text);if(value>=0)SetPercent(value);}));
        }
        void PickLocal() {
            Microsoft.Win32.OpenFileDialog dialog=new Microsoft.Win32.OpenFileDialog{Filter=I18n.T("Firmware Stadia (*.bin)")+"|*.bin"};
            if(dialog.ShowDialog()!=true)return;
            try {
                byte[] data=File.ReadAllBytes(dialog.FileName);FirmwareImage.Parse(data);
                customFirmware=data;customName=Path.GetFileName(dialog.FileName);
                I18n.SetText(fileInfo,I18n.T("Firmware local: ")+customName);fileInfo.Visibility=Visibility.Visible;
                I18n.SetText(status,I18n.T("Sigue los pasos para instalar el firmware."));
            }catch(Exception ex){customFirmware=null;I18n.SetText(status,I18n.Error(ex));}
        }
        async void Start() {
            if(busy)return;
            if(customFirmware==null) {
                int? build=FirmwareFlasher.ReadBuild();
                if(build.HasValue&&build.Value>=320480&&
                    MessageBox.Show(this,I18n.T("¿Reinstalar el firmware Bluetooth? El mando ya lo tiene instalado."),I18n.T("Instalar firmware Bluetooth"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            }
            busy=true;start.IsEnabled=false;retry.Visibility=Visibility.Collapsed;deviceTimer.Stop();doneHint.Visibility=Visibility.Collapsed;
            try {
                Report("Descargando el firmware…",2);
                byte[] firmware=customFirmware;
                if(firmware==null) {
                    string serial=FirmwareFlasher.ReadSerial();
                    FirmwareChoice choice=FirmwareFlasher.ChooseFirmware(serial);
                    string path=await Task.Run(()=>FirmwareFiles.Ensure(choice.File,Report));
                    firmware=await Task.Run(()=>File.ReadAllBytes(path));
                }
                Report("Verificando el archivo…",10);
                await Task.Run(()=>FirmwareImage.Parse(firmware));
                Report("Esperando el modo de carga (SDP)…",12);
                await WaitFor(FirmwareFlasher.SdpVid,FirmwareFlasher.SdpPid,180,"No se encontró el mando en modo de carga.");
                Report("Modo de carga detectado. Enviando el cargador…",15);
                string loaderPath=await Task.Run(()=>FirmwareFiles.Ensure("restricted_ivt_flashloader.bin",null));
                byte[] loader=await Task.Run(()=>File.ReadAllBytes(loaderPath));
                writing=true;
                try {await Task.Run(()=>FirmwareFlasher.UploadFlashloader(loader,Report));}finally{writing=false;}
                Report("Esperando el programador…",35);
                await WaitFor(FirmwareFlasher.LoaderVid,FirmwareFlasher.LoaderPid,30,"No se encontró el programador.");
                Report("Instalación en curso…",40);
                string vendorPath=await Task.Run(()=>FirmwareFiles.Ensure("flashloader_fcb_get_vendor_id.bin",null));
                string winbondPath=await Task.Run(()=>FirmwareFiles.Ensure("flashloader_fcb_w25q128jw.bin",null));
                writing=true;
                try {await Task.Run(()=>FirmwareFlasher.Flash(firmware,loaderPath,vendorPath,winbondPath,Report));}finally{writing=false;}
                Report("Instalación completada.",100);
                I18n.SetText(doneHint,I18n.T("Empareja el mando: mantén pulsado Y y el botón Stadia 2 segundos (luz naranja) y añádelo en los ajustes Bluetooth de Windows."));
                doneHint.Visibility=Visibility.Visible;
            }catch(OperationCanceledException){Report("Instalación en curso…",-1);}
            catch(Exception ex){string log="";try{log=Entry.Log(ex);}catch{}Report(I18n.Error(ex),-1);retry.Visibility=Visibility.Visible;
                MessageBox.Show(this,I18n.Error(ex)+(String.IsNullOrEmpty(log)?"":Environment.NewLine+I18n.T("Registro: ")+log),I18n.T("Instalar firmware Bluetooth"),MessageBoxButton.OK,MessageBoxImage.Warning);}
            finally {busy=false;start.IsEnabled=true;if(!closed)deviceTimer.Start();UpdateDevice();}
        }
        async Task WaitFor(ushort vendor,ushort product,int seconds,string error) {
            DateTime until=DateTime.UtcNow.AddSeconds(seconds);
            while(!FirmwareFlasher.Present(vendor,product)) {
                if(closed)throw new OperationCanceledException();
                if(DateTime.UtcNow>until)throw new FileNotFoundException(error);
                await Task.Delay(500);
            }
        }
        protected override void OnClosing(CancelEventArgs e) {
            if(writing){e.Cancel=true;I18n.SetText(status,I18n.T("Instalación en curso…"));return;}
            closed=true;deviceTimer.Stop();base.OnClosing(e);
        }
    }
}
