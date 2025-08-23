namespace ImageServiceLibrary.Models;
public readonly record struct OperationLog(string Operation,
                                           Result Result,
                                           TimeSpan ElapsedTime,
                                           string Description = "-") {
    public DateTime Timestamp { get; } = DateTime.Now;
    public override string ToString() =>
        $"{Timestamp:yyyy-MM-dd HH:mm:ss} | {Result} | {Operation} | {Description}";

    public static string FormatElapsed(TimeSpan ts) =>
        ts.TotalMilliseconds < 1000 ? $"{ts.TotalMilliseconds:F0} ms" :
        ts.TotalSeconds < 60 ? $"{ts.TotalSeconds:F2} s" :
        $"{(int)ts.TotalMinutes}m {ts.Seconds}s";
}
