using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    internal class ResponseContentStream : Stream
    {
        private readonly Stream _innerStream;
        private readonly HttpResponseMessage _response;
        private readonly TimeSpan _readTimeout;
        private long _bytesRead;
        private bool _disposed;

        internal long? RemainingLength => _response.Content.Headers.ContentLength - _bytesRead;

        public ResponseContentStream(Stream innerStream, HttpResponseMessage response, TimeSpan readTimeout)
        {
            _innerStream = innerStream ?? throw new ArgumentNullException(nameof(innerStream));
            _response = response ?? throw new ArgumentNullException(nameof(response));
            _readTimeout = readTimeout;
        }

        public override bool CanRead => !_disposed && _innerStream.CanRead;

        public override bool CanSeek => !_disposed && _innerStream.CanSeek;

        public override bool CanWrite => !_disposed && _innerStream.CanWrite;

        public override long Length => _innerStream.Length;

        public override long Position
        {
            get => _innerStream.Position;
            set => _innerStream.Position = value;
        }

        public override void Flush()
        {
            _innerStream.Flush();
        }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            return _innerStream.FlushAsync(cancellationToken);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_readTimeout != Timeout.InfiniteTimeSpan)
            {
                return ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            }

            int read = _innerStream.Read(buffer, offset, count);
            _bytesRead += read;
            return read;
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            using CancellationTokenSource? deadline = _readTimeout == Timeout.InfiniteTimeSpan
                ? null
                : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, CancellationToken.None);
            deadline?.CancelAfter(_readTimeout);

            try
            {
                int read = await _innerStream.ReadAsync(buffer, offset, count, deadline?.Token ?? cancellationToken).ConfigureAwait(false);
                _bytesRead += read;
                return read;
            }
            catch (OperationCanceledException ex) when (deadline?.IsCancellationRequested == true && !cancellationToken.IsCancellationRequested)
            {
                TimeoutException timeout = new TimeoutException("The Mattermost file read timed out.", ex);
                Trace.TraceWarning(timeout.Message);
                throw timeout;
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            _innerStream.Write(buffer, offset, count);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return _innerStream.WriteAsync(buffer, offset, count, cancellationToken);
        }

#if NETSTANDARD2_1
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return _innerStream.WriteAsync(buffer, cancellationToken);
        }
#endif

        public override long Seek(long offset, SeekOrigin origin)
        {
            return _innerStream.Seek(offset, origin);
        }

        public override void SetLength(long value)
        {
            _innerStream.SetLength(value);
        }

#if NETSTANDARD2_1
        public override async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                await _innerStream.DisposeAsync().ConfigureAwait(false);
            }
            finally
            {
                _response.Dispose();
            }
        }
#endif

        protected override void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (disposing)
            {
                try
                {
                    _innerStream.Dispose();
                }
                finally
                {
                    _response.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
