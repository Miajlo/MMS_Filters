using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models; 
public enum FilterType {
    NONE = 0,
    SHARPEN,
    PIXELATE,
    KUWAHARA,
    CONTRAST
}

public enum Result : byte {
    SUCCESS,
    WARNING,
    ERROR
}
