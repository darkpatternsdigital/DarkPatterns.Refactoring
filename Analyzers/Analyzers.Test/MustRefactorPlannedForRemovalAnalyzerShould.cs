using System.Threading.Tasks;
using AnalyzerTesting.CSharp.Extensions;
using DarkPatterns.Refactoring.Verifiers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DarkPatterns.Refactoring;

[TestClass]
public class MustRefactorPlannedForRemovalAnalyzerShould
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public async Task Produce_no_diagnostics_by_default()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources(@"")
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_for_used_methods_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class OutdatedClass
                {
                    [PlannedRemoval("1", "Use NewMethod instead")]
                    public static void MethodToRemove()
                    {
                    }
                }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        OutdatedClass.{|#0:MethodToRemove|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("MethodToRemove", "ShouldBeRefactored", "1", "Use NewMethod instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_for_used_fields_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class SomeClass
                {
                    [PlannedRemoval("1", "Use newField instead")]
                    private object fieldToRemove;

                    public void ShouldBeRefactored()
                    {
                        {|#0:fieldToRemove|} = new object();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("fieldToRemove", "ShouldBeRefactored", "1", "Use newField instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_for_used_properties_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class SomeClass
                {
                    [PlannedRemoval("1", "Use NewProperty instead")]
                    public object PropertyToRemove { get; set; }

                    public void ShouldBeRefactored()
                    {
                        {|#0:PropertyToRemove|} = new object();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("PropertyToRemove", "ShouldBeRefactored", "1", "Use NewProperty instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static void MethodToRemove()
                    {
                    }
                }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#0:OutdatedClass|}.{|#1:MethodToRemove|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_constructing_classes_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                }

                class SomeClass
                {
                    public object ShouldBeRefactored() => new {|#0:OutdatedClass|}();
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_with_static_references()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                using static OutdatedClass;

                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static void MethodToRemove()
                    {
                    }
                }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#1:MethodToRemove|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_via_using_statement()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                using Alias = OutdatedClass;

                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static void MethodToRemove()
                    {
                    }
                }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#0:Alias|}.{|#1:MethodToRemove|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_via_typeof_expression()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                }

                class SomeClass
                {
                    public Type ShouldBeRefactored()
                    {
                        return typeof({|#0:OutdatedClass|});
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_via_type_argument()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static void MethodToRemove()
                    {
                    }
                }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        GenericMethod<{|#0:OutdatedClass|}>();
                    }

                    public void GenericMethod<T>() { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_on_method_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class OutdatedClass
                {
                    [PlannedRemoval("1", "Use NewMethod instead")]
                    public static void MethodToRemove()
                    {
                    }
                }
                
                class SomeClass
                {
                    [PlannedRefactor("1", "Use something else")]
                    public void ShouldBeRefactored()
                    {
                        {|#0:OutdatedClass.MethodToRemove|}();
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_on_method_when_class_is_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class OutdatedClass
                {
                    [PlannedRemoval("1", "Use NewMethod instead")]
                    public static void MethodToRemove()
                    {
                    }
                }
                
                [PlannedRefactor("1", "Use something else")]
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        OutdatedClass.MethodToRemove();
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_on_method_when_class_is_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class OutdatedClass
                {
                    [PlannedRemoval("1", "Use NewMethod instead")]
                    public static void MethodToRemove()
                    {
                    }
                }
                
                [PlannedRemoval("1", "Should not be used directly anyway")]
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        OutdatedClass.MethodToRemove();
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_on_method_when_entire_assembly_is_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [assembly: PlannedRemoval("1", "Use the Common assembly")]

                class OutdatedClass
                {
                    public static void MethodToRemove()
                    {
                    }
                }
                
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        OutdatedClass.MethodToRemove();
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    #region fields
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_field()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    private {|#0:OutdatedClass|} shouldBeRefactored;
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "shouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_field_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    private OutdatedClass shouldBeRefactored;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    // TODO: test field initialization
    #endregion fields

    #region properties
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_property()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    private {|#0:OutdatedClass|} ShouldBeRefactored { get; set; }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_property_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    private OutdatedClass ShouldBeRefactored { get; set; }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    // TODO: test property initialization
    #endregion properties

    #region method return type
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_method_return_type()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    private {|#0:OutdatedClass|} ShouldBeRefactored() => null;
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_method_return_type_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    private OutdatedClass ShouldBeRefactored() => null;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion method return type

    #region method parameter type
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_method_parameter_type()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    private void ShouldBeRefactored({|#0:OutdatedClass|} outdatedClass) { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_method_parameter_type_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    private void ShouldBeRefactored({|#0:OutdatedClass|} outdatedClass) { }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion method parameter type

    #region method type parameter constraint
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_method_type_parameter_constraint()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    private void ShouldBeRefactored<T>()
                        where T : {|#0:OutdatedClass|}
                    {
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_method_type_parameter_constraint_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class SomeClass
                {
                    [PlannedRefactor("1", "Needs rework")]
                    private void ShouldBeRefactored<T>()
                        where T : {|#0:OutdatedClass|}
                    {
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion method type parameter constraint

    #region class type parameter constraint
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_private_class_type_parameter_constraint()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class Outer
                {
                    private class ShouldBeRefactored<T>
                        where T : {|#0:OutdatedClass|}
                    {
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_class_type_parameter_constraint_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                class Outer
                {
                    [PlannedRefactor("1", "Needs rework")]
                    private class ShouldBeRefactored<T>
                        where T : {|#0:OutdatedClass|}
                    {
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion class type parameter constraint

    #region generic names
    [TestMethod]
    public async Task Warn_when_calling_generic_methods_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#0:GenericMethod|}<int>();
                    }

                    [PlannedRemoval("1", "Use something else")]
                    public void GenericMethod<T>() { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("GenericMethod", "ShouldBeRefactored", "1", "Use something else"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_generic_classes_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass<T> { }

                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        new {|#0:OutdatedClass|}<int>();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion generic names

    #region field initializers
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_field_initializer()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static int Value = 1;
                }

                class SomeClass
                {
                    private static int shouldBeRefactored = {|#0:OutdatedClass|}.{|#1:Value|};
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "shouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "shouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_public_field_initializer_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass
                {
                    public static int Value = 1;
                }

                class SomeClass
                {
                    [PlannedRefactor("1", "Stop using OutdatedClass")]
                    public static int ShouldBeRefactored = OutdatedClass.Value;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion field initializers

    #region base list
    [TestMethod]
    public async Task Warn_when_implementing_interfaces_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use INewInterface instead")]
                public interface IOutdated<T> { }

                public class ShouldBeRefactored : {|#0:IOutdated|}<ShouldBeRefactored> { }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("IOutdated", "ShouldBeRefactored", "1", "Use INewInterface instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_implementing_interfaces_being_removed_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use INewInterface instead")]
                public interface IOutdated<T> { }

                [PlannedRefactor("1", "Drop IOutdated")]
                public class ShouldBeRefactored : IOutdated<ShouldBeRefactored> { }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion base list

    #region declarations removed by another ticket
    [TestMethod]
    public async Task Warn_when_public_signature_already_removed_by_another_ticket_uses_classes_being_removed()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    [PlannedRemoval("2", "No longer needed")]
                    public {|#0:OutdatedClass|} ShouldBeRefactored { get; set; }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_public_signature_already_removed_by_another_ticket_is_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    [PlannedRemoval("2", "No longer needed")]
                    [PlannedRefactor("1", "Change the type if 2 is not done first")]
                    public OutdatedClass ShouldBeRefactored { get; set; }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion declarations removed by another ticket

    [TestMethod]
    public async Task Warn_when_another_reference_also_defines_the_attributes()
    {
        var test = TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#0:OutdatedClass|}.{|#1:MethodToRemove|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"));

        // A second copy of the attribute, in a referenced assembly that does not use the Annotations package
        test.TestState.AdditionalProjects["Legacy"].Sources.Add("""
            namespace DarkPatterns.Refactoring
            {
                public sealed class PlannedRemovalAttribute(string ticketNumber, string recommendedAlternative) : System.Attribute
                {
                    public string TicketNumber => ticketNumber;
                    public string RecommendedAlternative => recommendedAlternative;
                }
            }

            [DarkPatterns.Refactoring.PlannedRemoval("1", "Use NewClass instead")]
            public class OutdatedClass
            {
                public static void MethodToRemove() { }
            }
            """);
        test.TestState.AdditionalProjectReferences.Add("Legacy");

        await test.RunAsync(TestContext.CancellationToken);
    }

    #region signature initializers
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_public_parameter_default_value()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class SomeClass
                {
                    public void ShouldBeRefactored(int x = {|#0:OutdatedClass|}.{|#1:Value|}) { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_private_parameter_default_value()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class SomeClass
                {
                    private void ShouldBeRefactored(int x = {|#0:OutdatedClass|}.{|#1:Value|}) { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_public_enum_member_value()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public enum SomeEnum
                {
                    ShouldBeRefactored = {|#0:OutdatedClass|}.{|#1:Value|},
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_lambda_parameter_default_value()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        var f = (int x = {|#0:OutdatedClass|}.{|#1:Value|}) => x;
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion signature initializers

    #region exposure
    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_an_internal_delegate()
    {
        // DPDREF05 reports this one.
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                internal delegate OutdatedClass ShouldBeRefactored(OutdatedClass data);
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_public_delegate()
    {
        // DPDREF05 reports this one.
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public delegate OutdatedClass ShouldBeRefactored(OutdatedClass data);
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_public_member_of_a_private_nested_class()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class Outer
                {
                    private class Inner
                    {
                        public {|#0:OutdatedClass|} ShouldBeRefactored { get; set; }
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion exposure

    #region names that differ from the removed symbol's name
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_through_an_alias()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                using Old = OutdatedClass;

                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public static int Value = 1;
                }

                public class SomeClass
                {
                    public int ShouldBeRefactored() => {|#0:Old|}.{|#1:Value|};
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_attributes_being_removed_by_their_short_name()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewAttribute instead")]
                public class OutdatedAttribute : Attribute { }

                public class SomeClass
                {
                    [{|#0:Outdated|}]
                    private int shouldBeRefactored;
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedAttribute", "shouldBeRefactored", "1", "Use NewAttribute instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_var_stands_for_classes_being_removed_when_enabled()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class Factory
                {
                    [PlannedRemoval("1", "Use NewClass instead")]
                    public static OutdatedClass Create() => new OutdatedClass();
                }

                public class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        {|#0:var|} x = Factory.{|#1:Create|}();
                    }
                }
                """)
            .SetBuildProperty("DPDRefactoringReportVar", "true")
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("Create", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_for_var_by_default()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class Factory
                {
                    [PlannedRemoval("1", "Use NewClass instead")]
                    public static OutdatedClass Create() => new OutdatedClass();
                }

                public class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        var x = Factory.{|#1:Create|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("Create", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_for_var_by_default_when_a_referenced_assembly_is_marked_for_removal()
    {
        // An assembly-level removal turns off the name filter, so `var` must be skipped on its own.
        var test = TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                class SomeClass
                {
                    public void ShouldBeRefactored()
                    {
                        var x = new {|#0:OutdatedClass|}();
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("Legacy", "ShouldBeRefactored", "1", "Use the Common assembly"));

        test.TestState.AdditionalProjects["Legacy"].Sources.Add("""
            [assembly: DarkPatterns.Refactoring.PlannedRemoval("1", "Use the Common assembly")]

            namespace DarkPatterns.Refactoring
            {
                public sealed class PlannedRemovalAttribute(string ticketNumber, string recommendedAlternative) : System.Attribute
                {
                    public string TicketNumber => ticketNumber;
                    public string RecommendedAlternative => recommendedAlternative;
                }
            }

            public class OutdatedClass { }
            """);
        test.TestState.AdditionalProjectReferences.Add("Legacy");

        await test.RunAsync(TestContext.CancellationToken);
    }
    #endregion names that differ from the removed symbol's name

    [TestMethod]
    public async Task Warn_once_when_using_attributes_being_removed_on_a_public_class()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewAttribute instead")]
                public class OutdatedAttribute : Attribute { }

                [{|#0:Outdated|}]
                public class ShouldBeRefactored { }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedAttribute", "ShouldBeRefactored", "1", "Use NewAttribute instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    #region uses outside the signature
    [TestMethod]
    public async Task Warn_when_referring_to_classes_being_removed_in_a_documentation_cref()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    /// <remarks>See <see cref="{|#0:OutdatedClass|}"/>.</remarks>
                    public string? ShouldBeRefactored { get; set; }
                }
                """)
            .WithDocumentationComments()
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_referring_to_classes_being_removed_in_a_documentation_cref_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    /// <remarks>See <see cref="OutdatedClass"/>.</remarks>
                    [PlannedRefactor("1", "Remove the cref")]
                    public string? ShouldBeRefactored { get; set; }
                }
                """)
            .WithDocumentationComments()
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_a_constructor_initializer()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class BaseClass
                {
                    public BaseClass(int value) { }
                }

                public class ShouldBeRefactored : BaseClass
                {
                    public ShouldBeRefactored() : base({|#0:OutdatedClass|}.{|#1:Value|}) { }
                }
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", ".ctor", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", ".ctor", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_primary_constructor_base_arguments()
    {
        await TestBuilder.TestCSharp<MustRefactorPlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class BaseClass(int value);

                public class ShouldBeRefactored() : BaseClass({|#0:OutdatedClass|}.{|#1:Value|});
                """)
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", ".ctor", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRefactorPlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", ".ctor", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion uses outside the signature
}
