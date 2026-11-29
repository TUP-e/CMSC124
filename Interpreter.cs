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
        _ => throw new ArgumentOutOfRangeException(nameof(expression))
    };

    public static string Stringify(object? value) => value switch
    {
        null => "nil",
        bool boolean => boolean ? "true" : "false",
        double number => (number == 0 ? 0 : number).ToString(CultureInfo.InvariantCulture),
        string text => text,
        _ => value.ToString() ?? "nil"
    };
}
