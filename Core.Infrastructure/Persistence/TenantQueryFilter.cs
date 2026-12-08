using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Common;

namespace Core.Infrastructure.Persistence;

/// <summary>The values the tenancy filter reads, per query, from the owning DbContext.</summary>
public interface ITenantFilterSource
{
    Guid? CurrentWorkspaceId { get; }
    bool TenantFilterBypassed { get; }
}

/// <summary>Applies one global query filter on <c>WorkspaceId</c> to every <see cref="IGymScoped"/> entity.</summary>
public static class TenantQueryFilter
{
    private static readonly MethodInfo ApplyToMethod =
        typeof(TenantQueryFilter).GetMethod(nameof(ApplyTo), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <param name="modelBuilder">The model being built.</param>
    /// <param name="source">The DbContext itself (<c>this</c>), so EF re-binds the filter to the context running each query.</param>
    public static void Apply<TSource>(ModelBuilder modelBuilder, TSource source) where TSource : DbContext, ITenantFilterSource
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(e => typeof(IGymScoped).IsAssignableFrom(e.ClrType) && e.BaseType is null)
                     .ToList())
        {
            ApplyToMethod.MakeGenericMethod(typeof(TSource), entityType.ClrType).Invoke(null, [modelBuilder, source]);
        }
    }

    private static void ApplyTo<TSource, TEntity>(ModelBuilder modelBuilder, TSource source)
        where TSource : DbContext, ITenantFilterSource
        where TEntity : class, IGymScoped
    {
        // e => context.TenantFilterBypassed || (Guid?)e.WorkspaceId == context.CurrentWorkspaceId
        // Built with the context as a direct constant (not a closure) so EF swaps in the current context per query.
        var e = Expression.Parameter(typeof(TEntity), "e");
        var context = Expression.Constant(source, typeof(TSource));
        var bypassed = Expression.Property(context, nameof(ITenantFilterSource.TenantFilterBypassed));
        var current = Expression.Property(context, nameof(ITenantFilterSource.CurrentWorkspaceId));
        var rowWorkspace = Expression.Convert(Expression.Property(e, nameof(IGymScoped.WorkspaceId)), typeof(Guid?));
        var body = Expression.OrElse(bypassed, Expression.Equal(rowWorkspace, current));
        modelBuilder.Entity<TEntity>().HasQueryFilter(Expression.Lambda<Func<TEntity, bool>>(body, e));
    }
}
