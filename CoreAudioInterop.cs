using System;
using System.Runtime.InteropServices;

namespace WindowsMicrophoneChecker;

internal static class CoreAudio
{
    internal static readonly PROPERTYKEY PKEY_Device_FriendlyName = new(
        new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
        14);
}

internal enum EDataFlow
{
    eRender,
    eCapture,
    eAll,
    EDataFlow_enum_count
}

internal enum ERole
{
    eConsole,
    eMultimedia,
    eCommunications,
    ERole_enum_count
}

[Flags]
internal enum DEVICE_STATE : uint
{
    ACTIVE = 0x00000001,
    DISABLED = 0x00000002,
    NOTPRESENT = 0x00000004,
    UNPLUGGED = 0x00000008,
    MASK_ALL = 0x0000000F
}

internal enum AudioSessionState
{
    Inactive = 0,
    Active = 1,
    Expired = 2
}

[Flags]
internal enum CLSCTX : uint
{
    INPROC_SERVER = 0x1,
    INPROC_HANDLER = 0x2,
    LOCAL_SERVER = 0x4,
    INPROC_SERVER16 = 0x8,
    REMOTE_SERVER = 0x10,
    INPROC_HANDLER16 = 0x20,
    RESERVED1 = 0x40,
    RESERVED2 = 0x80,
    RESERVED3 = 0x100,
    RESERVED4 = 0x200,
    NO_CODE_DOWNLOAD = 0x400,
    RESERVED5 = 0x800,
    NO_CUSTOM_MARSHAL = 0x1000,
    ENABLE_CODE_DOWNLOAD = 0x2000,
    NO_FAILURE_LOG = 0x4000,
    DISABLE_AAA = 0x8000,
    ENABLE_AAA = 0x10000,
    FROM_DEFAULT_CONTEXT = 0x20000,
    ACTIVATE_X86_SERVER = 0x40000,
    ACTIVATE_32_BIT_SERVER = ACTIVATE_X86_SERVER,
    ACTIVATE_64_BIT_SERVER = 0x80000,
    ENABLE_CLOAKING = 0x100000,
    APPCONTAINER = 0x400000,
    ACTIVATE_AAA_AS_IU = 0x800000,
    PS_DLL = 0x80000000,
    ALL = INPROC_SERVER | INPROC_HANDLER | LOCAL_SERVER | REMOTE_SERVER
}

internal enum STGM : int
{
    READ = 0x00000000,
    WRITE = 0x00000001,
    READWRITE = 0x00000002
}

[StructLayout(LayoutKind.Sequential)]
internal struct PROPERTYKEY
{
    internal PROPERTYKEY(Guid fmtid, uint pid)
    {
        Fmtid = fmtid;
        Pid = pid;
    }

    public Guid Fmtid;
    public uint Pid;
}

[StructLayout(LayoutKind.Explicit)]
internal struct PROPVARIANT
{
    [FieldOffset(0)] public ushort vt;
    [FieldOffset(8)] public IntPtr pointerValue;

    public string? GetValue()
    {
        const ushort VT_LPWSTR = 31;
        if (vt == VT_LPWSTR && pointerValue != IntPtr.Zero)
        {
            return Marshal.PtrToStringUni(pointerValue);
        }

        return null;
    }
}

internal static class Ole32
{
    [DllImport("ole32.dll")]
    internal static extern int PropVariantClear(ref PROPVARIANT pvar);
}

[ComImport]
[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
internal class MMDeviceEnumeratorComObject
{
}

[ComImport]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceEnumerator
{
    int EnumAudioEndpoints(EDataFlow dataFlow, DEVICE_STATE stateMask, out IMMDeviceCollection devices);

    int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);

    int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice device);

    int RegisterEndpointNotificationCallback(IntPtr client);

    int UnregisterEndpointNotificationCallback(IntPtr client);
}

[ComImport]
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceCollection
{
    int GetCount(out uint count);

    int Item(uint nDevice, out IMMDevice device);
}

[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
    int Activate(
        [In] ref Guid iid,
        [In] CLSCTX dwClsCtx,
        [In] IntPtr pActivationParams,
        [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);

    int OpenPropertyStore(STGM stgmAccess, out IPropertyStore properties);

    int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);

    int GetState(out DEVICE_STATE state);
}

[ComImport]
[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
    int GetCount(out uint propertyCount);

    int GetAt(uint propertyIndex, out PROPERTYKEY key);

    int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);

    int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);

    int Commit();
}

[ComImport]
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionManager2
{
    int GetAudioSessionControl(ref Guid audioSessionGuid, uint streamFlags, out IAudioSessionControl sessionControl);

    int GetSimpleAudioVolume(ref Guid audioSessionGuid, uint streamFlags, out IntPtr audioVolume);

    int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);

    int RegisterSessionNotification(IntPtr sessionNotification);

    int UnregisterSessionNotification(IntPtr sessionNotification);

    int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string sessionID, IntPtr duckNotification);

    int UnregisterDuckNotification(IntPtr duckNotification);
}

[ComImport]
[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionEnumerator
{
    int GetCount(out int sessionCount);

    int GetSession(int sessionCount, out IAudioSessionControl session);
}

[ComImport]
[Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionControl
{
    int GetState(out AudioSessionState state);

    int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);

    int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);

    int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);

    int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);

    int GetGroupingParam(out Guid groupingId);

    int SetGroupingParam(ref Guid groupingId, ref Guid eventContext);

    int RegisterAudioSessionNotification(IntPtr client);

    int UnregisterAudioSessionNotification(IntPtr client);
}

[ComImport]
[Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionControl2
{
    int GetState(out AudioSessionState state);

    int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);

    int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);

    int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);

    int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);

    int GetGroupingParam(out Guid groupingId);

    int SetGroupingParam(ref Guid groupingId, ref Guid eventContext);

    int RegisterAudioSessionNotification(IntPtr client);

    int UnregisterAudioSessionNotification(IntPtr client);

    int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string retVal);

    int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string retVal);

    int GetProcessId(out uint retVal);

    int IsSystemSoundsSession();

    int SetDuckingPreference(bool optOut);
}
