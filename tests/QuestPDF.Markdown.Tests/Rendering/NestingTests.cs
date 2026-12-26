using QuestPDF.Fluent;

namespace QuestPDF.Markdown.Tests.Rendering;

internal sealed class NestingTests
{
    // The default stack size of a thread on 64-bit Windows, set here to get the same result on every platform
    private const int StackSize = 1024 * 1024;

    [Test]
    public async Task RendersNestedEmphasis()
    {
        var exception = RenderOnThread(NestedEmphasis(500));

        await Assert.That(exception).IsNull();
    }

    [Test]
    public async Task ThrowsWhenEmphasisIsNestedTooDeep()
    {
        var exception = RenderOnThread(NestedEmphasis(20_000));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task ThrowsWhenImagesAreNestedTooDeep()
    {
        const int levels = 5_000;
        var md =
            string.Concat(Enumerable.Repeat("![", levels))
            + "a"
            + string.Concat(Enumerable.Repeat("](u)", levels));

        var exception = RenderOnThread(md);

        await Assert.That(exception).IsNotNull();
    }

    private static string NestedEmphasis(int levels)
    {
        var delimiters = new string('*', levels * 2);
        return $"{delimiters}a{delimiters}";
    }

    private static InsufficientExecutionStackException? RenderOnThread(string md)
    {
        InsufficientExecutionStackException? exception = null;

        var thread = new Thread(
            () =>
            {
                try
                {
                    Document.Create(c => c.Page(p => p.Content().Markdown(md))).GeneratePdf();
                }
                catch (InsufficientExecutionStackException e)
                {
                    exception = e;
                }
            },
            StackSize
        );
        thread.Start();
        thread.Join();

        return exception;
    }
}
