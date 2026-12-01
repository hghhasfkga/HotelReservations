using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Common;

public static class QueryableExtensions
{
    public static IQueryable<T> Search<T>(
        this IQueryable<T> source,
        string? term,
        params Expression<Func<T, string>>[] selectors)
    {
        if (string.IsNullOrWhiteSpace(term) || selectors.Length == 0)
        {
            return source;
        }

        var value = term.Trim();
        var parameter = Expression.Parameter(typeof(T), "x");
        Expression? body = null;

        foreach (var selector in selectors)
        {
            var property = new ParameterReplacer(selector.Parameters[0], parameter).Visit(selector.Body)!;
            var contains = Expression.Call(
                property,
                typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!,
                Expression.Constant(value));

            body = body is null ? contains : Expression.OrElse(body, contains);
        }

        var predicate = Expression.Lambda<Func<T, bool>>(body!, parameter);
        return source.Where(predicate);
    }

    public static IQueryable<T> Sort<T>(
        this IQueryable<T> source,
        string? sortBy,
        bool descending,
        IReadOnlyDictionary<string, Expression<Func<T, object>>> map)
    {
        if (string.IsNullOrWhiteSpace(sortBy) || !map.TryGetValue(sortBy, out var expression))
        {
            return source;
        }

        var method = descending ? "OrderByDescending" : "OrderBy";
        var call = Expression.Call(
            typeof(Queryable),
            method,
            new[] { typeof(T), expression.ReturnType },
            source.Expression,
            Expression.Quote(expression));

        return source.Provider.CreateQuery<T>(call);
    }

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> source,
        PagedQuery paging,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, paging.Page);
        var pageSize = Math.Clamp(paging.PageSize, 1, 100);

        var total = await source.CountAsync(cancellationToken);
        var items = await source
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    private sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ParameterReplacer(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node)
            => ReferenceEquals(node, _from) ? _to : base.VisitParameter(node);
    }
}
