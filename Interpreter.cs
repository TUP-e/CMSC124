using System.Globalization;

public sealed class Interpreter
{
    // The current scope and the global scope shared by the REPL.
    private readonly Scope globals = new();
    private Scope environment;

    public Interpreter() => environment = globals;

    // Executes statements in order. Bare expressions are printed only in the REPL.
    public bool Execute(IReadOnlyList<Stmt> program, bool echoExpressions = false)
    {
        try
        {
            foreach (Stmt statement in program)
            {
                if (echoExpressions && statement is ExpressionStmt bare)
                    Console.WriteLine(Stringify(Evaluate(bare.Expression)));
                else
                    Execute(statement);
            }

            return true;
        }
        catch (RuntimeError error)
        {
            ReportRuntimeError(error);
            return false;
        }
    }

    private void Execute(Stmt statement)
    {
        switch (statement)
        {
            case ExpressionStmt expression:
                Evaluate(expression.Expression); // value discarded
                break;

            case PrintStmt print:
                Console.WriteLine(Stringify(Evaluate(print.Value)));
                break;

            case VarStmt declaration:
            {
                // A missing initializer defaults to nil. Evaluate before defining the variable
                // so `var x = x` can refer to an outer x.
                object? value = declaration.Initializer == null ? null : Evaluate(declaration.Initializer);
                environment.Define(declaration.Name.Lexeme, value);
                break;
            }

            case BlockStmt block:
                ExecuteBlock(block.Statements, new Scope(environment));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(statement));
        }
    }

    // Restores the previous scope even if a runtime error occurs.
    private void ExecuteBlock(IReadOnlyList<Stmt> statements, Scope scope)
    {
        Scope previous = environment;
        try
        {
            environment = scope;
            foreach (Stmt statement in statements)
                Execute(statement);
        }
        finally
        {
            environment = previous;
        }
    }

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
            ReportRuntimeError(error);
            return false;
        }
    }

    // Shared by every entry point (--eval, program mode, REPL) so diagnostics stay identical.
    private static void ReportRuntimeError(RuntimeError error) =>
        Console.Error.WriteLine(
            $"[line {error.Token.Line}, col {error.Token.Column}] Runtime error: {error.Message}");

    private object? Evaluate(Expr expression) => expression switch
    {
        LiteralExpr literal => literal.Value,
        GroupingExpr grouping => Evaluate(grouping.Expression),
        VariableExpr variable => environment.Get(variable.Name),
        AssignExpr assign => EvaluateAssign(assign),
        UnaryExpr unary => EvaluateUnary(unary),
        BinaryExpr binary => EvaluateBinary(binary),
        _ => throw new ArgumentOutOfRangeException(nameof(expression))
    };

    // Updates the nearest existing variable and returns the assigned value.
    private object? EvaluateAssign(AssignExpr assign)
    {
        object? value = Evaluate(assign.Value);
        environment.Assign(assign.Name, value);
        return value;
    }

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

    private object? EvaluateBinary(BinaryExpr binary)
    {
        Token op = binary.Operator;
        object? left = Evaluate(binary.Left);

        if (op.Type == TokenType.OR)
            return IsTruthy(left) ? left : Evaluate(binary.Right);

        if (op.Type == TokenType.AND)
            return IsTruthy(left) ? Evaluate(binary.Right) : left;

        object? right = Evaluate(binary.Right);

        switch (op.Type)
        {
            case TokenType.PLUS:
                if (left is double a && right is double b)
                    return a + b;
                if (left is string s && right is string t)
                    return s + t;
                throw new RuntimeError(op, "Operands must be two numbers or two strings.");

            case TokenType.MINUS:
            {
                var (x, y) = Numbers(op, left, right);
                return x - y;
            }

            case TokenType.STAR:
            {
                var (x, y) = Numbers(op, left, right);
                return x * y;
            }

            case TokenType.SLASH:
            {
                var (x, y) = Numbers(op, left, right);
                if (y == 0)
                    throw new RuntimeError(op, "Division by zero.");
                return x / y;
            }

            case TokenType.PERCENT:
            {
                var (x, y) = Numbers(op, left, right);
                if (y == 0)
                    throw new RuntimeError(op, "Modulo by zero.");
                return x % y;
            }

            case TokenType.GREATER:
            {
                var (x, y) = Numbers(op, left, right);
                return x > y;
            }

            case TokenType.GREATER_EQUAL:
            {
                var (x, y) = Numbers(op, left, right);
                return x >= y;
            }

            case TokenType.LESS:
            {
                var (x, y) = Numbers(op, left, right);
                return x < y;
            }

            case TokenType.LESS_EQUAL:
            {
                var (x, y) = Numbers(op, left, right);
                return x <= y;
            }

            case TokenType.EQUAL_EQUAL:
                return IsEqual(left, right);

            case TokenType.NOT_EQUAL:
                return !IsEqual(left, right);

            default:
                throw new ArgumentOutOfRangeException(nameof(binary));
        }
    }
    private static (double Left, double Right) Numbers(Token op, object? left, object? right)
    {
        if (left is double l && right is double r)
            return (l, r);

        throw new RuntimeError(op, "Operands must be numbers.");
    }

    private static bool IsEqual(object? a, object? b)
    {
        if (a == null || b == null)
            return a == null && b == null;

        if (a.GetType() != b.GetType())
            return false;

        return a.Equals(b);
    }
    public static string Stringify(object? value) => value switch
    {
        null => "nil",
        bool boolean => boolean ? "true" : "false",
        double number => (number == 0 ? 0 : number).ToString(CultureInfo.InvariantCulture),
        string text => text,
        _ => value.ToString() ?? "nil"
    };
}
