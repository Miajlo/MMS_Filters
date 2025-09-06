namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents a log entry for an application operation, including the result, duration, and additional information.
/// </summary>
public readonly struct OperationLog {

    /// <summary>
    /// Gets the operation that was performed.
    /// </summary>
    public AppOperation Operation { get; }

    /// <summary>
    /// Gets the result of the operation.
    /// </summary>
    public Result Result { get; }

    /// <summary>
    /// Gets the elapsed time of the operation in [milliseconds].
    /// </summary>
    public long Elapsed { get; }

    /// <summary>
    /// Gets additional information about the operation. Defaults to "-" if not provided.
    /// Can contain messages such as error details, file paths, or other contextual info on success or failure.
    /// </summary>
    /// <example>
    /// On an I/O operation:
    /// <code>
    /// var log = new OperationLog(
    ///     AppOperation.SaveFile,
    ///     Result.Success,
    ///     TimeSpan.FromMilliseconds(123),
    ///     "File saved to C:\\temp\\output.txt"
    /// );
    /// 
    /// var errorLog = new OperationLog(
    ///     AppOperation.LoadFile,
    ///     Result.Failure,
    ///     TimeSpan.FromMilliseconds(50),
    ///     "File not found: C:\\temp\\missing.txt"
    /// );
    /// </code>
    /// </example>
    public string Information { get; }

    /// <summary>
    /// Gets the timestamp when this log entry was created.
    /// </summary>
    public DateTime Timestamp { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationLog"/> struct.
    /// </summary>
    /// <param name="operation">The operation that was performed.</param>
    /// <param name="result">The result of the operation.</param>
    /// <param name="elapsedTime">The duration of the operation as a <see cref="TimeSpan"/>.</param>
    /// <param name="information">Optional additional information. Defaults to "-".</param>
    public OperationLog(AppOperation operation, Result result, TimeSpan elapsedTime, string information = "-") {
        Operation = operation;
        Result = result;
        Elapsed = (long)elapsedTime.TotalMilliseconds;
        Information = information;
        Timestamp = DateTime.Now;
    }

    /// <summary>
    /// Returns a string representation of the log entry in the format:
    /// <c>yyyy-MM-dd HH:mm:ss | Result | Operation | Information | Elapsed (ms)</c>.
    /// </summary>
    /// <returns>A formatted string representing this log entry.</returns>
    public override string ToString() =>
        $"{Timestamp:yyyy-MM-dd HH:mm:ss} | {Result} | {Operation} | {Information} | {Elapsed}";    
}
