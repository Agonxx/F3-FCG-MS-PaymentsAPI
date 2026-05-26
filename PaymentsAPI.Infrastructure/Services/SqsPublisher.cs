using Amazon.SQS;
using Amazon.SQS.Model;
using PaymentsAPI.Domain.Interfaces.Services;
using System.Text.Json;

namespace PaymentsAPI.Infrastructure.Services
{
    public class SqsPublisher : ISqsPublisher
    {
        private static readonly Lazy<AmazonSQSClient> _client =
            new(() => new AmazonSQSClient(Amazon.RegionEndpoint.USEast1));

        public async Task PublishAsync<T>(string queueUrl, T message)
        {
            var body = JsonSerializer.Serialize(message);
            await _client.Value.SendMessageAsync(new SendMessageRequest
            {
                QueueUrl = queueUrl,
                MessageBody = body
            });
        }
    }
}
