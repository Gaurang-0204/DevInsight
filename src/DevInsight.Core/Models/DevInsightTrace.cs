using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevInsight.Core.Models
{
    /// <summary>
    /// Holds all captured data for a single HTTP request.
    /// Created at the start of a request and completed at the end.
    /// </summary>
    public sealed class DevInsightTrace
    {
        /// <summary>
        /// Globally unique identifier for this trace.
        /// Matches the X-DevInsight-TraceId response header.
        /// </summary>
        public string TraceId { get; } = Guid.NewGuid().ToString("N");

        /// <summary>The HTTP request path. E.g. "/api/orders/42"</summary>
        public required string RequestPath { get; init; }

        /// <summary>The HTTP method. E.g. "GET", "POST".</summary>
        public required string HttpMethod { get; init; }

        /// <summary>UTC timestamp when the request arrived.</summary>
        public DateTimeOffset StartedAt { get; } = DateTimeOffset.UtcNow;

        /// <summary>Total request duration. Null until the request completes.</summary>
        public TimeSpan? TotalDuration { get; set; }

        /// <summary>HTTP response status code. Null until the response is written.</summary>
        public int? StatusCode { get; set; }

        /// <summary>
        /// Thread-safe ordered list of all steps within this trace.
        /// Add steps via AddStep() — never mutate this list directly.
        /// </summary>
        private readonly List<DevInsightStep> _steps = new();

        /// <summary>Read-only snapshot of all steps.</summary>
        public IReadOnlyList<DevInsightStep> Steps
        {
            get { lock (_steps) { return _steps.AsReadOnly(); } }
        }

        /// <summary>Appends a step to this trace in a thread-safe manner.</summary>
        public void AddStep(DevInsightStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            lock (_steps) { _steps.Add(step); }
        }
    }

}
