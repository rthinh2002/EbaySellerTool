using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Auth;

namespace EbaySellerTool.Tests.TestSupport;

internal sealed class InMemoryTokenStore : ITokenStore
{
    public EbayToken? Token { get; set; }

    public Task<EbayToken?> LoadAsync(EbayEnvironment environment, CancellationToken cancellationToken) => Task.FromResult(Token);

    public Task SaveAsync(EbayEnvironment environment, EbayToken token, CancellationToken cancellationToken)
    {
        Token = token;
        return Task.CompletedTask;
    }
}
