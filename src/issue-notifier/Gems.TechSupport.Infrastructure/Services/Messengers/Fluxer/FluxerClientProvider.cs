using Fluxer.Net;
using Gems.TechSupport.Application.Abstractions.Messengers;


namespace Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
internal sealed class FluxerClientProvider(FluxerClient client) : IFluxerClientProvider
{
    public async Task SendMessageAsync(ulong channelId, string content)
    {
        await client.Rest.SendMessageAsync(channelId, content);
    }
}

