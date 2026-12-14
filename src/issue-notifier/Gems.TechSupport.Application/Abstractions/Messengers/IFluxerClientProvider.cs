namespace Gems.TechSupport.Application.Abstractions.Messengers
{
    public interface IFluxerClientProvider
    {
        Task SendMessageAsync(ulong channelId, string content);
    }
}
