# COLLECTIVE

## Creators

- Jhon Chriztopher Nice (TUP-e)
- Josef Magloire Placer (Dxdiag77)

## Overview

We envision a programming language specifically designed around object-oriented programming for game development. Creating something in the language is centered around classes and instances/entities with inherent properties. Python is the benchmark for simplicity, while the language retains the four pillars of Java's object-oriented programming approach. This will mix easy and intuitive syntax with modularity and safety which are essential in effective game development.

The inspiration and target users for this language are aspiring game developers who have little or no prior programming experience. The word "Colt" can mean an inexperienced individual, so the goal of our language is to make it easier for such aspiring game developers to create at least simple games without first having to learn a large amount of syntax. The scripting experience should be simple and lightweight, minimizing unnecessary syntax rules and avoiding small syntax mistakes such as forgetting a semicolon.

## Host language and build

- Host language: C# v.14
- Version metadata: `global.json` (pins .NET SDK 10.0.100)
- Build: `./build.sh` (after making the scripts executable; see below)
- A fresh clone needs the .NET SDK selected by `global.json`; `./build.sh` restores and publishes the interpreter to `build/`.

The current Git index does not mark `build.sh` or `run` executable. On Linux,
macOS, or Git Bash, run `chmod +x build.sh run` once after cloning, then use the
commands below.

## Running it


| Command | What it does |
|---|---|
| `./run <file>` | Parses the whole program, then executes its declarations and statements in order. |
| `./run --tokenize <file>` | Prints the token stream, one `Token(...)` line per token. |
| `./run --parse <file>` | Parses each expression and prints its AST. Added in Lab 2. |
| `./run --eval <file>` | Evaluates each expression and prints its value. Added in Lab 3. |
| `./run` | Starts the REPL. Variables persist between inputs; bare expressions print their values. Open blocks continue on `... ` lines. |
| Unrecognized flag or extra arguments | Prints usage to stderr and exits 65. |


Exit codes:

- `0` — successful execution.
- `65` — lexical, syntax, or usage error. A program with a lexical or syntax error is not executed.
- `70` — runtime error. Output printed before the error remains visible.

## File extension

`.colt`

Every `tests/lab*/manifest.json` uses `"ext": ".colt"`.

## Lexical structure

Collective uses a simple, dynamically typed lexical structure designed for beginner-friendly game development and object-oriented programming. Source code is divided into tokens by scanning the input from left to right. Whitespace and comments are ignored, except that newlines are counted for line tracking and mark where statements end. Newlines are not emitted as tokens. The scanner recognizes punctuation, operators, literals, identifiers, reserved keywords, and the end-of-file marker.

### Keywords

| Keyword    | Purpose                                                     |
| ---------- | ----------------------------------------------------------- |
| `class`    | Declares a class.                                           |
| `extends`  | Declares that a class inherits from another class.          |
| `new`      | Creates a new instance of a class.                          |
| `this`     | Refers to the current object instance.                      |
| `public`   | Declares a member as publicly accessible.                   |
| `private`  | Declares a member as accessible only within its class.      |
| `abstract` | Declares an abstract class or member.                       |
| `var`      | Declares a variable.                                        |
| `def`      | Declares a function or method.                              |
| `print`    | Prints a value to standard output.                          |
| `if`       | Starts a conditional statement.                             |
| `else`     | Provides an alternative branch for a conditional statement. |
| `while`    | Starts a while loop.                                        |
| `for`      | Reserved keyword retained for now; its syntax is not implemented yet. |
| `in`       | Reserved for possible `for`-`in` syntax.                    |
| `return`   | Returns a value from a method or function.                  |
| `break`    | Immediately exits the nearest loop.                         |
| `continue` | Skips the remainder of the current loop iteration.          |
| `and`      | Short-circuiting logical AND.                               |
| `or`       | Short-circuiting logical OR.                                |
| `true`     | Boolean literal representing true.                          |
| `false`    | Boolean literal representing false.                         |
| `nil`      | Represents the absence of a value (commonly known as NULL). |

### Operators

| Operator | Category      | Operands | Associativity | Precedence    |
| -------- | ------------- | -------- | ------------- | ------------- |
| `=`      | assignment    | binary   | right         | 1 (lowest)    |
| `or`     | logical (keyword) | binary | left        | 2             |
| `and`    | logical (keyword) | binary | left        | 3             |
| `==` `!=` | equality     | binary   | left          | 4             |
| `<` `<=` `>` `>=` | comparison | binary | left     | 5             |
| `+` `-`  | additive      | binary   | left          | 6             |
| `*` `/` `%` | multiplicative | binary | left        | 7             |
| `!` `-`  | unary         | unary    | right         | 8             |
| `.` `()` | member access / call | postfix | left     | 9 (highest)   |


The scanner recognizes both single-character operators and their multi-character forms. All binary operators are left-associative except assignment, which is right-associative. The Lab 2 parser implements the logical, equality, comparison, additive, multiplicative, and unary levels plus grouping; assignment and postfix member access/calls are reserved for later labs. Precedence for the implemented subset is encoded in the grammar below.

### Token inventory

The scanner emits 46 token types, including `EOF`, which is emitted once at the end of every file. `FOR` remains reserved by the group's current decision; its loop syntax is not part of the scanner's responsibilities. This updates the draft lab plan's recommendation to drop `for`.

| Token type | Example lexeme | Purpose |
|---|---|---|
| `LEFT_PAREN` | `(` | Opens a grouped expression or argument/parameter list. |
| `RIGHT_PAREN` | `)` | Closes a group or argument/parameter list. |
| `LEFT_BRACE` | `{` | Opens a block or class body. |
| `RIGHT_BRACE` | `}` | Closes a block or class body. |
| `DOT` | `.` | Member-access punctuation. |
| `COMMA` | `,` | Separates arguments and parameters. |
| `PLUS` | `+` | Binary addition. Unary plus is not supported. |
| `MINUS` | `-` | Subtraction or unary negation. |
| `STAR` | `*` | Multiplication. |
| `SLASH` | `/` | Division; `//` begins a line comment. |
| `PERCENT` | `%` | Remainder. |
| `EQUAL` | `=` | Assignment. |
| `EQUAL_EQUAL` | `==` | Equality comparison. |
| `NOT` | `!` | Logical negation. |
| `NOT_EQUAL` | `!=` | Inequality comparison. |
| `LESS` | `<` | Less-than comparison. |
| `LESS_EQUAL` | `<=` | Less-than-or-equal comparison. |
| `GREATER` | `>` | Greater-than comparison. |
| `GREATER_EQUAL` | `>=` | Greater-than-or-equal comparison. |
| `IDENTIFIER` | `player` | User-defined name that is not a reserved word. |
| `STRING` | `"hello"` | Double-quoted string literal. |
| `NUMBER` | `42`, `.5` | Numeric literal. |
| `CLASS` | `class` | Class declaration. |
| `EXTENDS` | `extends` | Class inheritance clause. |
| `NEW` | `new` | Instance-creation expression. |
| `THIS` | `this` | Current-instance reference. |
| `PUBLIC` | `public` | Public member visibility. |
| `PRIVATE` | `private` | Private member visibility. |
| `ABSTRACT` | `abstract` | Abstract class or method declaration. |
| `VAR` | `var` | Variable declaration. |
| `DEF` | `def` | Function or method declaration. |
| `PRINT` | `print` | Value-output statement. |
| `IF` | `if` | Conditional statement. |
| `ELSE` | `else` | Alternate conditional branch. |
| `WHILE` | `while` | While-loop statement. |
| `FOR` | `for` | Reserved keyword retained for now; syntax is not implemented yet. |
| `IN` | `in` | Reserved for possible `for`-`in` syntax. |
| `RETURN` | `return` | Function or method return statement. |
| `BREAK` | `break` | Exits the nearest loop. |
| `CONTINUE` | `continue` | Skips to the next loop iteration. |
| `AND` | `and` | Short-circuiting logical conjunction. |
| `OR` | `or` | Short-circuiting logical disjunction. |
| `TRUE` | `true` | Boolean true literal. |
| `FALSE` | `false` | Boolean false literal. |
| `NIL` | `nil` | Absence-of-value literal. |
| `EOF` | *(empty)* | End-of-file marker used by the parser. |

### Literals

| Kind    | Syntax          | Produces                                                             |
| ------- | --------------- | -------------------------------------------------------------------- |
| number  | `42`, `3.14`, `.5`, `1_000` | A numeric runtime value.                                |
| string  | `"hello"`       | A string runtime value containing the characters between the double quotes. |
| boolean | `true`, `false` | A boolean runtime value.                                             |
| nil     | `nil`           | The language's value representing the absence of a value.            |

Number rules:

- A number is an optional integer part followed by an optional fractional part, with at least one digit in total.
- A leading dot is allowed: `.5` is the number `0.5`.
- A dot is part of the number only when a digit follows it. `5.` scans as `NUMBER(5)` followed by `DOT`, and so does `5.toString`.
- Underscores may separate digits: `1_000` and `1_000.25`. They must sit between digits, so `1_`, `1__0`, and `1_.0` are rejected as invalid numbers, while `_1` is an identifier.
- Commas do not group digits: `1,000` scans as `NUMBER(1)`, `COMMA`, `NUMBER(000)`.
- There is no exponent notation: `1e5` is rejected as an invalid number or identifier.
- A leading `-` is the unary minus operator, not part of the literal.

The scanner keeps the source lexeme (`1_000`) and stores the parsed value (`1000`) separately in the token. Strings use double quotes only; a single quote is an unrecognized character.

Strings support the following escape sequences:

| Escape | Meaning |
|---|---|
| `\n` | newline |
| `\t` | tab |
| `\"` | double quote |
| `\\` | backslash |

Strings cannot span multiple lines. A newline before the closing quote is an unterminated-string error.

Any other escape sequence, such as `\q`, is an error. The scanner reports the invalid escape, drops both the backslash and the escaped character, keeps scanning the rest of the string, and exits 65 after printing the tokens it managed to scan. Adjacent string literals are separate tokens; there is no implicit concatenation.

### Identifiers

* **Start characters:** letters (`A-Z`, `a-z`) or `_`
* **Continue characters:** letters, digits (`0-9`), or `_`
* **Alphabet:** ASCII letters only; non-ASCII letters are not identifiers.
* **Case-sensitive:** Yes
* Identifiers may not begin with a digit.
* Reserved keywords are recognized as keyword tokens rather than identifiers.

Examples of valid identifiers:

```text
player
Player
player1
_player
enemy_health
```

Examples of invalid identifiers:

```text
1player
```

### Comments

* **Line comments:** `//`
* Everything from `//` to the end of the current line is ignored by the scanner.
* Line comments may appear after other source code on the same line.
* Block comments are not supported. `/*` is not a comment; it scans as `/` followed by `*`.
* Comments are discarded and do not produce tokens.
* Newlines encountered after comments are still counted for source-line tracking.

### Whitespace and termination

* Spaces, tabs, and carriage returns are discarded by the scanner.
* Newlines are not emitted as tokens, but they increment the line counter and mark the end of a statement.
* Blank lines and leading or trailing whitespace are ignored.
* Statements are line-based. A statement ends at a line break unless the previous line ends with a token that can continue it. Expressions may continue after an implemented operator, `(`, or `,`; declarations and assignments also continue after `=`. Lines inside blocks may be separated freely.
* There is no semicolon terminator. `;` is an unrecognized character.
* Blocks are delimited by `{` and `}`.
* Grouped expressions, method calls, and parameter lists use `(` and `)`.
* Arguments and similar comma-separated elements use `,`.
* Member access uses `.`.


## Token output format

`--tokenize` prints one line per token, in source order, followed by the EOF token:

```text
Token(type=EQUAL_EQUAL, lexeme="==", literal=null, line=2)
Token(type=NUMBER, lexeme="1_000", literal=1000, line=2)
Token(type=STRING, lexeme=""a\nb"", literal=a\nb, line=3)
Token(type=EOF, lexeme="", literal=null, line=4)
```

- `type` — the `TokenType` name.
- `lexeme` — the exact source text of the token, printed verbatim between quotes. A string token therefore shows its own quotes doubled.
- `literal` — the parsed value. Numbers print in host double form (`1`, `0.5`); strings re-escape `\\`, `\n`, `\t`, and `\"`; booleans print `true` or `false`; every other token, including `nil`, prints `null`.
- `line` — the 1-based line on which the token starts. EOF takes the line reached after the final newline.

The format is frozen as of Lab 1. Any change must be recorded in the changelog.

## Grammar

```
expression  → logic_or
logic_or    → logic_and ( "or" logic_and )*
logic_and   → equality ( "and" equality )*
equality    → comparison ( ( "==" | "!=" ) comparison )*
comparison  → term ( ( ">" | ">=" | "<" | "<=" ) term )*
term        → factor ( ( "+" | "-" ) factor )*
factor      → unary ( ( "*" | "/" | "%" ) unary )*
unary       → ( "!" | "-" ) unary | primary
primary     → NUMBER | STRING | "true" | "false" | "nil"
            | IDENTIFIER
            | "(" expression ")"
```

The Lab 4 grammar adds assignment above `logic_or`, plus statements:

```
program     → declaration* EOF
declaration → varDecl | statement
varDecl     → "var" IDENTIFIER ( "=" expression )?
statement   → printStmt | block | exprStmt
printStmt   → "print" expression
block       → "{" declaration* "}"
exprStmt    → expression
expression  → assignment
assignment  → IDENTIFIER "=" assignment | logic_or
```

Where forms are legal:

- `var` declarations and `print` statements may appear at the top level and
  inside any block, nested to any depth. They end at a line break.
- `{ ... }` is a statement. A block may be empty, may sit on one line
  (`{ print 1 }`), and may span lines freely; line breaks inside braces do not
  end the block.
- Assignment is an expression, so `var y = (x = 15)` and `a = b = 3` work. It is
  right-associative. The target must be a plain variable name; `a + 1 = 2` and
  `1 = 2` are syntax errors ("Invalid assignment target.").
- `var x` with no initializer binds `x` to `nil`.
- A statement ends at a line break unless the last token can continue it. `=`
  joins the continuation tokens (`var total =` then the value on the next line).
  A line that starts with an operator is a new statement: `-2` on its own line is
  an expression statement, and `*2` is a syntax error.
- There is no statement terminator character. Two statements on one line need a
  block boundary between them; `print 1 print 2` is "Expect end of statement."
- After a syntax error the parser discards tokens up to the next line (or the `}`
  that closes the enclosing block), keeps parsing, reports every error it finds,
  prints nothing, executes nothing, and exits 65.

Precedence from lowest to highest is logical OR, logical AND, equality,
comparison, addition and subtraction, multiplication/division/remainder,
unary, and primary. Binary operators associate left; unary operators associate
right. In `--parse` and `--eval`, each non-empty line is one expression. An expression may continue on
the next line when the previous line ends with one of the implemented operators
(`+`, `-`, `*`, `/`, `%`, `==`, `!=`, `<`, `<=`, `>`, `>=`, `!`, `and`, `or`),
`(`, `,`, or `=`. A line beginning with an operator starts a new expression and is
a syntax error. An empty file or a file containing only comments is accepted
and produces no output. Member access, calls, `this`, and `new` are reserved
for later labs.

## Parse output format

```
(+ 2.0 (* 3.0 4.0))
(* (group (+ 2.0 3.0)) 4.0)
```

- Operators are printed before their operands in prefix, parenthesized form.
- Explicit groupings print as `(group expression)`.
- Numbers print with at least one fractional digit (`1.0`); strings are quoted
  and escape backslash, newline, tab, and double quote. Booleans print as
  `true` or `false`; nil prints as `nil`.
- A file with a syntax error prints no parsed expressions to stdout, reports
  each error with a line, column, source line, and caret on stderr, and exits
  65.

## Semantics

### Values and types

Runtime values use C# `object?`: `double` for numbers, `string` for strings,
`bool` for booleans, and `null` for `nil`.

### Value printing

- Numbers: invariant-culture formatting with trailing fractional zeros removed
  (`5`, not `5.0`); negative zero prints as `0`.
- Nil: `nil`.
- Strings: printed without quotes.
- Booleans: `true` or `false`.

### Truthiness

Only `false` and `nil` are falsey. Every other value, including `0` and the
empty string, is truthy.

### Operator semantics

- Arithmetic: `-`, `*`, `/`, and `%` require two numbers; unary `-` requires a
  number. `+` adds two numbers or concatenates two strings.
- Mixed types: runtime error for arithmetic and comparison; `+` does not coerce.
- Comparison: numbers only; results are booleans.
- Equality across types: false when the runtime types differ; equality works
  for numbers, strings, booleans, and nil.
- Division and modulo by zero: runtime errors (exit 70).
- Evaluation order: binary operands evaluate left to right; `and` and `or`
  short-circuit and return the deciding operand.

### Scope and bindings

COLLECTIVE is imperative, dynamically typed, and mutable. `var` creates a binding in the current scope; a declaration inside a block shadows an outer binding without replacing it. Re-declaring a name in the same scope replaces its value. Assignment updates the nearest existing binding found by walking outward through enclosing block scopes; assignment to an unknown name is a runtime error and never creates a binding.

Lookup follows lexical (static) scope: a name resolves to the nearest declaration in the surrounding source blocks. The initializer is evaluated before its new name is defined, so it can read an outer binding with the same name. A declaration without an initializer binds the name to `nil`.

A binding becomes visible when its declaration executes. Its storage lasts for that block's execution; Lab 4 has no closures that can retain a block after it exits. Values can change type through assignment because types belong to values, not names. File mode prints only explicit `print` statements; expression-statement results are discarded. The REPL also prints bare expression values and keeps variables across inputs. Undefined reads and assignments are runtime errors (exit 70 in file mode).

### Control flow and functions

`print`, `var`, expression, and block statements are implemented. Conditional and loop statements, functions, calls, and classes are not implemented yet; they are future work.

## Native functions


| Name | Arguments | Returns | Notes |
|---|---|---|---|
| None | — | — | Native functions are not implemented yet. |


## Errors and diagnostics

Message format (real output for `a;b`):

```text
[line 1, col 2] Error: Unexpected character ';'.
  1 | a;b
    |  ^
  Trace: 0 earlier line(s) read, 1 token(s) scanned before this error:
    line 1: IDENTIFIER(a) <-- error here
Token(type=IDENTIFIER, lexeme="a", literal=null, line=1)
Token(type=IDENTIFIER, lexeme="b", literal=null, line=1)
Token(type=EOF, lexeme="", literal=null, line=1)
Scanning reached the end of the file (line 1): 2 valid token(s), 1 error(s).
```

The `[line N, col C]` diagnostic, the source line, the caret, and the trace go to stderr. The token dump and the final summary go to stdout. A file is rejected only after the whole input has been scanned, so every valid token still appears.

Runtime errors use the `[line N, col C]` message prefix and exit 70.


| Failure | Exit code |
|---|---|
| Lexical error: unexpected character, invalid number, invalid escape, unterminated string | 65 |
| Syntax error: parser could not build a tree | 65 |
| Runtime error: bad operand type, division or modulo by zero | 70 |
| Usage error: unknown option or wrong argument count | 65 |
| Accepted: clean scan or successful execution | 0 |


## Testing conventions


| Folder | Activity | Mode | Flag |
|---|---|---|---|
| tests/lab0 | Smoke test | sidecar | none |
| tests/lab1 | Scanner | sidecar | `--tokenize` |
| tests/lab2 | Parser | sidecar | `--parse` |
| tests/lab3 | Evaluator | inline | `--eval` |
| tests/lab4 | Statements and scope | inline | none |
| tests/lab5 (planned) | Functions | inline | none |


Each source file under `tests/lab1` is paired with a `.expected` file holding the exact stdout of `./run --tokenize`. A rejected file also has a `.exit` file containing `65`. Expectations are read and signed off, never regenerated blindly. The folder covers keywords, identifiers, numbers (leading dot, trailing dot, underscores, commas), strings and escapes, comments, whitespace and line tracking, multi-character operators with their single-character neighbors, and error recovery.

On Windows, run these commands from Git Bash; on Linux/macOS, run them from Bash:

```bash
curl -sSL https://raw.githubusercontent.com/WhiteLicorice/cmsc-124-harness/v1.1/run_tests.py -o run_tests.py
./build.sh
python3 run_tests.py tests/lab0
python3 run_tests.py tests/lab1
python3 run_tests.py tests/lab2
python3 run_tests.py tests/lab3
python3 run_tests.py tests/lab4
```

## Sample code

The Lab 4 example is a small damage calculation with assignment and nested
block scopes. Run it with `./run examples/damage_turn.colt`.

```colt
var hp = 100
var armor = 5
var damage = 40
{
  var damage = 20
  hp = hp - damage - armor
  print damage
}
print hp
```

File-mode output:

```text
20
75
```

## Design rationale

- **No semicolons.** Newlines already exist in every source file, the scanner already tracks them, and a beginner is more likely to forget a terminator than to miscount a line. The parser uses token line numbers instead of a `NEWLINE` token, which keeps the scanner and the token output simple. In Lab 2, expressions continue onto the next line only when the previous line ends with an implemented operator, including `and` and `or`, or with `(` or `,`; continuation after `=` and `.` arrives with assignment and member access in later labs. That rule makes continuation visible at the end of the line instead of hiding it at the start of the next one.
- **Syntax error synchronization.** Line splitting follows the previous token instead of the open-parenthesis depth: a line break after a complete operand ends that expression even if an opening `(` is unmatched. The parser reports the missing `)` and resumes at the next expression line; only a trailing operator, `(`, or `,` continues the expression. This keeps one malformed group from consuming the rest of the file.
- **Word logical operators.** `and` and `or` read like English and match the target audience; the Lab 2 parser implements them with `and` binding tighter than `or`. `!` and `!=` stay because they are already familiar and removing them would make unary negation and inequality inconsistent.
- **OOP keywords reserved early.** Classes, inheritance, and access control are the language's premise, so the scanner reserves all seven words from the beginning. Reserving them now means one stable token vocabulary across the labs and no later renaming of user identifiers. `var` and `def` are reserved for explicit declarations; the planned binding semantics make assignment update an existing name so a typo becomes a runtime error instead of a silent new binding.
- **Keep `for` reserved for now.** The draft lab plan recommended dropping it, but the current group decision is to retain the keyword while its eventual loop syntax remains undecided. This keeps the scanner vocabulary stable until that syntax is settled.
- **Numeric ergonomics.** `.5` is accepted because it is readable; `5.` is split into a number and a dot so member access such as `5.toString` stays unambiguous. Underscores group digits the way Python does, while commas are rejected as separators because they already separate arguments.
- **Small string escape set.** `\n`, `\t`, `\"`, and `\\` cover the common cases. An invalid escape is reported rather than silently dropped, because a string that quietly loses a character is harder to debug than a rejected file.
- **Stable token dump.** A fixed, grep-able `Token(...)` format lets every lab compare exact output and makes scanner regressions visible in CI.
- **Diagnostics with context.** Every lexical error prints the location, the source line, a caret, and the tokens scanned so far. That trace is why the scanner prints its partial output before exiting 65.

## Known limitations

- Program mode supports `print`, `var`, expression statements, blocks, and assignment. The REPL keeps state and accepts multiline blocks. `--parse` and `--eval` remain expression-only modes.
- Conditional and loop statements, functions, calls, closures, and classes are not implemented yet. OOP keywords are reserved, but their forms are not parsed.
- `for` and `in` are reserved, but their loop syntax is not implemented in Lab 1.
- No block comments, no multiline strings, no exponent notation, and no comma digit separators.
- Identifiers are ASCII-only; Unicode identifiers are not supported.
- A rejected file prints its partial token dump to stdout before exiting 65. This is deliberate and was confirmed with the instructor; the Lab 1 manual's default says nothing rejected belongs on stdout.
- There is no type annotation syntax; `var` is always dynamically typed.

## Changelog


| Activity | What changed in the language |
|---|---|
| Lab 1 | Added `var`, `def`, `and`, `or`, and `in` to the reserved words; retained `for` as a keyword by the group's current decision. Froze the token output format and the lexical rules for numbers, strings, comments, and line-based termination. Documented the partial token dump on lexical errors. |
| Lab 2 | Added an expression grammar and recursive descent parser for literals, grouping, unary operators, logical `and`/`or`, arithmetic (including `%`), and comparisons. `--parse` prints prefix parenthesized ASTs, formats numbers with a fractional digit, and rejects syntax errors with exit 65. Assignment and postfix member/call syntax remain reserved for later labs. |
| Lab 3 | Added expression evaluation for literals, arithmetic, comparisons, equality, truthiness, and short-circuiting logical operators. `--eval` and the REPL print values; runtime errors report their location and exit 70 in file mode. |
| Lab 4 | Added program execution, `print`, mutable variables, assignment, lexical block scopes, syntax recovery, and a persistent statement-aware REPL. Added inline Lab 4 tests and documented binding and storage rules. |
