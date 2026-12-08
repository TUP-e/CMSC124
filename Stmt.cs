// Statement nodes (Lab 4). Expression nodes live in Parser.cs.
public abstract record Stmt;
public sealed record ExpressionStmt(Expr Expression) : Stmt;
public sealed record PrintStmt(Expr Value) : Stmt;
public sealed record VarStmt(Token Name, Expr? Initializer) : Stmt;
public sealed record BlockStmt(IReadOnlyList<Stmt> Statements) : Stmt;
