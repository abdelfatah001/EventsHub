using Application.Payments.Paymob;
using Domain.Contracts;
using Domain.Entities;
using Domain.Interfaces.PaymentService;
using Infrastructure.Payments.Paymob.DTOs;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;

namespace Infrastructure.Payments.Paymob
{
    public class PaymobPaymentService : IPaymentService
    {
        private readonly PaymobOptions _options;
        private readonly IPaymobClient _paymobClient;

        public PaymobPaymentService(IOptions<PaymobOptions> options, IPaymobClient paymobClient)
        {
            _options = options.Value;
            _paymobClient = paymobClient;
        }

        public async Task<PaymentResult> CreatePaymentAsync(PaymentRequest request)
        {
            var intentionRequest = new PaymobIntentionRequest
            {
                AmountCents = (int)(request.Amount * 100), // Convert to cents
                Currency = request.Currency,
                PaymentMethods = _options.CardIntegrationId,

                SpecialReference = request.OrderId.ToString(),
                BillingData = new PaymentBillingData
                {
                    FirstName = request.CustomerName,
                    LastName = "Customer",
                    Email = request.CustomerEmail,
                    PhoneNumber = request.CustomerPhone
                }
            };

            var intention = await _paymobClient.CreatePaymentIntentAsync(intentionRequest);

            if (intention == null)
            {
                throw new Exception("Paymob API error.");
            }

            var paymentUrl =
                $"https://accept.paymob.com/unifiedcheckout/" +
                $"?publicKey={Uri.EscapeDataString(_options.PublicKey)}" +
                $"&clientSecret={Uri.EscapeDataString(intention.ClientSecret)}";

            return new PaymentResult
            {
                PaymentUrl = paymentUrl,
                ProviderReference = intention.IntentionOrderId.ToString(),
                ClientSecret = intention.ClientSecret
            };
        }
    }
}
