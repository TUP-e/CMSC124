using System.Globalization;

public sealed class Interpreter
{
    public bool Interpret(IReadOnlyList<Expr> expressions)
    {
        try
        {
            foreach (Expr expression in expressions)
                Console.WriteLine(Stringify(Evaluate(expression)));

            return true;
        }
        catch (RuntimeError error)
        {
            Console.Error.WriteLine(
                $"[line {error.Token.Line}, col {error.Token.Column}] Runtime error: {error.Message}");
            return false;
        }
    }

    private object? Evaluate(Expr expression) => expression switch
    {
        LiteralExpr literal => literal.Value,
        GroupingExpr grouping => Evaluate(grouping.Expression),
        UnaryExpr unary => EvaluateUnary(unary),
        _ => throw new ArgumentOutOfRangeException(nameof(expression))
    };

    private object? EvaluateUnary(UnaryExpr unary)
    {
        object? right = Evaluate(unary.Right);

        if (unary.Operator.Type == TokenType.NOT)
            return !IsTruthy(right);

        if (right is double number)
            return -number;

        throw new RuntimeError(unary.Operator, "Operand must be a number.");
    }
    private static bool IsTruthy(object? value) => value is not (null or false);

    public static string Stringify(object? value) => value switch
    {
        null => "nil",
        bool boolean => boolean ? "true" : "false",
        double number => (number == 0 ? 0 : number).ToString(CultureInfo.InvariantCulture),
        string text => text,
        _ => value.ToString() ?? "nil"
    };
}
