using NCalc;
using NCalc.Visitors;

namespace AnyRpg.Rules;

/// <summary>
/// Finds every call of a function in a formula, also one in a branch the formula never takes.
/// The formula library reads a formula as a tree, and hands each kind of part to its own Visit:
///
///   if(Level > 4, max(Level, 2), floor(Level / 2))
///
///   if ---+--- Level > 4
///         +--- max ---+--- Level
///         |           +--- 2
///         +--- floor ----- Level / 2          ==> if, max, floor
/// </summary>
internal class FunctionCalls : ILogicalExpressionVisitor<IEnumerable<Function>>
{
    public IEnumerable<Function> Visit(Function call) => In(call.Parameters).Prepend(call);

    public IEnumerable<Function> Visit(LogicalExpressionList list) => In([.. list]);

    public IEnumerable<Function> Visit(TernaryExpression choice) =>
        In(choice.LeftExpression, choice.MiddleExpression, choice.RightExpression);

    public IEnumerable<Function> Visit(BinaryExpression pair) => In(pair.LeftExpression, pair.RightExpression);

    public IEnumerable<Function> Visit(UnaryExpression one) => In(one.Expression);

    public IEnumerable<Function> Visit(ValueExpression value) => [];

    public IEnumerable<Function> Visit(Identifier name) => [];

    private IEnumerable<Function> In(params LogicalExpression[] parts) => parts.SelectMany(part => part.Accept(this));
}
