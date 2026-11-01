using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class PaymentServices : IPayment
    {
        private readonly HaparotContext _context;
        private readonly ILogger<PaymentServices> _logger;

        public PaymentServices(HaparotContext context, ILogger<PaymentServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreatePayment(Payment payment)
        {
            try
            {
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Payment.");
                return false;
            }
        }

        public async Task<Payment?> GetPaymentById(int id)
        {
            try
            {
                return await _context.Payments.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Payment {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Payment>> GetPayments()
        {
            try
            {
                var items = await _context.Payments.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Payments successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Payments.");
                return Enumerable.Empty<Payment>();
            }
        }

        public async Task<bool> EditPayment(Payment payment)
        {
            try
            {
                _context.Payments.Update(payment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit Payment {Id}.", payment.Id);
                return false;
            }
        }

        public async Task<bool> DeletePayment(int id)
        {
            try
            {
                var payment = await _context.Payments.FirstOrDefaultAsync(x => x.Id == id);
                if (payment is null)
                {
                    _logger.LogWarning("Payment {Id} not found for delete.", id);
                    return false;
                }

                _context.Payments.Remove(payment); 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Payment {Id}.", id);
                return false;
            }
        }
    }
}
