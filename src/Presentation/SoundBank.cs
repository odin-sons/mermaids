using System;
using System.Collections.Generic;
using System.IO;

namespace Siren
{
    internal enum Cue
    {
        Song,
        Cry,
        Kiss,
        Wail,
        Rock,
        Tail,
        Dive,
        Hum,
        Snatch,
        KissA,
        NetCast,
        NetCatch,
    }

    // Only the index is resident until a listener needs a particular clip.
    internal sealed class SoundBank
    {
        internal readonly struct Entry
        {
            internal readonly int Offset,
                Samples;

            internal Entry(int offset, int samples)
            {
                Offset = offset;
                Samples = samples;
            }
        }

        internal const int Rate = 32000;

        internal static Cue SampleGroup(Cue cue, bool underwater) =>
            cue == Cue.Kiss && underwater ? Cue.KissA : cue;

        internal readonly Dictionary<Cue, List<Entry>> Groups = new Dictionary<Cue, List<Entry>>();

        internal SoundBank(Stream stream)
        {
            using var r = new BinaryReader(stream);
            if (r.ReadUInt32() != 0x32584653)
                throw new InvalidDataException("Invalid SFX bank");
            while (stream.Position < stream.Length)
            {
                var cue = (Cue)Enum.Parse(typeof(Cue), r.ReadString());
                int count = r.ReadInt32();
                if (
                    count <= 0
                    || count > Rate * 30
                    || stream.Length - stream.Position < PackedSize(count)
                )
                    throw new InvalidDataException("Invalid clip length for " + cue);
                if (!Groups.TryGetValue(cue, out var entries))
                    Groups.Add(cue, entries = new List<Entry>());
                entries.Add(new Entry((int)stream.Position, count));
                stream.Position += PackedSize(count);
            }
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
                if (!Groups.ContainsKey(cue))
                    throw new InvalidDataException("Missing " + cue);
        }

        // A mono IMA WAV block holds a predictor and 2040 low-nibble-first deltas.
        const int Block = 1024,
            PerBlock = 2041;

        static int PackedSize(int samples) => ((samples + PerBlock - 1) / PerBlock) * Block;

        static readonly int[] Change = { -1, -1, -1, -1, 2, 4, 6, 8 };
        static readonly int[] Step =
        {
            7,
            8,
            9,
            10,
            11,
            12,
            13,
            14,
            16,
            17,
            19,
            21,
            23,
            25,
            28,
            31,
            34,
            37,
            41,
            45,
            50,
            55,
            60,
            66,
            73,
            80,
            88,
            97,
            107,
            118,
            130,
            143,
            157,
            173,
            190,
            209,
            230,
            253,
            279,
            307,
            337,
            371,
            408,
            449,
            494,
            544,
            598,
            658,
            724,
            796,
            876,
            963,
            1060,
            1166,
            1282,
            1411,
            1552,
            1707,
            1878,
            2066,
            2272,
            2499,
            2749,
            3024,
            3327,
            3660,
            4026,
            4428,
            4871,
            5358,
            5894,
            6484,
            7132,
            7845,
            8630,
            9493,
            10442,
            11487,
            12635,
            13899,
            15289,
            16818,
            18500,
            20350,
            22385,
            24623,
            27086,
            29794,
            32767,
        };

        internal static float[] Decode(Stream stream, Entry entry)
        {
            using var r = new BinaryReader(stream);
            stream.Position = entry.Offset;
            var bytes = r.ReadBytes(PackedSize(entry.Samples));
            if (bytes.Length != PackedSize(entry.Samples))
                throw new EndOfStreamException();
            var samples = new float[entry.Samples];
            int pos = 0;
            for (int start = 0; start < bytes.Length; start += Block)
            {
                int value = (short)(bytes[start] | bytes[start + 1] << 8);
                int index = bytes[start + 2];
                if (index >= Step.Length)
                    throw new InvalidDataException("Invalid IMA step index");
                samples[pos++] = value / 32768f;
                for (int i = 0; i < PerBlock - 1 && pos < samples.Length; i++)
                {
                    int code = (bytes[start + 4 + i / 2] >> ((i & 1) * 4)) & 15;
                    int delta = ((2 * (code & 7) + 1) * Step[index]) >> 3;
                    value = Math.Max(
                        -32768,
                        Math.Min(32767, value + ((code & 8) == 0 ? delta : -delta))
                    );
                    index = Math.Max(0, Math.Min(88, index + Change[code & 7]));
                    samples[pos++] = value / 32768f;
                }
            }
            samples[0] = samples[samples.Length - 1] = 0;
            return samples;
        }
    }

    internal sealed class CuePicker
    {
        readonly Random random;
        readonly Dictionary<Cue, int> previous = new Dictionary<Cue, int>();

        internal CuePicker(Random random)
        {
            this.random = random;
        }

        internal int Pick(Cue cue, int count)
        {
            if (count == 1)
                return 0;
            bool skip = previous.TryGetValue(cue, out int last);
            int i = random.Next(skip ? count - 1 : count);
            if (skip && i >= last)
                i++;
            previous[cue] = i;
            return i;
        }
    }
}
