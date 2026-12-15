// Read-only access to the standard BLE Battery Service, never the HID service.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <setupapi.h>
#include <bthledef.h>
#include <bluetoothleapis.h>
#include <vector>
#include <string>
#include <algorithm>
#include <stdio.h>
#include <winusb.h>

static HRESULT ReadUsbBattery(int* level) {
    *level=-1;const GUID guid={0x8d3e4437,0x0f1f,0x483b,{0xb5,0x2e,0xc7,0x30,0x6f,0x0c,0x89,0xc0}};
    HDEVINFO list=SetupDiGetClassDevsW(&guid,nullptr,nullptr,DIGCF_PRESENT|DIGCF_DEVICEINTERFACE);
    if(list==INVALID_HANDLE_VALUE)return HRESULT_FROM_WIN32(GetLastError());
    HRESULT result=HRESULT_FROM_WIN32(ERROR_NOT_FOUND);
    for(DWORD i=0;;i++) {
        SP_DEVICE_INTERFACE_DATA data={};data.cbSize=sizeof(data);
        if(!SetupDiEnumDeviceInterfaces(list,nullptr,&guid,i,&data))break;
        DWORD size=0;SetupDiGetDeviceInterfaceDetailW(list,&data,nullptr,0,&size,nullptr);
        if(!size||size>65536)continue;std::vector<BYTE> buffer(size);
        auto detail=reinterpret_cast<SP_DEVICE_INTERFACE_DETAIL_DATA_W*>(buffer.data());detail->cbSize=sizeof(*detail);
        if(!SetupDiGetDeviceInterfaceDetailW(list,&data,detail,size,nullptr,nullptr))continue;
        std::wstring path(detail->DevicePath);std::transform(path.begin(),path.end(),path.begin(),[](wchar_t c){return (wchar_t)towlower(c);});
        if(path.find(L"vid_18d1&pid_9400&mi_00")==std::wstring::npos)continue;
        HANDLE device=CreateFileW(detail->DevicePath,GENERIC_READ|GENERIC_WRITE,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,FILE_FLAG_OVERLAPPED,nullptr);
        if(device==INVALID_HANDLE_VALUE){result=HRESULT_FROM_WIN32(GetLastError());continue;}
        WINUSB_INTERFACE_HANDLE usb=nullptr;
        if(WinUsb_Initialize(device,&usb)) {
            ULONG timeout=1000;WinUsb_SetPipePolicy(usb,0,PIPE_TRANSFER_TIMEOUT,sizeof(timeout),&timeout);
            WINUSB_SETUP_PACKET setup={};setup.RequestType=0x21;setup.Request=0x83;ULONG actual=0;
            if(WinUsb_ControlTransfer(usb,setup,nullptr,0,&actual,nullptr)) {
                Sleep(100);BYTE bytes[64]={};setup.RequestType=0xa1;setup.Request=0x84;setup.Length=sizeof(bytes);
                if(WinUsb_ControlTransfer(usb,setup,bytes,sizeof(bytes),&actual,nullptr)&&actual==2&&bytes[1]==0&&bytes[0]<=100){*level=bytes[0];result=S_OK;}
                else result=HRESULT_FROM_WIN32(GetLastError()?GetLastError():ERROR_INVALID_DATA);
            }else result=HRESULT_FROM_WIN32(GetLastError());
            WinUsb_Free(usb);
        }else result=HRESULT_FROM_WIN32(GetLastError());
        CloseHandle(device);if(SUCCEEDED(result))break;
    }
    SetupDiDestroyDeviceInfoList(list);return result;
}

static HRESULT ReadUsbFirmwareVersion(int* version) {
    *version=0;const GUID guid={0x8d3e4437,0x0f1f,0x483b,{0xb5,0x2e,0xc7,0x30,0x6f,0x0c,0x89,0xc0}};
    HDEVINFO list=SetupDiGetClassDevsW(&guid,nullptr,nullptr,DIGCF_PRESENT|DIGCF_DEVICEINTERFACE);
    if(list==INVALID_HANDLE_VALUE)return HRESULT_FROM_WIN32(GetLastError());
    HRESULT result=HRESULT_FROM_WIN32(ERROR_NOT_FOUND);
    for(DWORD i=0;;i++) {
        SP_DEVICE_INTERFACE_DATA data={};data.cbSize=sizeof(data);
        if(!SetupDiEnumDeviceInterfaces(list,nullptr,&guid,i,&data))break;
        DWORD size=0;SetupDiGetDeviceInterfaceDetailW(list,&data,nullptr,0,&size,nullptr);
        if(!size||size>65536)continue;std::vector<BYTE> buffer(size);
        auto detail=reinterpret_cast<SP_DEVICE_INTERFACE_DETAIL_DATA_W*>(buffer.data());detail->cbSize=sizeof(*detail);
        if(!SetupDiGetDeviceInterfaceDetailW(list,&data,detail,size,nullptr,nullptr))continue;
        std::wstring path(detail->DevicePath);std::transform(path.begin(),path.end(),path.begin(),[](wchar_t c){return (wchar_t)towlower(c);});
        if(path.find(L"vid_18d1&pid_9400&mi_00")==std::wstring::npos)continue;
        HANDLE device=CreateFileW(detail->DevicePath,GENERIC_READ|GENERIC_WRITE,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,FILE_FLAG_OVERLAPPED,nullptr);
        if(device==INVALID_HANDLE_VALUE){result=HRESULT_FROM_WIN32(GetLastError());continue;}
        WINUSB_INTERFACE_HANDLE usb=nullptr;
        if(WinUsb_Initialize(device,&usb)) {
            ULONG timeout=1000;WinUsb_SetPipePolicy(usb,0,PIPE_TRANSFER_TIMEOUT,sizeof(timeout),&timeout);
            WINUSB_SETUP_PACKET setup={};setup.RequestType=0xa1;setup.Request=0x81;setup.Length=64;ULONG actual=0;
            BYTE bytes[64]={};
            if(WinUsb_ControlTransfer(usb,setup,bytes,sizeof(bytes),&actual,nullptr)&&actual>=4) {
                *version=(int)((unsigned)bytes[0]|((unsigned)bytes[1]<<8)|((unsigned)bytes[2]<<16)|((unsigned)bytes[3]<<24));result=S_OK;
            }else result=HRESULT_FROM_WIN32(GetLastError()?GetLastError():ERROR_INVALID_DATA);
            WinUsb_Free(usb);
        }else result=HRESULT_FROM_WIN32(GetLastError());
        CloseHandle(device);if(SUCCEEDED(result))break;
    }
    SetupDiDestroyDeviceInfoList(list);return result;
}

static HRESULT ReadBattery(UINT64 address,int* level) {
    *level=-1;if(!address)return ReadUsbBattery(level);
    const GUID serviceGuid={0x6e3bb679,0x4372,0x40c8,{0x9e,0xaa,0x45,0x09,0xdf,0x26,0x0c,0xd8}};
    HDEVINFO list=SetupDiGetClassDevsW(&serviceGuid,nullptr,nullptr,DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
    if(list==INVALID_HANDLE_VALUE)return HRESULT_FROM_WIN32(GetLastError());
    wchar_t mac[20];swprintf_s(mac,L"%012llx",address);HRESULT answer=HRESULT_FROM_WIN32(ERROR_NOT_FOUND);
    for(DWORD i=0;;i++) {
        SP_DEVICE_INTERFACE_DATA data={};data.cbSize=sizeof(data);
        if(!SetupDiEnumDeviceInterfaces(list,nullptr,&serviceGuid,i,&data))break;
        DWORD size=0;SetupDiGetDeviceInterfaceDetailW(list,&data,nullptr,0,&size,nullptr);
        if(!size || size>65536)continue;std::vector<BYTE> bytes(size);
        auto detail=reinterpret_cast<SP_DEVICE_INTERFACE_DETAIL_DATA_W*>(bytes.data());detail->cbSize=sizeof(*detail);
        if(!SetupDiGetDeviceInterfaceDetailW(list,&data,detail,size,nullptr,nullptr))continue;
        std::wstring path(detail->DevicePath);std::transform(path.begin(),path.end(),path.begin(),[](wchar_t c){return (wchar_t)towlower(c);});
        if(path.find(L"0000180f")==std::wstring::npos || path.find(mac)==std::wstring::npos || path.find(L"9400")==std::wstring::npos)continue;
        HANDLE device=CreateFileW(detail->DevicePath,GENERIC_READ,FILE_SHARE_READ | FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,0,nullptr);
        if(device==INVALID_HANDLE_VALUE){answer=HRESULT_FROM_WIN32(GetLastError());continue;}
        USHORT count=0;HRESULT hr=BluetoothGATTGetCharacteristics(device,nullptr,0,nullptr,&count,BLUETOOTH_GATT_FLAG_NONE);
        if(hr==HRESULT_FROM_WIN32(ERROR_MORE_DATA) && count>0 && count<128) {
            std::vector<BTH_LE_GATT_CHARACTERISTIC> chars(count);USHORT actual=0;
            hr=BluetoothGATTGetCharacteristics(device,nullptr,count,chars.data(),&actual,BLUETOOTH_GATT_FLAG_NONE);
            if(SUCCEEDED(hr) && actual<=count)for(USHORT j=0;j<actual;j++) {
                auto& ch=chars[j];bool battery=ch.CharacteristicUuid.IsShortUuid && ch.CharacteristicUuid.Value.ShortUuid==0x2a19;
                if(!battery)continue;USHORT needed=0;
                hr=BluetoothGATTGetCharacteristicValue(device,&ch,0,nullptr,&needed,BLUETOOTH_GATT_FLAG_FORCE_READ_FROM_DEVICE);
                if(hr==HRESULT_FROM_WIN32(ERROR_MORE_DATA) && needed>=sizeof(ULONG)+1 && needed<4096) {
                    std::vector<BYTE> value(needed);USHORT used=0;
                    auto v=reinterpret_cast<PBTH_LE_GATT_CHARACTERISTIC_VALUE>(value.data());
                    hr=BluetoothGATTGetCharacteristicValue(device,&ch,needed,v,&used,BLUETOOTH_GATT_FLAG_FORCE_READ_FROM_DEVICE);
                    if(SUCCEEDED(hr) && used<=needed && v->DataSize==1 && v->Data[0]<=100){*level=v->Data[0];answer=S_OK;break;}
                    if(SUCCEEDED(hr))hr=HRESULT_FROM_WIN32(ERROR_INVALID_DATA);
                }
            }
        }
        CloseHandle(device);if(*level>=0)break;answer=hr;
    }
    SetupDiDestroyDeviceInfoList(list);return answer;
}
extern "C" __declspec(dllexport) HRESULT WINAPI StadiaReadBattery(UINT64 address,int* level) {
    if(!level)return E_POINTER;try{return ReadBattery(address,level);}catch(...){*level=-1;return E_FAIL;}
}
extern "C" __declspec(dllexport) HRESULT WINAPI StadiaGetFirmwareVersion(int* version) {
    if(!version)return E_POINTER;try{return ReadUsbFirmwareVersion(version);}catch(...){*version=0;return E_FAIL;}
}
// ------------------------------------------------------------------ SDP / HAB eFuse
static HRESULT FindSdpDevice(std::wstring& path) {
    const GUID usbInterface={0xa5dcbf10,0x6530,0x11d2,{0x90,0x1f,0x00,0xc0,0x4f,0xb9,0x51,0xed}};
    HDEVINFO list=SetupDiGetClassDevsW(&usbInterface,nullptr,nullptr,DIGCF_PRESENT|DIGCF_DEVICEINTERFACE);
    if(list==INVALID_HANDLE_VALUE)return HRESULT_FROM_WIN32(GetLastError());
    HRESULT result=HRESULT_FROM_WIN32(ERROR_NOT_FOUND);
    for(DWORD i=0;;i++) {
        SP_DEVICE_INTERFACE_DATA data={};data.cbSize=sizeof(data);
        if(!SetupDiEnumDeviceInterfaces(list,nullptr,&usbInterface,i,&data))break;
        DWORD size=0;SetupDiGetDeviceInterfaceDetailW(list,&data,nullptr,0,&size,nullptr);
        if(!size||size>65536)continue;
        std::vector<BYTE> buffer(size);
        auto detail=reinterpret_cast<SP_DEVICE_INTERFACE_DETAIL_DATA_W*>(buffer.data());
        detail->cbSize=sizeof(*detail);
        if(!SetupDiGetDeviceInterfaceDetailW(list,&data,detail,size,nullptr,nullptr))continue;
        std::wstring candidate(detail->DevicePath),lower(candidate);
        std::transform(lower.begin(),lower.end(),lower.begin(),[](wchar_t c){return (wchar_t)towlower(c);});
        if(lower.find(L"vid_1fc9&pid_0135")==std::wstring::npos)continue;
        path=candidate;result=S_OK;break;
    }
    SetupDiDestroyDeviceInfoList(list);
    return result;
}

static HRESULT ReadSdpProduct(HANDLE device,std::wstring& product) {
    WINUSB_INTERFACE_HANDLE usb=nullptr;
    if(!WinUsb_Initialize(device,&usb))return HRESULT_FROM_WIN32(GetLastError());
    HRESULT result=HRESULT_FROM_WIN32(ERROR_NOT_FOUND);
    ULONG timeout=1500;WinUsb_SetPipePolicy(usb,0,PIPE_TRANSFER_TIMEOUT,sizeof(timeout),&timeout);
    BYTE lang[16]={};ULONG actual=0;
    WINUSB_SETUP_PACKET setup={};
    setup.RequestType=0x80;setup.Request=0x06;setup.Value=0x0300;setup.Index=0;setup.Length=sizeof(lang);
    if(WinUsb_ControlTransfer(usb,setup,lang,sizeof(lang),&actual,nullptr) && actual>=4) {
        WORD langId=(WORD)(lang[2]|(lang[3]<<8));
        for(int index=2;index>=1;index--) {
            BYTE buf[256]={};actual=0;
            setup.Value=(USHORT)(0x0300|index);setup.Index=langId;setup.Length=sizeof(buf);
            if(WinUsb_ControlTransfer(usb,setup,buf,sizeof(buf),&actual,nullptr) && actual>=2 && buf[1]==3) {
                int chars=(int)((buf[0]-2)/2);if(chars<0)chars=0;if(chars>127)chars=127;
                std::wstring text;
                for(int j=0;j<chars;j++)text.push_back((wchar_t)(buf[2+j*2]|(buf[3+j*2]<<8)));
                product=text;result=S_OK;break;
            }
        }
    }
    WinUsb_Free(usb);
    return result;
}

// state: 0 = no SDP device, 1 = SDP device with WinUSB (ready), 2 = SDP device without WinUSB driver
extern "C" __declspec(dllexport) HRESULT WINAPI StadiaSdpStatus(int* state,wchar_t* product,int productChars) {
    if(!state)return E_POINTER;*state=0;if(product&&productChars>0)product[0]=0;
    try {
        std::wstring path;
        HRESULT hr=FindSdpDevice(path);
        if(FAILED(hr))return S_OK;
        HANDLE device=CreateFileW(path.c_str(),GENERIC_READ|GENERIC_WRITE,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,FILE_FLAG_OVERLAPPED,nullptr);
        if(device==INVALID_HANDLE_VALUE){*state=2;return S_OK;}
        std::wstring name;
        HRESULT read=ReadSdpProduct(device,name);
        CloseHandle(device);
        if(product&&productChars>0&&SUCCEEDED(read)){wcsncpy_s(product,(size_t)productChars,name.c_str(),_TRUNCATE);}
        *state=SUCCEEDED(read)?1:2;
        return S_OK;
    } catch(...){return E_FAIL;}
}

// Sends the 2047-byte NXP SDP overrun payload via SET_REPORT control transfer (WinUSB).
// The device resets itself after burning; a broken/pending transfer is a normal outcome.
extern "C" __declspec(dllexport) HRESULT WINAPI StadiaSdpBurnFuse(const BYTE* payload,int length) {
    if(!payload||length!=2047)return E_INVALIDARG;
    try {
        std::wstring path;
        HRESULT hr=FindSdpDevice(path);
        if(FAILED(hr))return hr;
        HANDLE device=CreateFileW(path.c_str(),GENERIC_READ|GENERIC_WRITE,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,FILE_FLAG_OVERLAPPED,nullptr);
        if(device==INVALID_HANDLE_VALUE)return HRESULT_FROM_WIN32(GetLastError());
        HRESULT result=S_OK;
        WINUSB_INTERFACE_HANDLE usb=nullptr;
        if(!WinUsb_Initialize(device,&usb))result=HRESULT_FROM_WIN32(GetLastError());
        else {
            ULONG timeout=10000;WinUsb_SetPipePolicy(usb,0,PIPE_TRANSFER_TIMEOUT,sizeof(timeout),&timeout);
            WINUSB_SETUP_PACKET setup={};
            setup.RequestType=0x21;setup.Request=0x09;setup.Value=0x02FF;setup.Index=0;setup.Length=(USHORT)length;
            ULONG actual=0;
            if(!WinUsb_ControlTransfer(usb,setup,const_cast<PUCHAR>(payload),(ULONG)length,&actual,nullptr)) {
                DWORD err=GetLastError();
                if(!(err==ERROR_PIPE_NOT_CONNECTED||err==ERROR_IO_DEVICE||err==ERROR_GEN_FAILURE||err==ERROR_SEM_TIMEOUT||err==ERROR_OPERATION_ABORTED||err==ERROR_PIPE_BUSY))
                    result=HRESULT_FROM_WIN32(err);
            }
            WinUsb_Free(usb);
        }
        CloseHandle(device);
        return result;
    } catch(...){return E_FAIL;}
}

#ifdef BATTERY_PROBE
int wmain(int argc,wchar_t** argv){if(argc!=2)return 2;UINT64 address=_wcstoui64(argv[1],nullptr,16);int level=-1;HRESULT hr=ReadBattery(address,&level);printf("Battery HRESULT=0x%08lX level=%d\n",(unsigned long)hr,level);return SUCCEEDED(hr)?0:1;}
#endif
