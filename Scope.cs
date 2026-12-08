// Stores local variables and links to the enclosing scope.
public sealed class Scope
{
    private readonly Dictionary<string, object?> values = new();
    private readonly Scope? enclosing;

    public Scope(Scope? enclosing = null) => this.enclosing = enclosing;

    // Adds or replaces a variable in this scope.
    public void Define(string name, object? value) => values[name] = value;

    // Reads the nearest binding, walking outward; unknown names are runtime errors.
    public object? Get(Token name)
    {
        if (values.TryGetValue(name.Lexeme, out object? value))
            return value;
        if (enclosing != null)
            return enclosing.Get(name);
        throw new RuntimeError(name, $"Undefined variable '{name.Lexeme}'.");
    }
}
