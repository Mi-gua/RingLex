using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ring
{
    internal class Entry
    {
        public string Word, Phonetic, Meaning;
    }

    // Only the sparse directory lives in memory; one compressed page per search.
    internal static class Lexicon
    {
        private const int Magic = 0x3144584C; // LXD1
        private static readonly string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "words.bin");
        private static readonly Lazy<Directory> cache = new Lazy<Directory>(Load);
        private class Directory
        {
            internal string[] Keys;
            internal int[] Offsets;
        }

        private static Directory Load()
        {
            using (var input = new BinaryReader(File.OpenRead(PathName)))
            {
                if (input.ReadInt32() != Magic) throw new InvalidDataException();
                int index = input.ReadInt32();
                if (index < 8 || index >= input.BaseStream.Length) throw new InvalidDataException();
                input.BaseStream.Position = index;
                int n = input.ReadInt32();
                if (n < 1 || n > 65536) throw new InvalidDataException();
                var dir = new Directory { Keys = new string[n], Offsets = new int[n + 1] };
                for (int i = 0; i < n; ++i)
                {
                    dir.Keys[i] = input.ReadString();
                    dir.Offsets[i] = input.ReadInt32();
                    if (dir.Offsets[i] < 8 || dir.Offsets[i] >= index) throw new InvalidDataException();
                }
                dir.Offsets[n] = index;
                return dir;
            }
        }

        private static string Find(string key, Stream file, Directory dir)
        {
            int pos = Array.BinarySearch(dir.Keys, key, StringComparer.Ordinal);
            if (pos < 0) pos = ~pos - 1;
            if (pos < 0) return null;
            int bytes = dir.Offsets[pos + 1] - dir.Offsets[pos];
            if (bytes <= 0 || bytes > 262144) return null;
            file.Position = dir.Offsets[pos];
            byte[] page = new BinaryReader(file, Encoding.UTF8, true).ReadBytes(bytes);
            using (var raw = new MemoryStream(page))
            using (var zip = new DeflateStream(raw, CompressionMode.Decompress))
            using (var reader = new StreamReader(zip, Encoding.UTF8))
            {
                string line;
                string needle = key + "\t";
                while ((line = reader.ReadLine()) != null)
                    if (line.StartsWith(needle, StringComparison.Ordinal)) return line.Substring(needle.Length);
            }
            return null;
        }

        public static Entry Lookup(string word)
        {
            if (String.IsNullOrWhiteSpace(word) || word.Length > 128) return null;
            string key = word.Trim().Trim('“', '”', '"', '‘', '’', '\'', ':', ',', '.', '?', '!', ';')
                .Replace('’', '\'').Replace('‐', '-').Replace('‑', '-').Replace('\u00A0', ' ').ToLowerInvariant();
            if (key.EndsWith("'s", StringComparison.Ordinal) && key.Length > 3) key = key.Substring(0, key.Length - 2);
            if (key.Length == 0) return null;
            try
            {
                Directory dir = cache.Value;
                using (var file = File.OpenRead(PathName))
                {
                    string value = Find(key, file, dir);
                    if (value == null && key.IndexOf('-') >= 0) value = Find(key.Replace('-', ' '), file, dir);
                    if (value == null && key.IndexOf(' ') >= 0) value = Find(key.Replace(' ', '-'), file, dir);
                    if (value == null) return null;
                    if (value[0] == '=') value = Find(value.Substring(1), file, dir);
                    if (String.IsNullOrEmpty(value)) return null;
                    string[] fields = value.Split('\t');
                    if (fields.Length != 3) return null;
                    return new Entry { Word = fields[0], Phonetic = fields[1], Meaning = fields[2].Replace("\\n", "\n") };
                }
            }
            catch (Exception ex)
            {
                if (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is FormatException || ex is ArgumentException || ex is IndexOutOfRangeException) return null;
                throw;
            }
        }
    }
}
