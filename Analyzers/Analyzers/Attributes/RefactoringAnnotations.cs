using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using DarkPatterns.Refactoring.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DarkPatterns.Refactoring.Attributes;

/// <summary>
/// Per-compilation lookup of <c>PlannedRemoval</c> and <c>PlannedRefactor</c> attributes.
/// One instance is shared by every analyzer in this assembly for a given compilation, and
/// results are cached per symbol, so each symbol's attributes are read at most once.
/// </summary>
internal sealed class RefactoringAnnotations
{
    public const string PlannedRemovalMetadataName = "DarkPatterns.Refactoring.PlannedRemovalAttribute";
    public const string PlannedRefactorMetadataName = "DarkPatterns.Refactoring.PlannedRefactorAttribute";
    public const string ReportVarOption = "build_property.DPDRefactoringReportVar";

    private static readonly ConditionalWeakTable<Compilation, RefactoringAnnotations> instances = new();

    private readonly Compilation compilation;
    // Usually one of each. More than one when several referenced assemblies define the attribute,
    // for example two builds of the Annotations package; attributes from any of them count.
    private readonly ImmutableArray<INamedTypeSymbol> removalTypes;
    private readonly ImmutableArray<INamedTypeSymbol> refactorTypes;
    private readonly ImmutableArray<IAssemblySymbol> annotationsAssemblies;
    private readonly ConcurrentDictionary<ISymbol, SymbolAnnotations> symbolCache = new(SymbolEqualityComparer.Default);
    private readonly ConcurrentDictionary<IAssemblySymbol, bool> assemblyCache = new(SymbolEqualityComparer.Default);
    private readonly Lazy<ImmutableHashSet<string>?> removalNames;
    private readonly bool reportVar;

    private RefactoringAnnotations(Compilation compilation, AnalyzerOptions options)
    {
        this.compilation = compilation;
        reportVar = options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(ReportVarOption, out var value)
            && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        removalTypes = compilation.GetTypesByMetadataName(PlannedRemovalMetadataName);
        refactorTypes = compilation.GetTypesByMetadataName(PlannedRefactorMetadataName);
        annotationsAssemblies = removalTypes.Concat(refactorTypes)
            .Select(type => type.ContainingAssembly)
            .Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default)
            .ToImmutableArray();
        removalNames = new(FindRemovalNames, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public static RefactoringAnnotations For(Compilation compilation, AnalyzerOptions options) =>
        instances.GetValue(compilation, c => new RefactoringAnnotations(c, options));

    public bool IsAvailable => !annotationsAssemblies.IsEmpty;

    public SymbolAnnotations GetAnnotations(ISymbol symbol)
    {
        if (!IsAvailable || CannotBeAnnotated(symbol))
            return SymbolAnnotations.None;
        return symbolCache.GetOrAdd(symbol.OriginalDefinition, ReadAnnotations);
    }

    /// <summary>
    /// False when <paramref name="name"/> cannot refer to a symbol planned for removal, so binding it
    /// can be skipped. Binding every name is most of the analyzers' cost.
    /// </summary>
    public bool CanReferToRemoval(SimpleNameSyntax name)
    {
        // `var` binds to the inferred type. Whatever produced the value is usually reported already,
        // so `var` is only reported when DPDRefactoringReportVar is set.
        if (name is IdentifierNameSyntax { IsVar: true })
            return reportVar;
        return removalNames.Value is not { } names || names.Contains(name.Identifier.ValueText);
    }

    public IEnumerable<(ISymbol Symbol, PlannedRemoval Removal)> GetRemovalsInChain(ISymbol? target)
    {
        // Locals, parameters and the like can only be referenced from inside their own declaring
        // member, whose tickets already cover them, so their chain never needs checking.
        if (target == null || !IsAvailable || CannotBeAnnotated(target))
            return [];
        // Containers live in the same assembly, so one check covers the whole chain.
        if (!IsRelevantAssembly(target as IAssemblySymbol ?? target.ContainingAssembly))
            return [];

        return from symbol in AnnotatableChain(target)
               let removal = GetAnnotations(symbol).Removal
               where removal != null
               select (symbol, removal);
    }

    public HashSet<string> GetRemovalTickets(ISymbol owner) =>
        new(from symbol in AnnotatableChain(owner)
            let removal = GetAnnotations(symbol).Removal
            where removal != null
            select removal.TicketNumber);

    public HashSet<string> GetRemovalAndRefactorTickets(ISymbol owner)
    {
        var result = GetRemovalTickets(owner);
        foreach (var symbol in AnnotatableChain(owner))
            result.UnionWith(GetAnnotations(symbol).Refactors.Select(refactor => refactor.TicketNumber));
        return result;
    }

    public bool IsInRemovalChain(ISymbol owner) =>
        AnnotatableChain(owner).Any(symbol => GetAnnotations(symbol).Removal != null);

    /// <summary>
    /// Every name a use of a removed symbol can be written with: the names of removed symbols, and of
    /// everything inside removed types, since a use reports when the symbol or any container is removed.
    /// Null when an assembly or module is removed, because then any name in it can be a removed use.
    /// </summary>
    private ImmutableHashSet<string>? FindRemovalNames()
    {
        // An alias binds to its target.
        var names = new HashSet<string>(StringComparer.Ordinal);
        names.UnionWith(FindAliasNames());

        var assemblies = compilation.SourceModule.ReferencedAssemblySymbols.Prepend(compilation.Assembly).Where(IsRelevantAssembly);
        foreach (var assembly in assemblies)
        {
            if (GetAnnotations(assembly).Removal != null || assembly.Modules.Any(module => GetAnnotations(module).Removal != null))
                return null;
            AddRemovalNames(assembly.GlobalNamespace, insideRemoval: false, names);
        }
        return names.ToImmutableHashSet(StringComparer.Ordinal);
    }

    private void AddRemovalNames(INamespaceOrTypeSymbol container, bool insideRemoval, HashSet<string> names)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamespaceSymbol ns)
            {
                AddRemovalNames(ns, insideRemoval: false, names);
                continue;
            }

            var removed = insideRemoval || GetAnnotations(member).Removal != null;
            if (removed)
                AddNamesUsedFor(member, names);
            if (member is INamedTypeSymbol type)
                AddRemovalNames(type, removed, names);
        }
    }

    private static void AddNamesUsedFor(ISymbol symbol, HashSet<string> names)
    {
        // Constructors are named by their type; `[Foo]` binds to the constructor of `FooAttribute`.
        var named = symbol is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor } ? symbol.ContainingType : symbol;
        names.Add(named.Name);
        if (named is INamedTypeSymbol && named.Name.Length > "Attribute".Length && named.Name.EndsWith("Attribute", StringComparison.Ordinal))
            names.Add(named.Name.Substring(0, named.Name.Length - "Attribute".Length));
    }

    private IEnumerable<string> FindAliasNames() =>
        from tree in compilation.SyntaxTrees
        from usingDirective in tree.GetRoot().DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).OfType<UsingDirectiveSyntax>()
        where usingDirective.Alias != null
        select usingDirective.Alias!.Name.Identifier.ValueText;

    private static IEnumerable<ISymbol> AnnotatableChain(ISymbol symbol) =>
        symbol.AndAllContainers().Where(container => container.Kind != SymbolKind.Namespace);

    /// <summary>Symbol kinds that the attributes' <c>AttributeUsage</c> does not allow.</summary>
    private static bool CannotBeAnnotated(ISymbol symbol) =>
        symbol.Kind is SymbolKind.Local
            or SymbolKind.Parameter
            or SymbolKind.RangeVariable
            or SymbolKind.Label
            or SymbolKind.Discard
            or SymbolKind.Namespace
            or SymbolKind.TypeParameter
            or SymbolKind.Preprocessing
            or SymbolKind.ErrorType;

    private bool IsRelevantAssembly(IAssemblySymbol? assembly)
    {
        if (assembly == null)
            return false;
        return assemblyCache.GetOrAdd(assembly, a =>
            SymbolEqualityComparer.Default.Equals(a, compilation.Assembly)
            || annotationsAssemblies.Contains(a, SymbolEqualityComparer.Default)
            || a.Modules.Any(module => module.ReferencedAssemblySymbols.Any(reference => annotationsAssemblies.Contains(reference, SymbolEqualityComparer.Default))));
    }

    private SymbolAnnotations ReadAnnotations(ISymbol symbol)
    {
        PlannedRemoval? removal = null;
        ImmutableArray<PlannedRefactor>.Builder? refactors = null;
        bool removalVersionMismatch = false;
        bool refactorVersionMismatch = false;

        foreach (var attribute in symbol.GetAttributes())
        {
            // An unbound constructor means the attribute usage does not compile; the compiler reports that.
            if (attribute.AttributeClass is not { } attributeClass || attribute.AttributeConstructor == null)
                continue;

            if (removalTypes.Contains(attributeClass, SymbolEqualityComparer.Default))
            {
                if (TryReadArguments(attribute, out var ticketNumber, out var recommendedAlternative))
                    removal ??= new PlannedRemoval(ticketNumber, recommendedAlternative);
                else
                    removalVersionMismatch = true;
            }
            else if (refactorTypes.Contains(attributeClass, SymbolEqualityComparer.Default))
            {
                if (TryReadArguments(attribute, out var ticketNumber, out var refactorInstructions))
                    (refactors ??= ImmutableArray.CreateBuilder<PlannedRefactor>()).Add(new PlannedRefactor(ticketNumber, refactorInstructions));
                else
                    refactorVersionMismatch = true;
            }
        }

        if (removal == null && refactors == null && !removalVersionMismatch && !refactorVersionMismatch)
            return SymbolAnnotations.None;
        return new SymbolAnnotations(removal, refactors?.ToImmutable() ?? [], removalVersionMismatch, refactorVersionMismatch);
    }

    /// <summary>
    /// Both attributes take <c>(string ticketNumber, string text)</c>. Anything else came from an
    /// Annotations version this analyzer does not understand.
    /// </summary>
    private static bool TryReadArguments(AttributeData attribute, out string ticketNumber, out string text)
    {
        ticketNumber = text = string.Empty;
        var args = attribute.ConstructorArguments;
        if (args.Length != 2 || !args.All(arg => arg.Kind == TypedConstantKind.Primitive && arg.Type?.SpecialType == SpecialType.System_String))
            return false;

        ticketNumber = args[0].Value as string ?? string.Empty;
        text = args[1].Value as string ?? string.Empty;
        return true;
    }
}

internal sealed class PlannedRemoval(string ticketNumber, string recommendedAlternative)
{
    public string TicketNumber => ticketNumber;
    public string RecommendedAlternative => recommendedAlternative;
}

internal sealed class PlannedRefactor(string ticketNumber, string refactorInstructions)
{
    public string TicketNumber => ticketNumber;
    public string RefactorInstructions => refactorInstructions;
}

internal sealed class SymbolAnnotations(PlannedRemoval? removal, ImmutableArray<PlannedRefactor> refactors, bool removalVersionMismatch, bool refactorVersionMismatch)
{
    public static readonly SymbolAnnotations None = new(null, [], false, false);

    public PlannedRemoval? Removal => removal;
    public ImmutableArray<PlannedRefactor> Refactors => refactors;
    public bool RemovalVersionMismatch => removalVersionMismatch;
    public bool RefactorVersionMismatch => refactorVersionMismatch;
}
