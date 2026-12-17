using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace stlink_gui
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct StlinkDevInfo
    {
        public uint ChipId;
        public uint CoreId;
        public uint FlashBase;
        public uint FlashSize;
        public uint SramSize;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string DevType;
    }

    public static class StlinkNative
    {
        private const string DllName = "stlink_wrapper.dll";

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void wrap_init_chipids();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr wrap_open_usb();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void wrap_close(IntPtr sl);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void wrap_get_dev_info(IntPtr sl, out StlinkDevInfo info);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int wrap_read_flash_chunk(IntPtr sl, uint addr, byte[] dst, ushort len);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int wrap_write_flash(IntPtr sl, byte[] data, uint size, uint addr);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int wrap_erase_mass(IntPtr sl);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void wrap_reset(IntPtr sl);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int wrap_parse_ihex([MarshalAs(UnmanagedType.LPStr)] string path, out IntPtr mem, out uint size, out uint begin);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void wrap_free_mem(IntPtr ptr);
    }
}
