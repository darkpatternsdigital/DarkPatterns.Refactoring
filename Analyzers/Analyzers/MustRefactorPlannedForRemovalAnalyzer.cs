using System.Collections.Immutable;
using DarkPatterns.Refactoring.Attributes;
using DarkPatterns.Refactoring.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DarkPatterns.Refactoring;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class MustRefactorPlannedForRemovalAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DPDREF04";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(Resources.MustRefactorPlannedForRemovalTitle), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(Resources.MustRefactorPlannedForRemovalMessageFormat), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(Resources.MustRefactorPlannedForRemovalDescription), Resources.ResourceManager, typeof(Resources));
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

            compilationContext.RegisterCodeBlockStartAction<SyntaxKind>(codeBlockStartContext =>
            {
                var owner = codeBlockStartContext.OwningSymbol;
                // If the code is planned for refactor or removal, it can use things planned for removal in the same ticket
                var tickets = annotations.GetRemovalAndRefactorTickets(owner);

                // See https://github.com/dotnet/roslyn/blob/main/docs/analyzers/Analyzer%20Actions%20Semantics.md for more information
                codeBlockStartContext.RegisterSyntaxNodeAction(ctx =>
                {
                    // Attribute arguments and primary constructor base types are code blocks too; the declaration
                    // action below reports everything outside bodies, including on types, which have no code blocks.
                    if (ctx.Node.GetSignaturePosition() != SignaturePosition.Body) return;
                    ctx.ReportRemovedSymbolUses(annotations, Rule, owner, tickets);
                }, RemovalUseAnalysis.NameKinds);
            });

            compilationContext.RegisterDeclarationNameAction(symbol =>
            {
                // Signatures only reachable from inside their containing type are checked here. So are base
                // lists (removing a base type is a refactor of the derived type) and declarations already
                // planned for removal by another ticket (PlannedRemoval allows only one ticket, so a
                // PlannedRefactor must cover the rest).
                bool checkSignature = !symbol.IsExposed() || annotations.IsInRemovalChain(symbol);
                var tickets = annotations.GetRemovalAndRefactorTickets(symbol);

                return ctx =>
                {
                    var position = ctx.Node.GetSignaturePosition();
                    if (position == SignaturePosition.Body) return;
                    if (position == SignaturePosition.Signature && !checkSignature) return;

                    ctx.ReportRemovedSymbolUses(annotations, Rule, symbol, tickets);
                };
            });
        });
    }
}
