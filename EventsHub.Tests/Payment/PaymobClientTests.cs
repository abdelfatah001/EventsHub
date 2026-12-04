using Application.Payments.Paymob;
using Infrastructure.Payments.Paymob;
using Infrastructure.Payments.Paymob.DTOs;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EventsHub.Tests.PaymentTests
{
    public class PaymobClientTests
    {
        private readonly Mock<HttpMessageHandler> _httpMessageHandler = new();
        private HttpClient _httpClient;
        private readonly IOptions<PaymobOptions> _paymobOptions;
        private readonly IPaymobClient _paymobClient;

        public PaymobClientTests()
        {
            _paymobOptions = Options.Create(new PaymobOptions
            {
                BaseUrl = "https://accept.paymob.com/",
                SecretKey = "test_secret"
            });

            _httpClient = new HttpClient(_httpMessageHandler.Object)
            {
                BaseAddress = new Uri(_paymobOptions.Value.BaseUrl)
            };

            _paymobClient = new PaymobClient(_httpClient, _paymobOptions.Value);
        }

        private PaymobIntentionRequest CreatePaymobIntentionRequest()
        {
            return new PaymobIntentionRequest
            {
                AmountCents = 10000, // Example amount in cents
                Currency = "EGP",
                PaymentMethods = new List<int> { 1 }, // Example payment method ID
                SpecialReference = "Order123",
                BillingData = new PaymentBillingData
                {
                    FirstName = "John",
                    LastName = "Doe",
                    Email = "john.doe@example.com", 
                    PhoneNumber = "01234567890",
                }
            };
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_ShouldReturnValidResponse()
        {
            // Arrange
            var request = CreatePaymobIntentionRequest();

            var HttpResponse = new HttpResponseMessage
            {
                StatusCode = System.Net.HttpStatusCode.OK,
                Content = JsonContent.Create(new PaymobIntentionResponse
                {
                    Id = "12345",
                    ClientSecret = "client_secret_example",
                    SpecialReference = "Order123"
                })
            };

            var expectedResponse = new PaymobIntentionResponse
            {
                Id = "12345",
                ClientSecret = "client_secret_example",
                SpecialReference = request.SpecialReference
            };

            _httpMessageHandler
                .Protected()  // the method we want to mock is protected while SendAsync is public
                .Setup<Task<HttpResponseMessage>>(
                     "SendAsync",
                     ItExpr.IsAny<HttpRequestMessage>(),  // ItExpr for protected methods
                     ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(HttpResponse);


            // Act
            var result = await _paymobClient.CreatePaymentIntentAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(expectedResponse.Id, result.Id);
            Assert.Equal(expectedResponse.ClientSecret, result.ClientSecret);
            Assert.Equal(expectedResponse.SpecialReference, result.SpecialReference);


        }

        [Fact]
        public async Task CreatePaymentIntentAsync_WhenResponseIsNotSuccessful_ThrowsHttpRequestException()
        {
            // Arrange
            var request = CreatePaymobIntentionRequest();

            var HttpResponse = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Unauthorized,
                Content = JsonContent.Create(new
                {
                    message = "Invalid secret key"
                })
            };


            _httpMessageHandler
                .Protected()  // the method we want to mock is protected while SendAsync is public
                .Setup<Task<HttpResponseMessage>>(
                     "SendAsync",
                     ItExpr.IsAny<HttpRequestMessage>(),  // ItExpr for protected methods
                     ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(HttpResponse);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<HttpRequestException>(
                () => _paymobClient.CreatePaymentIntentAsync(request));

            Assert.Contains("401", exception.Message);
            Assert.Contains("Invalid secret key", exception.Message);
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_WhenNetworkFails_ThrowsHttpRequestException()
        {
            // Arrange
            var request = CreatePaymobIntentionRequest();

            _httpMessageHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("Network connection failed"));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<HttpRequestException>(
                () => _paymobClient.CreatePaymentIntentAsync(request));

            Assert.Equal("Network connection failed", exception.Message);
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_WhenResponseContainsInvalidJson_ThrowsJsonException()
        {
            // Arrange
            var request = CreatePaymobIntentionRequest();

            var httpResponse = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("This is not valid JSON")
            };

            _httpMessageHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act & Assert
            await Assert.ThrowsAsync<JsonException>(
                () => _paymobClient.CreatePaymentIntentAsync(request));
        }

    }
}
