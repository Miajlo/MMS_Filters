using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
/// <summary>
/// Helper struct to store separated keybind information and action mapped to it
/// </summary>
/// <param name="Key">This param represents the <see cref="Keys"/> part the the keybind, only key like N,M,O....</param>
/// <param name="Ctrl">This parameter represents weather a shortcut requires ctrl to be held or not</param>
/// <param name="Shift">This parameter represents weather a shortcut requires left shift to be held or not</param>
/// <param name="Operation">This parameter represents operation that is mapped to a keybind</param>
public record ApplicationShortcut(Keys Key, bool Ctrl, bool Shift, AppOperation Operation);
