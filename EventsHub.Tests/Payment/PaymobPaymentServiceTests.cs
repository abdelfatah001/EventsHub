using Application.Payments.Paymob;
using Domain.Contracts;
using Infrastructure.Payments.Paymob;
using Infrastructure.Payments.Paymob.DTOs;
using Microsoft.Extensions.Options;
using Moq;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventsHub.Tests.PaymentTests
{
    public class PaymobPaymentServiceTests
    {
        private readonly IOptions<PaymobOptions> _options;
        private readonly Mock<IPaymobClient> _paymobClient;
        private readonly PaymobPaymentService _paymobPaymentService;

        public PaymobPaymentServiceTests()
        {
            _options = Options.Create(new PaymobOptions());
            _paymobClient = new Mock<IPaymobClient>();
            _paymobPaymentService = new PaymobPaymentService(_options, _paymobClient.Object);
        }
        private PaymentRequest CreatePaymentRequestInstance()
        {
            return new PaymentRequest()
            {
                OrderId = 1,
                Amount = 100,
                Currency = "EGP",
                CustomerName = "John Doe",
                CustomerEmail = "johndoe@example.com",
                CustomerPhone = "01234567890"

            };
            
        }


        [Fact]
        public async Task CreatePaymentAsync_WhenSucceed_ReturnsPaymentResult()
        {
            // Tests that CreatePaymentAsync correctly maps the payment request into a Paymob intention request,
            // calls the Paymob client, and maps the returned response into a PaymentResult,
            // including the payment URL, provider reference, and client secret.

            // Arrange
            var paymentRequest = CreatePaymentRequestInstance();

            var IntentionResponse = new PaymobIntentionResponse
            {
                Id = "12345",
                ClientSecret = "test",
                SpecialReference = paymentRequest.OrderId.ToString()
            };

            string expectedPaymentUrl =
                $"https://accept.paymob.com/unifiedcheckout/?publicKey={Uri.EscapeDataString(_options.Value.PublicKey)}" +
                $"&clientSecret={Uri.EscapeDataString(IntentionResponse.ClientSecret)}";

            _paymobClient
                .Setup(c => c.CreatePaymentIntentAsync(
                    It.Is<PaymobIntentionRequest>(req =>
                        req.AmountCents == (int)(paymentRequest.Amount * 100) &&
                        req.Currency == paymentRequest.Currency &&
                        req.BillingData.FirstName == paymentRequest.CustomerName  &&
                        req.BillingData.LastName == "Customer" &&
                        req.BillingData.Email == paymentRequest.CustomerEmail &&
                        req.BillingData.PhoneNumber == paymentRequest.CustomerPhone &&
                        req.PaymentMethods.SequenceEqual(_options.Value.CardIntegrationId) &&
                        req.SpecialReference == paymentRequest.OrderId.ToString()
                ), It.IsAny<CancellationToken>()
                ))
                .ReturnsAsync(IntentionResponse);

            // Act
            var result = await _paymobPaymentService.CreatePaymentAsync(paymentRequest);

            // Assert

            Assert.NotNull(result);
            Assert.Equal(expectedPaymentUrl, result.PaymentUrl);
            Assert.Equal(IntentionResponse.IntentionOrderId.ToString(), result.ProviderReference);
            Assert.Equal(IntentionResponse.ClientSecret, result.ClientSecret);


        }

        [Fact]
        public async Task CreatePaymentAsync_WhenPaymentIntentRequestFails_PropagatesException()
        {
            // Arrange
            var paymentRequest = CreatePaymentRequestInstance();
            _paymobClient
                .Setup(c => c.CreatePaymentIntentAsync(
                    It.IsAny<PaymobIntentionRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Paymob API error."));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<Exception>(() => _paymobPaymentService.CreatePaymentAsync(paymentRequest));
            Assert.Equal("Paymob API error.", exception.Message);
        }


    }
}
