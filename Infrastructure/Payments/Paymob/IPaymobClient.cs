using Infrastructure.Payments.Paymob.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Payments.Paymob
{
    public interface IPaymobClient
    {
        Task<PaymobIntentionResponse> CreatePaymentIntentAsync(
            PaymobIntentionRequest request,
            CancellationToken cancellationToken = default);
    }
}
