using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models;
public struct Code(ulong bits, uint lenght) {
    public ulong Bits { get; set; } = bits;
    public uint Length { get; set; } = lenght;
}