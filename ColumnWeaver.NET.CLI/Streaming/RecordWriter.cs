using System;
using System.IO;
using System.Text;

namespace ColumnWeaver.NET.CLI.Streaming
{
    /// <summary>
    /// Buffered output writer for transformed structured records.
    /// Supports writing to stdout (via provided TextWriter) or direct to a file with 64 KB buffering.
    /// </summary>
    public sealed class RecordWriter : IDisposable
    {
        private readonly TextWriter _writer;
        private readonly bool _ownsWriter;

        public RecordWriter(TextWriter writer, bool ownsWriter = false)
        {
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _ownsWriter = ownsWriter;
        }

        public static RecordWriter Create(string? outputPath, TextWriter fallbackWriter)
        {
            if (string.IsNullOrWhiteSpace(outputPath) || outputPath == "-")
            {
                return new RecordWriter(fallbackWriter, ownsWriter: false);
            }

            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 65536);
            var writer = new StreamWriter(stream, Encoding.UTF8, bufferSize: 65536);
            return new RecordWriter(writer, ownsWriter: true);
        }

        public void WriteRecord(string record)
        {
            _writer.WriteLine(record);
        }

        public void Flush()
        {
            _writer.Flush();
        }

        public void Dispose()
        {
            _writer.Flush();
            if (_ownsWriter)
            {
                _writer.Dispose();
            }
        }
    }
}
