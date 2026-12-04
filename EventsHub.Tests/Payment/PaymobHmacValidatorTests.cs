using Application.Payments.Paymob;
using Domain.Contracts;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace EventsHub.Tests.PaymentTests
{
    public class PaymobHmacValidatorTests
    {
        private readonly PaymobHmacValidator _hmacValidator;
        private readonly IOptions<PaymobOptions> _options;

        public PaymobHmacValidatorTests()
        {
            _options = Options.Create(new PaymobOptions
            {
                HmacSecret = "test-secret-key"
            });

            _hmacValidator = new PaymobHmacValidator(_options);
        }

        private string GenerateHmac(PaymobCallback callback)
        {
            var concatenatedValues =
                callback.AmountCents +
                callback.CreatedAt +
                callback.Currency +
                callback.ErrorOccurred +
                callback.HasParentTransaction +
                callback.Id +
                callback.IntegrationId +
                callback.Is3dSecure +
                callback.IsAuth +
                callback.IsCapture +
                callback.IsRefunded +
                callback.IsStandalonePayment +
                callback.IsVoided +
                callback.OrderId +
                callback.Owner +
                callback.Pending +
                callback.SourceDataPan +
                callback.SourceDataSubType +
                callback.SourceDataType +
                callback.Success;

            using var hmac = new HMACSHA512(
                Encoding.UTF8.GetBytes(_options.Value.HmacSecret));

            var hash = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(concatenatedValues));

            return Convert.ToHexString(hash).ToLowerInvariant();
        }


        private PaymobCallback CreatePaymobCallbackInstance()
        {
            return new PaymobCallback
            {
                AmountCents = 25000,
                CreatedAt = "2026-12-04T10:00:00",
                Currency = "EGP",
                ErrorOccurred = false,
                HasParentTransaction = false,
                Id = 12345,
                IntegrationId = 98765,
                Is3dSecure = true,
                IsAuth = true,
                IsCapture = false,
                IsRefunded = false,
                IsStandalonePayment = true,
                IsVoided = false,
                OrderId = 100,
                Owner = 123,
                Pending = false,
                SourceDataPan = "1234",
                SourceDataSubType = "VISA",
                SourceDataType = "card",
                Success = true
            };
        }

        [Fact]
        public void IsValid_WhenHmacIsCorrect_ReturnsTrue()
        {
            // Arrange
            var callback = CreatePaymobCallbackInstance();

            string validHmac = GenerateHmac(callback);

            // Act
            var result = _hmacValidator.IsValid(validHmac, callback);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_WhenHmacIsIncorrect_ReturnsFalse()
        {
            // Arrange
            var callback = CreatePaymobCallbackInstance();

            string invalidHmac = "invalid_hmac_signature";

            // Act
            var result = _hmacValidator.IsValid(invalidHmac, callback);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_WhenCallbackDataIsModified_ReturnsFalse()
        {
            // Arrange
            var callback = CreatePaymobCallbackInstance();

            string validHmac = GenerateHmac(callback);

            callback.AmountCents += 100;

            // Act
            var result = _hmacValidator.IsValid(validHmac, callback);

            // Assert
            Assert.False(result);
        }
    }
}
