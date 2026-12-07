using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using DarkPatterns.Refactoring.Utilities;
using Microsoft.CodeAnalysis;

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

    private static readonly ConditionalWeakTable<Compilation, RefactoringAnnotations> instances = new();

    private readonly Compilation compilation;
    // Usually one of each. More than one when several referenced assemblies define the attribute,
    // for example two builds of the Annotations package; attributes from any of them count.
    private readonly ImmutableArray<INamedTypeSymbol> removalTypes;
    private readonly ImmutableArray<INamedTypeSymbol> refactorTypes;
    private readonly ImmutableArray<IAssemblySymbol> annotationsAssemblies;
    private readonly ConcurrentDictionary<ISymbol, SymbolAnnotations> symbolCache = new(SymbolEqualityComparer.Default);
    private readonly ConcurrentDictionary<IAssemblySymbol, bool> assemblyCache = new(SymbolEqualityComparer.Default);

    private RefactoringAnnotations(Compilation compilation)
    {
        this.compilation = compilation;
        removalTypes = compilation.GetTypesByMetadataName(PlannedRemovalMetadataName);
        refactorTypes = compilation.GetTypesByMetadataName(PlannedRefactorMetadataName);
        annotationsAssemblies = removalTypes.Concat(refactorTypes)
            .Select(type => type.ContainingAssembly)
            .Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default)
            .ToImmutableArray();
    }

    public static RefactoringAnnotations For(Compilation compilation) =>
        instances.GetValue(compilation, static c => new RefactoringAnnotations(c));

    public bool IsAvailable => !annotationsAssemblies.IsEmpty;

    public SymbolAnnotations GetAnnotations(ISymbol symbol)
    {
        if (!IsAvailable || CannotBeAnnotated(symbol))
            return SymbolAnnotations.None;
        return symbolCache.GetOrAdd(symbol.OriginalDefinition, ReadAnnotations);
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
