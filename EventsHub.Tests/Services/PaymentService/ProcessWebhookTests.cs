using Application.Orders;
using Application.Payments;
using Application.Tickets;
using Application.TicketTypes;
using Domain.Contracts;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.PaymentService;
using Moq;

namespace EventsHub.Tests.Services.PaymentService
{
    public class ProcessWebhookTests
    {
        private readonly Mock<IHmacValidator> _hmacValidator;
        private readonly Mock<IPaymentRepo> _paymentRepo;
        private readonly Mock<ITicketService> _ticketService;
        private readonly Mock<ITicketTypeService> _ticketTypeService;
        private readonly Mock<IOrderService> _orderService;
        private readonly Mock<IUnitOfWork> _unitOfWork;

        private PaymobWebhookService _paymobWebhookService;

        public ProcessWebhookTests()
        {
            _hmacValidator = new Mock<IHmacValidator>();
            _paymentRepo = new Mock<IPaymentRepo>();
            _ticketService = new Mock<ITicketService>();
            _ticketTypeService = new Mock<ITicketTypeService>();
            _orderService = new Mock<IOrderService>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _paymobWebhookService = new PaymobWebhookService(
                _hmacValidator.Object,
                _paymentRepo.Object,
                _ticketService.Object,
                _ticketTypeService.Object,
                _orderService.Object,
                _unitOfWork.Object
            );
        }

        private PaymobCallback CreatePaymobCallbackInstance()
        {
            var callback = new PaymobCallback()
            {
                OrderId = 143,
                Success = true,
                AmountCents = 10000,
                Currency = "EGP",
            };
            return callback;
        }

        private Payment CreatePaymentInstance()
        {
            var payment = new Payment()
            {
                OrderId = 143,
                Amount = 100,
                Currency = "EGP",
                Status = Domain.Enums.enPaymentStatus.Pending,
                ProviderReference = "143"
            };
            return payment;
        }

        private Order CreateOrderInstance()
        {
            var order = new Order()
            {
                Id = 143,
                Status = Domain.Enums.enOrderStatus.PendingPayment,
                OrderItems = new List<OrderItem>
                {
                    new OrderItem
                    {
                        Id = 1,
                        TicketTypeId = 1,
                        Quantity = 2,
                    }
                }
            };
            return order;
        }

        [Fact]
        public async Task ProcessWebhookAsync_WhenHmacIsvalidAndPaymentSucceed_GenerateTicketsAndStoreThem()
        {
            // Arrange
            string validHmac = "valid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();

            var payment = CreatePaymentInstance();

            var order = CreateOrderInstance();

            _hmacValidator
                .Setup(h => h.IsValid(validHmac, callback))
                .Returns(true);

            _paymentRepo
                .Setup(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()))
                .ReturnsAsync(payment);

            _orderService
                .Setup(o => o.GetOrderWithItemsByIdAsync(payment.OrderId))
                .ReturnsAsync(order);



            // Act
            await _paymobWebhookService.ProcessWebhookAsync(validHmac, callback);

            // Assert
            Assert.Equal(enPaymentStatus.Succeed, payment.Status);
            Assert.Equal(enOrderStatus.Paid, order.Status);
            Assert.Equal(callback.Id, payment.TransactionId);

            _hmacValidator.Verify(h => h.IsValid(validHmac, callback), Times.Once);
            _paymentRepo.Verify(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()), Times.Once);
            _orderService.Verify(o => o.GetOrderWithItemsByIdAsync(payment.OrderId), Times.Once);

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);


            _ticketService.Verify(t => t.GenerateTicketsAsync
                (It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Exactly(order.OrderItems.Count));

        }
       

        [Fact]
        public async Task ProcessWebhookAsync_WhenHmacIsvalidAndAndPaymentFailed_ReleaseReservedTickets()
        {
            // Arrange
            string validHmac = "valid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();
            callback.Success = false; // Simulate payment failure

            var payment = CreatePaymentInstance();

            var order = CreateOrderInstance();

            _hmacValidator
                .Setup(h => h.IsValid(validHmac, callback))
                .Returns(true);

            _paymentRepo
                .Setup(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()))
                .ReturnsAsync(payment);

            _orderService
                .Setup(o => o.GetOrderWithItemsByIdAsync(payment.OrderId))
                .ReturnsAsync(order);



            // Act
            await _paymobWebhookService.ProcessWebhookAsync(validHmac, callback);

            // Assert
            Assert.Equal(enPaymentStatus.Failed, payment.Status);
            Assert.Equal(enOrderStatus.PaymentFailed, order.Status);
            Assert.Equal(callback.Id, payment.TransactionId);

            _hmacValidator.Verify(h => h.IsValid(validHmac, callback), Times.Once);
            _paymentRepo.Verify(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()), Times.Once);
            _orderService.Verify(o => o.GetOrderWithItemsByIdAsync(payment.OrderId), Times.Once);

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            _ticketTypeService.Verify(t => t.ReleaseReservedTickets
                (It.IsAny<int>(), It.IsAny<int>()), Times.Exactly(order.OrderItems.Count));

            _ticketService.Verify(t => t.GenerateTicketsAsync
                (It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);

        }
      
        
        [Fact]
        public async Task ProcessWebhookAsync_WhenOrderIsNotExist_ThrowKeyNotFoundException()
        {
            string validHmac = "valid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();

            var payment = CreatePaymentInstance();


            _hmacValidator
                .Setup(h => h.IsValid(validHmac, callback))
                .Returns(true);

            _paymentRepo
                .Setup(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()))
                .ReturnsAsync(payment);

            _orderService
                .Setup(o => o.GetOrderWithItemsByIdAsync(payment.OrderId))
                .ReturnsAsync((Order?)null);



            // Act & Assert

            await Assert.ThrowsAsync<KeyNotFoundException>
                (() => _paymobWebhookService.ProcessWebhookAsync(validHmac, callback));

            _hmacValidator.Verify(h => h.IsValid(validHmac, callback), Times.Once);
            _paymentRepo.Verify(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()), Times.Once);
            _orderService.Verify(o => o.GetOrderWithItemsByIdAsync(payment.OrderId), Times.Once);

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);


        } 
        

        [Fact]
        public async Task ProcessWebhookAsync_WhenPaymentIsNotExist_ThrowKeyNotFoundException()
        {
            // Arrange
            
            string validHmac = "valid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();

            _hmacValidator
                .Setup(h => h.IsValid(validHmac, callback))
                .Returns(true);

            _paymentRepo
                .Setup(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()))
                .ReturnsAsync((Payment?)null);


            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>
                (() => _paymobWebhookService.ProcessWebhookAsync(validHmac, callback));



        }

        [Fact]
        public async Task ProcessWebhookAsync_WhenPaymentIsAlreadyProcessedBefore_Return()
        {
            // Arrange

            string validHmac = "valid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();

            var payment = CreatePaymentInstance();
            payment.Status = enPaymentStatus.Succeed; // Simulate already processed payment

            var order = CreateOrderInstance();

            _hmacValidator
                .Setup(h => h.IsValid(validHmac, callback))
                .Returns(true);

            _paymentRepo
                .Setup(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()))
                .ReturnsAsync(payment);

            _orderService
                .Setup(o => o.GetOrderWithItemsByIdAsync(payment.OrderId))
                .ReturnsAsync(order);



            // Act
            await _paymobWebhookService.ProcessWebhookAsync(validHmac, callback);


            // Assert
            _hmacValidator.Verify(h => h.IsValid(validHmac, callback), Times.Once);
            _paymentRepo.Verify(p => p.GetPaymentByProviderReferenceAsync(callback.OrderId.ToString()), Times.Once);
            _orderService.Verify(o => o.GetOrderWithItemsByIdAsync(payment.OrderId), Times.Never);

        }

        [Fact]
        public async Task ProcessWebhookAsync_WhenHmacValidationFailed_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            string InvalidHmac = "Invalid_hmac_signature";

            var callback = CreatePaymobCallbackInstance();

            var payment = CreatePaymentInstance();

            var order = CreateOrderInstance();

            _hmacValidator
                .Setup(h => h.IsValid(InvalidHmac, callback))
                .Returns(false);



            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>
                (() => _paymobWebhookService.ProcessWebhookAsync(InvalidHmac, callback));


        }

    }
}