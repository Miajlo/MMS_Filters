namespace ImageServiceLibrary.Models;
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

