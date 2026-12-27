using System.Diagnostics.CodeAnalysis;
using QuestPDF.Fluent;

namespace QuestPDF.Markdown.Tests.Rendering;

internal sealed class NestingTests
{
    // The default stack size of a thread on 64-bit Windows, set here to get the same result on every platform
    private const int StackSize = 1024 * 1024;

    [Test]
    public async Task RendersEmphasisNestedUpToLimit()
    {
        var exception = RenderOnThread(NestedEmphasis(MarkdownRenderer.MaxInlineDepth));

        await Assert.That(exception).IsNull();
    }

    [Test]
    public async Task ThrowsWhenEmphasisIsNestedPastLimit()
    {
        var exception = RenderOnThread(NestedEmphasis(MarkdownRenderer.MaxInlineDepth + 1));

        await Assert.That(exception).IsTypeOf<ArgumentException>();
    }

    [Test]
    public async Task ThrowsWhenEmphasisIsNestedVeryDeep()
    {
        // Without a limit this overflows the stack and ends the process
        var exception = RenderOnThread(NestedEmphasis(20_000));

        await Assert.That(exception).IsTypeOf<ArgumentException>();
    }

    [Test]
    public async Task ThrowsWhenImagesAreNestedVeryDeep()
    {
        const int levels = 5_000;
        var md =
            string.Concat(Enumerable.Repeat("![", levels))
            + "a"
            + string.Concat(Enumerable.Repeat("](u)", levels));

        var exception = RenderOnThread(md);

        await Assert.That(exception).IsTypeOf<ArgumentException>();
    }

    [Test]
    public async Task ThrowsWhenStackIsTooSmall()
    {
        // On a very small stack the stack check is hit before the depth limit
        var exception = RenderOnThread(
            NestedEmphasis(MarkdownRenderer.MaxInlineDepth),
            stackSize: 64 * 1024
        );

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
    }

    private static string NestedEmphasis(int levels)
    {
        var delimiters = new string('*', levels * 2);
        return $"{delimiters}a{delimiters}";
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "An unhandled exception on a thread ends the test process"
    )]
    private static Exception? RenderOnThread(string md, int stackSize = StackSize)
    {
        Exception? exception = null;

        var thread = new Thread(
            () =>
            {
                try
                {
                    Document.Create(c => c.Page(p => p.Content().Markdown(md))).GeneratePdf();
                }
                catch (Exception e)
                {
                    exception = e;
                }
            },
            stackSize
        );
        thread.Start();
        thread.Join();

        return exception;
    }
}
