using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Infrastructure.Configurations;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class OutboxEmailRepository : IOutboxEmailRepository
{
  private readonly DbSet<OutboxEmail> dbSet;

  public OutboxEmailRepository(AppDbContext context)
  {
    this.dbSet = context.Set<OutboxEmail>();
  }

  public void Add(OutboxEmail email) => this.dbSet.Add(email);

  public async Task<List<OutboxEmail>> ClaimDue(DateTime utcNow, DateTime leaseUntil, int maxAttempts, int take, CancellationToken cancellationToken = default)
  {
    var claimed = await this.dbSet
      .FromSql($"""
        UPDATE outbox_emails
        SET "Attempts" = "Attempts" + 1, "NextAttemptAt" = {leaseUntil}
        WHERE "Id" IN (
          SELECT "Id" FROM outbox_emails
          WHERE "SentAt" IS NULL AND "NextAttemptAt" <= {utcNow} AND "Attempts" < {maxAttempts}
          ORDER BY "CreatedAt"
          LIMIT {take}
          FOR UPDATE SKIP LOCKED)
        RETURNING *
        """)
      .AsNoTracking()
      .ToListAsync(cancellationToken);

    // RETURNING doesn't keep the subquery's order.
    return claimed.OrderBy(e => e.CreatedAt).ToList();
  }

  public Task MarkSent(Guid id, CancellationToken cancellationToken = default)
  {
    var now = DateTime.UtcNow;
    return this.dbSet.Where(e => e.Id == id)
      .ExecuteUpdateAsync(s => s.SetProperty(e => e.SentAt, now).SetProperty(e => e.LastError, (string?)null), cancellationToken);
  }

  public Task MarkFailed(Guid id, string error, DateTime nextAttemptAt, CancellationToken cancellationToken = default)
  {
    var text = error.Length > OutboxEmailLimits.LastError ? error[..OutboxEmailLimits.LastError] : error;
    return this.dbSet.Where(e => e.Id == id)
      .ExecuteUpdateAsync(s => s.SetProperty(e => e.LastError, text).SetProperty(e => e.NextAttemptAt, nextAttemptAt), cancellationToken);
  }

  public Task<int> DeleteSentBefore(DateTime cutoff, CancellationToken cancellationToken = default) =>
    this.dbSet.Where(e => e.SentAt < cutoff).ExecuteDeleteAsync(cancellationToken);
}
