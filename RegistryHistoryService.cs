using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace WindowsMicrophoneChecker;

public sealed class RegistryHistoryService
{
    private const string MicrophoneConsentStorePath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";

    public List<MicHistoryEntry> ReadMicrophoneHistory()
    {
        var entries = new List<MicHistoryEntry>();

        using var microphoneRoot = Registry.CurrentUser.OpenSubKey(MicrophoneConsentStorePath);
        if (microphoneRoot is null)
        {
            return entries;
        }

        foreach (var appKeyName in microphoneRoot.GetSubKeyNames())
        {
            if (string.Equals(appKeyName, "NonPackaged", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            using var appKey = microphoneRoot.OpenSubKey(appKeyName);
            if (appKey is null)
            {
                continue;
            }

            entries.Add(ReadEntry(appKeyName, appKey, isNonPackaged: false));
        }

        using var nonPackaged = microphoneRoot.OpenSubKey("NonPackaged");
        if (nonPackaged is not null)
        {
            foreach (var appPathKeyName in nonPackaged.GetSubKeyNames())
            {
                using var appKey = nonPackaged.OpenSubKey(appPathKeyName);
                if (appKey is null)
                {
                    continue;
                }

                entries.Add(ReadEntry(appPathKeyName, appKey, isNonPackaged: true));
            }
        }

        entries.Sort((a, b) => string.CompareOrdinal(b.StartTime, a.StartTime));
        return entries;
    }

    private static MicHistoryEntry ReadEntry(string keyName, RegistryKey appKey, bool isNonPackaged)
    {
        long startFileTime = ParseFileTimeValue(appKey.GetValue("LastUsedTimeStart"));
        long stopFileTime = ParseFileTimeValue(appKey.GetValue("LastUsedTimeStop"));

        return new MicHistoryEntry
        {
            ProcessName = CleanProcessName(keyName, isNonPackaged),
            StartTime = FormatFileTime(startFileTime),
            EndTime = FormatFileTime(stopFileTime),
            Status = DetermineStatus(startFileTime, stopFileTime)
        };
    }

    private static string CleanProcessName(string rawName, bool isNonPackaged)
    {
        if (!isNonPackaged)
        {
            var uwpName = rawName.Trim();
            if (uwpName.Contains('!'))
            {
                var parts = uwpName.Split('!', StringSplitOptions.RemoveEmptyEntries);
                return parts[^1];
            }

            return uwpName;
        }

        var decoded = rawName.Replace('#', '\\').Trim();
        if (decoded.StartsWith("\\\\?\\", StringComparison.Ordinal))
        {
            decoded = decoded[4..];
        }

        try
        {
            var filename = Path.GetFileNameWithoutExtension(decoded);
            return string.IsNullOrWhiteSpace(filename) ? decoded : filename;
        }
        catch
        {
            return decoded;
        }
    }

    private static string DetermineStatus(long startFileTime, long stopFileTime)
    {
        if (startFileTime <= 0)
        {
            return "Keine Nutzung erkannt";
        }

        if (stopFileTime <= 0 || stopFileTime < startFileTime)
        {
            return "Aktiv/Unbeendet";
        }

        return "Beendet";
    }

    private static string FormatFileTime(long fileTime)
    {
        if (fileTime <= 0)
        {
            return "-";
        }

        try
        {
            var local = DateTime.FromFileTimeUtc(fileTime).ToLocalTime();
            return local.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }
        catch
        {
            return "Ungueltiger Zeitstempel";
        }
    }

    private static long ParseFileTimeValue(object? value)
    {
        if (value is null)
        {
            return 0;
        }

        if (value is long longValue)
        {
            return longValue;
        }

        if (value is int intValue)
        {
            return intValue;
        }

        if (value is byte[] bytes && bytes.Length >= 8)
        {
            return BitConverter.ToInt64(bytes, 0);
        }

        if (value is string text)
        {
            if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            {
                return parsed;
            }

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
                long.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long hexParsed))
            {
                return hexParsed;
            }
        }

        return 0;
    }
}
