using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models; 
public class OperationResult {
    public Result Result { get; set; } = Result.SUCCESS;
    public string Description { get; set; } = "-";

    public static OperationResult Success(string description = "-") =>
        new() { Result = Result.SUCCESS, Description = description ?? "-" };

    public static OperationResult Warning(string description) =>
        new() { Result = Result.WARNING, Description = description ?? "-" };

    public static OperationResult Error(string description) =>
        new() { Result = Result.ERROR, Description = description ?? "-" };
}
