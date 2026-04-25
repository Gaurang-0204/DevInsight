using DevInsight.Core.Abstractions;
using DevInsight.Core.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevInsight.Core.Storage
{
    /// <summary>
    /// Thread-safe, AsyncLocal-backed implementation of IDevInsightTraceStore.
    ///
    /// AsyncLocal<T> ensures each HTTP request has its own isolated trace context,
    /// even when requests run concurrently on multiple thread pool threads.
    /// This is the same mechanism ASP.NET Core uses for IHttpContextAccessor.
    ///
    /// Completed traces are stored in a bounded ConcurrentDictionary so the
    /// Debug API can retrieve them across requests.
    /// </summary>
    public sealed class DevInsightTraceStore : IDevInsightTraceStore
    {
        // One trace per async execution context — completely isolated per request
        private static readonly AsyncLocal<DevInsightTrace?> _current = new();

        // Bounded cross-request store — newest traces at the front
        private readonly ConcurrentDictionary<string, DevInsightTrace> _completed = new();

        // Maximum number of completed traces to retain in memory
        private readonly int _maxTraces;

        // Insertion-ordered list of trace IDs for eviction (oldest-first)
        private readonly Queue<string> _order = new();
        private readonly object _orderLock = new();

        public DevInsightTraceStore(int maxTraces = 50)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(maxTraces, 1);
            _maxTraces = maxTraces;
        }

        /// <inheritdoc/>
        public DevInsightTrace BeginTrace(string requestPath, string httpMethod)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(httpMethod);

            var trace = new DevInsightTrace
            {
                RequestPath = requestPath,
                HttpMethod = httpMethod.ToUpperInvariant(),
            };

            // Bind trace to the current async execution context
            _current.Value = trace;
            return trace;
        }

        /// <inheritdoc/>
        public DevInsightTrace? GetCurrentTrace() => _current.Value;

        /// <inheritdoc/>
        public void EndTrace(int statusCode)
        {
            var trace = _current.Value;
            if (trace is null) return;

            trace.TotalDuration = DateTimeOffset.UtcNow - trace.StartedAt;
            trace.StatusCode = statusCode;

            // Move to completed store with bounded eviction
            lock (_orderLock)
            {
                if (_order.Count >= _maxTraces)
                {
                    var oldest = _order.Dequeue();
                    _completed.TryRemove(oldest, out _);
                }
                _completed[trace.TraceId] = trace;
                _order.Enqueue(trace.TraceId);
            }

            // Clear current context — prevents memory leaks on long-lived threads
            _current.Value = null;
        }

        /// <inheritdoc/>
        public IReadOnlyList<DevInsightTrace> GetRecentTraces(int count = 50)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

            lock (_orderLock)
            {
                return _order
                    .Reverse()                          // newest first
                    .Take(count)
                    .Select(id => _completed[id])
                    .ToList()
                    .AsReadOnly();
            }
        }

        /// <inheritdoc/>
        public DevInsightTrace? GetTrace(string traceId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(traceId);
            _completed.TryGetValue(traceId, out var trace);
            return trace;
        }
    }

}
