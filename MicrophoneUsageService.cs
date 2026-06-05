using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WindowsMicrophoneChecker;

public sealed class MicrophoneUsageService
{
    public List<LiveMicUsage> GetLiveMicrophoneUsages()
    {
        var result = new List<LiveMicUsage>();
        var dedup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        IMMDeviceEnumerator? deviceEnumerator = null;
        IMMDeviceCollection? deviceCollection = null;

        try
        {
            deviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            Marshal.ThrowExceptionForHR(deviceEnumerator.EnumAudioEndpoints(EDataFlow.eCapture, DEVICE_STATE.ACTIVE, out deviceCollection));
            Marshal.ThrowExceptionForHR(deviceCollection.GetCount(out uint count));

            for (uint i = 0; i < count; i++)
            {
                IMMDevice? device = null;
                IAudioSessionManager2? sessionManager = null;
                IAudioSessionEnumerator? sessionEnumerator = null;

                try
                {
                    Marshal.ThrowExceptionForHR(deviceCollection.Item(i, out device));
                    var microphoneName = GetFriendlyName(device);

                    Guid sessionManagerGuid = typeof(IAudioSessionManager2).GUID;
                    Marshal.ThrowExceptionForHR(device.Activate(ref sessionManagerGuid, CLSCTX.ALL, IntPtr.Zero, out object managerObj));
                    sessionManager = (IAudioSessionManager2)managerObj;

                    Marshal.ThrowExceptionForHR(sessionManager.GetSessionEnumerator(out sessionEnumerator));
                    Marshal.ThrowExceptionForHR(sessionEnumerator.GetCount(out int sessionCount));
                    var deviceHadRows = false;

                    for (int sessionIndex = 0; sessionIndex < sessionCount; sessionIndex++)
                    {
                        IAudioSessionControl? sessionControl = null;

                        try
                        {
                            Marshal.ThrowExceptionForHR(sessionEnumerator.GetSession(sessionIndex, out sessionControl));
                            if (sessionControl is not IAudioSessionControl2 sessionControl2)
                            {
                                continue;
                            }

                            Marshal.ThrowExceptionForHR(sessionControl2.GetProcessId(out uint rawPid));
                            if (rawPid == 0)
                            {
                                continue;
                            }

                            var pid = unchecked((int)rawPid);
                            var processName = ResolveProcessName(pid);
                            var uniqueKey = $"{pid}|{microphoneName}";
                            if (!dedup.Add(uniqueKey))
                            {
                                continue;
                            }

                            result.Add(new LiveMicUsage
                            {
                                ProcessName = processName,
                                Pid = pid,
                                MicrophoneName = microphoneName
                            });
                            deviceHadRows = true;
                        }
                        catch
                        {
                            // Skip inaccessible session entries.
                        }
                        finally
                        {
                            ReleaseCom(sessionControl);
                        }
                    }

                    if (!deviceHadRows)
                    {
                        result.Add(new LiveMicUsage
                        {
                            ProcessName = "(keine aktive Sitzung)",
                            Pid = 0,
                            MicrophoneName = microphoneName
                        });
                    }
                }
                catch
                {
                    // Skip endpoints that cannot be queried right now.
                }
                finally
                {
                    ReleaseCom(sessionEnumerator);
                    ReleaseCom(sessionManager);
                    ReleaseCom(device);
                }
            }
        }
        finally
        {
            ReleaseCom(deviceCollection);
            ReleaseCom(deviceEnumerator);
        }

        return result;
    }

    private static string GetFriendlyName(IMMDevice device)
    {
        IPropertyStore? propertyStore = null;

        try
        {
            Marshal.ThrowExceptionForHR(device.OpenPropertyStore(STGM.READ, out propertyStore));
            var key = CoreAudio.PKEY_Device_FriendlyName;
            Marshal.ThrowExceptionForHR(propertyStore.GetValue(ref key, out PROPVARIANT value));
            try
            {
                return value.GetValue() ?? "Unbekanntes Mikrofon";
            }
            finally
            {
                Ole32.PropVariantClear(ref value);
            }
        }
        catch
        {
            return "Unbekanntes Mikrofon";
        }
        finally
        {
            ReleaseCom(propertyStore);
        }
    }

    private static string ResolveProcessName(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            if (!string.IsNullOrWhiteSpace(process.ProcessName))
            {
                return process.ProcessName;
            }
        }
        catch
        {
            // Fall back to PID-based name.
        }

        return $"PID_{pid}";
    }

    private static void ReleaseCom(object? obj)
    {
        if (obj is null)
        {
            return;
        }

        if (Marshal.IsComObject(obj))
        {
            Marshal.ReleaseComObject(obj);
        }
    }
}
