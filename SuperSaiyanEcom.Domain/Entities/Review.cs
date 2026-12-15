namespace SuperSaiyanEcom.Domain.Entities;

public class Review: AuditableEntity
{
  public Review() {}
  public Review(string comment, decimal rating, Guid userId, Guid productId)
  {
    this.CommentBody = comment;
    this.Rating = rating;
    this.UserId = userId;
    this.ProductId = productId;
  }
  public string CommentBody { get; set; }
  public decimal Rating { get; set; }
  public Guid UserId { get; set; }
  public User User { get; set; }
  public Guid ProductId { get; set; }
  public Product Product {get; set; }
}
