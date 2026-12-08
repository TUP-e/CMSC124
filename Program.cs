if (args.Length == 0)
{
    RunRepl();
    return;
}

if (args[0] == "--tokenize")
{
    if (args.Length != 2)
    {
        Console.Error.WriteLine("Usage: ./run --tokenize <file>");
        Environment.ExitCode = 65;
        return;
    }

    try
    {
        string source = File.ReadAllText(args[1]);

        var scanner = new Scanner(source);
        var tokens = scanner.ScanTokens();

        foreach (var token in tokens)
        {
            Console.WriteLine(token);
        }

        if (scanner.HadError)
        {
            Console.Error.WriteLine(
                $"Scanning reached the end of the file (line {tokens[^1].Line}): " +
                $"{tokens.Count - 1} valid token(s), {scanner.ErrorCount} error(s).");

            Environment.ExitCode = 65;
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        Environment.ExitCode = 65;
    }

    return;
}

if (args[0] == "--parse")
{
    if (args.Length != 2)
    {
        Console.Error.WriteLine("Usage: ./run --parse <file>");
        Environment.ExitCode = 65;
        return;
    }

    try
    {
        string source = File.ReadAllText(args[1]);
        var scanner = new Scanner(source);
        var tokens = scanner.ScanTokens();

        if (scanner.HadError)
        {
            Environment.ExitCode = 65;
            return;
        }

        var parser = new Parser(tokens, source);
        var expressions = parser.Parse();
        if (parser.HadError)
        {
            Environment.ExitCode = 65;
            return;
        }

        foreach (Expr expression in expressions)
            Console.WriteLine(AstPrinter.Print(expression));
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        Environment.ExitCode = 65;
    }

    return;
}

if (args[0] == "--eval")
{
    if (args.Length != 2)
    {
        Console.Error.WriteLine("Usage: ./run --eval <file>");
        Environment.ExitCode = 65;
        return;
    }

    try
    {
        string source = File.ReadAllText(args[1]);
        var scanner = new Scanner(source);
        var tokens = scanner.ScanTokens();

        if (scanner.HadError)
        {
            Environment.ExitCode = 65;
            return;
        }

        var parser = new Parser(tokens, source);
        var expressions = parser.Parse();
        if (parser.HadError)
        {
            Environment.ExitCode = 65;
            return;
        }

        // the interpreter reports runtime errors itself; we only set the exit code
        if (!new Interpreter().Interpret(expressions))
            Environment.ExitCode = 70;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        Environment.ExitCode = 65;
    }

    return;
}

// Runs a program file (Lab 4). Unknown flags are usage errors.
if (args.Length != 1 || args[0].StartsWith("--"))
{
    Console.Error.WriteLine("Usage: ./run [--tokenize | --parse | --eval] <file>   or   ./run <file>   or   ./run");
    Environment.ExitCode = 65;
    return;
}

try
{
    string source = File.ReadAllText(args[0]);
    var scanner = new Scanner(source);
    var tokens = scanner.ScanTokens();

    // Exit 65: rejected before anything runs. Nothing has been executed or printed.
    if (scanner.HadError)
    {
        Environment.ExitCode = 65;
        return;
    }

    var parser = new Parser(tokens, source);
    var program = parser.ParseProgram();
    if (parser.HadError)
    {
        Environment.ExitCode = 65;
        return;
    }

    // Exit 70: the interpreter reports runtime errors.
    if (!new Interpreter().Execute(program))
        Environment.ExitCode = 70;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Environment.ExitCode = 65;
}

return;

// Keeps variables across the REPL session and prints bare expressions.
static void RunRepl()
{
    var interpreter = new Interpreter();
    var buffer = new System.Text.StringBuilder();

    while (true)
    {
        Console.Write(buffer.Length == 0 ? "> " : "... ");

        string? line = Console.ReadLine();

        if (line == null)
            break;

        buffer.AppendLine(line);
        string source = buffer.ToString();

        var scanner = new Scanner(source);
        var tokens = scanner.ScanTokens();

        if (scanner.HadError)
        {
            buffer.Clear();
            continue;
        }

        // An open `{` means the block is not finished: keep reading lines.
        if (BraceDepth(tokens) > 0)
            continue;

        buffer.Clear();

        if (tokens.Count <= 1) // only EOF: blank or comment-only line
            continue;

        var parser = new Parser(tokens, source);
        var program = parser.ParseProgram();
        if (!parser.HadError)
            interpreter.Execute(program, echoExpressions: true);
    }
}

static int BraceDepth(List<Token> tokens)
{
    int depth = 0;
    foreach (Token token in tokens)
    {
        if (token.Type == TokenType.LEFT_BRACE) depth++;
        else if (token.Type == TokenType.RIGHT_BRACE) depth--;
    }
    return depth;
}
