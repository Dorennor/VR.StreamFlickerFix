using System.Buffers.Binary;
using System.IO;

using VR.StreamFlickerFix.Native;

namespace VR.StreamFlickerFix.Helpers
{
    /// <summary>Loads icons from inside the exe, so that the published app stays a single file.</summary>
    internal static class EmbeddedIcon
    {
        private const int HeaderSize = 6;
        private const int EntrySize = 16;
        private const int IconFormatVersion = 0x00030000;

        /// <returns>An icon handle to pass to DestroyIcon, or 0 if it could not be loaded.</returns>
        public static nint Load(string resourceName, int size)
        {
            using Stream? stream = typeof(EmbeddedIcon).Assembly.GetManifestResourceStream(resourceName);

            if (stream is null)
                return 0;

            byte[] file = new byte[stream.Length];
            stream.ReadExactly(file);
            ReadOnlySpan<byte> image = FindBestImage(file, size);

            return NativeMethods.CreateIconFromResourceEx(image, image.Length, fIcon: true, IconFormatVersion, size, size, 0);
        }

        /// <summary>Scaling down looks better than scaling up, so this prefers the smallest image that is large enough.</summary>
        private static ReadOnlySpan<byte> FindBestImage(ReadOnlySpan<byte> file, int size)
        {
            int count = BinaryPrimitives.ReadUInt16LittleEndian(file[4..]);
            ReadOnlySpan<byte> best = file[HeaderSize..];
            int bestWidth = 0;

            for (int i = 0; i < count; i++)
            {
                ReadOnlySpan<byte> entry = file.Slice(HeaderSize + (i * EntrySize), EntrySize);
                int width = entry[0];

                // A width of 0 means 256 in the ICO format.
                if (width == 0)
                    width = 256;

                if (IsBetterWidth(width, bestWidth, size))
                {
                    bestWidth = width;
                    best = entry;
                }
            }

            int length = BinaryPrimitives.ReadInt32LittleEndian(best[8..]);
            int offset = BinaryPrimitives.ReadInt32LittleEndian(best[12..]);

            return file.Slice(offset, length);
        }

        private static bool IsBetterWidth(int width, int bestWidth, int size)
        {
            if (bestWidth < size)
                return width > bestWidth;

            return width >= size && width < bestWidth;
        }
    }
}
