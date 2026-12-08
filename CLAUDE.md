# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Two NuGet packages that help track planned refactors and removals in C# codebases:

- `DarkPatterns.Refactoring.Annotations` (`Annotations/`): the `[PlannedRemoval(ticket, alternative)]` and `[PlannedRefactor(ticket, instructions)]` attributes.
- `DarkPatterns.Refactoring.Analyzers` (`Analyzers/`): Roslyn analyzers that report diagnostics `DPDREF01`–`DPDREF05` (listed in `Analyzers/Analyzers/AnalyzerReleases.Unshipped.md`).

## Commands

Solution file: `DarkPatterns.Refactoring.slnx`. Output goes to `artifacts/` (`UseArtifactsOutput`). Packages are produced on build (`GeneratePackageOnBuild`) into `artifacts/package/<config>/`.

```sh
dotnet restore
dotnet build                      # CI: dotnet build --no-restore --configuration Release
dotnet test                       # MSTest, Analyzers/Analyzers.Test
dotnet test --filter "FullyQualifiedName~MustRefactorAnalyzerShould"                         # one class
dotnet test --filter "FullyQualifiedName~MustRefactorAnalyzerShould.Warn_for_classes_being_refactored"  # one test
```

`examples/RefactoringExample` uses the analyzer as a project reference and is built with the solution. Use it to check analyzer behavior end-to-end, including the `PlannedRefactoring.txt` manifest wiring.

## Architecture

**The analyzer does not reference the Annotations assembly.** `Attributes/RefactoringAnnotations.cs` finds the attribute types in the compilation by metadata name (`DarkPatterns.Refactoring.PlannedRemovalAttribute`, `...PlannedRefactorAttribute`; every match counts, in case several references define them), compares attribute classes by symbol, and reads the `(ticket, text)` pair from `AttributeData.ConstructorArguments`. A bound constructor with any other shape is a malformed attribute, which DPDREF02/03 report as `DPDREF01` (VersionMismatch). Any change to an attribute constructor in `Annotations/` must be matched in `RefactoringAnnotations.TryReadArguments`.

**Performance:** DPDREF04/05 run on every `IdentifierName`/`GenericName`, so `RefactoringAnnotations` is the hot path. One instance per compilation is shared by all analyzers (a static `ConditionalWeakTable`) and caches each symbol's attributes. It skips symbols that cannot be marked from elsewhere (locals, parameters, type parameters), symbols in assemblies that do not reference the annotations, and registers nothing when the compilation cannot see the annotations. Before binding a name (`SemanticModel.GetSymbolInfo`, the main cost), `CanReferToRemoval` checks it against the set of names a removed use can be written with: removed symbols, everything inside removed types, constructors and attributes by their type's name, and aliases. `var` is skipped unless the `DPDRefactoringReportVar` MSBuild property is `true` (passed to the analyzer as `build_property.DPDRefactoringReportVar` through `CompilerVisibleProperty` in `Build.props`). An assembly- or module-level `PlannedRemoval` turns the filter off. A new way to name a symbol (anything whose identifier text differs from the symbol's `Name`) must be added to `FindRemovalNames`, or its uses will be skipped. Keep new per-identifier work behind the filter and the cache.

**Manifest (`PlannedRefactoring.txt`)** lists the ticket IDs that are still *planned*. Each line is `TICKET` or `TICKET explanation`. Flow:
1. `Analyzers.Package/Build.targets` (packed as `build/DarkPatterns.Refactoring.Analyzers.targets`) adds `PlannedRefactoring.txt` from the project root as a `DPDRefactoringManifest` item. It also adds or tags it as an `AdditionalFiles` item with metadata `DPDRefactoringManifest="true"`. Consumers can opt out with `DPDDisableDefaultRefactoringManifest=true` or supply their own `DPDRefactoringManifest` items.
2. `Build.props` makes that metadata compiler-visible through `CompilerVisibleItemMetadata`.
3. `Build.props` also has `_MarkAdditionalFilesForDPDRefactoring`, which runs just before the editorconfig is written. Other packages (for example DarkPatterns.OpenApiCodegen) may copy every `AdditionalFiles` item during the build without our metadata; the duplicate's empty value would win in the editorconfig and the manifest would be ignored. The target sets `DPDRefactoringManifest=true` on every `AdditionalFiles` item whose full path is a manifest, keeping its other metadata.
4. `Manifest/ManifestUtilities.GetRefactoringManifest()` reads the `AdditionalFiles` whose `build_metadata.AdditionalFiles.DPDRefactoringManifest == true` and builds an `ILookup<ticket, explanation>`.

**Analyzer semantics:**
- `ReadyForRemovalAnalyzer` (DPDREF02) and `MustRefactorAnalyzer` (DPDREF03) warn on a `PlannedRemoval` or `PlannedRefactor` symbol whose ticket is **not** in the manifest. Removing a ticket from the manifest marks the work as due.
- `MustRefactorPlannedForRemovalAnalyzer` (DPDREF04) and `MustRemovePlannedForRemovalAnalyzer` (DPDREF05) ignore the manifest. They warn when a `PlannedRemoval` symbol is used inside a symbol that lacks an attribute with the same ticket. Both share `RemovalUseAnalysis.cs`; `GetSignaturePosition()` (in `Utilities/SyntaxNodeUtilities.cs`) classifies each use:
  - In an exposed signature (`SymbolUtilities.IsExposed()`: reachable from outside its containing type, so not private and not inside a private type; top-level `internal` counts as exposed): DPDREF05. Code elsewhere reaches the removed symbol through this declaration, so it is part of the removal: it must be `PlannedRemoval` with that ticket, which propagates the marking.
  - In a body, arrow expression, initializer (`EqualsValueClause`: field and property initializers, parameter defaults, enum member values), base constructor arguments (`: base(...)`, primary constructor base types), a base list, an attribute on the declaration, a documentation comment `cref` (only bound when documentation comments are parsed, as in `dotnet format` and the IDE), a signature that is not exposed, or a declaration already `PlannedRemoval` by another ticket: DPDREF04; `PlannedRefactor` (or `PlannedRemoval`) with that ticket is enough.
  - DPDREF04 is a refactor that stays inside the declaration: callers never name the removed symbol through it. Each name is checked by exactly one of the two rules.

**Diagnostic strings** live in `Analyzers/Analyzers/Resources.resx`, with a generated `Resources.Designer.cs`. Each rule has a `*Title`, `*MessageFormat` and `*Description` entry. When adding a rule, also add it to `AnalyzerReleases.Unshipped.md`, because `EnforceExtendedAnalyzerRules` is on.

**Packaging:** `Analyzers.Package` is the packable project. It packs `DarkPatterns.Refactoring.Analyzers.dll` into `analyzers/dotnet/cs` and the build props and targets into `build/`. The `Analyzers` project itself sets `IsPackable=false`. `Analyzers.CodeFixes` and `Analyzers.Vsix` exist but are not in the solution.

**Versions** are set in the root `Directory.Build.props` as `AnnotationsVersion` and `AnalyzersVersion`. Bump them there. CI publishes to nuget.org on `main` and to GitHub Packages with a `sha.<commit>` suffix on other branches. Assemblies are strong-named when `Refactoring.snk` exists at the root. CI decodes it from a secret, and it is not in the repo.

## Tests

Tests use `Microsoft.CodeAnalysis.Testing` with `AnalyzerTesting.CSharp.Extensions`. Helpers are in `Analyzers.Test/Verifiers/CSharpAnalyzerVerifier\`1+Test.cs`:
- `TestBuilder.TestCSharp<TAnalyzer>()` references the real Annotations assembly and adds global usings for `System` and `DarkPatterns.Refactoring`.
- `.AddRefactorManifest("...")` adds a manifest additional file together with the analyzer-config metadata that `Build.targets` would normally provide.
- Expected locations use markup `{|#0:Name|}` together with `Rule.AsResult().WithLocation(0).WithArguments(...)`.

Test classes are named `<Analyzer>Should`, with methods in `Snake_case_behavior`.

The codebase uses C# 14 (`LangVersion 14`) features such as `extension(...)` blocks for extension members.
