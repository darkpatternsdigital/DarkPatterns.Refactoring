using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using DarkPatterns.Refactoring.Attributes;
using DarkPatterns.Refactoring.Manifest;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DarkPatterns.Refactoring;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class MustRefactorAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DPDREF03";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(Resources.MustRefactorTitle), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(Resources.MustRefactorMessageFormat), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(Resources.MustRefactorDescription), Resources.ResourceManager, typeof(Resources));
    private const string Category = "DarkPatterns.Refactoring";

    public static readonly DiagnosticDescriptor Rule = new(DiagnosticId, Title, MessageFormat, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: Description);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get { return [Rule, VersionMismatch.Rule]; } }

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationStartContext =>
        {
            var annotations = RefactoringAnnotations.For(compilationStartContext.Compilation, compilationStartContext.Options);
            if (!annotations.IsAvailable)
                return;
            var manifest = compilationStartContext.GetRefactoringManifest();

            // See https://github.com/dotnet/roslyn/blob/main/docs/analyzers/Analyzer%20Actions%20Semantics.md for more information
            compilationStartContext.RegisterSymbolAction(ctx => AnalyzeSymbol(ctx, annotations, manifest), SymbolKind.NamedType);
            compilationStartContext.RegisterSymbolAction(ctx => AnalyzeSymbol(ctx, annotations, manifest), SymbolKind.Method);
            compilationStartContext.RegisterSymbolAction(ctx => AnalyzeSymbol(ctx, annotations, manifest), SymbolKind.Property);
            compilationStartContext.RegisterSymbolAction(ctx => AnalyzeSymbol(ctx, annotations, manifest), SymbolKind.Field);
            compilationStartContext.RegisterSymbolAction(ctx => AnalyzeSymbol(ctx, annotations, manifest), SymbolKind.Event);
        });
    }

    private static void AnalyzeSymbol(SymbolAnalysisContext context, RefactoringAnnotations annotations, RefactoringManifest manifest)
    {
        var symbolAnnotations = annotations.GetAnnotations(context.Symbol);
        if (symbolAnnotations.RefactorVersionMismatch)
            context.ReportDiagnostic(Diagnostic.Create(VersionMismatch.Rule, context.Symbol.Locations[0]));

        foreach (var plannedRefactor in symbolAnnotations.Refactors)
        {
            // check manifest - if it's in the manifest, skip
            if (manifest.PlannedIssues.Contains(plannedRefactor.TicketNumber))
                continue;

            var diagnostic = Diagnostic.Create(Rule, context.Symbol.Locations[0], context.Symbol.Name, plannedRefactor.TicketNumber, plannedRefactor.RefactorInstructions);
            context.ReportDiagnostic(diagnostic);
        }
    }
}
