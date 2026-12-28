using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;
using SmartService.Domain.Identity;
using SmartService.Infrastructure.Identity;

namespace SmartService.Infrastructure.Persistence;

internal static class StoreExtensions
{
    public static async Task SaveChangesOrConflictAsync(this DbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                "This request was just changed. Please try again.",
                exception);
        }
    }

    public static EntityEntry<TEntity>? FindTracked<TEntity>(this DbContext dbContext, Func<TEntity, bool> match)
        where TEntity : class
    {
        return dbContext.ChangeTracker.Entries<TEntity>().FirstOrDefault(entry => match(entry.Entity));
    }

    /// <summary>
    /// Records a value that was already written with ExecuteUpdateAsync, so the tracked entity
    /// matches the database and the next save does not write it again.
    /// </summary>
    public static void SyncTrackedValue<TEntity, TValue>(
        this EntityEntry<TEntity> entry,
        Expression<Func<TEntity, TValue>> property,
        TValue value)
        where TEntity : class
    {
        var tracked = entry.Property(property);
        tracked.CurrentValue = value;
        tracked.OriginalValue = value;
        tracked.IsModified = false;
    }

    /// <summary>
    /// Forces the next save to write the request row, which checks its RowVersion and locks it
    /// for the rest of the transaction even when none of its fields changed.
    /// </summary>
    public static void MarkRequestChanged(this DbContext dbContext, ServiceRequest serviceRequest)
    {
        dbContext.Entry(serviceRequest).Property(request => request.Status).IsModified = true;
    }

    public static IQueryable<ApplicationUser> QueryCustomers(this ApplicationDbContext dbContext)
    {
        return from user in dbContext.Users.AsNoTracking()
               join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
               join role in dbContext.Roles on userRole.RoleId equals role.Id
               where role.Name == UserRoleNames.Customer
               select user;
    }
}
