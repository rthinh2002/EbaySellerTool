using EbaySellerTool.Api.Workspace;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Api;

public sealed class WorkspaceFilesTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly WorkspaceFiles _workspace;

    public WorkspaceFilesTests()
    {
        _workspace = new WorkspaceFiles(Options.Create(new WorkspaceOptions { Root = _directory.Path }), new FakeTimeProvider());
    }

    [Fact]
    public void FindImage_FileInImagesFolder_ReturnsItsPath()
    {
        var path = _directory.CreateFile(@"images\card01.jpg");

        Assert.Equal(path, _workspace.FindImage("card01.jpg"));
    }

    [Theory]
    [InlineData(@"..\token.bin")]
    [InlineData("../token.bin")]
    [InlineData(@"C:\Windows\win.ini")]
    [InlineData("")]
    public void FindImage_AnythingButAPlainFileName_IsRejected(string fileName)
    {
        _directory.CreateFile("token.bin");

        Assert.Null(_workspace.FindImage(fileName));
    }

    [Fact]
    public void FindImage_MissingFile_ReturnsNull()
    {
        Assert.Null(_workspace.FindImage("missing.jpg"));
    }

    public void Dispose() => _directory.Dispose();
}
