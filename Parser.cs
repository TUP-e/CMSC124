using System.Globalization;

public abstract record Expr;
public sealed record LiteralExpr(object? Value) : Expr;
public sealed record UnaryExpr(Token Operator, Expr Right) : Expr;
public sealed record BinaryExpr(Expr Left, Token Operator, Expr Right) : Expr;
public sealed record GroupingExpr(Expr Expression) : Expr;
public sealed record VariableExpr(Token Name) : Expr;
public sealed record AssignExpr(Token Name, Expr Value) : Expr;

public sealed class Parser
{
    private readonly List<Token> tokens;
    private readonly string source;
    private readonly string[] sourceLines;
    private int current;
    // Index of the first token of the statement being parsed
    private int statementStart;
    private int blockDepth;

    public bool HadError { get; private set; }

    public Parser(List<Token> tokens, string source)
    {
        this.tokens = tokens;
        this.source = source;
        sourceLines = source.Replace("\r\n", "\n").Split('\n');
    }

    public IReadOnlyList<Expr> Parse()
    {
        var expressions = new List<Expr>();
        int start = 0;

        for (int i = 0; i < tokens.Count - 1; i++)
        {
            if (IsLineBoundary(i))
            {
                ParseChunk(start, i, expressions);
                start = i;
            }
        }

        ParseChunk(start, tokens.Count - 1, expressions);
        return HadError ? Array.Empty<Expr>() : expressions;
    }

    private bool IsLineBoundary(int index)
    {
        if (index == 0)
            return false;

        Token previous = tokens[index - 1];
        Token next = tokens[index];
        if (previous.Line == next.Line)
            return false;

        // A complete line is also a recovery point if a group was left unclosed.
        return !CanContinue(previous.Type);
    }

    private static bool CanContinue(TokenType type) => type is
        TokenType.PLUS or TokenType.MINUS or TokenType.STAR or TokenType.SLASH or TokenType.PERCENT or
        TokenType.EQUAL_EQUAL or TokenType.NOT_EQUAL or TokenType.LESS or TokenType.LESS_EQUAL or
        TokenType.GREATER or TokenType.GREATER_EQUAL or TokenType.NOT or TokenType.AND or TokenType.OR or
        TokenType.LEFT_PAREN or TokenType.COMMA or TokenType.EQUAL;

    private void ParseChunk(int start, int end, List<Expr> expressions)
    {
        if (start >= end)
            return;

        var chunk = tokens.GetRange(start, end - start);
        if (end == tokens.Count - 1)
            chunk.Add(tokens[end]);
        else
        {
            Token last = tokens[end - 1];
            chunk.Add(new Token(TokenType.EOF, "", null, last.Line, last.Column + last.Lexeme.Length));
        }

        var parser = new Parser(chunk, source);
        try
        {
            expressions.Add(parser.Expression());
            if (!parser.Check(TokenType.EOF))
                throw parser.Error(parser.Peek(), "Unexpected token after expression.");
            if (parser.HadError)
                HadError = true; // e.g. an invalid assignment target, reported without unwinding
        }
        catch (ParseError error)
        {
            parser.Report(error);
            HadError = true;
        }
    }

    // Lab 4:
    // Parses the entire program using one parser instance
    public IReadOnlyList<Stmt> ParseProgram()
    {
        var statements = new List<Stmt>();
        while (!AtEnd())
        {
            Stmt? statement = Declaration();
            if (statement != null)
                statements.Add(statement);
        }
        return HadError ? Array.Empty<Stmt>() : statements;
    }

    // Reports errors and skips to the next statement
    private Stmt? Declaration()
    {
        try
        {
            statementStart = current;
            if (Match(TokenType.VAR))
                return VarDeclaration();
            return Statement();
        }
        catch (ParseError error)
        {
            Report(error);
            Synchronize();
            return null;
        }
    }

    // A simple statement ends at EOF or at a line break.
    private Stmt VarDeclaration()
    {
        Token name = ConsumeHere(TokenType.IDENTIFIER, "Expect variable name.");
        Expr? initializer = Match(TokenType.EQUAL) ? Expression() : null;
        EndStatement();
        return new VarStmt(name, initializer);
    }

    // A simple statement ends at EOF or at a line break
    private Stmt Statement()
    {
        if (Match(TokenType.PRINT))
        {
            Expr value = Expression();
            EndStatement();
            return new PrintStmt(value);
        }

        if (Match(TokenType.LEFT_BRACE))
            return new BlockStmt(Block());

        Expr expression = Expression();
        EndStatement();
        return new ExpressionStmt(expression);
    }

    // block → "{" declaration* "}"   (line breaks inside braces are free)
    private List<Stmt> Block()
    {
        var statements = new List<Stmt>();
        blockDepth++;
        while (!Check(TokenType.RIGHT_BRACE) && !AtEnd())
        {
            Stmt? statement = Declaration();
            if (statement != null)
                statements.Add(statement);
        }
        blockDepth--;
        Consume(TokenType.RIGHT_BRACE, "Expect '}' after block.");
        return statements;
    }

    // A simple statement ends at EOF or at a line break
    private void EndStatement()
    {
        if (AtEnd() || Check(TokenType.RIGHT_BRACE) || Peek().Line > Previous().Line)
            return;
        throw Error(Peek(), "Expect end of statement.");
    }

    // Checks whether the current statement has ended at a line break
    private bool AtLineBreak() =>
        current > statementStart &&
        tokens[current].Line > tokens[current - 1].Line &&
        !CanContinue(tokens[current - 1].Type);

    // Uses the previous token for errors at a statement-ending line break
    private Token ErrorToken() => AtLineBreak() ? Previous() : Peek();

    // Skips tokens until the next statement can begin.
    private void Synchronize()
    {
        bool freshStatement = current > 0 && Peek().Line > Previous().Line &&
                              (Check(TokenType.PRINT) || Check(TokenType.VAR));
        bool blockEnd = Check(TokenType.RIGHT_BRACE) && blockDepth > 0;
        if (!AtEnd() && !freshStatement && !blockEnd)
            Advance();

        while (!AtEnd())
        {
            if (Peek().Line > Previous().Line && !CanContinue(Previous().Type))
                return;
            if (Check(TokenType.RIGHT_BRACE) && blockDepth > 0)
                return;
            Advance();
        }
    }

    // ------ expressions ------

    private Expr Expression() => Assignment();

    // assignment → IDENTIFIER "=" assignment | logic_or
    // Parses the left side first, then checks if it's a valid assignment target.
    private Expr Assignment()
    {
        Expr expression = LogicOr();
        if (Match(TokenType.EQUAL))
        {
            Token equals = Previous();
            Expr value = Assignment();
            if (expression is VariableExpr variable)
                return new AssignExpr(variable.Name, value);
            Report(Error(equals, "Invalid assignment target."));
        }
        return expression;
    }

    private Expr LogicOr()
    {
        Expr expression = LogicAnd();
        while (Match(TokenType.OR))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, LogicAnd());
        }
        return expression;
    }

    private Expr LogicAnd()
    {
        Expr expression = Equality();
        while (Match(TokenType.AND))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, Equality());
        }
        return expression;
    }

    private Expr Equality()
    {
        Expr expression = Comparison();
        while (Match(TokenType.EQUAL_EQUAL, TokenType.NOT_EQUAL))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, Comparison());
        }
        return expression;
    }

    private Expr Comparison()
    {
        Expr expression = Term();
        while (Match(TokenType.GREATER, TokenType.GREATER_EQUAL, TokenType.LESS, TokenType.LESS_EQUAL))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, Term());
        }
        return expression;
    }

    private Expr Term()
    {
        Expr expression = Factor();
        while (Match(TokenType.MINUS, TokenType.PLUS))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, Factor());
        }
        return expression;
    }

    private Expr Factor()
    {
        Expr expression = Unary();
        while (Match(TokenType.SLASH, TokenType.STAR, TokenType.PERCENT))
        {
            Token op = Previous();
            expression = new BinaryExpr(expression, op, Unary());
        }
        return expression;
    }

    private Expr Unary()
    {
        if (Match(TokenType.NOT, TokenType.MINUS))
        {
            Token op = Previous();
            return new UnaryExpr(op, Unary());
        }

        return Primary();
    }

    private Expr Primary()
    {
        if (Match(TokenType.FALSE)) return new LiteralExpr(false);
        if (Match(TokenType.TRUE)) return new LiteralExpr(true);
        if (Match(TokenType.NIL)) return new LiteralExpr(null);
        if (Match(TokenType.NUMBER, TokenType.STRING)) return new LiteralExpr(Previous().Literal);
        if (Match(TokenType.IDENTIFIER)) return new VariableExpr(Previous());

        if (Match(TokenType.LEFT_PAREN))
        {
            Expr expression = Expression();
            ConsumeHere(TokenType.RIGHT_PAREN, "Expect ')' after expression.");
            return new GroupingExpr(expression);
        }

        throw Error(ErrorToken(), "Expect expression.");
    }

    // Expression-level matching never crosses a statement-ending line break.
    private bool Match(params TokenType[] types)
    {
        if (AtLineBreak())
            return false;

        foreach (TokenType type in types)
        {
            if (Check(type))
            {
                Advance();
                return true;
            }
        }
        return false;
    }

    private Token Consume(TokenType type, string message)
    {
        if (Check(type)) return Advance();
        throw Error(Peek(), message);
    }

    // Like Consume, but a statement-ending line break counts as "not found".
    private Token ConsumeHere(TokenType type, string message)
    {
        if (!AtLineBreak() && Check(type)) return Advance();
        throw Error(ErrorToken(), message);
    }

    private bool Check(TokenType type) => Peek().Type == type;
    private Token Advance() { if (!Check(TokenType.EOF)) current++; return Previous(); }
    private bool AtEnd() => Check(TokenType.EOF);
    private Token Peek() => tokens[current];
    private Token Previous() => tokens[current - 1];

    private ParseError Error(Token token, string message) => new(token, message);

    private void Report(ParseError error)
    {
        HadError = true;
        Token token = error.Token;
        string where = token.Type == TokenType.EOF ? "at end" : $"at '{token.Lexeme}'";
        Console.Error.WriteLine($"[line {token.Line}, col {token.Column}] Error {where}: {error.Message}");

        int lineIndex = token.Line - 1;
        if (lineIndex >= 0 && lineIndex < sourceLines.Length)
        {
            string text = sourceLines[lineIndex].Replace('\t', ' ');
            string gutter = token.Line.ToString(CultureInfo.InvariantCulture);
            Console.Error.WriteLine($"  {gutter} | {text}");
            Console.Error.WriteLine($"  {new string(' ', gutter.Length)} | {new string(' ', Math.Max(0, token.Column - 1))}^");
        }
    }

    private sealed class ParseError(Token token, string message) : Exception(message)
    {
        public Token Token { get; } = token;
    }
}

public static class AstPrinter
{
    public static string Print(Expr expression) => expression switch
    {
        LiteralExpr literal => PrintLiteral(literal.Value),
        UnaryExpr unary => Parenthesize(unary.Operator.Lexeme, unary.Right),
        BinaryExpr binary => Parenthesize(binary.Operator.Lexeme, binary.Left, binary.Right),
        GroupingExpr grouping => Parenthesize("group", grouping.Expression),
        VariableExpr variable => variable.Name.Lexeme,
        AssignExpr assign => $"(= {assign.Name.Lexeme} {Print(assign.Value)})",
        _ => throw new ArgumentOutOfRangeException(nameof(expression))
    };

    private static string Parenthesize(string name, params Expr[] expressions) =>
        $"({name}{(expressions.Length == 0 ? "" : " " + string.Join(" ", expressions.Select(Print)))})";

    private static string PrintLiteral(object? value) => value switch
    {
        null => "nil",
        bool boolean => boolean ? "true" : "false",
        double number => number.ToString("0.0###############", CultureInfo.InvariantCulture),
        string text => $"\"{Escape(text)}\"",
        _ => value.ToString() ?? "nil"
    };

    private static string Escape(string text) => text
        .Replace("\\", "\\\\")
        .Replace("\n", "\\n")
        .Replace("\t", "\\t")
        .Replace("\"", "\\\"");
}
