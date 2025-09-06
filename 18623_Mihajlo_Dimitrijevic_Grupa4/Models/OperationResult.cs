using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

/// <summary>
/// Represents the result of an operation, including its status and an optional descriptive message.
/// </summary>
public class OperationResult {

    /// <summary>
    /// The outcome of the operation.
    /// Uses the <see cref="Result"/> enum to indicate success, warning, or error.
    /// </summary>
    public Result Result { get; set; } = Result.SUCCESS;

    /// <summary>
    /// A description or message providing details about the operation result.
    /// Defaults to "-".
    /// </summary>
    public string Description { get; set; } = "-";

    /// <summary>
    /// Creates a successful <see cref="OperationResult"/> with an optional description.
    /// </summary>
    /// <param name="description">A descriptive message for the success. Defaults to "-".</param>
    /// <returns>An <see cref="OperationResult"/> with <see cref="Result.SUCCESS"/>.</returns>
    public static OperationResult Success(string description = "-") =>
        new() { Result = Result.SUCCESS, Description = description ?? "-" };

    /// <summary>
    /// Creates a warning <see cref="OperationResult"/> with a description.
    /// </summary>
    /// <param name="description">A descriptive message for the warning.</param>
    /// <returns>An <see cref="OperationResult"/> with <see cref="Result.WARNING"/>.</returns>
    public static OperationResult Warning(string description) =>
        new() { Result = Result.WARNING, Description = description ?? "-" };

    /// <summary>
    /// Creates an error <see cref="OperationResult"/> with a description.
    /// </summary>
    /// <param name="description">A descriptive message for the error.</param>
    /// <returns>An <see cref="OperationResult"/> with <see cref="Result.ERROR"/>.</returns>
    public static OperationResult Error(string description) =>
        new() { Result = Result.ERROR, Description = description ?? "-" };
}
