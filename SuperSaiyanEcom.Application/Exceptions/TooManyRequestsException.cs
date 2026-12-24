namespace SuperSaiyanEcom.Application.Exceptions;

public class TooManyRequestsException : Exception
{
  public TooManyRequestsException(string message, TimeSpan retryAfter) : base(message)
  {
    this.RetryAfter = retryAfter;
  }

  public TimeSpan RetryAfter { get; }
}
