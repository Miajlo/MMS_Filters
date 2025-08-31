using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Utils; 
public static class ImageUtils {
    public static List<string> GetBuiltinImageExtensions() {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

        foreach (ImageCodecInfo codec in codecs) {
            string[] codecExtensions = codec!.FilenameExtension!.Split(';');
            foreach (string ext in codecExtensions) {
                string cleanExt = ext.Replace("*", "").ToLowerInvariant().Trim();
                if (!string.IsNullOrEmpty(cleanExt)) {
                    extensions.Add(cleanExt);
                }
            }
        }

        var result = extensions.ToList();
        result.Sort();
        return result;
    }

    public static List<string> GetAllSupportedExtensions() {
        var list = new List<string>(GetBuiltinImageExtensions());
        list.AddRange(FormatManager.GetAllCustomFormats());
        return list;
    }

    public static string GetFileDialogFilter() {
        var extensions = GetAllSupportedExtensions();
        return string.Join("|", extensions.Select(ext => $"{ext.TrimStart('.').ToUpper()} files (*{ext})|*{ext}"));
    }
}
