using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestPlatform.PlatformAbstractions;

namespace DarkPatterns.Refactoring.Verifiers;

public static class TestBuilder
{
    public static CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> TestCSharp<TAnalyzer>()
        where TAnalyzer : DiagnosticAnalyzer, new()
        => new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>()
            .AddSolutionTransform((solution, project) =>
                solution.AddMetadataReferences(project.Id, [
                    MetadataReference.CreateFromFile(typeof(PlannedRefactorAttribute).Assembly!.GetAssemblyLocation())
                ])
            )
        .AddSources("""
            global using System;
            global using DarkPatterns.Refactoring;
            """);
}

public static class FluentTestExtensions
{
    extension<TTest>(TTest test)
        where TTest : AnalyzerTest<DefaultVerifier>
    {
        public TTest AddRefactorManifest(string manifestContents, string filename = "/PlannedRefactoring.txt")
        {
            test.TestState.AdditionalFiles.Add((filename, manifestContents));
            test.TestState.AnalyzerConfigFiles.Add((filename + Guid.NewGuid(), $"""
            [{filename}]
            build_metadata.AdditionalFiles.DPDRefactoringManifest = true
            """));
            //test.TestState.
            return test;
        }

        /// <summary>Binds crefs in documentation comments, as `dotnet format` and the IDE do.</summary>
        public TTest WithDocumentationComments()
        {
            test.SolutionTransforms.Add((solution, projectId) =>
            {
                var parseOptions = (CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!;
                return solution.WithProjectParseOptions(projectId, parseOptions.WithDocumentationMode(DocumentationMode.Diagnose));
            });
            return test;
        }

        public TTest SetBuildProperty(string name, string value)
        {
            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig" + Guid.NewGuid(), $"""
            is_global = true
            build_property.{name} = {value}
            """));
            return test;
        }
    }
}