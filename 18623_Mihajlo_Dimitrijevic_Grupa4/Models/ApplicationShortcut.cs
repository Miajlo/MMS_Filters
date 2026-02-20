using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models; 
public record ApplicationShortcut(Keys Key, bool Ctrl, bool Shift, AppOperation Operation);
