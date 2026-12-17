using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    internal class UploadProgressStream : Stream
    {
        private readonly Stream _source;
        private readonly long _length;
        private readonly Action<int> _report;
        private long _read;
        private int _percent;

        private UploadProgressStream(Stream source, long length, Action<int> report)
        {
            _source = source;
            _length = length;
            _report = report;
        }

        internal static Stream Wrap(Stream source, Action<int>? report)
        {
            if (report is null) { return source; }
            long? remaining = source.CanSeek
                ? source.Length - source.Position
                : (source as ResponseContentStream)?.RemainingLength;
            if (remaining is long length && length > 0)
            {
                return new UploadProgressStream(source, length, report);
            }
            return source;
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            ReportRead(_source.Read(buffer, offset, count));

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReportRead(await _source.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false));

        private int ReportRead(int count)
        {
            _read += count;
            int percent = (int)(_read * 100d / _length);
            if (percent > _percent && percent < 100)
            {
                _percent = percent;
                ReportProgress(_report, percent);
            }
            return count;
        }

        internal static void ReportProgress(Action<int>? report, int percent)
        {
            try
            {
                report?.Invoke(percent);
            }
            catch (Exception ex)
            {
                Trace.TraceError("Upload progress callback failed at {0}%: {1}", percent, ex.Message);
            }
        }

        public override bool CanRead => _source.CanRead;
        public override bool CanSeek => _source.CanSeek;
        public override bool CanWrite => false;
        public override long Length => _source.Length;
        public override long Position { get => _source.Position; set => _source.Position = value; }
        public override long Seek(long offset, SeekOrigin origin) => _source.Seek(offset, origin);
        public override void Flush() { }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _source.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
