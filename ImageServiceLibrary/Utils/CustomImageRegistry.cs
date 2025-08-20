using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Utils;



public static class CustomImageRegistry {
    private class Handlers {
        public Action<Bitmap, string> Save = null!;
        public Func<string, Bitmap> Load = null!;
    }

    private static readonly Dictionary<string, Handlers> _map = new(StringComparer.OrdinalIgnoreCase);

    public static void Register(string extension, Action<Bitmap, string> save, Func<string, Bitmap> load) {
        if (string.IsNullOrWhiteSpace(extension)) throw new ArgumentException(nameof(extension));
        if (!extension.StartsWith(".")) extension = "." + extension;
        _map[extension.ToLowerInvariant()] = new Handlers { Save = save, Load = load };
    }

    public static bool TryGet(string extension, out Action<Bitmap, string> save, out Func<string, Bitmap> load) {
        save = null!; load = null!;
        if (string.IsNullOrWhiteSpace(extension)) return false;
        if (!extension.StartsWith(".")) extension = "." + extension;
        if (_map.TryGetValue(extension.ToLowerInvariant(), out var h)) {
            save = h.Save; load = h.Load; return true;
        }
        return false;
    }
}
