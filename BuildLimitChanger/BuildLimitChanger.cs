using OnixRuntime.Plugin;
using PeNet;
using System.Diagnostics;

namespace BuildLimitChanger {
    public class BuildLimitChanger : OnixPluginBase {
        public static BuildLimitChanger Instance { get; private set; } = null!;
        public static BuildLimitChangerConfig Config { get; private set; } = null!;
        public BuildLimitChanger(OnixPluginInitInfo initInfo) : base(initInfo) {
            Instance = this;
            // If you can clean up what the plugin leaves behind manually, please do not unload the plugin when disabling.
            base.DisablingShouldUnloadPlugin = false;
#if DEBUG
            // base.WaitForDebuggerToBeAttached();
#endif
        }
        IntPtr? functionAddress = null;
        DimensionHook hook;
        bool finishedSearch = false;
        bool enableHookOnSearchFinish = false;
        void Find() {
            var start_time = DateTime.Now;
            var modulePath = Environment.ProcessPath!;
            var peFile = new PeFile(modulePath);
            var textSection = peFile.ImageSectionHeaders?.FirstOrDefault(s => s.Name == ".text") ?? throw new Exception("Failed to find .text section in the plugin binary.");
            var size = (int)Math.Min(textSection.SizeOfRawData, textSection.VirtualSize == 0 ? textSection.SizeOfRawData : textSection.VirtualSize);
            if (size <= 0) throw new Exception(".text section has zero size.");

            byte[] textBytes = new byte[size];
            using var fs = File.OpenRead(modulePath);
            fs.Seek(textSection.PointerToRawData, SeekOrigin.Begin);
            int read = fs.Read(textBytes, 0, size);
            if (read != size) Array.Resize(ref textBytes, read);

            var processModule = Process.GetCurrentProcess().Modules.Cast<ProcessModule>().First(m => string.Equals(m.FileName, modulePath, StringComparison.OrdinalIgnoreCase));
            ulong baseVA = (ulong)processModule.BaseAddress + textSection.VirtualAddress;
            functionAddress = (IntPtr?)Finder.GetDimensionConstructor(textBytes, baseVA);
            finishedSearch = true;
            if (functionAddress == null) {
                Console.WriteLine("Failed to find the dimension constructor function address.");
                return;
            }
            var end_time = DateTime.Now;
            Console.WriteLine($"Found function address: {functionAddress:x} Took: {(end_time - start_time).TotalSeconds}s");
            if (enableHookOnSearchFinish) {
                EnableHook();
                enableHookOnSearchFinish = false;
            }
        }

        private void EnableHook() {
            if (functionAddress == null) {
                if (finishedSearch) {
                    Console.WriteLine("Function address is null, cannot setup hook.");
                } else {
                    Console.WriteLine("Function address is null, will enable hook when search finishes.");
                    enableHookOnSearchFinish = true;
                }
                return;
            }
            hook.SetupHook((nint)functionAddress);
            Console.WriteLine($"Hook enabled");
        }

        private void DisableHook() {
            if (functionAddress == null) {
                if (finishedSearch) {
                    Console.WriteLine("Function address is null, cannot remove hook.");
                } else {
                    enableHookOnSearchFinish = false;
                }
                return;
            }
            hook.RemoveHook();
            Console.WriteLine("Hook disabled");
        }

        protected override void OnLoaded() {
            Console.WriteLine($"Plugin {CurrentPluginManifest.Name} loaded!");
            Config = new BuildLimitChangerConfig(PluginDisplayModule);
            hook = new(Config);
            new Thread(Find).Start();
        }

        protected override void OnEnabled() {
            EnableHook();
        }

        protected override void OnDisabled() {
            DisableHook();
        }

        protected override void OnUnloaded() {
            // Ensure every task or thread is stopped when this function returns.
            // You can give them base.PluginEjectionCancellationToken which will be cancelled when this function returns. 
            if (functionAddress == null) {
                Console.WriteLine("Function address is null, cannot remove hook.");
                return;
            }
            hook.RemoveHook();
            Console.WriteLine("Hook removed successfully.");
            Console.WriteLine($"Plugin {CurrentPluginManifest.Name} unloaded!");
        }
    }
}