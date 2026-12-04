using Application.Payments;
using Domain.Contracts;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Interfaces.PaymentService;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventsHub.Tests.Services.PaymentService
{
    public class CreatePaymentIntentTests
    {
        private readonly Mock<IPaymentRepo> _paymentRepo;
        private readonly Mock<IPaymentService> _paymentService;
        private readonly Mock<IUnitOfWork> _unitOfWork;
        
        private PaymobIntentService _paymobService;

        public CreatePaymentIntentTests()
        {
            _paymentRepo = new Mock<IPaymentRepo>();
            _paymentService = new Mock<IPaymentService>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _paymobService = new PaymobIntentService(_paymentRepo.Object, _paymentService.Object, _unitOfWork.Object);
        }

        private PaymentRequest CreatePaymentRequestInstance ()
        {
            var PaymentRequest = new PaymentRequest()
            {
                OrderId = 1,
                Amount = 100,
                Currency = "EGP"
            };

            return PaymentRequest;
        }


        [Fact]
        public async Task InitiateOrderPayment_WhenCreatedSuccessfully_CreatePaymentIntention()
        {
            var paymentRequest = CreatePaymentRequestInstance();

            Payment? capturedPayment = null;

            var paymentResult = new PaymentResult
            {
                ProviderReference = "PAYMOB_REF_123"
            };

            _paymentRepo
                .Setup(r => r.AddPaymentAsync(It.IsAny<Payment>()))
                .Callback<Payment>(p => capturedPayment = p)  // this captures the actual Payment object passed to the method.
                .ReturnsAsync((Payment p) => p); // Returns the same Payment object that was passed to AddPaymentAsync().

            _paymentService
                .Setup(s => s.CreatePaymentAsync(paymentRequest))
                .ReturnsAsync(paymentResult);

            // Act
            var result = await _paymobService.InitiateOrderPaymentAsync(paymentRequest);

            // Assert

            Assert.NotNull(capturedPayment);
            Assert.Equal(paymentRequest.OrderId, capturedPayment.OrderId);
            Assert.Equal(paymentRequest.Amount, capturedPayment.Amount);
            Assert.Equal(paymentRequest.Currency, capturedPayment.Currency);
            Assert.Equal(enPaymentStatus.Pending, capturedPayment.Status);
            Assert.Equal("Paymob", capturedPayment.Provider);
            Assert.Equal("PAYMOB_REF_123", capturedPayment.ProviderReference);

            _paymentRepo.Verify(r => r.AddPaymentAsync(It.IsAny<Payment>()), Times.Once);

            _paymentService.Verify(s => s.CreatePaymentAsync(paymentRequest), Times.Once);

            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);

        }

        [Fact]
        public async Task InitiateOrderPayment_WhenPaymentIntentRequestFails_ThrowsBusinessException()
        {
            var paymentRequest = CreatePaymentRequestInstance();

            Payment? capturedPayment = null;

            _paymentRepo
                .Setup(r => r.AddPaymentAsync(It.IsAny<Payment>()))
                .Callback<Payment>(p => capturedPayment = p)  // call back to capture the Payment object
                .ReturnsAsync((Payment p) => p);

            _paymentService
                .Setup(s => s.CreatePaymentAsync(paymentRequest))
                .ReturnsAsync((PaymentResult?)null);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessException>(() => _paymobService.InitiateOrderPaymentAsync(paymentRequest));

            Assert.NotNull(capturedPayment);
            Assert.Equal(enPaymentStatus.Failed, capturedPayment.Status);
            Assert.Null(capturedPayment.ProviderReference);

            _paymentRepo.Verify(r => r.AddPaymentAsync(It.IsAny<Payment>()), Times.Once);

            _paymentService.Verify(s => s.CreatePaymentAsync(paymentRequest), Times.Once);

            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);

        }
    }
}
