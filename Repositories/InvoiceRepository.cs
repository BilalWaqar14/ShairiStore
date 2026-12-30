using Microsoft.EntityFrameworkCore;
using ShairiStore.Models;

namespace ShairiStore.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _context;

    public InvoiceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<CombinedOrderInvoice>> GetAllInvoicesAsync(int pageNumber, int pageSize)
    {
        var incoming = await _context.OrderInvoices
                                     .Include(x=> x.Orders)
                                     .Include(x=> x.InvoiceStatus)
                                     .Include(x => x.User)
                                     .ToListAsync();

        var outgoing = await _context.OutgoingOrderInvoices
                                     .Include(x => x.Orders)
                                     .Include(x => x.InvoiceStatus)
                                     .Include(x => x.User)
                                     .ToListAsync();

        var invoices = incoming
            .Select(MapIncomingInvoice)
            .Concat(outgoing.Select(MapOutgoingInvoice))
            .OrderByDescending(x => x.InvoiceId)
            .ThenByDescending(x => x.InvoiceSource)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<CombinedOrderInvoice>(
            invoices,
            incoming.Count + outgoing.Count,
            pageNumber,
            pageSize);
    }

    private static CombinedOrderInvoice MapIncomingInvoice(OrderInvoice invoice)
    {
        return new CombinedOrderInvoice
        {
            InvoiceId = invoice.InvoiceId,
            OrderId = invoice.OrderId,
            Orders = invoice.Orders is null ? null : new CombinedInvoiceOrder
            {
                OrderId = invoice.Orders.OrderId,
                OrderTypeId = invoice.Orders.OrderTypeId,
                SellerId = invoice.Orders.SellerId,
                BrokerId = invoice.Orders.BrokerId,
                OrderStatusId = invoice.Orders.OrderStatusId,
                WarehouseId = invoice.Orders.WarehouseId,
                OrderBy = invoice.Orders.OrderBy,
                OrderName = invoice.Orders.OrderName,
                OrderDate = invoice.Orders.OrderDate,
                TotalAmount = invoice.Orders.TotalAmount,
                OrderNotes = invoice.Orders.OrderNotes,
                OrderScreenShot = invoice.Orders.OrderScreenShot
            },
            InvoiceAmount = invoice.InvoiceAmount,
            PendingAmount = invoice.PendingAmount,
            PaymentScreenshot = invoice.PaymentScreenshot,
            InvoiceDate = invoice.InvoiceDate,
            InvoiceBy = invoice.InvoiceBy,
            InvoiceStatusId = invoice.InvoiceStatusId,
            InvoiceStatus = invoice.InvoiceStatus,
            UpdatedBy = invoice.UpdatedBy,
            UpdatedAt = invoice.UpdatedAt,
            User = invoice.User,
            InvoiceSource = "Out-going"
        };
    }

    private static CombinedOrderInvoice MapOutgoingInvoice(OutgoingOrderInvoice invoice)
    {
        return new CombinedOrderInvoice
        {
            InvoiceId = invoice.InvoiceId,
            OrderId = invoice.OrderId,
            Orders = invoice.Orders is null ? null : new CombinedInvoiceOrder
            {
                OrderId = invoice.Orders.OrderId,
                OrderTypeId = invoice.Orders.OrderTypeId,
                SellerId = invoice.Orders.SellerId,
                OrderStatusId = invoice.Orders.OrderStatusId,
                WarehouseId = invoice.Orders.WarehouseId,
                OrderBy = invoice.Orders.OrderBy,
                OrderName = invoice.Orders.OrderName,
                CustomerName = invoice.Orders.CustomerName,
                OrderDate = invoice.Orders.OrderDate,
                TotalAmount = invoice.Orders.TotalAmount,
                OrderNotes = invoice.Orders.OrderNotes,
                OrderScreenShot = invoice.Orders.OrderScreenShot
            },
            InvoiceAmount = invoice.InvoiceAmount,
            PendingAmount = invoice.PendingAmount,
            PaymentScreenshot = invoice.PaymentScreenshot,
            InvoiceDate = invoice.InvoiceDate,
            InvoiceBy = invoice.InvoiceBy,
            InvoiceStatusId = invoice.InvoiceStatusId,
            InvoiceStatus = invoice.InvoiceStatus,
            UpdatedBy = invoice.UpdatedBy,
            UpdatedAt = invoice.UpdatedAt,
            User = invoice.User,
            InvoiceSource = "In-coming"
        };
    }

    public async Task<OrderInvoice?> GetInvoiceByIdAsync(int invoiceId)
    {
        return await _context.OrderInvoices.FindAsync(invoiceId);
    }

    public async Task<OrderInvoice> CreateInvoiceAsync(OrderInvoice invoice)
    {
        _context.OrderInvoices.Add(invoice);
        await _context.SaveChangesAsync();
        return invoice;
    }

    public async Task<OrderInvoice?> UpdateInvoiceAsync(int invoiceId, OrderInvoice invoice)
    {
        var existingInvoice = await _context.OrderInvoices.FindAsync(invoiceId);
        if (existingInvoice == null) return null;

        _context.Entry(existingInvoice).CurrentValues.SetValues(invoice);
        await _context.SaveChangesAsync();
        return existingInvoice;
    }

    public async Task<bool> DeleteInvoiceAsync(int invoiceId)
    {
        var invoice = await _context.OrderInvoices.FindAsync(invoiceId);
        if (invoice == null) return false;

        _context.OrderInvoices.Remove(invoice);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<OrderInvoice>> GetInvoicesAsync()
    {
        var totalRecords = await _context.OrderInvoices.CountAsync();
        var invoices = await _context.OrderInvoices
                                     .AsNoTracking()
                                     .Include(x => x.Orders)
                                     .Include(x => x.InvoiceStatus)
                                     .OrderByDescending(i => i.InvoiceAmount)
                                     .ToListAsync();

        return invoices;
    }
}