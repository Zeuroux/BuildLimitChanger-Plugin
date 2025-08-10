using System.Runtime.InteropServices;

namespace BuildLimitChanger {
    public class DimensionHook(BuildLimitChangerConfig Config) {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate long TargetFunction(
            IntPtr d, IntPtr l, uint id, int range, IntPtr s, IntPtr label
        );

        private TargetFunction? _original;
        private IntPtr _originalAddress;
        private IntPtr _hookAddress;
        private byte[]? _originalBytes;
        private GCHandle _delegateHandle;

        public void SetupHook(IntPtr functionAddr) {
            _originalAddress = functionAddr;
            var hookDelegate = new TargetFunction(HookedFunction);
            _delegateHandle = GCHandle.Alloc(hookDelegate);
            _hookAddress = Marshal.GetFunctionPointerForDelegate(hookDelegate);
            _originalBytes = new byte[14];
            Marshal.Copy(functionAddr, _originalBytes, 0, 14);
            CreateTrampoline();
            InstallHook();
        }

        private void CreateTrampoline() {
            IntPtr trampolineAddr = VirtualAlloc(IntPtr.Zero, 64, 0x1000 | 0x2000, 0x40);
            if (trampolineAddr == IntPtr.Zero)
                throw new Exception("Failed to allocate trampoline memory");
            Marshal.Copy(_originalBytes!, 0, trampolineAddr, _originalBytes!.Length);
            byte[] jumpBack = CreateAbsoluteJump(_originalAddress + _originalBytes.Length);
            Marshal.Copy(jumpBack, 0, trampolineAddr + _originalBytes.Length, jumpBack.Length);
            _original = Marshal.GetDelegateForFunctionPointer<TargetFunction>(trampolineAddr);
        }

        private void InstallHook() {
            byte[] hookJump = CreateAbsoluteJump(_hookAddress);
            VirtualProtect(_originalAddress, (uint)hookJump.Length, 0x40, out uint oldProtect);
            Marshal.Copy(hookJump, 0, _originalAddress, hookJump.Length);
            VirtualProtect(_originalAddress, (uint)hookJump.Length, oldProtect, out _);
        }

        private static byte[] CreateAbsoluteJump(IntPtr target) {
            return [
                0x48, 0xB8,
                (byte)(target.ToInt64() & 0xFF),
                (byte)((target.ToInt64() >> 8) & 0xFF),
                (byte)((target.ToInt64() >> 16) & 0xFF),
                (byte)((target.ToInt64() >> 24) & 0xFF),
                (byte)((target.ToInt64() >> 32) & 0xFF),
                (byte)((target.ToInt64() >> 40) & 0xFF),
                (byte)((target.ToInt64() >> 48) & 0xFF),
                (byte)((target.ToInt64() >> 56) & 0xFF),
                0xFF, 0xE0
            ];
        }

        public void RemoveHook() {
            if (_originalBytes != null && _originalAddress != IntPtr.Zero) {
                VirtualProtect(_originalAddress, (uint)_originalBytes.Length, 0x40, out uint oldProtect);
                Marshal.Copy(_originalBytes, 0, _originalAddress, _originalBytes.Length);
                VirtualProtect(_originalAddress, (uint)_originalBytes.Length, oldProtect, out _);
            }

            if (_delegateHandle.IsAllocated) {
                _delegateHandle.Free();
            }
        }

        private long HookedFunction(IntPtr d, IntPtr l, uint id, int range, IntPtr s, IntPtr label) {
            var new_range = range;
            var dimension_name = PtrToStr(label);
            switch (dimension_name) {
                case "Overworld":
                    var overworldMax = Config.OverworldMax;
                    var overworldMin = Config.OverworldMin;
                    new_range = CombineHex(Aligned(overworldMax, true), Aligned(overworldMin, false));
                    break;
                case "Nether":
                    var netherMax = Config.NetherMax;
                    var netherMin = Config.NetherMin;
                    new_range = CombineHex(Aligned(netherMax, true), Aligned(netherMin, false));
                    break;
                case "The End":
                    var endMax = Config.EndMax;
                    var endMin = Config.EndMin;
                    new_range = CombineHex(Aligned(endMax, true), Aligned(endMin, false));
                    break;
            }
            if (new_range != range)
                Console.WriteLine($"Changing height range of {dimension_name} from 0x{range:x} to 0x{new_range:x}");
            return _original!(d, l, id, new_range, s, label);
        }
        public static int CombineHex(short max, short min) {
            return (max << 16) | ((ushort)min);
        }
        public static (short Max, short Min) SplitHex(int combined) {
            return ((short)(combined >> 16), (short)(combined & 0xFFFF));
        }

        private static short Aligned(int val, bool up) {
            short r = (short)((short)val % 16);
            if (r == 0) return (short)val;
            var newval = (short)(up ? val + (16 - r) : val - r);
            Console.WriteLine($"{val} is not divisible by 16, aligning to {newval}");
            return newval;
        }

        public static string PtrToStr(IntPtr ptr) => Marshal.PtrToStringAnsi(IntPtr.Add(ptr, 0)) ?? "";


        [DllImport("kernel32.dll")]
        private static extern IntPtr VirtualAlloc(IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll")]
        private static extern bool VirtualProtect(IntPtr lpAddress, uint dwSize, uint flNewProtect, out uint lpflOldProtect);
    }
}