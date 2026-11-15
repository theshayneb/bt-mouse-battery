using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MouseBattery
{
    internal sealed class BatteryDevice
    {
        public string Id;
        public string Name;
        public int Level;
    }

    /// <summary>
    /// Reads the battery level Windows already knows for Bluetooth devices: the
    /// same value shown in Settings > Bluetooth &amp; devices. It is a device
    /// property (DEVPKEY_Bluetooth_Battery), so this never talks to the mouse
    /// directly and never interferes with its connection.
    /// </summary>
    internal static class BatteryReader
    {
        // DEVPKEY_Bluetooth_Battery
        private static readonly DEVPROPKEY BatteryKey =
            new DEVPROPKEY(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);

        // DEVPKEY_Device_FriendlyName, then DEVPKEY_NAME as a fallback
        private static readonly DEVPROPKEY FriendlyNameKey =
            new DEVPROPKEY(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);
        private static readonly DEVPROPKEY NameKey =
            new DEVPROPKEY(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 10);

        private const uint DIGCF_PRESENT = 0x2;
        private const uint DIGCF_ALLCLASSES = 0x4;
        private const uint DEVPROP_TYPE_BYTE = 0x3;
        private const uint DEVPROP_TYPE_STRING = 0x12;
        private static readonly IntPtr InvalidHandle = new IntPtr(-1);

        public static List<BatteryDevice> ReadAll()
        {
            var found = new List<BatteryDevice>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            IntPtr set = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
            if (set == InvalidHandle)
            {
                return found;
            }

            try
            {
                var buffer = new byte[1024];
                for (uint i = 0; ; i++)
                {
                    var info = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA)) };
                    if (!SetupDiEnumDeviceInfo(set, i, ref info))
                    {
                        break;
                    }

                    uint type;
                    int size = GetProperty(set, ref info, BatteryKey, buffer, out type);
                    if (size < 1 || type != DEVPROP_TYPE_BYTE)
                    {
                        continue;
                    }

                    int level = buffer[0];
                    if (level > 100)
                    {
                        continue;
                    }

                    string name = GetString(set, ref info, FriendlyNameKey, buffer)
                                  ?? GetString(set, ref info, NameKey, buffer)
                                  ?? "Bluetooth device";

                    // A device can expose the value on more than one node; keep one.
                    if (!seenNames.Add(name))
                    {
                        continue;
                    }

                    found.Add(new BatteryDevice { Id = GetInstanceId(set, ref info) ?? name, Name = name, Level = level });
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }

            return found;
        }

        private static int GetProperty(IntPtr set, ref SP_DEVINFO_DATA info, DEVPROPKEY key, byte[] buffer, out uint type)
        {
            uint required;
            if (!SetupDiGetDevicePropertyW(set, ref info, ref key, out type, buffer, (uint)buffer.Length, out required, 0))
            {
                return -1;
            }
            return (int)required;
        }

        private static string GetString(IntPtr set, ref SP_DEVINFO_DATA info, DEVPROPKEY key, byte[] buffer)
        {
            uint type;
            int size = GetProperty(set, ref info, key, buffer, out type);
            if (size < 2 || type != DEVPROP_TYPE_STRING)
            {
                return null;
            }
            string value = Encoding.Unicode.GetString(buffer, 0, size).TrimEnd('\0').Trim();
            return value.Length == 0 ? null : value;
        }

        private static string GetInstanceId(IntPtr set, ref SP_DEVINFO_DATA info)
        {
            var sb = new StringBuilder(512);
            uint required;
            return SetupDiGetDeviceInstanceIdW(set, ref info, sb, (uint)sb.Capacity, out required) ? sb.ToString() : null;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;

            public DEVPROPKEY(Guid fmtid, uint pid)
            {
                this.fmtid = fmtid;
                this.pid = pid;
            }
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string enumerator, IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr deviceInfoSet, uint memberIndex, ref SP_DEVINFO_DATA deviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiGetDevicePropertyW(
            IntPtr deviceInfoSet,
            ref SP_DEVINFO_DATA deviceInfoData,
            ref DEVPROPKEY propertyKey,
            out uint propertyType,
            byte[] propertyBuffer,
            uint propertyBufferSize,
            out uint requiredSize,
            uint flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiGetDeviceInstanceIdW(
            IntPtr deviceInfoSet,
            ref SP_DEVINFO_DATA deviceInfoData,
            StringBuilder deviceInstanceId,
            uint deviceInstanceIdSize,
            out uint requiredSize);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);
    }
}
