using System.ComponentModel.DataAnnotations;

namespace SuperSaiyanEcom.Application.Models;

public class ReviewWriteDto
{
  [Required, StringLength(1256)]
  public string CommentBody { get; set; } = string.Empty;

  [Range(0, 5)]
  public decimal Rating { get; set; }

  [Required]
  public Guid UserId { get; set; }

  [Required]
  public Guid ProductId { get; set; }
}

public class ReviewReadDto
{
  public Guid Id { get; set; }
  public string CommentBody { get; set; } = string.Empty;
  public decimal Rating { get; set; }
  public Guid UserId { get; set; }
  public string? Username { get; set; }
  public Guid ProductId { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime? UpdatedAt { get; set; }
}
