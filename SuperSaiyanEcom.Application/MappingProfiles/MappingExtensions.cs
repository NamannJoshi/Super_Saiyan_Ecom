using AutoMapper;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public static class MappingExtensions
{
  /// <summary>Keeps client payloads from overwriting identity and audit columns.</summary>
  public static IMappingExpression<TSource, TDest> IgnoreAuditFields<TSource, TDest>(
    this IMappingExpression<TSource, TDest> map) where TDest : AuditableEntity
  {
    return map
      .ForMember(d => d.Id, o => o.Ignore())
      .ForMember(d => d.CreatedAt, o => o.Ignore())
      .ForMember(d => d.UpdatedAt, o => o.Ignore());
  }
}
