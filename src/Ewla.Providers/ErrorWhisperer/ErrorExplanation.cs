namespace Ewla.Providers.ErrorWhisperer;

public record ErrorExplanation(string Title, string Summary, string Detail);

public static class ErrorDatabase
{
    public static readonly Dictionary<string, ErrorExplanation> KnownErrors = new()
    {
        ["C2065"] = new(
            "Undeclared Identifier",
            "The compiler found an undeclared identifier. This usually means the variable or type hasn't been declared in the current scope, or you're missing a #include directive.",
            "Common causes:\n- Typo in the identifier name\n- Missing #include for the header that declares it\n- The declaration is in a different namespace (missing 'using namespace' or qualified name)\n- The variable is declared in a different scope (e.g., inside an if block)"),

        ["C2061"] = new(
            "Syntax Error",
            "This syntax error means the compiler encountered an unexpected token. It is usually caused by a missing semicolon, mismatched braces, or a bad template declaration.",
            "Common causes:\n- Missing semicolon at the end of a class definition or statement\n- Mismatched parentheses or braces\n- Incorrect template syntax\n- Using a keyword as an identifier"),

        ["C1083"] = new(
            "Cannot Open Include File",
            "The compiler cannot find the specified include file. Check that the file exists and the include path is configured correctly.",
            "Common causes:\n- The header file doesn't exist or has a different name\n- The include directory isn't in the project's include paths\n- Case sensitivity mismatch (especially when cross-compiling)\n- Relative path is wrong from the including file's location"),

        ["LNK2019"] = new(
            "Unresolved External Symbol",
            "The linker reports an unresolved external symbol. This means something was declared (e.g., in a header) but never implemented or its library wasn't linked.",
            "Common causes:\n- Function declared in a header but never defined in any .cpp file\n- Missing library in the linker inputs (e.g., forgot to link a .lib)\n- Name mangling mismatch (missing extern \"C\" for C functions called from C++)\n- The .cpp file containing the definition isn't part of the build"),

        ["LNK1120"] = new(
            "Unresolved Externals",
            "This is a summary error indicating one or more unresolved external symbols. Look for accompanying LNK2019 errors above — they identify the specific missing symbols.",
            "This error always accompanies LNK2019 errors. Fix the LNK2019 errors and this one will resolve.\n\nSee the LNK2019 explanations for specific guidance on each unresolved symbol."),
    };
}
