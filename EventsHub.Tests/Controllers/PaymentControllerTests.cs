using API.Controllers.UserControllers;
using API.DTOs.Payments;
using Application.Payments;
using Domain.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EventsHub.Tests.Controllers
{
    public class PaymentControllerTests
    {
        private readonly Mock<IPaymobWebhookService> _webhookService;

        private readonly PaymentController _paymentController;

        public PaymentControllerTests()
        {
            _webhookService = new Mock<IPaymobWebhookService>();

            _paymentController = new PaymentController(
                _webhookService.Object);
        }

        private PaymobWebhookRequest CreateWebhookRequest(string json)
        {
            using var document = JsonDocument.Parse(json);

            return new PaymobWebhookRequest
            {
                Obj = document.RootElement.Clone()
            };
        }

        [Fact]
        public async Task HandleWebhookAsync_WhenHmacIsMissing_ReturnsBadRequest()
        {
            // Arrange
            var request = CreateWebhookRequest("{}");

            // Act
            var result = await _paymentController.HandleWebhookAsync(null, request);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);

            _webhookService.Verify(
                s => s.ProcessWebhookAsync(
                    It.IsAny<string>(),
                    It.IsAny<PaymobCallback>()),
                Times.Never);
        }

        [Fact]
        public async Task HandleWebhookAsync_WhenPayloadIsNotObject_ReturnsBadRequest()
        {
            // Arrange
            var request = CreateWebhookRequest("[]"); // [] is an array not object

            // Act
            var result = await _paymentController.HandleWebhookAsync(
                "valid-hmac", request);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);

            _webhookService.Verify(
                s => s.ProcessWebhookAsync(
                    It.IsAny<string>(),
                    It.IsAny<PaymobCallback>()),
                Times.Never);
        }

        [Fact]
        public async Task HandleWebhookAsync_WhenOrderIsMissing_ReturnsBadRequest()
        {
            // Arrange
            var request = CreateWebhookRequest(
                """
                {
                    "id": 12345,
                    "success": true
                }
                """);

            // Act
            var result = await _paymentController.HandleWebhookAsync(
                "valid-hmac", request);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task HandleWebhookAsync_WhenOrderIdIsMissing_ReturnsBadRequest()
        {
            // Arrange
            var request = CreateWebhookRequest(
                """
                {
                    "order": {}
                }
                """);

            // Act
            var result = await _paymentController.HandleWebhookAsync(
                "valid-hmac", request);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task HandleWebhookAsync_WhenOrderIdIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            var request = CreateWebhookRequest(
                """
        {
            "order": {
                "id": "invalid"
            }
        }
        """);

            // Act
            var result = await _paymentController.HandleWebhookAsync(
                "valid-hmac", request);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }
        [Fact]
        public async Task HandleWebhookAsync_WhenSourceDataExists_ExtractsItsValues()
        {
            // Arrange
            var request = CreateWebhookRequest(
                """
                {
                    "id": 12345,
                    "amount_cents": 25000,
                    "success": true,
                    "order": {
                        "id": 100
                    },
                    "source_data": {
                        "pan": "1234",
                        "sub_type": "VISA",
                        "type": "card"
                    }
                }
                """);

            PaymobCallback capturedCallback = null;

            _webhookService
                .Setup(s => s.ProcessWebhookAsync(
                    It.IsAny<string>(),
                    It.IsAny<PaymobCallback>()))
                .Callback<string, PaymobCallback>((hmac, callback) =>
                {
                    capturedCallback = callback;
                })
                .Returns(Task.CompletedTask);

            // Act
            await _paymentController.HandleWebhookAsync("valid-hmac", request);

            // Assert
            Assert.NotNull(capturedCallback);
            Assert.Equal(100, capturedCallback.OrderId);
            Assert.Equal("1234", capturedCallback.SourceDataPan);
            Assert.Equal("VISA", capturedCallback.SourceDataSubType);
            Assert.Equal("card", capturedCallback.SourceDataType);
        }
        [Fact]
        public async Task HandleWebhookAsync_WhenRequestIsValid_ReturnsOkAndProcessesWebhook()
        {
            // Arrange
            string validHmac = "valid-hmac";

            var request = CreateWebhookRequest(
                """
                {
                    "id": 12345,
                    "amount_cents": 25000,
                    "success": true,
                    "order": {
                        "id": 100
                    }
                }
                """);

            _webhookService
                .Setup(s => s.ProcessWebhookAsync(
                    validHmac,
                    It.IsAny<PaymobCallback>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _paymentController.HandleWebhookAsync(
                validHmac, request);

            // Assert
            Assert.IsType<OkResult>(result);

            _webhookService.Verify(
                s => s.ProcessWebhookAsync(
                    validHmac,
                    It.Is<PaymobCallback>(c => c.OrderId == 100)),
                Times.Once);
        }
    }
}
