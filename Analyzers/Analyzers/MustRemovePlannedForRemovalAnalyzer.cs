using System.Collections.Immutable;
using DarkPatterns.Refactoring.Attributes;
using DarkPatterns.Refactoring.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DarkPatterns.Refactoring;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class MustRemovePlannedForRemovalAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DPDREF05";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(Resources.MustRemovePlannedForRemovalTitle), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(Resources.MustRemovePlannedForRemovalMessageFormat), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(Resources.MustRemovePlannedForRemovalDescription), Resources.ResourceManager, typeof(Resources));
    private const string Category = "DarkPatterns.Refactoring";

    public static readonly DiagnosticDescriptor Rule = new(DiagnosticId, Title, MessageFormat, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: Description);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get { return [Rule]; } }

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var annotations = RefactoringAnnotations.For(compilationContext.Compilation, compilationContext.Options);
            if (!annotations.IsAvailable)
                return;

            compilationContext.RegisterDeclarationNameAction(symbol =>
            {
                // Signatures only reachable from inside their containing type are a local refactor (DPDREF04).
                if (!symbol.IsExposed()) return null;
                // A declaration already planned for removal (by any ticket) is checked by DPDREF04 instead,
                // which also accepts PlannedRefactor for the other tickets.
                if (annotations.IsInRemovalChain(symbol)) return null;

                var tickets = annotations.GetRemovalTickets(symbol);

                return ctx =>
                {
                    // Bodies and initializers (including parameter defaults) are uses, and base lists, attributes and
                    // documentation comments are a refactor of the declaration: DPDREF04 checks them.
                    if (ctx.Node.GetSignaturePosition() != SignaturePosition.Signature) return;

                    ctx.ReportRemovedSymbolUses(annotations, Rule, symbol, tickets);
                };
            });
        });
    }
}
