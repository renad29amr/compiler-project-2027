using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JASON_Compiler
{

    public class Symbol
    {
        public string Name;
        public string Type;
        public string Kind;
        public string Scope;

        public Symbol(string name, string type, string kind, string scope)
        {
            Name = name;
            Type = type;
            Kind = kind;
            Scope = scope;
        }
    }
    public class SymbolTable
    {
        public List<Symbol> Symbols = new List<Symbol>();

        public bool Exists(string name, string CurrentScope)
        {   // check whether the table has the given name (variable or procedure)
            return Symbols.Any(s => s.Name == name && s.Scope == CurrentScope);
        }

        public void Add(Symbol symbol)
        {   // add new symbol (variable or procedure)
            Symbols.Add(symbol);
        }

        public Symbol Lookup(string name, string CurrentScope)
        {   // return the first element with this value or default element
            //return Symbols.FirstOrDefault(s => s.Name == name && s.Scope == CurrentScope);

            string scope = CurrentScope;

            while (scope != "Global")
            {
                Symbol symbol = Symbols.FirstOrDefault(s => s.Name == name && s.Scope == scope);

                if (symbol != null)
                {
                    return symbol;
                }

                int last = scope.LastIndexOf('.');
                if (last == -1)
                {
                    break;
                }
                scope = scope.Substring(0, last);
            }
            return Symbols.FirstOrDefault(s => s.Name == name && s.Scope == "Global");
        }
    }
    public class SemanticAnalyzer
    {
        public SymbolTable symbolTable = new SymbolTable();

        int ifScopeCounter = 0;
        int whileScopeCounter = 0;
        int loopDepth = 0;
        bool breakRequested = false;
        bool continueRequested = false;
        public string CurrentScope = "Global";
        Dictionary<string, object> RuntimeVal = new Dictionary<string, object>();
        string RunTimeScope = "Global";
        public void StartSemanticAnalysis(Node root)
        {
            Errors.Error_List.Clear();
            ifScopeCounter = 0;
            whileScopeCounter = 0;
            loopDepth = 0;
            symbolTable = new SymbolTable();
            CurrentScope = "Global";

            Traverse(root);

            if (!Errors.Error_List.Any(e => e.StartsWith("Semantic Error")))
            {
                DynamicAnalysis(root);
            }
        }
        bool isleaf(Node node)
        {
            return node.Children.Count == 0;
        }

        void ProcessVarDecl(Node node)
        {
            Node vardecls = node.Children[1];
            ProcessVarDecls(vardecls);
        }

        string Normalizetype(string type)
        {
            if (type == null)
            {
                return "Unknown";
            }
            switch (type.ToLower())
            {
                case "int":
                case "integer":
                    return "Int";

                case "float":
                case "real":
                    return "Float";

                case "bool":
                case "boolean":
                    return "Bool";

                case "char":
                    return "Char";

                case "string":
                    return "String";

                case "void":
                    return "Void";

                default:
                    return type;
            }

        }

        string GetType(Node node)
        {
            if (node == null)
            {
                return "Unknown";
            }
            if (node.Name == "ArrayType")
            {
                return "Array" + GetType(node.Children[2]);
            }
            if (node.Name == "Type")
            {
                return GetType(node.Children[0]);
            }
            if (node.Children.Count == 0)
            {
                return Normalizetype(node.Name);
            }
            return GetType(node.Children[0]);
        }
        string GetObjCreationType(Node node)
        {
            if (node == null)
            {
                return "Unknown";
            }
            if (node.Name == "ObjectCreation")
            {
                return node.Children[1].Name;
            }

            foreach (Node child in node.Children)
            {
                string type = GetObjCreationType(child);
                if (type != "unknown")
                {
                    return type;
                }
            }
            return "unknown";
        }
        void AddVar(Node id, Node Type, Node init, string kind)
        {
            string name = id.Name;
            string type = "unknown";
            if (Type != null && Type.Children.Count > 1)
            {
                type = GetType(Type.Children[1]);
            }
            else
            {
                type = GetObjCreationType(init);
            }
            if (symbolTable.Exists(name, CurrentScope))
            {
                Errors.Error_List.Add("Semantic Error : Duplicate declare for : " + name + "\r\n");
                return;
            }
            symbolTable.Add(new Symbol(name, type, kind, CurrentScope));
        }
        void ProcessVarDecls(Node node)
        {
            AddVar(
                node.Children[0],
                node.Children[1],
                node.Children[2],
                "Variable"
                );
            Node tail = node.Children[3];

            for (int i = 0; i + 3 < tail.Children.Count; i += 4)
            {
                AddVar(
                tail.Children[i + 1],
                tail.Children[i + 2],
                tail.Children[i + 3],
                "Variable"
                );
            }
        }

        void ProcessConstDecl(Node node)
        {
            string name = node.Children[1].Name;
            string type = GetType(node.Children[3]);

            if (symbolTable.Exists(name, CurrentScope))
            {
                Errors.Error_List.Add("Semantic Error: Duplicate Declare for: " + name + "\r\n");
                return;
            }
            symbolTable.Add(new Symbol(name, type, "Constant", CurrentScope));
        }

        void ProcessParam(Node node)
        {
            if (node.Children.Count == 0)
            {
                return;
            }
            ProcessParams(node.Children[0]);
            Node tail = node.Children[1];
            for (int i = 0; i < tail.Children.Count; i += 2)
            {
                ProcessParams(tail.Children[i + 1]);
            }
        }
        void ProcessConstructorDecl(Node node)
        {
            Node header = node.Children[0];
            string oldScope = CurrentScope;
            CurrentScope = oldScope + "." + header.Children[0].Name;

            ProcessParam(header.Children[2]);
            Analyze(node.Children[1]);
            CurrentScope = oldScope;
        }
        void ProcessParams(Node node)
        {
            string name = node.Children[0].Name;
            string type = GetType(node.Children[2]);

            if (symbolTable.Exists(name, CurrentScope))
            {
                Errors.Error_List.Add("Semantic Error : Duplicate Parameter : " + name + "\r\n");
                return;
            }
            symbolTable.Add(new Symbol(name, type, "Parameter", CurrentScope));

        }
        void ProcessFuncDecl(Node node)
        {
            Node header = node.Children[0];
            String funcName = header.Children[1].Name;
            String retType = GetType(header.Children[6]);

            if (symbolTable.Exists(funcName, CurrentScope))
            {
                Errors.Error_List.Add("Semantic Error: Duplicate Declare for: " + funcName + "\r\n");
                return;
            }
            symbolTable.Add(new Symbol(funcName, retType, "Function", CurrentScope));

            string oldScope = CurrentScope;
            if (oldScope == "Global")
            {
                CurrentScope = funcName;
            }
            else
            {
                CurrentScope = oldScope + "." + funcName;
            }
            try
            {
                ProcessParam(header.Children[3]);
                Analyze(node.Children[1]);
            }
            finally
            {
                CurrentScope = oldScope;
            }
        }

        void ProcessClassDecl(Node node)
        {
            string ClassName = node.Children[1].Name;
            if (symbolTable.Exists(ClassName, CurrentScope))
            {
                Errors.Error_List.Add("Semantic Error : Duplicate Class: " + ClassName + "\r\n");
                return;
            }
            symbolTable.Add(new Symbol(ClassName, "Class", "Class", CurrentScope));

            string oldScope = CurrentScope;
            CurrentScope = ClassName;
            try
            {
                Analyze(node.Children[2]);
            }
            finally
            {
                CurrentScope = oldScope;
            }
        }

        string GetLiteralType(Node node)
        {
            if (node.Children.Count > 0)
            {
                return GetLiteralType(node.Children[0]);
            }
            switch (node.TokenType)
            {
                case Token_Class.Int:
                    return "Int";
                case Token_Class.Float:
                    return "Float";
                case Token_Class.String:
                    return "String";
                case Token_Class.Char:
                    return "Char";
            }
            if (node.Name == "true" || node.Name == "false")
            {
                return "Bool";
            }
            if (node.Name == "null")
            {
                return "Null";
            }
            return "Unknown";
        }
        string GetPrimaryType(Node node)
        {
            if (node.Children.Count == 0)
            {
                return "Unknown";
            }

            Node child = node.Children[0];

            if (child.Name == "Literal" || child.Name == "IdentifierExpression")
            {
                return child.dType;
            }
            if (child.Name == "InputExpression")
            {
                return "String";
            }
            if (child.Name == "ParenthesizedExpression")
            {
                return child.Children[1].dType;
            }
            if (child.Name == "ObjectCreation")
            {
                return child.Children[1].Name;
            }
            return "Unknown";
        }

        string GetFactorType(Node node)
        {
            if (node.Children.Count == 0)
            {
                return "Unknown";
            }

            if (node.Children[0].Name == "UnaryOp")
            {
                Token_Class op = node.Children[0].Children[0].TokenType;
                string operandType = node.Children[1].dType;
                if (operandType.ToLower() == "int" || operandType.ToLower() == "float")
                {
                    return node.Children[1].dType;
                }
                Errors.Error_List.Add($"Semantic Error: Unary operator cannot be applied to type {operandType}");
                return "Unknown";
            }
            return node.Children[0].dType;
        }

        string GetResultType(string left, string right)
        {
            if (left == "Unknown" || right == "Unknown")
            {
                return "Unknown";
            }
            if ((left == "Float" && right == "Float") || (left == "Float" && right == "Int") || (left == "Int" && right == "Float"))
            {
                return "Float";
            }
            if (left == "Int" && right == "Int")
            {
                return "Int";
            }
            return "Unknown";
        }

        string GetTermType(Node node)
        {
            if (node.Children.Count < 2)
            {
                return "Unknown";
            }
            string res = node.Children[0].dType;
            Node tail = node.Children[1];
            for (int i = 0; i < tail.Children.Count; i += 2)
            {
                string op = tail.Children[i].Children[0].Name;
                string right = tail.Children[i + 1].dType;

                string resultType = GetResultType(res, right);

                if (res != "Unknown" &&
                    right != "Unknown" &&
                    resultType == "Unknown")
                {
                    Errors.Error_List.Add(
                        $"Semantic Error: Operator '{op}' cannot be applied to types '{res}' and '{right}'");
                }

                res = resultType;
            }
            return res;
        }

        string GetExpressionType(Node node)
        {
            if (node.Children.Count < 2)
            {
                return "Unknown";
            }
            string res = node.Children[0].dType;
            Node tail = node.Children[1];
            for (int i = 0; i < tail.Children.Count; i += 2)
            {
                string right = tail.Children[i + 1].dType;
                string op = tail.Children[i].Children[0].Name;
                string resultType = GetResultType(res, right);

                if (res != "Unknown" &&
                    right != "Unknown" &&
                    resultType == "Unknown")
                {
                    Errors.Error_List.Add(
                        $"Semantic Error: Operator '{op}' cannot be applied to types '{res}' and '{right}'");
                }

                res = resultType;
            }
            return res;
        }

        int CountArguments(Node argumentList)
        {
            if (argumentList == null || argumentList.Children.Count == 0)
                return 0;

            Node arguments = argumentList.Children[0];

            int count = 1;

            Node tail = arguments.Children[1];

            for (int i = 0; i < tail.Children.Count; i++)
            {
                if (tail.Children[i].Name == "Argument")
                    count++;
            }

            return count;
        }

        Symbol GetEnclosingFunction(string scope)
        {
            while (!string.IsNullOrEmpty(scope))
            {
                int lastDot = scope.LastIndexOf('.');

                string functionName = lastDot == -1
                    ? scope
                    : scope.Substring(lastDot + 1);

                string parentScope = lastDot == -1
                    ? "Global"
                    : scope.Substring(0, lastDot);

                foreach (Symbol symbol in symbolTable.Symbols)
                {
                    if (symbol.Kind == "Function" &&
                        symbol.Name == functionName &&
                        symbol.Scope == parentScope)
                    {
                        return symbol;
                    }
                }

                if (lastDot == -1)
                    break;

                scope = parentScope;
            }

            return null;
        }


        bool BlockAlwaysReturns(Node block)
        {
            if (block == null || block.Children.Count < 2)
                return false;

            return StatementsAlwaysReturns(block.Children[1]);
        }

        bool StatementsAlwaysReturns(Node statements)
        {
            if (statements == null)
                return false;

            foreach (Node statement in statements.Children)
            {
                if (StatementAlwaysReturns(statement))
                    return true;
            }

            return false;
        }

        bool StatementAlwaysReturns(Node statement)
        {
            if (statement == null || statement.Children.Count == 0)
                return false;

            Node actualStatement = statement.Children[0];

            if (actualStatement.Name == "ReturnStatement")
                return true;

            if (actualStatement.Name == "Block")
                return BlockAlwaysReturns(actualStatement);

            if (actualStatement.Name == "IfStatement")
            {
                Node ifBlock = actualStatement.Children[2];
                Node elseClause = actualStatement.Children[3];

                if (elseClause.Children.Count < 2)
                    return false;

                Node elseBlock = elseClause.Children[1];

                return BlockAlwaysReturns(ifBlock)
                    && BlockAlwaysReturns(elseBlock);
            }

            return false;
        }


        void BottomUP(Node node)
        {
            if (node == null)
            {
                return;
            }
            foreach (Node child in node.Children)
            {
                BottomUP(child);
            }
            switch (node.Name)
            {
                case "Literal":
                    node.dType = GetLiteralType(node);
                    break;
                case "PrimaryExpression":
                    node.dType = GetPrimaryType(node);
                    break;
                case "Factor":
                    node.dType = GetFactorType(node);
                    break;
                case "Term":
                    node.dType = GetTermType(node);
                    break;
                case "Expression":
                    node.dType = GetExpressionType(node);
                    break;
                case "ParenthesizedExpression":
                    node.dType = node.Children[1].dType;
                    break;
                case "IdentifierExpression":
                    {
                        if (node.Children.Count > 0)
                        {
                            string name = node.Children[0].Name;

                            Symbol symbol = symbolTable.Lookup(name, node.Scope);

                            int callIndex = node.Children.FindIndex(
                                c => c.TokenType == Token_Class.LParen
                            );
                            int dotIndex = node.Children.FindIndex(
    c => c.TokenType == Token_Class.Dot
);

                            if (dotIndex != -1 && symbol != null)
                            {
                                string memberName = node.Children[dotIndex + 1].Name;

                                symbol = symbolTable.Lookup(memberName, symbol.Type);

                                name = memberName;
                            }
                            // Function Call
                            if (callIndex != -1)
                            {
                                if (symbol == null)
                                {
                                    Errors.Error_List.Add(
                                        "Semantic Error: Undeclared function: " + name + "\r\n"
                                    );

                                    node.dType = "Unknown";
                                    break;
                                }

                                if (symbol.Kind != "Function")
                                {
                                    Errors.Error_List.Add(
                                        "Semantic Error: '" + name + "' is not a function\r\n"
                                    );

                                    node.dType = "Unknown";
                                    break;
                                }

                                Node argumentList = node.Children.Find(
                                    c => c.Name == "ArgumentList"
                                );

                                int argumentsCount = CountArguments(argumentList);

                                string functionScope = symbol.Scope == "Global"
                                    ? name
                                    : symbol.Scope + "." + name;

                                List<Symbol> parameters = new List<Symbol>();

                                foreach (Symbol s in symbolTable.Symbols)
                                {
                                    if (s.Kind == "Parameter" && s.Scope == functionScope)
                                        parameters.Add(s);
                                }

                                int parametersCount = parameters.Count;

                                if (argumentsCount != parametersCount)
                                {
                                    Errors.Error_List.Add(
                                        $"Semantic Error: Function '{name}' expects {parametersCount} arguments, but got {argumentsCount}\r\n"
                                    );
                                }

                                // Check argument types
                                if (argumentList != null && argumentList.Children.Count > 0)
                                {
                                    Node arguments = argumentList.Children[0];
                                    List<Node> argumentNodes = new List<Node>();

                                    argumentNodes.Add(arguments.Children[0]);

                                    Node tail = arguments.Children[1];

                                    foreach (Node child in tail.Children)
                                    {
                                        if (child.Name == "Argument")
                                            argumentNodes.Add(child);
                                    }

                                    int count = Math.Min(argumentNodes.Count, parameters.Count);

                                    for (int i = 0; i < count; i++)
                                    {
                                        string argumentType = argumentNodes[i].Children[0].dType;
                                        string parameterType = parameters[i].Type;

                                        if (argumentType != "Unknown" &&
                                            parameterType != "Unknown" &&
                                            argumentType != parameterType)
                                        {
                                            Errors.Error_List.Add(
                                                $"Semantic Error: Argument {i + 1} of function '{name}' expects '{parameterType}', but got '{argumentType}'\r\n"
                                            );
                                        }
                                    }
                                }

                                // Set function return type
                                node.dType = symbol.Type;
                            }
                            else
                            {
                                // Normal Identifier
                                if (symbol != null)
                                {
                                    Node access = node.Children.FirstOrDefault(
                                        c => c.Name == "ArrayAccessTail"
                                    );

                                    if (access != null && symbol.Type.StartsWith("Array"))
                                    {
                                        node.dType = symbol.Type.Substring(5);
                                    }
                                    else
                                    {
                                        node.dType = symbol.Type;
                                    }
                                }
                                else
                                {
                                    Errors.Error_List.Add(
                                        "Semantic Error: Undeclared identifier: " + name + "\r\n"
                                    );

                                    node.dType = "Unknown";
                                }
                            }
                        }

                        break;
                    }

                case "VarDecls":
                    {
                        Node id = node.Children[0];
                        Node optionalType = node.Children[1];
                        Node init = node.Children[2];

                        if (init.Children.Count > 1)
                        {
                            Node value = init.Children[1];
                            string initializerType = "Unknown";

                            // Array initializer
                            if (value.Children.Count > 0 &&
                                (value.Children[0].Name == "[" ||
                                 value.Children[0].Name == "LBracket"))
                            {
                                Node list = value.Children[1];

                                if (list.Children.Count > 0)
                                {
                                    Node firstElement = list.Children[0];
                                    string elementType = firstElement.Children[0].dType;
                                    bool validArray = true;

                                    Node tail = list.Children[1];

                                    for (int i = 0; i < tail.Children.Count; i += 2)
                                    {
                                        string currentType =
                                            tail.Children[i + 1].Children[0].dType;

                                        if (currentType != elementType)
                                        {
                                            validArray = false;
                                            break;
                                        }
                                    }

                                    if (validArray)
                                        initializerType = "Array" + elementType;
                                    else
                                        Errors.Error_List.Add(
                                            $"Semantic Error: Array '{id.Name}' contains incompatible element types\r\n"
                                        );
                                }
                            }
                            else
                            {
                                initializerType = value.Children[0].dType;
                            }

                            if (initializerType != "Unknown")
                            {
                                Symbol symbol = symbolTable.Lookup(id.Name, node.Scope);

                                if (optionalType.Children.Count == 0)
                                {
                                    if (symbol != null)
                                        symbol.Type = initializerType;
                                }
                                else
                                {
                                    string declaredType = GetType(optionalType.Children[1]);

                                    if (declaredType != initializerType)
                                    {
                                        Errors.Error_List.Add(
                                            $"Semantic Error: Cannot assign '{initializerType}' to variable '{id.Name}' of type '{declaredType}'\r\n"
                                        );
                                    }
                                }
                            }
                        }

                        break;
                    }

                case "VarDeclsTail":
                    {
                        for (int i = 0; i + 3 < node.Children.Count; i += 4)
                        {
                            Node id = node.Children[i + 1];
                            Node optionalType = node.Children[i + 2];
                            Node init = node.Children[i + 3];

                            if (init.Children.Count > 1)
                            {
                                Node value = init.Children[1];
                                string initializerType = "Unknown";

                                if (value.Children.Count > 0 &&
                                    (value.Children[0].Name == "[" ||
                                     value.Children[0].Name == "LBracket"))
                                {
                                    Node list = value.Children[1];

                                    if (list.Children.Count > 0)
                                    {
                                        Node firstElement = list.Children[0];
                                        string elementType = firstElement.Children[0].dType;
                                        bool validArray = true;

                                        Node tail = list.Children[1];

                                        for (int j = 0; j < tail.Children.Count; j += 2)
                                        {
                                            string currentType =
                                                tail.Children[j + 1].Children[0].dType;

                                            if (currentType != elementType)
                                            {
                                                validArray = false;
                                                break;
                                            }
                                        }

                                        if (validArray)
                                            initializerType = "Array" + elementType;
                                        else
                                            Errors.Error_List.Add(
                                                $"Semantic Error: Array '{id.Name}' contains incompatible element types\r\n"
                                            );
                                    }
                                }
                                else
                                {
                                    initializerType = value.Children[0].dType;
                                }

                                if (initializerType != "Unknown")
                                {
                                    Symbol symbol = symbolTable.Lookup(id.Name, node.Scope);

                                    if (optionalType.Children.Count == 0)
                                    {
                                        if (symbol != null)
                                            symbol.Type = initializerType;
                                    }
                                    else
                                    {
                                        string declaredType = GetType(optionalType.Children[1]);

                                        if (declaredType != initializerType)
                                        {
                                            Errors.Error_List.Add(
                                                $"Semantic Error: Cannot assign '{initializerType}' to variable '{id.Name}' of type '{declaredType}'\r\n"
                                            );
                                        }
                                    }
                                }
                            }
                        }

                        break;
                    }

                case "Condition":
                    {
                        string left = node.Children[0].dType;
                        Node tail = node.Children[1];

                        if (left == "Unknown")
                        {
                            node.dType = "Unknown";
                            break;
                        }

                        if (tail.Children.Count == 0)
                        {
                            node.dType = left;

                            if (left != "Bool")
                            {
                                Errors.Error_List.Add(
                                    $"Semantic Error: Condition must be Bool, but got '{left}'");
                            }
                        }
                        else
                        {
                            string op = tail.Children[0].Children[0].Name;
                            string right = tail.Children[1].dType;

                            if (right == "Unknown")
                            {
                                node.dType = "Unknown";
                                break;
                            }

                            bool bothNumeric =
                                (left == "Int" || left == "Float") &&
                                (right == "Int" || right == "Float");

                            bool sameType = left == right;

                            bool isEquality = op == "==" || op == "!=";

                            bool valid = isEquality
                                ? sameType || bothNumeric
                                : bothNumeric;

                            if (!valid)
                            {
                                Errors.Error_List.Add(
                                    $"Semantic Error: Operator '{op}' cannot be applied to types '{left}' and '{right}'");

                                node.dType = "Unknown";
                            }
                            else
                            {
                                node.dType = "Bool";
                            }
                        }

                        break;
                    }

                case "IdentifierStatement":
                    {
                        string name = node.Children[0].Name;

                        int assignIndex = node.Children.FindIndex(
                            c => c.TokenType == Token_Class.Assign
                        );

                        int callIndex = node.Children.FindIndex(
                            c => c.TokenType == Token_Class.LParen
                        );

                        // Function Call
                        if (callIndex != -1)
                        {
                            Symbol symbol = symbolTable.Lookup(name, node.Scope);

                            int dotIndex = node.Children.FindIndex(c => c.TokenType == Token_Class.Dot);

                            if (dotIndex != -1 && symbol != null)
                            {
                                string memberName = node.Children[dotIndex + 1].Name;

                                symbol = symbolTable.Lookup(memberName, symbol.Type);

                                name = memberName;
                            }

                            if (symbol == null)
                            {
                                Errors.Error_List.Add(
                                    "Semantic Error: Undeclared function: " + name + "\r\n"
                                );
                                break;
                            }

                            if (symbol.Kind != "Function")
                            {
                                Errors.Error_List.Add(
                                    "Semantic Error: '" + name + "' is not a function\r\n"
                                );
                                break;
                            }

                            Node argumentList = node.Children.Find(
                                c => c.Name == "ArgumentList"
                            );

                            int argumentsCount = CountArguments(argumentList);

                            string functionScope = symbol.Scope == "Global"
                                ? name
                                : symbol.Scope + "." + name;

                            List<Symbol> parameters = new List<Symbol>();

                            foreach (Symbol s in symbolTable.Symbols)
                            {
                                if (s.Kind == "Parameter" && s.Scope == functionScope)
                                    parameters.Add(s);
                            }

                            int parametersCount = parameters.Count;

                            if (argumentsCount != parametersCount)
                            {
                                Errors.Error_List.Add(
                                    $"Semantic Error: Function '{name}' expects {parametersCount} arguments, but got {argumentsCount}\r\n"
                                );
                            }

                            // Check argument types
                            if (argumentList != null && argumentList.Children.Count > 0)
                            {
                                Node arguments = argumentList.Children[0];
                                List<Node> argumentNodes = new List<Node>();

                                argumentNodes.Add(arguments.Children[0]);

                                Node tail = arguments.Children[1];

                                foreach (Node child in tail.Children)
                                {
                                    if (child.Name == "Argument")
                                        argumentNodes.Add(child);
                                }

                                int count = Math.Min(argumentNodes.Count, parameters.Count);

                                for (int i = 0; i < count; i++)
                                {
                                    string argumentType = argumentNodes[i].Children[0].dType;
                                    string parameterType = parameters[i].Type;

                                    if (argumentType != "Unknown" &&
                                        parameterType != "Unknown" &&
                                        argumentType != parameterType)
                                    {
                                        Errors.Error_List.Add(
                                            $"Semantic Error: Argument {i + 1} of function '{name}' expects '{parameterType}', but got '{argumentType}'\r\n"
                                        );
                                    }
                                }
                            }
                        }

                        // Assignment
                        if (assignIndex != -1)
                        {
                            Symbol symbol = symbolTable.Lookup(name, node.Scope);

                            if (symbol != null)
                            {
                                if (symbol.Kind == "Constant")
                                {
                                    Errors.Error_List.Add(
                                        $"Semantic Error: Cannot reassign constant '{name}'\r\n"
                                    );
                                }
                                Node access = node.Children.FirstOrDefault(c => c.Name == "ArrayAccessTail");

                                string targetType = symbol.Type;

                                if (access != null && targetType.StartsWith("Array"))
                                {
                                    targetType = targetType.Substring(5);
                                }

                                string valueType = node.Children[assignIndex + 1].dType;
                                if (targetType != "Unknown" &&
                                    valueType != "Unknown" &&
                                    targetType != valueType)
                                {
                                    Errors.Error_List.Add(
                                        $"Semantic Error: Cannot assign '{valueType}' to variable '{name}' of type '{targetType}'\r\n"
                                    );
                                }
                            }
                        }

                        break;
                    }

                case "ReturnStatement":
                    {
                        Node returnValue = node.Children[1];

                        Symbol function = GetEnclosingFunction(node.Scope);

                        if (function != null)
                        {
                            string expectedType = function.Type;

                            string actualType = returnValue.Children.Count > 0
                                ? returnValue.Children[0].dType
                                : "Void";

                            if (actualType != "Unknown" &&
                                actualType != expectedType)
                            {
                                Errors.Error_List.Add(
                                    $"Semantic Error: Function '{function.Name}' returns '{actualType}', but expected '{expectedType}'\r\n"
                                );
                            }
                        }

                        break;
                    }


                case "FunctionDecl":
                    {
                        Node header = node.Children[0];
                        Node body = node.Children[1];

                        string functionName = header.Children[1].Name;
                        string returnType = GetType(header.Children[6]);

                        if (returnType != "Void" && !BlockAlwaysReturns(body))
                        {
                            Errors.Error_List.Add(
                                $"Semantic Error: Function '{functionName}' must return a value on all paths\r\n"
                            );
                        }

                        break;
                    }

            }
        }
        void CheckId(Node identifier)
        {
            string name = identifier.Name;
            Symbol symbol = symbolTable.Lookup(name, CurrentScope);

            if (symbol == null)
            {
                Errors.Error_List.Add("Semantic Error : Undeclred Identifier: " + name + "\r\n");
            }
        }

        void DynamicVarDecl(Node node)
        {
            Node vars = node.Children[1];
            DynamicVarDecls(vars);
        }

        void DynamicVarDecls(Node node)
        {
            DynamicAddVar(node.Children[0], node.Children[2]);

            Node tail = node.Children[3];

            for (int i = 0; i < tail.Children.Count; i += 4)
            {
                DynamicAddVar(tail.Children[i + 1], tail.Children[i + 3]);

            }
        }

        void DynamicAddVar(Node id, Node init)
        {
            if (init.Children.Count > 0)
            {
                object val = EvaluateInit(init.Children[1]);
                RuntimeVal[RunTimeScope + "." + id.Name] = val;
                id.Value = val;
                init.Value = val;
            }
        }

        void DynamicConstDecl(Node node)
        {
            object val = EvaluateInit(node.Children[5]);
            RuntimeVal[RunTimeScope + "." + node.Children[1].Name] = val;
            node.Children[1].Value = val;
            node.Value = val;
        }
        void DynamicStatement(Node node)
        {
            if (node == null || node.Children.Count == 0)
            {
                return;
            }
            if (node.Name == "Statement")
            {
                DynamicStatement(node.Children[0]);
                return;
            }
            if (node.Name == "Statements")
            {
                foreach (Node child in node.Children)
                {
                    DynamicStatement(child);

                    if (breakRequested || continueRequested)
                        break;
                }

                return;
            }
            if (node.Name == "Block")
            {
                DynamicStatement(node.Children[1]);
                return;
            }
            if (node.Name == "VarDecl")
            {
                DynamicVarDecl(node);
                return;
            }
            if (node.Name == "ConstDecl")
            {
                DynamicConstDecl(node);
                return;
            }
            if (node.Name == "IdentifierStatement")
            {
                int assign = node.Children.FindIndex(c => c.Name == "=");
                if (assign != -1)
                {
                    string name = node.Children[0].Name;
                    object val = EvaluateExpression(node.Children[assign + 1]);
                    Node access = node.Children.FirstOrDefault(c => c.Name == "ArrayAccessTail");
                    if (access != null)
                    {
                        object indxVal = EvaluateExpression(access.Children[1]);
                        object arrVal = GetRuntimeVal(name);
                        if (arrVal is List<object> && indxVal != null)
                        {
                            List<object> arr = (List<object>)arrVal;
                            Double indx = Convert.ToDouble(indxVal);
                            if (indx >= 0 && indx < arr.Count && indx % 1 == 0)
                            {
                                arr[(int)indx] = val;
                            }
                            else
                            {
                                Errors.Error_List.Add("Dynamic Semantic Error : Array index out of range\r\n");

                            }
                        }
                    }
                    else
                    {
                        RuntimeVal[RunTimeScope + "." + name] = val;
                        node.Children[0].Value = val;
                    }
                }
                return;
            }
            if (node.Name == "BreakStatement")
            {
                breakRequested = true;
                return;
            }

            if (node.Name == "ContinueStatement")
            {
                continueRequested = true;
                return;
            }
            if (node.Name == "ReturnStatement")
            {
                if (node.Children[1].Children.Count > 0)
                {
                    EvaluateExpression(node.Children[1].Children[0]);
                }
                return;
            }
            if (node.Name == "IfStatement")
            {
                bool cond = EvaluateCondition(node.Children[1]);
                if (cond)
                {
                    DynamicStatement(node.Children[2]);
                }
                else if (node.Children[3].Children.Count > 0)
                {
                    DynamicStatement(node.Children[3].Children[1]);
                }
                return;
            }
            if (node.Name == "WhileStatement")
            {
                int cnt = 0;

                while (EvaluateCondition(node.Children[1]))
                {
                    DynamicStatement(node.Children[2]);

                    if (breakRequested)
                    {
                        breakRequested = false;
                        break;
                    }

                    if (continueRequested)
                    {
                        continueRequested = false;
                    }

                    cnt++;

                    if (cnt >= 10000)
                    {
                        Errors.Error_List.Add(
                            "Dynamic Semantic Error: infinite loop"
                        );
                        break;
                    }
                }

                return;
            }
            if (node.Name == "ForStatement")
            {
                Node range = node.Children[3].Children[0];

                if (range.Children.Count == 3)
                {
                    double start = Convert.ToDouble(
                        EvaluateExpression(range.Children[0])
                    );

                    double end = Convert.ToDouble(
                        EvaluateExpression(range.Children[2])
                    );

                    string name = node.Children[1].Name;

                    for (double i = start; i <= end; i++)
                    {
                        RuntimeVal[RunTimeScope + "." + name] = i;

                        DynamicStatement(node.Children[4]);

                        if (breakRequested)
                        {
                            breakRequested = false;
                            break;
                        }

                        if (continueRequested)
                        {
                            continueRequested = false;
                            continue;
                        }
                    }
                }

                return;
            }
        }

        object GetRuntimeVal(string name)
        {
            string key = RunTimeScope + "." + name;

            if (RuntimeVal.ContainsKey(key))
            {
                return RuntimeVal[key];
            }

            key = "Global." + name;
            if (RuntimeVal.ContainsKey(key))
            {
                return RuntimeVal[key];
            }
            return null;
        }

        object EvaluateInit(Node node)
        {
            if (node.Children.Count == 0)
            {
                return null;
            }
            if (node.Children[0].Name == "[" || node.Children[0].Name == "LBracket")
            {
                List<object> arr = new List<object>();
                Node list = node.Children[1];
                if (list.Children.Count > 0)
                {
                    arr.Add(EvaluateInit(list.Children[0]));
                    Node tail = list.Children[1];
                    for (int i = 0; i < tail.Children.Count; i += 2)
                    {
                        arr.Add(EvaluateInit(tail.Children[i + 1]));
                    }

                }
                return arr;
            }
            return EvaluateExpression(node.Children[0]);
        }

        object EvaluateExpression(Node node)
        {
            object res = EvaluateTerm(node.Children[0]);
            Node tail = node.Children[1];

            for (int i = 0; i < tail.Children.Count; i += 2)
            {
                string op = tail.Children[i].Children[0].Name;
                object right = EvaluateTerm(tail.Children[i + 1]);
                res = Calculate(res, right, op);
            }
            return res;
        }

        bool EvaluateCondition(Node node)
        {
            object left = EvaluateExpression(node.Children[0]);
            Node tail = node.Children[1];
            if (tail.Children.Count == 0)
            {
                return left is bool && (bool)left;
            }
            string op = tail.Children[0].Children[0].Name;
            object right = EvaluateExpression(tail.Children[1]);
            if (left == null || right == null)
            {
                return false;
            }
            if (left is double || right is int)
            {
                double l = Convert.ToDouble(left);
                double r = Convert.ToDouble(right);
                switch (op)
                {
                    case ">":
                        return l > r;
                    case "<":
                        return l < r;
                    case ">=":
                        return l >= r;
                    case "<=":
                        return l <= r;
                    case "==":
                        return l == r;
                    case "!=":
                        return l != r;
                }
            }
            switch (op)
            {
                case "==":
                    return left.Equals(right);
                case "!=":
                    return !left.Equals(right);
            }
            return false;
        }

        object EvaluateTerm(Node node)
        {
            object res = EvaluateFactor(node.Children[0]);
            Node tail = node.Children[1];
            for (int i = 0; i < tail.Children.Count; i += 2)
            {
                string op = tail.Children[i].Children[0].Name;
                object right = EvaluateFactor(tail.Children[i + 1]);
                res = Calculate(res, right, op);
            }
            return res;
        }

        object EvaluateFactor(Node node)
        {
            if (node.Children[0].Name == "UnaryOp")
            {
                object val = EvaluateFactor(node.Children[1]);
                string op = node.Children[0].Children[0].Name;
                if (op == "-" && val != null)
                {
                    return -Convert.ToDouble(val);
                }
                return val;
            }
            return EvaluatePrim(node.Children[0]);
        }
        object EvaluatePrim(Node node)
        {
            Node child = node.Children[0];
            if (child.Name == "Literal")
            {
                return EvaluateLiteral(child);
            }
            if (child.Name == "ParenthesizedExpression")
            {
                return EvaluateExpression(child.Children[1]);
            }
            if (child.Name == "IdentifierExpression")
            {
                return EvaluateId(child);
            }
            return null;
        }


        object EvaluateLiteral(Node node)
        {
            if (node.Children.Count > 0)
            {
                return EvaluateLiteral(node.Children[0]);
            }
            double num;
            if (node.TokenType == Token_Class.Int || node.TokenType == Token_Class.Float)
            {
                if (double.TryParse(node.Name, out num))
                {
                    return num;
                }
            }
            if (node.TokenType == Token_Class.String || node.TokenType == Token_Class.Char)
            {
                return node.Name.Trim('"', '\'');
            }
            if (node.Name == "true")
            {
                return true;
            }
            if (node.Name == "false")
            {
                return false;
            }
            return null;
        }

        object Calculate(object left, object right, string op)
        {
            if (left == null || right == null)
            {
                return null;
            }
            if (!(left is double || left is int) || !(right is double || right is int))
            {
                return null;
            }
            double l = Convert.ToDouble(left);
            double r = Convert.ToDouble(right);
            switch (op)
            {
                case "+":
                    return l + r;
                case "-":
                    return l - r;
                case "*":
                    return l * r;
                case "/":
                    if (r == 0)
                    {
                        Errors.Error_List.Add("Dyanmic Semantic Error: Divide by 0 \r\n");
                        return null;
                    }
                    return l / r;
                case "%":
                    if (r == 0)
                    {
                        Errors.Error_List.Add("Dyanmic Semantic Error: Modulos by 0 \r\n");
                        return null;
                    }
                    return l % r;
            }
            return null;
        }

        object EvaluateId(Node node)
        {
            string name = node.Children[0].Name;
            object val = GetRuntimeVal(name);

            Node access = node.Children.FirstOrDefault(c => c.Name == "ArrayAccessTail");
            if (access != null)
            {
                object indxVal = EvaluateExpression(access.Children[1]);
                if (indxVal == null || !(indxVal is double || indxVal is int))
                {
                    Errors.Error_List.Add("Dynamic Semantic Error : invalid array index \r\n");
                    return null;
                }
                if (!(val is List<object>))
                {
                    Errors.Error_List.Add(
                        "Dynamic Semantic Error : Variable is not initialized array \r\n"
                    );
                    return null;
                }
                double indx = Convert.ToDouble(indxVal);
                List<object> arr = (List<object>)val;
                if (indx < 0 || indx >= arr.Count || indx % 1 != 0)
                {
                    Errors.Error_List.Add("Dynamic Semantic Error : index out of array range \r\n");
                    return null;
                }
                node.Value = arr[(int)indx];
                return node.Value;
            }
            node.Value = val;
            return val;
        }
        void DynamicAnalysis(Node root)
        {
            RuntimeVal.Clear();
            breakRequested = false;
            continueRequested = false;
            RunTimeScope = "Global";

            if (root.Children.Count == 0)
            {
                return;
            }
            Node decls = root.Children[0];
            Node mainBlk = null;

            foreach (Node decl in decls.Children)
            {
                Node item = decl.Children[0];
                if (item.Name == "VarDecl")
                {
                    DynamicVarDecl(item);
                }
                else if (item.Name == "ConstDecl")
                {
                    DynamicConstDecl(item);
                }
                else if (item.Name == "FunctionDecl")
                {
                    Node header = item.Children[0];
                    if (header.Children[1].Name == "main")
                    {
                        mainBlk = item.Children[1];
                    }
                }
            }
            if (mainBlk != null)
            {
                RunTimeScope = "main";
                DynamicStatement(mainBlk);
            }
        }

        void AnalyzeInNewScope(Node block, string scopeName)
        {
            string oldScope = CurrentScope;
            CurrentScope = oldScope + "." + scopeName;

            try
            {
                Analyze(block);
            }
            finally
            {
                CurrentScope = oldScope;
            }
        }

        void Analyze(Node node)
        {

            // write your code here and add any additional functions you need
            if (node == null)
            {
                return;
            }

            node.Scope = CurrentScope; ;

            if (node.Name == "VarDecl")
            {
                ProcessVarDecl(node);
            }
            if (node.Name == "ConstDecl")
            {
                ProcessConstDecl(node);
            }
            if (node.Name == "ClassDecl")
            {
                ProcessClassDecl(node);
                return;
            }
            if (node.Name == "FunctionDecl")
            {
                ProcessFuncDecl(node);
                return;
            }
            if (node.Name == "ConstructorDecl")
            {
                ProcessConstructorDecl(node);
                return;
            }
            if (node.Name == "IfStatement")
            {
                Analyze(node.Children[0]); // if keyword
                Analyze(node.Children[1]); // Condition

                ifScopeCounter++;
                AnalyzeInNewScope(node.Children[2], "If" + ifScopeCounter);

                if (node.Children[3].Children.Count > 0)
                {
                    AnalyzeInNewScope(
                        node.Children[3].Children[1],
                        "Else" + ifScopeCounter
                    );
                } // ElseClause
                return;
            }
            if (node.Name == "WhileStatement")
            {
                Analyze(node.Children[0]);
                Analyze(node.Children[1]);
                whileScopeCounter++;
                loopDepth++;

                try
                {
                    AnalyzeInNewScope(node.Children[2], "While" + whileScopeCounter);
                }
                finally
                {
                    loopDepth--;
                }

                return;
            }

            if (node.Name == "ForStatement")
            {
                Analyze(node.Children[0]);
                Analyze(node.Children[2]);
                Analyze(node.Children[3]);

                whileScopeCounter++;

                string oldScope = CurrentScope;
                CurrentScope = oldScope + "." + node.Name;

                Node loopId = node.Children[1];

                loopId.Scope = CurrentScope;

                if (!symbolTable.Exists(loopId.Name, CurrentScope))
                {
                    symbolTable.Add(
                        new Symbol(loopId.Name, "Int", "Variable", CurrentScope)
                    );
                }

                loopDepth++;

                try
                {
                    AnalyzeInNewScope(node.Children[4], "For" + whileScopeCounter);
                }
                finally
                {
                    loopDepth--;
                    CurrentScope = oldScope;
                }

                return;
            }

            if (node.Name == "BreakStatement" || node.Name == "ContinueStatement")
            {
                if (loopDepth == 0)
                {
                    string statement = node.Name == "BreakStatement"
                        ? "break"
                        : "continue";

                    Errors.Error_List.Add(
                        $"Semantic Error: '{statement}' cannot be used outside a loop\r\n"
                    );
                }

                return;
            }
            foreach (Node child in node.Children)
            {
                Analyze(child);
            }
        }
        void Traverse(Node root)
        {
            if (root == null)
            {
                return;
            }
            Analyze(root);
            BottomUP(root);
        }
    }
}