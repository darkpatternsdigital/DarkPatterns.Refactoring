using System;
using System.Collections.Generic;
using DarkPatterns.Refactoring.Attributes;
using DarkPatterns.Refactoring.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DarkPatterns.Refactoring;

internal static class RemovalUseAnalysis
{
    public static readonly SyntaxKind[] NameKinds = [SyntaxKind.IdentifierName, SyntaxKind.GenericName];

    private static readonly SymbolKind[] DeclarationKinds =
    [
        SymbolKind.Field,
        SymbolKind.Property,
        SymbolKind.TypeParameter,
        SymbolKind.FunctionPointerType,
        SymbolKind.Method,
        SymbolKind.NamedType,
    ];

    public static void RegisterDeclarationNameAction(
        this CompilationStartAnalysisContext context,
        Func<ISymbol, Action<SyntaxNodeAnalysisContext>?> analyzeDeclaration)
    {
        foreach (var kind in DeclarationKinds)
            context.RegisterSymbolStartAction(OnSymbolStart, kind);

        void OnSymbolStart(SymbolStartAnalysisContext symbolContext)
        {
            var symbol = symbolContext.Symbol;
            if (analyzeDeclaration(symbol) is not { } analyzeName)
                return;

            symbolContext.RegisterSyntaxNodeAction(nodeContext =>
            {
                // Names in a member's syntax belong to the member's own declaration.
                if (!SymbolEqualityComparer.IncludeNullability.Equals(nodeContext.ContainingSymbol, symbol)) return;
                analyzeName(nodeContext);
            }, NameKinds);
        }
    }

    public static void ReportRemovedSymbolUses(this SyntaxNodeAnalysisContext context, RefactoringAnnotations annotations, DiagnosticDescriptor rule, ISymbol owningSymbol, HashSet<string> allowedTickets)
    {
        if (context.Node is SimpleNameSyntax name && !annotations.CanReferToRemoval(name))
            return;

        var targetSymbol = context.SemanticModel.GetSymbolInfo(context.Node, context.CancellationToken).Symbol;

        foreach (var (removedSymbol, removal) in annotations.GetRemovalsInChain(targetSymbol))
        {
            if (allowedTickets.Contains(removal.TicketNumber))
                continue;

            context.ReportDiagnostic(Diagnostic.Create(rule, context.Node.GetNameLocation(), removedSymbol.Name, owningSymbol.Name, removal.TicketNumber, removal.RecommendedAlternative));
        }
    }
}
