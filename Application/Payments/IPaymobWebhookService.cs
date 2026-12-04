using Domain.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Payments
{
    public interface IPaymobWebhookService
    {
        Task ProcessWebhookAsync(
            string hmac,
            PaymobCallback callback);
    }
}
