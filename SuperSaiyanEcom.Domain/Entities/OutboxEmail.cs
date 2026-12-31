namespace SuperSaiyanEcom.Domain.Entities;

/// <summary>
/// An email waiting to be sent. Saved in the same transaction as the change it reports, then sent by a
/// background worker. The body is stored as plain text, so never queue secrets such as reset links.
/// </summary>
public class OutboxEmail : BaseEntity
{
  public OutboxEmail() { }

  public OutboxEmail(string toAddress, string subject, string htmlBody)
  {
    this.Id = Guid.NewGuid();
    this.ToAddress = toAddress;
    this.Subject = subject;
    this.HtmlBody = htmlBody;
    this.CreatedAt = DateTime.UtcNow;
    this.NextAttemptAt = this.CreatedAt;
  }

  public string ToAddress { get; set; } = string.Empty;
  public string Subject { get; set; } = string.Empty;
  public string HtmlBody { get; set; } = string.Empty;
  public DateTime CreatedAt { get; set; }
  public int Attempts { get; set; }
  public DateTime NextAttemptAt { get; set; }
  public DateTime? SentAt { get; set; }
  public string? LastError { get; set; }
}
