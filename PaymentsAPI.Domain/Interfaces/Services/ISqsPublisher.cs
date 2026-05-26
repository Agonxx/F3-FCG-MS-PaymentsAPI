namespace PaymentsAPI.Domain.Interfaces.Services
{
    public interface ISqsPublisher
    {
        Task PublishAsync<T>(string queueUrl, T message);
    }
}
