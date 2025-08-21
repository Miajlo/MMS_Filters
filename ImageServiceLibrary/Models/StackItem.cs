using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models; 
public struct StackItem(int nodeIndex, ulong bits, uint length) {
    public int NodeIndex = nodeIndex;
    public ulong Bits = bits;
    public uint Length = length;
}
