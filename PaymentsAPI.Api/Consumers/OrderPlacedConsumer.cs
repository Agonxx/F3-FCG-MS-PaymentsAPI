using MassTransit;
using PaymentsAPI.Domain.Interfaces.Services;
using Shared.Contracts.Events;

namespace PaymentsAPI.Api.Consumers
{
    public class OrderPlacedConsumer : IConsumer<OrderPlacedEvent>
    {
        private readonly IPagamentoService _service;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ISqsPublisher _sqsPublisher;
        private readonly ILogger<OrderPlacedConsumer> _logger;
        private readonly string _sqsQueueUrl;

        public OrderPlacedConsumer(IPagamentoService service, IPublishEndpoint publishEndpoint, ISqsPublisher sqsPublisher, ILogger<OrderPlacedConsumer> logger, IConfiguration configuration)
        {
            _service = service;
            _publishEndpoint = publishEndpoint;
            _sqsPublisher = sqsPublisher;
            _logger = logger;
            _sqsQueueUrl = configuration["AWS:SqsPaymentProcessedQueueUrl"];
        }

        public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
        {
            var ev = context.Message;

            _logger.LogInformation(
                "OrderPlacedEvent recebido: OrderId={OrderId} | JogoId={JogoId} | UserId={UserId} | Preco={Preco}",
                ev.OrderId, ev.JogoId, ev.UserId, ev.Preco);

            var pagamento = await _service.ProcessarAsync(ev.OrderId, ev.UserId, ev.JogoId, ev.Titulo, ev.Preco);

            var paymentEvent = new PaymentProcessedEvent(
                pagamento.OrderId,
                pagamento.UserId,
                pagamento.JogoId,
                pagamento.Titulo,
                pagamento.Preco,
                pagamento.Status,
                pagamento.ProcessadoEm
            );

            // Publica no RabbitMQ (CatalogAPI precisa para adicionar jogo à biblioteca)
            await _publishEndpoint.Publish(paymentEvent);

            // Publica no SQS para a AWS Lambda
            if (!string.IsNullOrEmpty(_sqsQueueUrl) && _sqsQueueUrl.StartsWith("https://"))
                await _sqsPublisher.PublishAsync(_sqsQueueUrl, paymentEvent);

            _logger.LogInformation(
                "PaymentProcessedEvent publicado: OrderId={OrderId} | Status={Status}",
                pagamento.OrderId, pagamento.Status);
        }
    }
}
