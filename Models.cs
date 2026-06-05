namespace WindowsMicrophoneChecker;

public sealed class LiveMicUsage
{
    public string ProcessName { get; set; } = string.Empty;
    public int Pid { get; set; }
    public string MicrophoneName { get; set; } = string.Empty;
}

public sealed class MicHistoryEntry
{
    public string ProcessName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
