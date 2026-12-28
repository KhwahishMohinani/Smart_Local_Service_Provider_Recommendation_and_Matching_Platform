using System.Linq.Expressions;

namespace SmartService.Application.Common;

/// <summary>
/// Lets one rule expression reuse another so the combined rule still translates to SQL.
/// </summary>
public static class ExpressionInlining
{
    /// <summary>
    /// Marks where <paramref name="rule"/> belongs. Only valid inside an expression passed to <see cref="Expand"/>.
    /// </summary>
    public static TResult Apply<TArgument, TResult>(Expression<Func<TArgument, TResult>> rule, TArgument argument) =>
        throw new InvalidOperationException(
            $"{nameof(Apply)} can only be used inside an expression passed to {nameof(Expand)}.");

    public static Expression<Func<TArgument, TResult>> Expand<TArgument, TResult>(
        Expression<Func<TArgument, TResult>> expression) =>
        (Expression<Func<TArgument, TResult>>)new RuleInliner().Visit(expression);

    private sealed class RuleInliner : ExpressionVisitor
    {
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType != typeof(ExpressionInlining) || node.Method.Name != nameof(Apply))
            {
                return base.VisitMethodCall(node);
            }

            var rule = Expression.Lambda<Func<LambdaExpression>>(node.Arguments[0]).Compile()();
            var argument = Visit(node.Arguments[1]);
            var body = new ParameterReplacer(rule.Parameters[0], argument).Visit(rule.Body);
            return Visit(body);
        }
    }

    private sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _parameter;
        private readonly Expression _replacement;

        public ParameterReplacer(ParameterExpression parameter, Expression replacement)
        {
            _parameter = parameter;
            _replacement = replacement;
        }

        protected override Expression VisitParameter(ParameterExpression node) =>
            node == _parameter ? _replacement : base.VisitParameter(node);
    }
}
