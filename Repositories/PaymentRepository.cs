using Microsoft.EntityFrameworkCore;
using ShairiStore.Models;

namespace ShairiStore.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _context;

    public PaymentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<CombinedOrderPayment>> ListAllPaymentsAsync(int pageNumber, int pageSize)
    {
        var incoming = await _context.OrderPayments
                                     .Include(x=> x.PaymentMethod)
                                     .Include(x=> x.InvoiceStatus)
                                     .Include(x=> x.User)
                                     .Include(x=> x.Order)
                                     .ToListAsync();
 
        var outgoing = await _context.OutgoingOrderPayments
                                     .Include(x => x.PaymentMethod)
                                     .Include(x => x.InvoiceStatus)
                                     .Include(x => x.User)
                                     .Include(x => x.Order)
                                     .ToListAsync();

        var payments = incoming
            .Select(MapIncomingPayment)
            .Concat(outgoing.Select(MapOutgoingPayment))
            .OrderByDescending(x => x.PaymentId)
            .ThenByDescending(x => x.PaymentSource)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<CombinedOrderPayment>(
            payments,
            incoming.Count + outgoing.Count,
            pageNumber,
            pageSize);
    }

    private static CombinedOrderPayment MapIncomingPayment(OrderPayment payment)
    {
        return new CombinedOrderPayment
        {
            PaymentId = payment.PaymentId,
            OrderId = payment.OrderId,
            Order = payment.Order is null ? null : new CombinedPaymentOrder
            {
                OrderId = payment.Order.OrderId,
                OrderTypeId = payment.Order.OrderTypeId,
                SellerId = payment.Order.SellerId,
                BrokerId = payment.Order.BrokerId,
                OrderStatusId = payment.Order.OrderStatusId,
                WarehouseId = payment.Order.WarehouseId,
                OrderBy = payment.Order.OrderBy,
                OrderName = payment.Order.OrderName,
                OrderDate = payment.Order.OrderDate,
                TotalAmount = payment.Order.TotalAmount,
                OrderNotes = payment.Order.OrderNotes,
                OrderScreenShot = payment.Order.OrderScreenShot
            },
            AmountPaid = payment.AmountPaid,
            RemainingAmount = payment.RemainingAmount,
            PaymentMethodId = payment.PaymentMethodId,
            PaymentMethod = payment.PaymentMethod,
            PaymentScreenshot = payment.PaymentScreenshot,
            PaymentDate = payment.PaymentDate,
            PaidBy = payment.PaidBy,
            InvoiceStatusId = payment.InvoiceStatusId,
            InvoiceStatus = payment.InvoiceStatus,
            UpdatedBy = payment.UpdatedBy,
            UpdatedAt = payment.UpdatedAt,
            User = payment.User,
            PaymentSource = "Out-going"
        };
    }

    private static CombinedOrderPayment MapOutgoingPayment(OutgoingOrderPayment payment)
    {
        return new CombinedOrderPayment
        {
            PaymentId = payment.PaymentId,
            OrderId = payment.OrderId,
            Order = payment.Order is null ? null : new CombinedPaymentOrder
            {
                OrderId = payment.Order.OrderId,
                OrderTypeId = payment.Order.OrderTypeId,
                SellerId = payment.Order.SellerId,
                OrderStatusId = payment.Order.OrderStatusId,
                WarehouseId = payment.Order.WarehouseId,
                OrderBy = payment.Order.OrderBy,
                OrderName = payment.Order.OrderName,
                CustomerName = payment.Order.CustomerName,
                OrderDate = payment.Order.OrderDate,
                TotalAmount = payment.Order.TotalAmount,
                OrderNotes = payment.Order.OrderNotes,
                OrderScreenShot = payment.Order.OrderScreenShot
            },
            AmountPaid = payment.AmountPaid,
            RemainingAmount = payment.RemainingAmount,
            PaymentMethodId = payment.PaymentMethodId,
            PaymentMethod = payment.PaymentMethod,
            PaymentScreenshot = payment.PaymentScreenshot,
            PaymentDate = payment.PaymentDate,
            PaidBy = payment.PaidBy,
            InvoiceStatusId = payment.InvoiceStatusId,
            InvoiceStatus = payment.InvoiceStatus,
            UpdatedBy = payment.UpdatedBy,
            UpdatedAt = payment.UpdatedAt,
            User = payment.User,
            PaymentSource = "In-coming"
        };
    }


    public async Task<List<OrderPayment>> ListPaymentsAsync()
    {
        var payments = await _context.OrderPayments
                                     .AsNoTracking()
                                     .Include(x => x.PaymentMethod)
                                     .Include(x => x.InvoiceStatus)
                                     .Include(x => x.User)
                                     .Include(x => x.Order)
                                     .OrderByDescending(i => i.RemainingAmount)
                                     .ToListAsync();

        return payments;
    }
}
