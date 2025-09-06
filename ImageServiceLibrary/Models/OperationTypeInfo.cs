namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents aggregated statistics for a specific operation type in the application.
/// </summary>
/// <param name="OperationType">
/// The type of operation, as defined by the <see cref="AppOperation"/> enum.
/// </param>
/// <param name="MinDuration">
/// The minimum execution duration of this operation type, in milliseconds.
/// </param>
/// <param name="AvrageDuration">
/// The average execution duration of this operation type, in milliseconds.
/// </param>
/// <param name="MaxDuration">
/// The maximum execution duration of this operation type, in milliseconds.
/// </param>
/// <param name="OperationCount">
/// The total number of times this operation type was executed.
/// </param>
/// <param name="SuccessCount">
/// The number of executions that completed successfully (result = <see cref="Result.SUCCESS"/>).
/// </param>
/// <param name="WarningCount">
/// The number of executions that completed with a warning (result = <see cref="Result.WARNING"/>).
/// </param>
/// <param name="ErrorCount">
/// The number of executions that failed (result = <see cref="Result.ERROR"/>).
/// </param>
public readonly record struct OperationTypeInfo(
    AppOperation OperationType,
    double MinDuration,
    double AvrageDuration,
    double MaxDuration,
    int OperationCount,
    int SuccessCount,
    int WarningCount,
    int ErrorCount
);

