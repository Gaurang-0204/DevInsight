using DevInsight.Core.Models;
using DevInsight.Core.Storage;
using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DevInsight.Core.Tests.StorageTest
{
    public sealed class DevInsightTraceStoreTests
    {
        // ── Test 1: Basic lifecycle ──────────────────────────────────────
        [Fact]
        public void BeginTrace_SetsCurrentTrace_OnSameContext()
        {
            var store = new DevInsightTraceStore();

            var trace = store.BeginTrace("/api/orders", "GET");

            store.GetCurrentTrace().Should().BeSameAs(trace);
            trace.RequestPath.Should().Be("/api/orders");
            trace.HttpMethod.Should().Be("GET");
            trace.TraceId.Should().NotBeNullOrWhiteSpace();
        }

        // ── Test 2: EndTrace persists and clears ─────────────────────────
        [Fact]
        public void EndTrace_PersistsTrace_AndClearsCurrentContext()
        {
            var store = new DevInsightTraceStore();
            var trace = store.BeginTrace("/api/products", "POST");

            store.EndTrace(200);

            store.GetCurrentTrace().Should().BeNull("context should be cleared after EndTrace");
            var retrieved = store.GetTrace(trace.TraceId);
            retrieved.Should().NotBeNull();
            retrieved!.StatusCode.Should().Be(200);
            retrieved.TotalDuration.Should().BePositive();
        }

        // ── Test 3: GetRecentTraces ordering ─────────────────────────────
        [Fact]
        public void GetRecentTraces_ReturnsNewestFirst()
        {
            var store = new DevInsightTraceStore();

            store.BeginTrace("/first", "GET"); store.EndTrace(200);
            store.BeginTrace("/second", "GET"); store.EndTrace(200);
            store.BeginTrace("/third", "GET"); store.EndTrace(200);

            var recent = store.GetRecentTraces(10);

            recent[0].RequestPath.Should().Be("/third", "most recent first");
            recent[1].RequestPath.Should().Be("/second");
            recent[2].RequestPath.Should().Be("/first");
        }

        // ── Test 4: Bounded eviction ──────────────────────────────────────
        [Fact]
        public void EndTrace_EvictsOldestTrace_WhenMaxExceeded()
        {
            var store = new DevInsightTraceStore(maxTraces: 3);

            string? firstId = null;
            for (int i = 0; i < 4; i++)
            {
                var t = store.BeginTrace($"/path/{i}", "GET");
                if (i == 0) firstId = t.TraceId;
                store.EndTrace(200);
            }

            store.GetRecentTraces(10).Should().HaveCount(3, "max 3 traces retained");
            store.GetTrace(firstId!).Should().BeNull("oldest trace was evicted");
        }

        // ── Test 5: CRITICAL — Concurrent isolation ───────────────────────
        [Fact]
        public async Task BeginTrace_IsolatesTraces_AcrossConcurrentAsyncContexts()
        {
            var store = new DevInsightTraceStore();
            var barrier = new Barrier(3); // synchronise 3 tasks at the same point
            var results = new DevInsightTrace?[3];

            async Task RunRequest(int index)
            {
                var trace = store.BeginTrace($"/concurrent/{index}", "GET");

                // Wait until all 3 tasks have called BeginTrace
                barrier.SignalAndWait();

                // Yield to simulate async I/O — may resume on a different thread
                await Task.Delay(10);

                // Each context must still see its OWN trace, not another task's
                results[index] = store.GetCurrentTrace();
            }

            await Task.WhenAll(
                Task.Run(() => RunRequest(0)),
                Task.Run(() => RunRequest(1)),
                Task.Run(() => RunRequest(2))
            );

            results[0]!.RequestPath.Should().Be("/concurrent/0");
            results[1]!.RequestPath.Should().Be("/concurrent/1");
            results[2]!.RequestPath.Should().Be("/concurrent/2");

            // Verify all three are distinct objects
            results[0].Should().NotBeSameAs(results[1]);
            results[1].Should().NotBeSameAs(results[2]);
        }
    }

}
