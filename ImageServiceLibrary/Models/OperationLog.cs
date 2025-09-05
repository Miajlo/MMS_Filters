namespace ImageServiceLibrary.Models;

public readonly struct OperationLog {
    public AppOperation Operation { get; }
    public Result Result { get; }
    public long Elapsed { get; }
    public string Information { get; }
    public DateTime Timestamp { get; }

    public OperationLog(AppOperation operation, Result result, TimeSpan elapsedTime, string information = "-") {
        Operation = operation;
        Result = result;
        Elapsed = (long)elapsedTime.TotalMilliseconds;
        Information = information;
        Timestamp = DateTime.Now;
    }

    public override string ToString() =>
        $"{Timestamp:yyyy-MM-dd HH:mm:ss} | {Result} | {Operation} | {Information} | {Elapsed}";
    
}
