using Iced.Intel;

namespace BuildLimitChanger {
    internal static class Finder {
        private static ulong? FindMaxLessThan(List<ulong> values, ulong target) {
            var filtered = values.Where(v => v < target);
            return filtered.Any() ? filtered.Max() : null;
        }
        const ulong TARGET_IMMEDIATE = 0x42100000;

        public static ulong? GetDimensionConstructor(byte[] data, ulong baseAddress) {
            bool seenRet = false;
            var possibleFnStarts = new List<ulong>();
            ulong? lastPossibleWaterMobCap = null;
            ulong? waterMobCap = null;
            ulong closestDistance = ulong.MaxValue;

            var decoder = Decoder.Create(64, new ByteArrayCodeReader(data), DecoderOptions.NoInvalidCheck);
            decoder.IP = baseAddress;
            var endRip = decoder.IP + (uint)data.Length;

            while (decoder.IP < endRip) {
                decoder.Decode(out Instruction instruction);
                switch (instruction.Mnemonic) {
                    case Mnemonic.Ret:
                        seenRet = true;
                        break;

                    case Mnemonic.Mov:
                        if (instruction.OpCount > 1 && instruction.Op1Kind == OpKind.Immediate32 && instruction.Immediate32 == TARGET_IMMEDIATE) {
                            ulong addr = instruction.IP;
                            if (lastPossibleWaterMobCap.HasValue) {
                                ulong dist = addr - lastPossibleWaterMobCap.Value;
                                if (dist < closestDistance) {
                                    closestDistance = dist;
                                    waterMobCap = addr;
                                }
                            }
                            lastPossibleWaterMobCap = addr;
                        }
                        break;

                    case Mnemonic.Push when seenRet:
                        possibleFnStarts.Add(instruction.IP);
                        seenRet = false;
                        break;

                    default:
                        break;
                }
            }

            if (!waterMobCap.HasValue) {
                Console.WriteLine("Failed to find water mob cap in the .text section.");
                return null;
            }

            var DimensionConstructor = FindMaxLessThan(possibleFnStarts, waterMobCap.Value);

            if (!DimensionConstructor.HasValue) {
                Console.WriteLine("Failed to find dimension constructor in the .text section.");
                return null;
            }

            return DimensionConstructor;
        }
    }
}