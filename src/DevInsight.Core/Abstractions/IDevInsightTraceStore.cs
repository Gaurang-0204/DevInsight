using DevInsight.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevInsight.Core.Abstractions
{
    /// <summary>
    /// Abstraction over the DevInsight trace storage mechanism.
    /// Implementations must be thread-safe for concurrent HTTP requests.
    /// </summary>
    public interface IDevInsightTraceStore
    {
        /// <summary>
        /// Begins a new trace for the current async execution context.
        /// Must be called once at the start of each HTTP request.
        /// </summary>
        DevInsightTrace BeginTrace(string requestPath, string httpMethod);

        /// <summary>
        /// Retrieves the active trace for the current async execution context.
        /// Returns null if no trace has been begun on this context.
        /// </summary>
        DevInsightTrace? GetCurrentTrace();

        /// <summary>
        /// Marks the current trace as complete and persists it to the store.
        /// Must be called once at the end of each HTTP request.
        /// </summary>
        void EndTrace(int statusCode);

        /// <summary>
        /// Retrieves recent completed traces for the Debug API endpoint.
        /// Returns traces ordered newest-first, up to <paramref name="count"/>.
        /// </summary>
        IReadOnlyList<DevInsightTrace> GetRecentTraces(int count = 50);

        /// <summary>
        /// Retrieves a specific trace by its TraceId.
        /// Returns null if not found.
        /// </summary>
        DevInsightTrace? GetTrace(string traceId);
    }

}
