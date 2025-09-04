namespace ImageServiceLibrary.Models;
public readonly record struct OperationLog(string Operation,
                                           Result Result,
                                           TimeSpan ElapsedTime,
                                           string Information = "-") {
    public DateTime Timestamp { get; } = DateTime.Now;
    public override string ToString() =>
        $"{Timestamp:yyyy-MM-dd HH:mm:ss} | {Result} | {Operation} | {Information}";

    public static string FormatElapsed(TimeSpan ts) =>
        ts.TotalMilliseconds < 1000 ? $"{ts.TotalMilliseconds:F0} ms" :
        ts.TotalSeconds < 60 ? $"{ts.TotalSeconds:F2} s" :
        $"{(int)ts.TotalMinutes}m {ts.Seconds}s";
}
