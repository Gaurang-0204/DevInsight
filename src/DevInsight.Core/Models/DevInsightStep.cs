using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevInsight.Core.Models
{
    /// <summary>
    /// Represents a single captured event within a DevInsight trace.
    /// A step is produced by a Controller action, a Service method call,
    /// or a SQL query — all are normalised to this model.
    /// </summary>
    public sealed class DevInsightStep
    {
        /// <summary>Category of step: Controller | Service | Sql</summary>
        public required string Type { get; init; }

        /// <summary>Human-readable name. E.g. "OrdersController.GetOrder"</summary>
        public required string Name { get; init; }
        public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
        public TimeSpan? Elapsed { get; set; }
        public string? SqlText { get; init; }
        public string? Database { get; init; }
    }

}
