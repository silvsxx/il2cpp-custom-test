using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Il2CppDumper
{
    internal static class CustomMetadataAdapter
    {
        private const uint Magic = 0xFAB11BAF;
        private const int MetadataVersion = 29;
        private const int ExpectedSize = 0x2369774;

        private readonly struct Region
        {
            public readonly int Offset;
            public readonly int Size;
            public Region(int offset, int size) { Offset = offset; Size = size; }
        }

        private static readonly Region[] Regions =
        {
            new Region(0x100, 0x97FAA0), new Region(0x97FBA0, 0x20855C),
            new Region(0xB880FC, 0x18E40), new Region(0xBA0F3C, 0x225534),
            new Region(0xDC6470, 0x13700), new Region(0xDD9B70, 0x2B324),
            new Region(0xE04E94, 0x233758), new Region(0x10385EC, 0xFB460),
            new Region(0x1133A4C, 0x5EE18), new Region(0x1192864, 0x3D6C),
            new Region(0x11965D0, 0x267964), new Region(0x13FDF34, 0x0),
            new Region(0x13FDF34, 0x24564), new Region(0x1422498, 0x56C0),
            new Region(0x1427B58, 0x4EB350), new Region(0x1912EA8, 0x23C58),
            new Region(0x1936B00, 0x143C8), new Region(0x194AEC8, 0x2F70),
            new Region(0x194DE38, 0x317B0), new Region(0x197F5E8, 0x3E88),
            new Region(0x1983470, 0x33BB50), new Region(0x1CBEFC0, 0x209C),
            new Region(0x1CC105C, 0x129828), new Region(0x1DEA884, 0x81448),
            new Region(0x1E6BCCC, 0x3638), new Region(0x1E6F304, 0x77184),
            new Region(0x1EE6488, 0x1C870), new Region(0x1F02CF8, 0x5DD54),
            new Region(0x1F60A4C, 0x9960), new Region(0x1F6A3AC, 0x3FF3C8),
            new Region(0x2369774, 0x0)
        };

        private static readonly string[] HeaderOrder =
        {
            "stringLiteral", "stringLiteralData", "string", "events", "properties",
            "methods", "parameterDefaultValues", "fieldDefaultValues",
            "fieldAndParameterDefaultValueData", "fieldMarshaledSizes", "parameters",
            "fields", "genericParameters", "genericParameterConstraints",
            "genericContainers", "nestedTypes", "interfaces", "vtableMethods",
            "interfaceOffsets", "typeDefinitions", "images", "assemblies", "fieldRefs",
            "referencedAssemblies", "attributeData", "attributeDataRange",
            "unresolvedVirtualCallParameterTypes", "unresolvedVirtualCallParameterRanges",
            "windowsRuntimeTypeNames", "windowsRuntimeStrings", "exportedTypeDefinitions"
        };

        private static readonly Dictionary<string, int> RegionFor = new()
        {
            ["stringLiteral"] = 23, ["stringLiteralData"] = 1, ["string"] = 14,
            ["events"] = 28, ["properties"] = 22, ["methods"] = 0,
            ["parameterDefaultValues"] = 25, ["fieldDefaultValues"] = 12,
            ["fieldAndParameterDefaultValueData"] = 27, ["parameters"] = 20,
            ["fields"] = 3, ["genericParameters"] = 18,
            ["genericParameterConstraints"] = 17, ["genericContainers"] = 26,
            ["nestedTypes"] = 16, ["interfaces"] = 4, ["vtableMethods"] = 10,
            ["interfaceOffsets"] = 8, ["typeDefinitions"] = 29,
            ["fieldRefs"] = 19, ["exportedTypeDefinitions"] = 21
        };

        public static bool IsSupportedCustomMetadata(byte[] data)
        {
            if (data == null || data.Length != ExpectedSize || data.Length < 0x100)
                return false;
            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0, 4)) == Magic)
                return false;

            var available = new Dictionary<uint, int>();
            for (int i = 0; i < 64; i++)
            {
                uint value = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(i * 4, 4));
                available.TryGetValue(value, out int count);
                available[value] = count + 1;
            }

            foreach (var region in Regions)
            {
                if (region.Offset < 0 || region.Size < 0 ||
                    (long)region.Offset + region.Size > data.Length)
                    return false;
                if (!Consume(available, (uint)region.Offset) ||
                    !Consume(available, (uint)region.Size))
                    return false;
            }

            for (int i = 1; i < Regions.Length; i++)
                if (Regions[i - 1].Offset + Regions[i - 1].Size != Regions[i].Offset)
                    return false;

            return available.Count == 2 &&
                   available.TryGetValue(0x343FF, out int firstTag) && firstTag == 1 &&
                   available.TryGetValue(0x8AD0F, out int secondTag) && secondTag == 1;
        }

        private static bool Consume(Dictionary<uint, int> available, uint value)
        {
            if (!available.TryGetValue(value, out int count) || count == 0)
                return false;
            if (count == 1) available.Remove(value);
            else available[value] = count - 1;
            return true;
        }

        public static byte[] Normalize(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.Length >= 4 &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0, 4)) == Magic)
                return data;
            if (!IsSupportedCustomMetadata(data))
                throw new InvalidDataException("Unsupported custom IL2CPP metadata layout. This adapter targets the analyzed Rec Room 2024 build.");

            var body = (byte[])data.Clone();
            Region typeDefs = Regions[29];
            int typeCount = typeDefs.Size / 88;
            int genericContainerCount = Regions[26].Size / 16;
            int repaired = 0;

            for (int i = 0; i < typeCount; i++)
            {
                int fieldOffset = typeDefs.Offset + i * 88 + 24;
                int value = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(fieldOffset, 4));
                if (value != -1 && (value < 0 || value >= genericContainerCount))
                {
                    BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(fieldOffset, 4), -1);
                    repaired++;
                }
            }

            const int imageSize = 40;
            const int assemblySize = 64;
            uint imageOffset = checked((uint)body.Length);
            uint assemblyOffset = checked(imageOffset + imageSize);

            var pairs = new Dictionary<string, (uint Offset, int Size)>();
            foreach (var entry in RegionFor)
            {
                Region region = Regions[entry.Value];
                pairs[entry.Key] = (checked((uint)region.Offset), region.Size);
            }
            pairs["images"] = (imageOffset, imageSize);
            pairs["assemblies"] = (assemblyOffset, assemblySize);

            // Original image partitions and attribute token ownership are custom-layout.
            // Leave those optional tables empty rather than fabricate incorrect attributes.
            pairs["fieldMarshaledSizes"] = (0, 0);
            pairs["referencedAssemblies"] = (0, 0);
            pairs["attributeData"] = (0, 0);
            pairs["attributeDataRange"] = (0, 0);
            pairs["unresolvedVirtualCallParameterTypes"] = (0, 0);
            pairs["unresolvedVirtualCallParameterRanges"] = (0, 0);
            pairs["windowsRuntimeTypeNames"] = (0, 0);
            pairs["windowsRuntimeStrings"] = (0, 0);

            using var headerStream = new MemoryStream();
            using (var writer = new BinaryWriter(headerStream, Encoding.UTF8, true))
            {
                writer.Write(Magic);
                writer.Write(MetadataVersion);
                foreach (string name in HeaderOrder)
                {
                    var pair = pairs[name];
                    writer.Write(pair.Offset);
                    writer.Write(pair.Size);
                }
            }
            if (headerStream.Length != 0x100)
                throw new InvalidDataException("Internal error: reconstructed metadata header is not 0x100 bytes.");

            var output = new byte[body.Length + imageSize + assemblySize];
            Buffer.BlockCopy(body, 0, output, 0, body.Length);
            using (var outputStream = new MemoryStream(output))
            {
                outputStream.Position = body.Length;
                using var writer = new BinaryWriter(outputStream);
                WriteSyntheticImage(writer, typeCount);
                WriteSyntheticAssembly(writer);
            }
            Buffer.BlockCopy(headerStream.ToArray(), 0, output, 0, 0x100);

            Console.WriteLine($"Detected Rec Room custom metadata; normalized to IL2CPP v{MetadataVersion}.");
            Console.WriteLine($"Recovered {typeCount:N0} types; repaired {repaired:N0} generic-container indices.");
            Console.WriteLine("Reduced mode: one synthetic Assembly-CSharp image; custom attributes omitted.");
            return output;
        }

        private static void WriteSyntheticImage(BinaryWriter writer, int typeCount)
        {
            writer.Write(0u); writer.Write(0); writer.Write(0); writer.Write((uint)typeCount);
            writer.Write(0); writer.Write(0u); writer.Write(-1); writer.Write(1u);
            writer.Write(0); writer.Write(0u);
        }

        private static void WriteSyntheticAssembly(BinaryWriter writer)
        {
            writer.Write(0); writer.Write(1u); writer.Write(0); writer.Write(0);
            writer.Write(20u); writer.Write(0u); writer.Write(0u); writer.Write(0u);
            writer.Write(0); writer.Write(0u);
            writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
            writer.Write(new byte[8]);
        }
    }
}
