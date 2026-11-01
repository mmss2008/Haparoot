
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IPayment
    {
        #region CRUDServices
        Task<bool> CreatePayment(Payment payment);
        Task<Payment?> GetPaymentById(int id);
        Task<IEnumerable<Payment>> GetPayments();
        Task<bool> EditPayment(Payment payment);
        Task<bool> DeletePayment(int id);
        #endregion
    }
}
