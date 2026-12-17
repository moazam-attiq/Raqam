using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Raqam.Api.Services.Recurring;
using Raqam.Application.Common;
using Raqam.Application.RecurringTransactions;
using Raqam.Domain.Common;
using Raqam.Domain.RecurringTransactions;
using Xunit;

namespace Raqam.Api.Tests;

/// <summary>Worker orchestration with isolated fake scopes; no global query against the real user database.</summary>
public class RecurringScheduleRunnerTests
{
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 17, 20, 0, 0, TimeSpan.Zero);
    }

    private sealed class State
    {
        public List<RecurringCandidate> Candidates { get; init; } = [];
        public List<(RecurringCandidate Candidate, Guid ScopeId)> Processed { get; } = [];
        public Func<RecurringCandidate, CancellationToken, OccurrenceResultStatus> Process { get; set; } =
            (_, _) => OccurrenceResultStatus.Generated;
        public DateOnly? ScannedDate { get; set; }
        public int DisposedQueries { get; set; }
        public int DisposedProcessors { get; set; }
    }

    private sealed class Repository(State state) : IRecurringTransactionRepository, IDisposable
    {
        public Task<IReadOnlyList<RecurringCandidate>> ListDueTodayAsync(DateOnly today, CancellationToken cancellationToken)
        {
            state.ScannedDate = today;
            return Task.FromResult<IReadOnlyList<RecurringCandidate>>(state.Candidates);
        }

        public Task<RecurringTransaction?> FindAsync(Guid userId, Guid id, CancellationToken token) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<RecurringTransaction>> ListAsync(Guid userId, CancellationToken token) =>
            throw new NotSupportedException();

        public void Add(RecurringTransaction schedule) => throw new NotSupportedException();
        public void Dispose() => state.DisposedQueries++;
    }

    private sealed class Processor(State state) : IRecurringOccurrenceProcessor, IDisposable
    {
        private readonly Guid _scopeId = Guid.NewGuid();

        public Task<RecurringOccurrenceResult> GenerateAutomaticallyAsync(RecurringCandidate candidate, CancellationToken token)
        {
            Assert.Equal(1, state.DisposedQueries);
            state.Processed.Add((candidate, _scopeId));
            return Task.FromResult(new RecurringOccurrenceResult(state.Process(candidate, token), null!));
        }

        public void Dispose() => state.DisposedProcessors++;
    }

    private static ServiceProvider Provider(State state) => new ServiceCollection()
        .AddSingleton(state)
        .AddScoped<IRecurringTransactionRepository>(sp => new Repository(sp.GetRequiredService<State>()))
        .AddScoped<IRecurringOccurrenceProcessor>(sp => new Processor(sp.GetRequiredService<State>()))
        .BuildServiceProvider();

    private static List<RecurringCandidate> Candidates(int count) =>
        Enumerable.Range(0, count).Select(_ =>
            new RecurringCandidate(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 18))).ToList();

    [Fact]
    public async Task Sweep_uses_Pakistan_date_fresh_scopes_and_continues_after_failures()
    {
        var state = new State { Candidates = Candidates(7) };
        state.Process = (candidate, _) => state.Candidates.IndexOf(candidate) switch
        {
            0 => OccurrenceResultStatus.Generated,
            1 => throw new DomainException("blocked"),
            2 => throw new ConflictException("conflicting save"),
            3 => throw new NotFoundException("reference missing"),
            4 => throw new InvalidOperationException("unexpected"),
            5 => OccurrenceResultStatus.AlreadyResolved,
            _ => OccurrenceResultStatus.NotDue,
        };
        await using var provider = Provider(state);
        var runner = new RecurringScheduleRunner(provider.GetRequiredService<IServiceScopeFactory>(),
            new FixedClock(), NullLogger<RecurringScheduleRunner>.Instance);

        var result = await runner.RunOnceAsync(CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 12, 18), state.ScannedDate);
        Assert.Equal(new RecurringSweepResult(7, 1, 1, 1, 2, 1, 1), result);
        Assert.Equal(state.Candidates, state.Processed.Select(item => item.Candidate).ToList());
        Assert.Equal(7, state.Processed.Select(item => item.ScopeId).Distinct().Count());
        Assert.Equal(7, state.DisposedProcessors);
    }

    [Fact]
    public async Task Cancellation_disposes_scope_without_attempting_later_candidates()
    {
        using var cancellation = new CancellationTokenSource();
        var state = new State { Candidates = Candidates(3) };
        state.Process = (_, token) =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            return OccurrenceResultStatus.Generated;
        };
        await using var provider = Provider(state);
        var runner = new RecurringScheduleRunner(provider.GetRequiredService<IServiceScopeFactory>(),
            new FixedClock(), NullLogger<RecurringScheduleRunner>.Instance);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunOnceAsync(cancellation.Token));
        Assert.Single(state.Processed);
        Assert.Equal(1, state.DisposedProcessors);
    }

    private sealed class BlockingRunner : IRecurringScheduleRunner
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls { get; private set; }

        public async Task<RecurringSweepResult> RunOnceAsync(CancellationToken token)
        {
            Calls++;
            Entered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new(0, 0, 0, 0, 0, 0, 0);
        }
    }

    [Fact]
    public async Task Disabled_worker_never_sweeps()
    {
        var runner = new BlockingRunner();
        using var worker = new RecurringWorker(runner, Options.Create(new RecurringWorkerOptions { Enabled = false }),
            TimeProvider.System, NullLogger<RecurringWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);
        Assert.Equal(0, runner.Calls);
    }

    [Fact]
    public async Task Enabled_worker_sweeps_immediately_and_stops_cleanly()
    {
        var runner = new BlockingRunner();
        using var worker = new RecurringWorker(runner, Options.Create(new RecurringWorkerOptions { Enabled = true }),
            TimeProvider.System, NullLogger<RecurringWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await runner.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await worker.StopAsync(stop.Token);
        Assert.Equal(1, runner.Calls);
    }
    private sealed class TransientFailureRunner : IRecurringScheduleRunner
    {
        public TaskCompletionSource Recovered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls { get; private set; }

        public async Task<RecurringSweepResult> RunOnceAsync(CancellationToken token)
        {
            if (++Calls == 1)
                throw new InvalidOperationException("scan unavailable");
            Recovered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new(0, 0, 0, 0, 0, 0, 0);
        }
    }

    [Fact]
    public async Task Failed_scan_is_retried_without_stopping_the_worker()
    {
        var runner = new TransientFailureRunner();
        // Direct unit-test options avoid waiting for the production minimum of ten seconds.
        using var worker = new RecurringWorker(runner, Options.Create(new RecurringWorkerOptions
            { Enabled = true, IntervalSeconds = 1 }), TimeProvider.System, NullLogger<RecurringWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await runner.Recovered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await worker.StopAsync(stop.Token);
        Assert.Equal(2, runner.Calls);
    }
}
