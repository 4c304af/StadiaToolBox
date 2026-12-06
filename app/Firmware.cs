// StadiaToolBox - SPDX-License-Identifier: GPL-3.0
// Copyright (C) 2026 StadiaToolBox contributors
// Portions based on minysito/StadiaLink (GPL-3.0).

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// Bluetooth firmware flashing for the Stadia controller.
// Protocol follows GaryOderNichts/StadiaController (MIT) and the official
// stadia.google.com updater: SDP (NXP ROM) loads the flashloader, then the
// blhost-style flashloader programs the external QSPI flash.
namespace StadiaStudio {
    public sealed class FirmwareChoice {public string File,DeviceType;}

    // Raw HID reports for the SDP (1FC9:0135) and flashloader (15A2:0073) devices.
    sealed class RawHid:IDisposable {
        readonly SafeFileHandle handle;
        readonly BlockingCollection<byte[]> reports=new BlockingCollection<byte[]>();
        readonly Thread reader;
        readonly int inputLength,outputLength;
        volatile bool stopped;
        [StructLayout(LayoutKind.Sequential)] struct Caps {
            public ushort Usage,UsagePage,InputReportByteLength,OutputReportByteLength,FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes,NumberInputButtonCaps,NumberInputValueCaps,NumberInputDataIndices,
                NumberOutputButtonCaps,NumberOutputValueCaps,NumberOutputDataIndices,
                NumberFeatureButtonCaps,NumberFeatureValueCaps,NumberFeatureDataIndices;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.U1)] static extern bool WriteFile(SafeFileHandle handle,byte[] buffer,uint size,out uint written,IntPtr overlapped);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.U1)] static extern bool ReadFile(SafeFileHandle handle,byte[] buffer,uint size,out uint read,IntPtr overlapped);
        [DllImport("hid.dll")][return:MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle handle,out IntPtr data);
        [DllImport("hid.dll")][return:MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,ref Caps caps);
        public RawHid(string path) {
            handle=CreateFileW(path,0xC0000000u,3,IntPtr.Zero,3,0,IntPtr.Zero);
            if(handle.IsInvalid)throw new IOException("No se pudo abrir el mando. Desenchúfalo, vuelve a conectarlo e inténtalo de nuevo.",new Win32Exception(Marshal.GetLastWin32Error()));
            IntPtr preparsed;Caps caps=new Caps();
            if(!HidD_GetPreparsedData(handle,out preparsed))throw new IOException("No se pudo abrir el mando. Desenchúfalo, vuelve a conectarlo e inténtalo de nuevo.",new Win32Exception(Marshal.GetLastWin32Error()));
            try {if(HidP_GetCaps(preparsed,ref caps)!=0x00110000)throw new IOException("No se pudo abrir el mando. Desenchúfalo, vuelve a conectarlo e inténtalo de nuevo.");}
            finally {HidD_FreePreparsedData(preparsed);}
            inputLength=caps.InputReportByteLength;outputLength=caps.OutputReportByteLength;
            if(inputLength<8)throw new IOException("La comunicación con el mando se interrumpió.");
            reader=new Thread(ReadLoop);reader.IsBackground=true;reader.Start();
        }
        public int InputLength{get{return inputLength;}}
        public int OutputLength{get{return outputLength;}}
        void ReadLoop() {
            byte[] buffer=new byte[inputLength];
            while(!stopped) {
                uint read=0;bool ok;
                try {ok=ReadFile(handle,buffer,(uint)buffer.Length,out read,IntPtr.Zero);}catch{ok=false;}
                if(!ok||read==0) {
                    if(stopped)break;
                    Thread.Sleep(20);
                    continue;
                }
                byte[] copy=new byte[inputLength];Buffer.BlockCopy(buffer,0,copy,0,inputLength);
                try {reports.Add(copy);}catch{break;}
            }
            try {reports.CompleteAdding();}catch{}
        }
        public void WriteReport(byte[] report) {
            if(report.Length>outputLength)throw new IOException("La comunicación con el mando se interrumpió.");
            byte[] buffer=new byte[outputLength];Buffer.BlockCopy(report,0,buffer,0,report.Length);
            uint written;if(!WriteFile(handle,buffer,(uint)buffer.Length,out written,IntPtr.Zero))throw new IOException("La comunicación con el mando se interrumpió.");
        }
        public byte[] ReadReport(int timeoutMs) {
            byte[] report;
            if(!reports.TryTake(out report,timeoutMs)) {
                if(stopped)throw new IOException("La comunicación con el mando se interrumpió.");
                throw new TimeoutException("El mando no respondió a tiempo.");
            }
            return report;
        }
        public void Dispose(){stopped=true;try{reports.CompleteAdding();}catch{}handle.Dispose();}
    }

    // NXP serial download protocol (ROM bootloader).
    sealed class SdpClient {
        public const ushort CommandWriteFile=0x0404,CommandJumpAddress=0x0B0B;
        readonly RawHid hid;
        public SdpClient(RawHid device){hid=device;}
        internal static byte[] BuildCommand(ushort type,uint address,byte format,uint count) {
            byte[] r=new byte[17];r[0]=1;r[1]=(byte)(type>>8);r[2]=(byte)type;
            r[3]=(byte)(address>>24);r[4]=(byte)(address>>16);r[5]=(byte)(address>>8);r[6]=(byte)address;
            r[7]=format;
            for(int i=0;i<2;i++){int o=8+i*4;r[o]=(byte)(count>>24);r[o+1]=(byte)(count>>16);r[o+2]=(byte)(count>>8);r[o+3]=(byte)count;}
            r[16]=0;return r;
        }
        public uint WriteFile(uint address,byte[] data) {
            hid.WriteReport(BuildCommand(CommandWriteFile,address,0,(uint)data.Length));
            int chunk=Math.Min(1024,hid.OutputLength-1);
            for(int sent=0;sent<data.Length;) {
                int take=Math.Min(chunk,data.Length-sent);byte[] r=new byte[1+take];r[0]=2;
                Buffer.BlockCopy(data,sent,r,1,take);hid.WriteReport(r);sent+=take;
                Thread.Sleep(2);
            }
            for(int attempt=0;attempt<40;attempt++) {
                byte[] report;
                try {report=hid.ReadReport(1500);}catch(TimeoutException){continue;}
                if(report[0]==3)continue; // HAB log
                if(report[0]==4)return (uint)((report[1]<<24)|(report[2]<<16)|(report[3]<<8)|report[4]);
            }
            throw new TimeoutException("El mando no respondió a tiempo.");
        }
        public void JumpAddress(uint address){hid.WriteReport(BuildCommand(CommandJumpAddress,address,0,0));}
    }

    // NXP blhost-style flashloader protocol.
    sealed class FlashloaderClient {
        public const byte CommandFlashEraseRegion=0x02,CommandReadMemory=0x03,CommandWriteMemory=0x04,
            CommandFillMemory=0x05,CommandReset=0x0b,CommandConfigureMemory=0x11;
        public const byte ResponseGeneric=0xa0,ResponseReadMemory=0xa3;
        readonly RawHid hid;
        public FlashloaderClient(RawHid device){hid=device;}
        internal static byte[] BuildFrame(byte reportId,byte[] data) {
            byte[] r=new byte[4+data.Length];r[0]=reportId;r[1]=0;r[2]=(byte)data.Length;r[3]=(byte)(data.Length>>8);
            Buffer.BlockCopy(data,0,r,4,data.Length);return r;
        }
        internal static byte[] BuildCommand(byte tag,byte flags,uint[] parameters) {
            byte[] cmd=new byte[4+parameters.Length*4];cmd[0]=tag;cmd[1]=flags;cmd[2]=0;cmd[3]=(byte)parameters.Length;
            for(int i=0;i<parameters.Length;i++){uint p=parameters[i];cmd[4+i*4]=(byte)p;cmd[5+i*4]=(byte)(p>>8);cmd[6+i*4]=(byte)(p>>16);cmd[7+i*4]=(byte)(p>>24);}
            return cmd;
        }
        // Returns true while more packets follow; throws when the device reports a failed command.
        internal static bool HandleResponse(byte[] resp) {
            byte tag=resp.Length>0?resp[0]:(byte)0,flags=resp.Length>1?resp[1]:(byte)0;
            int count=resp.Length>3?resp[3]:0;int available=(resp.Length-4)/4;
            if(count>available)count=available;
            uint[] parameters=new uint[count];
            for(int i=0;i<count;i++)parameters[i]=(uint)(resp[4+i*4]|(resp[5+i*4]<<8)|(resp[6+i*4]<<16)|(resp[7+i*4]<<24));
            if(tag==ResponseGeneric&&parameters.Length>0&&parameters[0]!=0)throw new IOException("El mando rechazó la operación.");
            if(tag==ResponseReadMemory&&parameters.Length>0&&parameters[0]!=0)throw new IOException("El mando rechazó la operación.");
            return (flags&1)!=0;
        }
        byte[] ReceiveResponse() {
            List<byte> data=new List<byte>();
            while(true) {
                byte[] report=hid.ReadReport(5000);int size=report[2]|(report[3]<<8);
                if(size>report.Length-4)size=report.Length-4;
                byte[] payload=new byte[size];Buffer.BlockCopy(report,4,payload,0,size);
                if(report[0]==3){if(!HandleResponse(payload))return data.ToArray();}
                else if(report[0]==4)data.AddRange(payload);
            }
        }
        void SendCommand(byte tag,byte flags,params uint[] parameters){hid.WriteReport(BuildFrame(1,BuildCommand(tag,flags,parameters)));}
        public void FlashEraseRegion(uint address,uint size) {
            while(size>0){uint erase=Math.Min(size,0x4000u);SendCommand(CommandFlashEraseRegion,0,address,erase,0);ReceiveResponse();address+=erase;size-=erase;}
        }
        public byte[] ReadMemory(uint address,uint size){SendCommand(CommandReadMemory,0,address,size,0);return ReceiveResponse();}
        public void WriteMemory(uint address,byte[] data) {
            SendCommand(CommandWriteMemory,1,address,(uint)data.Length,0);ReceiveResponse();
            int chunk=Math.Min(512,hid.OutputLength-4);
            for(int sent=0;sent<data.Length;) {
                int take=Math.Min(chunk,data.Length-sent);byte[] part=new byte[take];Buffer.BlockCopy(data,sent,part,0,take);
                hid.WriteReport(BuildFrame(2,part));sent+=take;
            }
            ReceiveResponse();
        }
        public void FillMemory(uint address,uint size,uint pattern){SendCommand(CommandFillMemory,0,address,size,pattern);ReceiveResponse();}
        public void Set32(uint address,uint value){FillMemory(address,4,value);}
        public uint Read32(uint address){byte[] b=ReadMemory(address,4);if(b.Length<4)throw new IOException("La comunicación con el mando se interrumpió.");return (uint)(b[0]|(b[1]<<8)|(b[2]<<16)|(b[3]<<24));}
        public void ConfigureMemory(uint type,uint address){SendCommand(CommandConfigureMemory,0,type,address);ReceiveResponse();}
        public void Reset(){SendCommand(CommandReset,0);ReceiveResponse();}
    }

    // Parses the signed firmware image like stadiatool's FirmwareBuildInfo.
    public sealed class FirmwareImage {
        public const uint IvTAddress=0x60001000;
        public bool Bootable;public uint ResetHandler;public string PartitionName;public uint PartitionOffset;public int Slot;
        byte[] raw;
        public byte[] IvT(){
            if(!Bootable)return null;byte[] b=new byte[0x1000];Buffer.BlockCopy(raw,0,b,0,Math.Min(b.Length,raw.Length));return b;
        }
        public static FirmwareImage Parse(byte[] data) {
            if(data==null||data.Length<0x500)throw new InvalidDataException("Firmware no válido: la imagen no es de un Stadia Controller.");
            FirmwareImage image=new FirmwareImage();image.raw=data;
            image.Bootable=Read32(data,0,true)==0xd1002041;
            int buildInfoOffset=0x400+(image.Bootable?0x1000:0);
            if(buildInfoOffset+0x100>data.Length)throw new InvalidDataException("Firmware no válido: la imagen no es de un Stadia Controller.");
            uint header=Read32(data,buildInfoOffset,false),size=Read32(data,buildInfoOffset+8,false),footer=Read32(data,buildInfoOffset+0xFC,false);
            if(header!=0x747315A2||size!=0x100||footer!=0x4786CD88)throw new InvalidDataException("Firmware no válido: la imagen no es de un Stadia Controller.");
            int resetOffset=4+(image.Bootable?0x1000:0);
            image.ResetHandler=Read32(data,resetOffset,false);
            uint rh=image.ResetHandler;
            if(rh>=0x60040000&&rh<=0x60800000){image.PartitionName="Application A";image.PartitionOffset=0x60040000;image.Slot=1;}
            else if(rh>=0x60840000&&rh<=0x61000000){image.PartitionName="Application B";image.PartitionOffset=0x60840000;image.Slot=2;}
            else if(rh>=0x60800000&&rh<=0x60802000){image.PartitionName="Bootloader A";image.PartitionOffset=0x60800000;image.Slot=3;}
            else if(rh>=0x60820000&&rh<=0x60822000){image.PartitionName="Bootloader B";image.PartitionOffset=0x60820000;image.Slot=4;}
            else throw new InvalidDataException("Firmware no válido: no se pudo determinar la partición.");
            return image;
        }
        internal static uint Read32(byte[] data,int offset,bool bigEndian) {
            if(offset+4>data.Length)throw new InvalidDataException("Firmware no válido: la imagen no es de un Stadia Controller.");
            return bigEndian?(uint)((data[offset]<<24)|(data[offset+1]<<16)|(data[offset+2]<<8)|data[offset+3])
                :(uint)(data[offset]|(data[offset+1]<<8)|(data[offset+2]<<16)|(data[offset+3]<<24));
        }
    }

    // Downloads and verifies the Google firmware files (cached per user).
    public static class FirmwareFiles {
        public static string Folder{get{return Path.Combine(ProfileLibrary.DirectoryPath,"firmware");}}
        static readonly Dictionary<string,string> hashes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"bruce_pvt_a_prod_signed.bin","466ddd2dbcd8d1a66e2826f25849a6e5e45d9bb7e696e3fe0d500af56a5507a3"},
            {"bruce_dvt_a_stage_signed.bin","e0bbada02813b3bae8657261502bf36c6f93d1f46da3005b2bfae27a794bcaf0"},
            {"bruce_dvt_a_dev_signed.bin","2ba45219a35403c43a1a65130b278823b04f05635efe1c4a5a6989a0c78b7245"},
            {"restricted_ivt_flashloader.bin","c39ea8962cc3094a9167ba80634f1ea0652b747b4572d1de2802d9f2f4e144c5"},
            {"flashloader_fcb_get_vendor_id.bin","9fb11e0bf9816b502d9abf42a4895aeaad6ff516ac09beeea2bf0b3c756349d0"},
            {"flashloader_fcb_w25q128jw.bin","c33b647b308ff189ab3c4daab1af0651247dbe0e7834185717f988aa3b9719fd"},
        };
        static readonly string[] mirrors={
            "https://raw.githubusercontent.com/ChristopherKlay/stadiacontroller/main/data/",
            "https://raw.githubusercontent.com/merlinschumacher/Stadia-Controller-Bluetooth-Firmware-Bin/main/",
            "https://stadia.google.com/controller/data/",
        };
        public static string Ensure(string name,Action<string,int> progress) {
            string expected;if(!hashes.TryGetValue(name,out expected))throw new FileNotFoundException("La descarga del firmware falló.",name);
            string path=Path.Combine(Folder,name);
            if(Verify(path,expected))return path;
            string bundled=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"firmware",name);
            if(Verify(bundled,expected))return bundled;
            Directory.CreateDirectory(Folder);
            string detail=name;
            foreach(string mirror in mirrors) {
                try {
                    using(WebClient web=new WebClient()) {
                        using(ManualResetEvent done=new ManualResetEvent(false)) {
                            Exception error=null;
                            if(progress!=null)web.DownloadProgressChanged+=(s,e)=>progress("Descargando el firmware…",Math.Max(0,Math.Min(100,e.ProgressPercentage)));
                            web.DownloadFileCompleted+=(s,e)=>{error=e.Error;done.Set();};
                            web.DownloadFileAsync(new Uri(mirror+name),path);
                            done.WaitOne();
                            if(error!=null)throw error;
                        }
                    }
                }catch(Exception e){detail=e.Message;continue;}
                if(Verify(path,expected))return path;
            }
            try {if(File.Exists(path))File.Delete(path);}catch{}
            throw new FileNotFoundException("La descarga del firmware falló.",detail);
        }
        public static bool Verify(string path,string expected) {
            try {
                if(!File.Exists(path)||new FileInfo(path).Length==0)return false;
                using(FileStream f=File.OpenRead(path))using(SHA256 sha=SHA256.Create()) {
                    string actual=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
                    return actual.Equals(expected,StringComparison.OrdinalIgnoreCase);
                }
            }catch{return false;}
        }
    }

    public static class FirmwareFlasher {
        public const ushort SdpVid=0x1FC9,SdpPid=0x0135,LoaderVid=0x15A2,LoaderPid=0x0073,OemVid=0x18D1,OemPid=0x9400;
        const uint McuRegister=0x400D8260,FlexSpiBase=0x402A8000,FlexSpiData=0x402A8100;
        [StructLayout(LayoutKind.Sequential)] struct Attributes {public int Size;public ushort Vendor,Product,Version;}
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")][return:MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetAttributes(SafeFileHandle h,ref Attributes a);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint size,ref Guid guid,string id,uint flags);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid guid,string id,char[] data,uint size,uint flags);
        [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevsW(ref Guid classGuid,string enumerator,IntPtr hwnd,uint flags);
        [DllImport("setupapi.dll",CharSet=CharSet.Unicode)][return:MarshalAs(UnmanagedType.U1)] static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint index,ref DeviceInfoData data);
        [DllImport("setupapi.dll",CharSet=CharSet.Unicode)][return:MarshalAs(UnmanagedType.U1)] static extern bool SetupDiGetDeviceInstanceIdW(IntPtr set,ref DeviceInfoData data,StringBuilder id,int size,out int needed);
        [DllImport("setupapi.dll")][return:MarshalAs(UnmanagedType.U1)] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("StadiaDevice.dll",CallingConvention=CallingConvention.Winapi)] static extern int StadiaGetFirmwareVersion(out int version);
        [StructLayout(LayoutKind.Sequential)] struct DeviceInfoData {public uint Size;public Guid ClassGuid;public uint DevInst;public IntPtr Reserved;}
        public static List<string> FindPaths(ushort vendor,ushort product) {
            Guid guid;HidD_GetHidGuid(out guid);uint size;
            List<string> found=new List<string>();
            if(CM_Get_Device_Interface_List_SizeW(out size,ref guid,null,0)!=0||size<2||size>1048576)return found;
            char[] chars=new char[size];if(CM_Get_Device_Interface_ListW(ref guid,null,chars,size,0)!=0)return found;
            string needle=String.Format(CultureInfo.InvariantCulture,"vid_{0:x4}&pid_{1:x4}",vendor,product);
            foreach(string path in new string(chars).Split(new char[]{'\0'},StringSplitOptions.RemoveEmptyEntries)) {
                if(path.IndexOf(needle,StringComparison.OrdinalIgnoreCase)<0)continue;
                using(SafeFileHandle h=CreateFileW(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) {
                    if(h.IsInvalid)continue;Attributes a=new Attributes();a.Size=Marshal.SizeOf(typeof(Attributes));
                    if(HidD_GetAttributes(h,ref a)&&a.Vendor==vendor&&a.Product==product)found.Add(path);
                }
            }
            return found;
        }
        public static bool Present(ushort vendor,ushort product){return FindPaths(vendor,product).Count>0;}
        public static string ReadSerial() {
            Guid guid=new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED"); // GUID_DEVINTERFACE_USB_DEVICE
            IntPtr set=SetupDiGetClassDevsW(ref guid,null,IntPtr.Zero,0x12);
            if(set==new IntPtr(-1))return null;
            try {
                for(uint i=0;;i++) {
                    DeviceInfoData data=new DeviceInfoData();data.Size=(uint)Marshal.SizeOf(typeof(DeviceInfoData));
                    if(!SetupDiEnumDeviceInfo(set,i,ref data))break;
                    StringBuilder id=new StringBuilder(512);int needed;
                    if(!SetupDiGetDeviceInstanceIdW(set,ref data,id,id.Capacity,out needed))continue;
                    string[] parts=id.ToString().Split('\\');
                    if(parts.Length<3||parts[0].IndexOf("USB",StringComparison.OrdinalIgnoreCase)<0)continue;
                    if(parts[1].IndexOf("VID_18D1",StringComparison.OrdinalIgnoreCase)<0||parts[1].IndexOf("PID_9400",StringComparison.OrdinalIgnoreCase)<0)continue;
                    return parts[2];
                }
            }finally{SetupDiDestroyDeviceInfoList(set);}
            return null;
        }
        public static int? ReadBuild() {
            try {int version;int hr=StadiaGetFirmwareVersion(out version);return hr>=0&&version>0?(int?)version:null;}catch{return null;}
        }
        public static FirmwareChoice ChooseFirmware(string serial) {
            if(!String.IsNullOrEmpty(serial)&&serial.Length>=2) {
                string prefix=serial.Substring(0,2);
                if(prefix=="91"||prefix=="92"||prefix=="93"||prefix=="94")throw new InvalidOperationException("Este mando no admite la actualización automática del firmware.");
                bool dvt=prefix=="95"||prefix=="96"||prefix=="97";
                if(!dvt&&prefix=="98"&&serial.Length>=4) {
                    uint head;if(uint.TryParse(serial.Substring(0,4),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out head))dvt=head<=0x9809;
                }
                return new FirmwareChoice{DeviceType=dvt?"dvt":"pvt",File=dvt?"bruce_dvt_a_stage_signed.bin":"bruce_pvt_a_prod_signed.bin"};
            }
            return new FirmwareChoice{DeviceType="pvt",File="bruce_pvt_a_prod_signed.bin"};
        }
        public static void UploadFlashloader(byte[] flashloader,Action<string,int> report) {
            List<string> loaders=FindPaths(SdpVid,SdpPid);
            if(loaders.Count==0)throw new FileNotFoundException("No se encontró el mando en modo de carga.");
            using(RawHid hid=new RawHid(loaders[0])) {
                SdpClient sdp=new SdpClient(hid);
                sdp.WriteFile(0x20000000,flashloader);
                sdp.JumpAddress(0x20000400);
            }
            if(report!=null)report("Esperando el programador…",35);
        }
        static uint WriteFlashRegister(FlashloaderClient fl,uint register,uint value,bool mask) {
            if(mask){uint current=fl.Read32(FlexSpiBase+register);value=current|value;if(value==current)return current;}
            fl.Set32(FlexSpiBase+register,value);return value;
        }
        static uint FlashRead32(FlashloaderClient fl,uint offset,ushort size) {
            WriteFlashRegister(fl,0x80,0x80000000,true);
            WriteFlashRegister(fl,0x14,0x1e,true);
            WriteFlashRegister(fl,0xA0,offset,false);
            WriteFlashRegister(fl,0xB8,1,false);
            WriteFlashRegister(fl,0xBC,1,false);
            WriteFlashRegister(fl,0xA4,size,false);
            WriteFlashRegister(fl,0xB0,1,false);
            for(int i=0;i<100;i++){uint value=fl.Read32(FlexSpiData);if(value!=0)return value;Thread.Sleep(20);}
            return 0;
        }
        public static void DumpFlash(uint address,uint length,string file,string firmwareDirectory) {
            List<string> loaders=FindPaths(LoaderVid,LoaderPid);
            if(loaders.Count==0)throw new FileNotFoundException("No se encontró el programador.");
            using(RawHid hid=new RawHid(loaders[0])) {
                FlashloaderClient fl=new FlashloaderClient(hid);
                byte[] vendorFcb=File.ReadAllBytes(Path.Combine(firmwareDirectory,"flashloader_fcb_get_vendor_id.bin"));
                byte[] winbondFcb=File.ReadAllBytes(Path.Combine(firmwareDirectory,"flashloader_fcb_w25q128jw.bin"));
                fl.WriteMemory(0x2000,vendorFcb);fl.ConfigureMemory(9,0x2000);
                uint flashType=FlashRead32(fl,0,2);
                if(flashType==0x17C8)fl.Set32(0x2000,0xC0000206);
                else if(flashType==0x17EF)fl.WriteMemory(0x2000,winbondFcb);
                else throw new InvalidDataException("Memoria flash no compatible.");
                fl.ConfigureMemory(9,0x2000);
                int chunk=Math.Min(0x1000,(int)length);
                List<byte> collected=new List<byte>();
                uint sent=0;
                while(sent<length) {
                    int take=(int)Math.Min((uint)chunk,length-sent);
                    byte[] part=fl.ReadMemory(address+sent,(uint)take);
                    if(part.Length==0)throw new IOException("Lectura vacía en 0x"+ (address+sent).ToString("X8"));
                    collected.AddRange(part);
                    sent+= (uint)part.Length;
                }
                File.WriteAllBytes(file,collected.ToArray());
            }
        }
        public static void Flash(byte[] firmware,string flashloaderFile,string fcbVendorFile,string fcbWinbondFile,Action<string,int> report) {
            Action<string,int> step=report??((t,p)=>{});
            FirmwareImage image=FirmwareImage.Parse(firmware);
            List<string> loaders=FindPaths(LoaderVid,LoaderPid);
            if(loaders.Count==0)throw new FileNotFoundException("No se encontró el programador.");
            step("Detectando el hardware…",42);
            using(RawHid hid=new RawHid(loaders[0])) {
                FlashloaderClient fl=new FlashloaderClient(hid);
                uint mcu=fl.Read32(McuRegister);
                if(mcu!=0x6C0000&&mcu!=0x6C0001)throw new InvalidDataException("MCU no compatible.");
                byte[] vendorFcb=File.ReadAllBytes(fcbVendorFile),winbondFcb=File.ReadAllBytes(fcbWinbondFile);
                fl.WriteMemory(0x2000,vendorFcb);fl.ConfigureMemory(9,0x2000);
                uint flashType=FlashRead32(fl,0,2);
                if(flashType==0x17C8)fl.Set32(0x2000,0xC0000206);
                else if(flashType==0x17EF)fl.WriteMemory(0x2000,winbondFcb);
                else throw new InvalidDataException("Memoria flash no compatible.");
                fl.ConfigureMemory(9,0x2000);
                fl.Set32(0x400F8030,0);fl.Set32(0x400F8034,0);fl.Set32(0x400F8038,0);
                byte[] ivt=image.IvT();
                if(ivt!=null){step("Borrando la memoria flash…",46);fl.FlashEraseRegion(FirmwareImage.IvTAddress,(uint)ivt.Length);fl.WriteMemory(FirmwareImage.IvTAddress,ivt);}
                step("Borrando la memoria flash…",50);
                fl.FlashEraseRegion(image.PartitionOffset,(uint)firmware.Length);
                step("Escribiendo el firmware…",65);
                int chunk=Math.Min(512,hid.OutputLength-4),sent=0;
                while(sent<firmware.Length) {
                    int take=Math.Min(chunk,firmware.Length-sent);byte[] part=new byte[take];Buffer.BlockCopy(firmware,sent,part,0,take);
                    fl.WriteMemory(image.PartitionOffset+(uint)sent,part);sent+=take;
                    step("Escribiendo el firmware…",65+(int)(30L*sent/(long)firmware.Length));
                }
                if(image.Slot==1)fl.Set32(0x400F8038,1);else if(image.Slot==2)fl.Set32(0x400F8038,2);
                step("Reiniciando el mando…",96);
                fl.Reset();
            }
        }
        // Pure protocol checks, no hardware required.
        public static void SelfTest() {
            byte[] command=SdpClient.BuildCommand(SdpClient.CommandWriteFile,0x20000000,0,1050984);
            if(command.Length!=17||command[0]!=1||command[1]!=0x04||command[2]!=0x04)throw new Exception("FAILED: sdp command frame");
            if(command[3]!=0x20)throw new Exception("FAILED: sdp address frame");
            if(command[8]!=0x00||command[9]!=0x10||command[10]!=0x09||command[11]!=0x68)throw new Exception("FAILED: sdp count frame");
            byte[] frame=FlashloaderClient.BuildFrame(1,FlashloaderClient.BuildCommand(FlashloaderClient.CommandWriteMemory,1,new uint[]{0x60040000,512,0}));
            if(frame.Length!=4+4+12||frame[0]!=1||frame[2]!=16||frame[3]!=0||frame[4]!=FlashloaderClient.CommandWriteMemory||frame[5]!=1||frame[7]!=3)throw new Exception("FAILED: flashloader frame");
            byte[] response=new byte[]{FlashloaderClient.ResponseGeneric,0,0,2,0,0,0,0,FlashloaderClient.CommandReset,0,0,0};
            if(FlashloaderClient.HandleResponse(response))throw new Exception("FAILED: final response flags");
            response[4]=0x05;response[5]=0x03;
            bool rejected=false;try{FlashloaderClient.HandleResponse(response);}catch(IOException){rejected=true;}
            if(!rejected)throw new Exception("FAILED: rejected command status");
            byte[] image=new byte[0x1500];
            image[0]=0xd1;image[1]=0x00;image[2]=0x20;image[3]=0x41;
            image[0x1004]=0x01;image[0x1005]=0x05;image[0x1006]=0x04;image[0x1007]=0x60;
            image[0x1400]=0xA2;image[0x1401]=0x15;image[0x1402]=0x73;image[0x1403]=0x74;
            image[0x1408]=0x00;image[0x1409]=0x01;image[0x140A]=0x00;image[0x140B]=0x00;
            image[0x14FC]=0x88;image[0x14FD]=0xCD;image[0x14FE]=0x86;image[0x14FF]=0x47;
            FirmwareImage parsed=FirmwareImage.Parse(image);
            if(!parsed.Bootable||parsed.Slot!=1||parsed.PartitionOffset!=0x60040000||parsed.ResetHandler!=0x60040501)throw new Exception("FAILED: bootable image parse");
            if(parsed.IvT()==null||parsed.IvT()[0]!=0xd1)throw new Exception("FAILED: ivt extraction");
            image=new byte[0x500];image[0]=0x20;image[1]=0x02;image[2]=0xb8;image[3]=0x28;
            image[4]=0x01;image[5]=0x05;image[6]=0x04;image[7]=0x60;
            image[0x400]=0xA2;image[0x401]=0x15;image[0x402]=0x73;image[0x403]=0x74;
            image[0x408]=0x00;image[0x409]=0x01;image[0x40A]=0x00;image[0x40B]=0x00;
            image[0x4FC]=0x88;image[0x4FD]=0xCD;image[0x4FE]=0x86;image[0x4FF]=0x47;
            parsed=FirmwareImage.Parse(image);
            if(parsed.Bootable||parsed.Slot!=1||parsed.PartitionOffset!=0x60040000)throw new Exception("FAILED: production image parse");
            bool refused=false;try{ChooseFirmware("910000000000");}catch(InvalidOperationException){refused=true;}
            if(!refused)throw new Exception("FAILED: refused serials");
            if(!ChooseFirmware("950000000000").File.StartsWith("bruce_dvt"))throw new Exception("FAILED: dvt selection");
            if(!ChooseFirmware("A10000000000").File.StartsWith("bruce_pvt"))throw new Exception("FAILED: pvt selection");
        }
    }
}
