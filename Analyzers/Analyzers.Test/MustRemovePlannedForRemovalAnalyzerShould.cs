using System.Threading.Tasks;
using AnalyzerTesting.CSharp.Extensions;
using DarkPatterns.Refactoring.Verifiers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DarkPatterns.Refactoring;

[TestClass]
public class MustRemovePlannedForRemovalAnalyzerShould
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public async Task Produce_no_diagnostics_by_default()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources(@"")
            .RunAsync(TestContext.CancellationToken);
    }

    #region fields
    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_private_field_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    private OutdatedClass shouldBeRefactored;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_field_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    protected {|#0:OutdatedClass|} shouldBeRefactored;
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "shouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    // TODO: test field initialization
    #endregion fields

    #region properties
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_property_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    protected {|#0:OutdatedClass|} ShouldBeRefactored { get; set; }
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_property_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                class OutdatedClass { }

                [PlannedRemoval("1", "Remove this class too")]
                class SomeClass
                {
                    protected OutdatedClass ShouldBeRefactored { get; set; }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    // TODO: test property initialization
    #endregion properties

    #region method return type
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_method_return_type_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    protected {|#0:OutdatedClass|} ShouldBeRefactored() => null;
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_method_return_type_when_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                class OutdatedClass { }

                [PlannedRemoval("1", "Remove this too")]
                class SomeClass
                {
                    protected {|#0:OutdatedClass|} ShouldBeRefactored() => null;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion method return type

    #region method parameter type
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_method_parameter_type_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    protected void ShouldBeRefactored({|#0:OutdatedClass|} outdatedClass) { }
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_method_parameter_type_when_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                class OutdatedClass { }

                class SomeClass
                {
                    [PlannedRemoval("1", "Needs rework")]
                    protected void ShouldBeRefactored({|#0:OutdatedClass|} outdatedClass) { }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion method parameter type

    #region method type parameter constraint
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_method_type_parameter_constraint_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                class SomeClass
                {
                    protected void ShouldBeRefactored<T>()
                        where T : {|#0:OutdatedClass|}
                    {
                    }
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_method_type_parameter_constraint_when_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                class OutdatedClass { }

                class SomeClass
                {
                    [PlannedRemoval("1", "Needs rework")]
                    protected void ShouldBeRefactored<T>()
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
    public async Task Warn_when_using_classes_being_removed_as_a_nonprivate_class_type_parameter_constraint_when_marked_for_refactor()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                [PlannedRefactor("1", "Needs rework")]
                public class ShouldBeRefactored<T>
                    where T : {|#0:OutdatedClass|}
                {
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_class_type_parameter_constraint_when_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                public class OutdatedClass { }

                [PlannedRemoval("1", "Needs rework")]
                public class ShouldBeRefactored<T>
                    where T : {|#0:OutdatedClass|}
                {
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion class type parameter constraint

    #region delegate
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_as_a_public_delegate()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public delegate {|#0:OutdatedClass|} ShouldBeRefactored({|#1:OutdatedClass|} data);
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_as_a_nonprivate_delegate_when_marked_for_removal()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Remove this class")]
                public class OutdatedClass { }

                [PlannedRemoval("1", "Needs rework")]
                public delegate {|#0:OutdatedClass|} ShouldBeRefactored({|#1:OutdatedClass|} data);
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion delegate

    #region generic names
    [TestMethod]
    public async Task Warn_when_using_generic_classes_being_removed_as_a_nonprivate_property()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass<T> { }

                public class SomeClass
                {
                    public {|#0:OutdatedClass|}<int> ShouldBeRefactored { get; set; }
                }
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion generic names

    #region field initializers
    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_nonprivate_field_initializer()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public static int Value = 1;
                }

                public class SomeClass
                {
                    public static readonly int ShouldBeRefactored = OutdatedClass.Value;
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion field initializers

    #region base list
    [TestMethod]
    public async Task Produce_no_diagnostic_when_implementing_interfaces_being_removed()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use INewInterface instead")]
                public interface IOutdated { }

                public class ShouldBeRefactored : IOutdated { }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion base list

    #region declarations removed by another ticket
    [TestMethod]
    public async Task Produce_no_diagnostic_when_public_signature_is_already_removed_by_another_ticket()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    [PlannedRemoval("2", "No longer needed")]
                    public OutdatedClass ShouldBeRefactored { get; set; }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion declarations removed by another ticket

    #region signature initializers
    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_public_parameter_default_value()
    {
        // DPDREF04 reports this one.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class SomeClass
                {
                    public void ShouldBeRefactored(int x = OutdatedClass.Value) { }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_public_enum_member_value()
    {
        // DPDREF04 reports this one.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public enum SomeEnum
                {
                    ShouldBeRefactored = OutdatedClass.Value,
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion signature initializers

    #region exposure
    [TestMethod]
    public async Task Warn_when_using_classes_being_removed_in_an_internal_delegate()
    {
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                internal delegate {|#0:OutdatedClass|} ShouldBeRefactored({|#1:OutdatedClass|} data);
                """)
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(0).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .AddExpectedDiagnostics(MustRemovePlannedForRemovalAnalyzer.Rule.AsResult().WithLocation(1).WithArguments("OutdatedClass", "ShouldBeRefactored", "1", "Use NewClass instead"))
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_public_member_of_a_private_nested_class()
    {
        // DPDREF04 reports this one.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class Outer
                {
                    private class Inner
                    {
                        public OutdatedClass ShouldBeRefactored { get; set; }
                    }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion exposure

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_attributes_being_removed_on_a_public_class()
    {
        // DPDREF04 reports this one: removing the attribute is a refactor of the class.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewAttribute instead")]
                public class OutdatedAttribute : Attribute { }

                [Outdated]
                public class ShouldBeRefactored { }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    #region uses outside the signature
    [TestMethod]
    public async Task Produce_no_diagnostic_when_referring_to_classes_being_removed_in_a_documentation_cref()
    {
        // DPDREF04 reports this one: removing the cref is a refactor of the member.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass { }

                public class SomeClass
                {
                    /// <remarks>See <see cref="OutdatedClass"/>.</remarks>
                    public string? ShouldBeRefactored { get; set; }
                }
                """)
            .WithDocumentationComments()
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_a_constructor_initializer()
    {
        // DPDREF04 reports this one.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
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
                    public ShouldBeRefactored() : base(OutdatedClass.Value) { }
                }
                """)
            .RunAsync(TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Produce_no_diagnostic_when_using_classes_being_removed_in_primary_constructor_base_arguments()
    {
        // DPDREF04 reports this one.
        await TestBuilder.TestCSharp<MustRemovePlannedForRemovalAnalyzer>()
            .AddSources("""
                [PlannedRemoval("1", "Use NewClass instead")]
                public class OutdatedClass
                {
                    public const int Value = 1;
                }

                public class BaseClass(int value);

                public class ShouldBeRefactored() : BaseClass(OutdatedClass.Value);
                """)
            .RunAsync(TestContext.CancellationToken);
    }
    #endregion uses outside the signature
}
