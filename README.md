# 🧩 JASON Compiler

\<p align="center">   \<img src="[https://img.shields.io/badge/Language-C%23-68217A?style=for-the-badge&logo=csharp&logoColor=white](https://img.shields.io/badge/Language-C%23-68217A?style=for-the-badge\&logo=csharp\&logoColor=white)" />   \<img src="[https://img.shields.io/badge/Framework-.NET-512BD4?style=for-the-badge&logo=dotnet&logoColor=white](https://img.shields.io/badge/Framework-.NET-512BD4?style=for-the-badge\&logo=dotnet\&logoColor=white)" />   \<img src="[https://img.shields.io/badge/UI-Windows%20Forms-0078D6?style=for-the-badge&logo=windows&logoColor=white](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?style=for-the-badge\&logo=windows\&logoColor=white)" />   \<img src="[https://img.shields.io/badge/Project-Compiler-2EA44F?style=for-the-badge](https://img.shields.io/badge/Project-Compiler-2EA44F?style=for-the-badge)" /> \</p>

A compiler project developed to analyze and process programs written in the JASON programming language. The project implements the main compiler phases, starting from lexical analysis and syntax parsing, followed by semantic analysis and dynamic evaluation.

---

## 📌 Project Overview

The JASON Compiler processes source code through a structured pipeline:

1. 🔍 **Lexical Analysis (Scanner):** Reads the source code and converts it into a sequence of tokens.
2. 🌳 **Syntax Analysis (Parser):** Validates the grammatical structure of the token sequence and builds a parse tree.
3. 🧠 **Semantic Analysis:** Checks semantic correctness, including variable declarations, scopes, types, and function usage.
4. ⚙️ **Dynamic Evaluation:** Evaluates supported expressions and statements while maintaining variable values and execution state.
5. ⚠️ **Error Reporting:** Detects and reports lexical, syntax, and semantic errors.

---

## ✨ Main Features

### 🔍 1. Lexical Analysis – Scanner

The Scanner is responsible for converting the source code into tokens.

**Implemented Features:**

- Recognition of keywords and data types.
- Identification of variables and identifiers.
- Recognition of integer and floating-point numbers.
- Handling of string and character literals.
- Detection of operators and delimiters.
- Ignoring whitespace and comments.
- Support for single-line (`//`) and multi-line (`/* */`) comments.
- Detection and reporting of lexical errors.
- Generation of a token stream for the next compiler phase.

### 🌳 2. Syntax Analysis – Parser

The Parser checks whether the token sequence follows the grammar rules of the JASON language.

**Supported Language Constructs:**

- Variable and constant declarations.
- Primitive data types and arrays.
- Class declarations.
- Function and method declarations.
- Constructors using `init`.
- Conditional statements (`if` and `else`).
- Loop statements (`while` and `for-in`).
- Range-based loops.
- Return, break, and continue statements.
- Arithmetic and logical expressions.
- Function and method calls.
- Object creation.
- Array and member access.
- Input and print statements.

The Parser also builds a parse tree to represent the program's syntactic structure.

### 🧠 3. Semantic Analysis

The Semantic Analyzer checks whether the program is semantically valid.

**Implemented Features:**

- Symbol table management.
- Hierarchical scope handling.
- Variable and constant declaration checking.
- Duplicate declaration detection.
- Undeclared identifier detection.
- Type compatibility checking.
- Array type consistency and access validation.
- Function argument and return-type checking.
- Validation of `break` and `continue` statements.
- Expression type propagation.
- Semantic error detection and reporting.

### ⚙️ 4. Dynamic Evaluation

The project includes dynamic evaluation for supported language constructs.

**Implemented Capabilities:**

- Evaluation of literal and arithmetic expressions.
- Evaluation of logical and conditional expressions.
- Tracking variable and constant values.
- Assignment evaluation.
- Array access and value handling.
- Execution of conditional statements.
- Evaluation of `while` loops and range-based `for` loops.
- Handling of `break` and `continue`.
- Detection of division and modulus by zero.
- Array bounds checking.
- A loop execution guard to prevent uncontrolled execution.

---

## 🔄 Compiler Architecture

The compiler follows a multi-stage architecture:

```text
          Source Code
               |
               v
       Lexical Analysis
            Scanner
               |
               v
          Token Stream
               |
               v
       Syntax Analysis
             Parser
               |
               v
           Parse Tree
               |
               v
       Semantic Analysis
               |
               v
       Symbol Table & Scopes
               |
               v
       Dynamic Evaluation
               |
               v
       Error Reporting
```

---

## 🛠️ Technologies Used

\<p>
&#x20; \<img src="[https://img.shields.io/badge/C%23-68217A?style=flat-square&logo=csharp&logoColor=white](https://img.shields.io/badge/C%23-68217A?style=flat-square\&logo=csharp\&logoColor=white)" />
&#x20; \<img src="[https://img.shields.io/badge/.NET-512BD4?style=flat-square&logo=dotnet&logoColor=white](https://img.shields.io/badge/.NET-512BD4?style=flat-square\&logo=dotnet\&logoColor=white)" />
&#x20; \<img src="[https://img.shields.io/badge/Windows%20Forms-0078D6?style=flat-square&logo=windows&logoColor=white](https://img.shields.io/badge/Windows%20Forms-0078D6?style=flat-square\&logo=windows\&logoColor=white)" />
\</p>

- C#
- .NET
- Windows Forms
- Regular Expressions
- Object-Oriented Programming
- Data Structures

---

## 📁 Project Structure

The main compiler components are organized into separate modules:

| Component                | Responsibility                                         |
| :----------------------- | :----------------------------------------------------- |
| 🔍 **Scanner**           | Lexical analysis and token generation                  |
| 🌳 **Parser**            | Syntax validation and parse tree construction          |
| 🧠 **Semantic Analyzer** | Semantic validation, symbol management, and evaluation |
| 🖥️ **Windows Forms**    | User interface for interacting with the compiler       |

---

## 💻 Example JASON Program

```jason
fun main() {
    var x: Int = 10;
    var y: Int = 20;

    if (x < y) {
        print(x + y);
    } else {
        print(x);
    }
}
```

---

## ⚠️ Error Handling

The compiler detects errors across different stages:

- 🔴 **Lexical Errors:** Invalid tokens or unrecognized characters.
- 🟠 **Syntax Errors:** Invalid program structures or grammar violations.
- 🟡 **Semantic Errors:** Undeclared variables, duplicate declarations, incompatible types, and invalid function usage.
- 🔵 **Evaluation Errors:** Issues such as division by zero and invalid array access.

---

## 🎯 Conclusion

The JASON Compiler demonstrates the implementation of fundamental compiler concepts through a modular architecture. It combines lexical analysis, syntax analysis, semantic validation, symbol table management, scope handling, and dynamic evaluation to process programs written in the JASON language.

---

\<p align="center">
&#x20; \<b>🚀 JASON Compiler — From Source Code to Semantic Analysis\</b>
\</p>
