using System.Data;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.MasterData;
using HMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Services.Phase3;

/// <summary>
/// Thread-safe, concurrency-safe transactional number sequence generator for MRNs, doctor/staff codes,
/// appointment numbers, OPD registrations, queue tokens, and consultations.
/// </summary>
public sealed class NumberSequenceService : INumberSequenceService
{
    private readonly HmsDbContext _dbContext;

    public NumberSequenceService(HmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> NextFormattedNumberAsync(
        Guid hospitalId,
        string sequenceType,
        string prefix,
        string? scopeKey = null,
        int padWidth = 6,
        CancellationToken cancellationToken = default)
    {
        var next = await NextCoreAsync(hospitalId, sequenceType, prefix, scopeKey ?? "GLOBAL", cancellationToken);
        return $"{prefix}-{next.ToString().PadLeft(padWidth, '0')}";
    }

    public async Task<int> NextIntegerSequenceAsync(
        Guid hospitalId,
        string sequenceType,
        string scopeKey,
        CancellationToken cancellationToken = default)
    {
        var next = await NextCoreAsync(hospitalId, sequenceType, sequenceType, scopeKey, cancellationToken);
        return checked((int)next);
    }

    private async Task<long> NextCoreAsync(
        Guid hospitalId,
        string sequenceType,
        string prefix,
        string scopeKey,
        CancellationToken cancellationToken)
    {
        var normalizedType = sequenceType.Trim().ToUpperInvariant();
        var normalizedScope = scopeKey.Trim().ToUpperInvariant();

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var hasAmbientTx = _dbContext.Database.CurrentTransaction is not null;
            var tx = hasAmbientTx
                ? null
                : await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            try
            {
                NumberSequence? seq;
                if (_dbContext.Database.IsSqlServer())
                {
                    seq = await _dbContext.NumberSequences
                        .FromSqlInterpolated($"""
                            SELECT *
                            FROM [NumberSequences] WITH (UPDLOCK, HOLDLOCK)
                            WHERE [HospitalId] = {hospitalId}
                              AND [SequenceType] = {normalizedType}
                              AND [ScopeKey] = {normalizedScope}
                              AND [IsDeleted] = 0
                            """)
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(cancellationToken);
                }
                else
                {
                    seq = await _dbContext.NumberSequences
                        .FirstOrDefaultAsync(
                            n => n.HospitalId == hospitalId && n.SequenceType == normalizedType && n.ScopeKey == normalizedScope,
                            cancellationToken);
                }

                if (seq is null)
                {
                    seq = new NumberSequence
                    {
                        HospitalId = hospitalId,
                        SequenceType = normalizedType,
                        ScopeKey = normalizedScope,
                        Prefix = prefix,
                        CurrentValue = 1
                    };
                    _dbContext.NumberSequences.Add(seq);
                }
                else
                {
                    seq.CurrentValue += 1;
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                {
                    await tx.CommitAsync(cancellationToken);
                }

                return seq.CurrentValue;
            }
            finally
            {
                if (tx is not null)
                {
                    await tx.DisposeAsync();
                }
            }
        });
    }
}
