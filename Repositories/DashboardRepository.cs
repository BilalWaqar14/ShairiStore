using Microsoft.EntityFrameworkCore;
using ShairiStore.Enums;
using ShairiStore.Models;

namespace ShairiStore.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly AppDbContext _context;

    public DashboardRepository(AppDbContext context)
    {
        _context = context;
    }
    private async Task<IList<double>> GetPieChartData(DashboardRequest request)
    {
        var pieChartData = new double[3];
        if (request.DashboardTypeId == (int)DashboardTypes.Payments)
        {
            // Query incoming + outgoing IN PARALLEL
            var incoming = await _context.OrderPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 4 || x.InvoiceStatusId == 2))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month, Status = x.InvoiceStatusId })
                .Select(g => new { g.Key.Month, g.Key.Status, Total = g.Sum(x => x.AmountPaid) })
                .ToListAsync();

            var outgoing = await _context.OutgoingOrderPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 4 || x.InvoiceStatusId == 2))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month, Status = x.InvoiceStatusId })
                .Select(g => new { g.Key.Month, g.Key.Status, Total = g.Sum(x => x.AmountPaid) })
                .ToListAsync();

            // Merge INCOMING
            foreach (var item in incoming)
            {
                if (item.Status == 1)      // Pending
                    pieChartData[1] += item.Total;

                else if (item.Status == 2) // Paid
                    pieChartData[0] += item.Total;

                else if (item.Status == 4) // Paid
                    pieChartData[2] += item.Total;
            }

            // Merge OUTGOING
            foreach (var item in outgoing)
            {
                if (item.Status == 1)      // Pending
                    pieChartData[1] += item.Total;

                else if (item.Status == 2) // Paid
                    pieChartData[0] += item.Total;

                else if (item.Status == 4) // Paid
                    pieChartData[2] += item.Total;

            }

        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Invoices)
        {
            // Query incoming + outgoing IN PARALLEL
            var incoming = await _context.OrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2 || x.InvoiceStatusId == 4))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month, Status = x.InvoiceStatusId })
                .Select(g => new { g.Key.Month, g.Key.Status, Total = g.Sum(x => x.InvoiceAmount) })
                .ToListAsync();

            var outgoing = await _context.OutgoingOrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2 || x.InvoiceStatusId == 4))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month, Status = x.InvoiceStatusId })
                .Select(g => new { g.Key.Month, g.Key.Status, Total = g.Sum(x => x.InvoiceAmount) })
                .ToListAsync();

            // Merge INCOMING
            foreach (var item in incoming)
            {
                if (item.Status == 1)      // Pending
                    pieChartData[1] += item.Total;

                else if (item.Status == 2) // Paid
                    pieChartData[0] += item.Total;

                else if (item.Status == 4) // Paid
                    pieChartData[2] += item.Total;
            }

            // Merge OUTGOING
            foreach (var item in outgoing)
            {
                if (item.Status == 1)      // Pending
                    pieChartData[1] += item.Total;

                else if (item.Status == 2) // Paid
                    pieChartData[0] += item.Total;

                else if (item.Status == 4) // Paid
                    pieChartData[2] += item.Total;
            }

        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Expenses)
        {
            // Query incoming + outgoing IN PARALLEL
            var pending = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate &&
                            x.UpdatedOn <= request.EndDate &&
                            (x.ExpenseStatusId == 1))
                .GroupBy(x => new { Month = x.UpdatedOn.Month })
                .Select(g => new { g.Key.Month, Total = (double)(g.Sum(x => x.RemainingAmount) ?? 0) })
                .ToListAsync();

            var paid = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate &&
                            x.UpdatedOn <= request.EndDate &&
                            (x.ExpenseStatusId == 2))
                .GroupBy(x => new { Month = x.UpdatedOn.Month })
                .Select(g => new { g.Key.Month, Total = (double)(g.Sum(x => x.AmountPaid) ?? 0) })
                .ToListAsync();

            // Merge INCOMING
            foreach (var item in pending)
            {
                if (item == null)
                {
                    pieChartData[1] += 0;
                }
                else
                {
                    pieChartData[1] += item.Total;
                }
            }

            // Merge OUTGOING
            foreach (var item in paid)
            {
                if (item == null)
                {
                    pieChartData[0] += 0;
                }
                else
                {
                    pieChartData[0] += item.Total;
                }
            }

            pieChartData[2] = 0;
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Credits)
        {
            // Query incoming + outgoing IN PARALLEL
            var pending = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month })
                .Select(g => new { g.Key.Month, Total = g.Sum(x => x.AmountPaid - x.RemainingAmount) })
                .ToListAsync();

            var paid = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 2))
                .GroupBy(x => new { Month = x.UpdatedAt.Value.Month })
                .Select(g => new { g.Key.Month, Total = g.Sum(x => x.AmountPaid) })
                .ToListAsync();

            // Merge INCOMING
            foreach (var item in pending)
            {
                pieChartData[1] += item.Total;
            }

            // Merge OUTGOING
            foreach (var item in paid)
            {
                pieChartData[0] += item.Total;
            }

            pieChartData[2] = 0;
        }
        else
        {
            return new List<double>();
        }

        return pieChartData;
    }

    public async Task<DashboardResponse> GetDashboardDataAsync1(DashboardRequest request)
    {
        var dashboard = new DashboardResponse();
        bool flag = true;

        // ========================================================================
        // =====================  EXISTING SUMMARY CALCULATIONS ===================
        // ========================================================================

        dashboard.OutgoingOrderInfo = await _context.OutgoingOrders
            .Where(x => x.OrderDate <= request.EndDate && x.OrderDate >= request.StartDate)
            .GroupBy(o => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 2 || d.OrderStatusId == 4 || d.OrderStatusId == 5 || d.OrderStatusId == 3)),
                PendingCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 3)),
                ReceivedCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 5 || d.OrderStatusId == 4))
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.IncomingOrderInfo = await _context.Orders
            .Where(x => x.OrderDate <= request.EndDate && x.OrderDate >= request.StartDate)
            .GroupBy(o => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 1 || d.OrderStatusId == 3 || d.OrderStatusId == 5)),
                PendingCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 3)),
                ReceivedCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 5))
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var incomingPayments = await _context.OrderPayments
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var outgoingPayments = await _context.OutgoingOrderPayments
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.PaymentInfo = new DashboardCard
        {
            TotalCount = incomingPayments.TotalCount + outgoingPayments.TotalCount,
            PendingCount = incomingPayments.PendingCount + outgoingPayments.PendingCount,
            ReceivedCount = incomingPayments.ReceivedCount + outgoingPayments.ReceivedCount,
        };

        var incomingInvoices = await _context.OrderInvoices
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var outgoingInvoices = await _context.OutgoingOrderInvoices
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.InvoiceInfo = new DashboardCard
        {
            TotalCount = incomingInvoices.TotalCount + outgoingInvoices.TotalCount,
            PendingCount = incomingInvoices.PendingCount + outgoingInvoices.PendingCount,
            ReceivedCount = incomingInvoices.ReceivedCount + outgoingInvoices.ReceivedCount,
        };

        dashboard.CreditInfo = await _context.Expenses
            .Where(x => x.UpdatedOn <= request.EndDate && x.UpdatedOn >= request.StartDate)
            .Where(x => x.ExpenseTypeId == (int)ExpenseTypes.Credit)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.ExpenseStatusId == 1 || p.ExpenseStatusId == 2),
                PendingCount = g.Count(p => p.ExpenseStatusId == 1),
                ReceivedCount = g.Count(p => p.ExpenseStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.ExpenseInfo = await _context.Expenses
            .Where(x => x.UpdatedOn <= request.EndDate && x.UpdatedOn >= request.StartDate)
            .Where(x => x.ExpenseTypeId != (int)ExpenseTypes.Credit)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.ExpenseStatusId == 1 || p.ExpenseStatusId == 2),
                PendingCount = g.Count(p => p.ExpenseStatusId == 1),
                ReceivedCount = g.Count(p => p.ExpenseStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        // ========================================================================
        // =====================  DYNAMIC DATE RANGE LOGIC ========================
        // ========================================================================

        var totalDays = (request.EndDate.Date - request.StartDate.Date).Days + 1;

        int arraySize;

        if (totalDays <= 1)
        {
            arraySize = 1;
        }
        else if (totalDays <= 31)
        {
            arraySize = totalDays;
        }
        else
        {
            // Count distinct months between dates
            arraySize = ((request.EndDate.Year - request.StartDate.Year) * 12)
                        + request.EndDate.Month
                        - request.StartDate.Month
                        + 1;
        }

        double[] pendingArr = new double[arraySize];
        double[] paidArr = new double[arraySize];

        // ========================================================================
        // =====================  APPLY MAPPING BASED ON TYPE ====================
        // ========================================================================

        if (request.DashboardTypeId == (int)DashboardTypes.Invoices)
        {
            var incoming = await _context.OrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .ToListAsync();

            var outgoing = await _context.OutgoingOrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .ToListAsync();

            var all = incoming.Select(x => new { x.UpdatedAt, x.InvoiceStatusId, Amount = x.InvoiceAmount })
                .Concat(outgoing.Select(x => new { x.UpdatedAt, x.InvoiceStatusId, Amount = x.InvoiceAmount }))
                .ToList();

            foreach (var item in all)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedAt.Value, arraySize);

                if (index < 0 || index >= arraySize) continue;

                if (item.InvoiceStatusId == 1) pendingArr[index] += item.Amount;
                else if (item.InvoiceStatusId == 2) paidArr[index] += item.Amount;
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Payments)
        {
            var incoming = await _context.OrderPayments
            .Where(x => x.UpdatedAt >= request.StartDate &&
                        x.UpdatedAt <= request.EndDate &&
                        (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
            .ToListAsync();

            var outgoing = await _context.OutgoingOrderPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .ToListAsync();

            var all = incoming.Select(x => new { x.UpdatedAt, x.InvoiceStatusId, Amount = x.AmountPaid })
                .Concat(outgoing.Select(x => new { x.UpdatedAt, x.InvoiceStatusId, Amount = x.AmountPaid }))
                .ToList();

            foreach (var item in all)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedAt.Value, arraySize);

                if (index < 0 || index >= arraySize) continue;

                if (item.InvoiceStatusId == 1) pendingArr[index] += item.Amount;
                else if (item.InvoiceStatusId == 2) paidArr[index] += item.Amount;
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Credits)
        {
            var pending = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            x.InvoiceStatusId == 1)
                .ToListAsync();

            var paid = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate &&
                            x.UpdatedAt <= request.EndDate &&
                            x.InvoiceStatusId == 2)
                .ToListAsync();

            foreach (var item in pending)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedAt.Value, arraySize);
                if (index >= 0 && index < arraySize)
                    pendingArr[index] += (item.AmountPaid - item.RemainingAmount);
            }

            foreach (var item in paid)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedAt.Value, arraySize);
                if (index >= 0 && index < arraySize)
                    paidArr[index] += item.AmountPaid;
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Expenses)
        {
            var pending = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate &&
                            x.UpdatedOn <= request.EndDate &&
                            x.ExpenseStatusId == 1)
                .ToListAsync();

            var paid = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate &&
                            x.UpdatedOn <= request.EndDate &&
                            x.ExpenseStatusId == 2)
                .ToListAsync();

            foreach (var item in pending)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedOn, arraySize);
                if (index >= 0 && index < arraySize)
                    pendingArr[index] += Convert.ToDouble(item.RemainingAmount ?? 0);
            }

            foreach (var item in paid)
            {
                int index = GetRangeIndex(request.StartDate, item.UpdatedOn, arraySize);
                if (index >= 0 && index < arraySize)
                    paidArr[index] += Convert.ToDouble(item.AmountPaid ?? 0);
            }
        }
        else
        {
            flag = false;
            dashboard.PaidAmounts = new List<double>();
            dashboard.PendingAmounts = new List<double>();
            return dashboard;
        }

        if (flag)
        {
            dashboard.PieChartData = await GetPieChartData(request);
        }

        dashboard.PaidAmounts = paidArr;
        dashboard.PendingAmounts = pendingArr;

        return dashboard;
    }

    public async Task<DashboardResponse> GetDashboardDataAsync(DashboardRequest request)
    {
        var dashboard = new DashboardResponse();
        bool flag = true;

        // ========================================================================
        // =====================  EXISTING SUMMARY CALCULATIONS ===================
        // ========================================================================

        dashboard.OutgoingOrderInfo = await _context.OutgoingOrders
            .Where(x => x.OrderDate <= request.EndDate && x.OrderDate >= request.StartDate)
            .GroupBy(o => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 2 || d.OrderStatusId == 4 || d.OrderStatusId == 5 || d.OrderStatusId == 3)),
                PendingCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 3)),
                ReceivedCount = g.Count(o => o.OutgoingOrderDetails.Any(d => d.OrderStatusId == 5 || d.OrderStatusId == 4))
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.IncomingOrderInfo = await _context.Orders
            .Where(x => x.OrderDate <= request.EndDate && x.OrderDate >= request.StartDate)
            .GroupBy(o => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 1 || d.OrderStatusId == 3 || d.OrderStatusId == 5)),
                PendingCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 3)),
                ReceivedCount = g.Count(o => o.OrderDetails.Any(d => d.OrderStatusId == 5))
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var incomingPayments = await _context.OrderPayments
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var outgoingPayments = await _context.OutgoingOrderPayments
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.PaymentInfo = new DashboardCard
        {
            TotalCount = incomingPayments.TotalCount + outgoingPayments.TotalCount,
            PendingCount = incomingPayments.PendingCount + outgoingPayments.PendingCount,
            ReceivedCount = incomingPayments.ReceivedCount + outgoingPayments.ReceivedCount,
        };

        var incomingInvoices = await _context.OrderInvoices
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        var outgoingInvoices = await _context.OutgoingOrderInvoices
            .Where(x => x.UpdatedAt <= request.EndDate && x.UpdatedAt >= request.StartDate)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.InvoiceStatusId == 1 || p.InvoiceStatusId == 2 || p.InvoiceStatusId == 3),
                PendingCount = g.Count(p => p.InvoiceStatusId == 1),
                ReceivedCount = g.Count(p => p.InvoiceStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.InvoiceInfo = new DashboardCard
        {
            TotalCount = incomingInvoices.TotalCount + outgoingInvoices.TotalCount,
            PendingCount = incomingInvoices.PendingCount + outgoingInvoices.PendingCount,
            ReceivedCount = incomingInvoices.ReceivedCount + outgoingInvoices.ReceivedCount,
        };

        dashboard.CreditInfo = await _context.Expenses
            .Where(x => x.UpdatedOn <= request.EndDate && x.UpdatedOn >= request.StartDate)
            .Where(x => x.ExpenseTypeId == (int)ExpenseTypes.Credit)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.ExpenseStatusId == 1 || p.ExpenseStatusId == 2),
                PendingCount = g.Count(p => p.ExpenseStatusId == 1),
                ReceivedCount = g.Count(p => p.ExpenseStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        dashboard.ExpenseInfo = await _context.Expenses
            .Where(x => x.UpdatedOn <= request.EndDate && x.UpdatedOn >= request.StartDate)
            .Where(x => x.ExpenseTypeId != (int)ExpenseTypes.Credit)
            .GroupBy(p => 1)
            .Select(g => new DashboardCard
            {
                TotalCount = g.Count(p => p.ExpenseStatusId == 1 || p.ExpenseStatusId == 2),
                PendingCount = g.Count(p => p.ExpenseStatusId == 1),
                ReceivedCount = g.Count(p => p.ExpenseStatusId == 2)
            })
            .FirstOrDefaultAsync() ?? new DashboardCard();

        // ========================================================================
        // =====================  DYNAMIC DATE RANGE LOGIC ========================
        // ========================================================================

        // Build buckets (either daily or monthly) and determine array size
        var buckets = BuildBuckets(request.StartDate.Date, request.EndDate.Date);
        var singleBuckets = BuildSingleBuckets(request.StartDate.Date, request.EndDate.Date);
        int arraySize = buckets.Count;
        double[] pendingArr = new double[arraySize];
        double[] paidArr = new double[arraySize];
        string[] labels = BuildLabels(singleBuckets, request.StartDate.Date, request.EndDate.Date);

        // Helper to map a DateTime to an index by scanning buckets (fast enough for reasonable sizes)
        int GetBucketIndex(DateTime dt)
        {
            var d = dt.Date;
            for (int i = 0; i < buckets.Count; i++)
            {
                if (d >= buckets[i].Start && d <= buckets[i].End) return i;
            }
            return -1;
        }

        // ========================================================================
        // =====================  APPLY MAPPING BASED ON TYPE ====================
        // ========================================================================

        if (request.DashboardTypeId == (int)DashboardTypes.Invoices)
        {
            var incoming = await _context.OrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .Select(x => new { Date = x.UpdatedAt, x.InvoiceStatusId, Amount = x.InvoiceAmount })
                .ToListAsync();

            var outgoing = await _context.OutgoingOrderInvoices
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .Select(x => new { Date = x.UpdatedAt, x.InvoiceStatusId, Amount = x.InvoiceAmount })
                .ToListAsync();

            var all = incoming.Concat(outgoing);

            foreach (var item in all)
            {
                if (!item.Date.HasValue) continue;
                int idx = GetBucketIndex(item.Date.Value);
                if (idx < 0) continue;

                if (item.InvoiceStatusId == 1) pendingArr[idx] += Convert.ToDouble(item.Amount);
                else if (item.InvoiceStatusId == 2) paidArr[idx] += Convert.ToDouble(item.Amount);
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Payments)
        {
            var incoming = await _context.OrderPayments
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .Select(x => new { Date = x.UpdatedAt, x.InvoiceStatusId, Amount = x.AmountPaid })
                .ToListAsync();

            var outgoing = await _context.OutgoingOrderPayments
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && (x.InvoiceStatusId == 1 || x.InvoiceStatusId == 2))
                .Select(x => new { Date = x.UpdatedAt, x.InvoiceStatusId, Amount = x.AmountPaid })
                .ToListAsync();

            var all = incoming.Concat(outgoing);

            foreach (var item in all)
            {
                if (!item.Date.HasValue) continue;
                int idx = GetBucketIndex(item.Date.Value);
                if (idx < 0) continue;

                if (item.InvoiceStatusId == 1) pendingArr[idx] += Convert.ToDouble(item.Amount);
                else if (item.InvoiceStatusId == 2) paidArr[idx] += Convert.ToDouble(item.Amount);
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Credits)
        {
            var pending = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && x.InvoiceStatusId == 1)
                .Select(x => new { Date = x.UpdatedAt, x.AmountPaid, x.RemainingAmount })
                .ToListAsync();

            var paid = await _context.CreditPayments
                .Where(x => x.UpdatedAt >= request.StartDate && x.UpdatedAt <= request.EndDate && x.InvoiceStatusId == 2)
                .Select(x => new { Date = x.UpdatedAt, x.AmountPaid })
                .ToListAsync();

            foreach (var item in pending)
            {
                if (!item.Date.HasValue) continue;
                int idx = GetBucketIndex(item.Date.Value);
                if (idx < 0) continue;
                pendingArr[idx] += Convert.ToDouble((item.AmountPaid - item.RemainingAmount));
            }

            foreach (var item in paid)
            {
                if (!item.Date.HasValue) continue;
                int idx = GetBucketIndex(item.Date.Value);
                if (idx < 0) continue;
                paidArr[idx] += Convert.ToDouble(item.AmountPaid);
            }
        }
        else if (request.DashboardTypeId == (int)DashboardTypes.Expenses)
        {
            var pending = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate && x.UpdatedOn <= request.EndDate && x.ExpenseStatusId == 1)
                .Select(x => new { Date = x.UpdatedOn, x.RemainingAmount })
                .ToListAsync();

            var paid = await _context.Expenses
                .Where(x => x.UpdatedOn >= request.StartDate && x.UpdatedOn <= request.EndDate && x.ExpenseStatusId == 2)
                .Select(x => new { Date = x.UpdatedOn, x.AmountPaid })
                .ToListAsync();

            foreach (var item in pending)
            {
                int idx = GetBucketIndex(item.Date);
                if (idx < 0) continue;
                pendingArr[idx] += Convert.ToDouble(item.RemainingAmount ?? 0);
            }

            foreach (var item in paid)
            {
                int idx = GetBucketIndex(item.Date);
                if (idx < 0) continue;
                paidArr[idx] += Convert.ToDouble(item.AmountPaid ?? 0);
            }
        }
        else
        {
            flag = false;
            dashboard.PaidAmounts = new List<double>();
            dashboard.PendingAmounts = new List<double>();
            return dashboard;
        }

        if (flag)
        {
            dashboard.PieChartData = await GetPieChartData(request);
        }
        dashboard.Labels = labels;
        dashboard.PaidAmounts = paidArr;
        dashboard.PendingAmounts = pendingArr;

        return dashboard;
    }

    // Helper — builds buckets based on rules you requested.
    // Returns a list of (Start, End) where both Start and End are DateTime.Date (no time part).
    private List<(DateTime Start, DateTime End)> BuildBuckets(DateTime startDate, DateTime endDate)
    {
        var buckets = new List<(DateTime Start, DateTime End)>();

        // Normalize
        startDate = startDate.Date;
        endDate = endDate.Date;

        int totalDays = (endDate - startDate).Days + 1;

        // 1-day case (today / yesterday / same day)
        if (totalDays <= 1)
        {
            buckets.Add((startDate, endDate));
            return buckets;
        }

        // If <= 31 days => daily buckets
        if (totalDays <= 31)
        {
            for (int i = 0; i < totalDays; i++)
            {
                var d = startDate.AddDays(i);
                buckets.Add((d, d)); // single day bucket
            }
            return buckets;
        }

        // Otherwise => monthly buckets, respecting month boundaries and partial months
        DateTime cursor = new DateTime(startDate.Year, startDate.Month, 1);

        while (cursor <= endDate)
        {
            var monthStart = cursor;
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            // clamp to requested range
            var bucketStart = monthStart < startDate ? startDate : monthStart;
            var bucketEnd = monthEnd > endDate ? endDate : monthEnd;

            buckets.Add((bucketStart, bucketEnd));

            cursor = cursor.AddMonths(1);
        }

        return buckets;
    }

    private List<DateTime> BuildSingleBuckets(DateTime startDate, DateTime endDate)
    {
        var buckets = new List<DateTime>();

        int dayDifference = (endDate.Date - startDate.Date).Days;

        bool isDaily = dayDifference <= 31;

        if (isDaily)
        {
            // DAILY BUCKETS
            for (var dt = startDate.Date; dt <= endDate.Date; dt = dt.AddDays(1))
            {
                buckets.Add(dt);
            }
        }
        else
        {
            // MONTHLY BUCKETS (start of each month)
            DateTime monthPointer = new DateTime(startDate.Year, startDate.Month, 1);

            while (monthPointer <= endDate)
            {
                buckets.Add(monthPointer);
                monthPointer = monthPointer.AddMonths(1);
            }
        }

        return buckets;
    }

    private string[] BuildLabels(List<DateTime> buckets, DateTime startDate, DateTime endDate)
    {
        var labels = new string[buckets.Count];

        int dayDifference = (endDate.Date - startDate.Date).Days;
        bool isDaily = dayDifference <= 31;

        for (int i = 0; i < buckets.Count; i++)
        {
            if (isDaily)
            {
                // Example: "Sep 22, 2025"
                labels[i] = buckets[i].ToString("MMM dd, yyyy");
            }
            else
            {
                // Example: "Sep", "Oct"
                labels[i] = buckets[i].ToString("MMM");
            }
        }

        return labels;
    }

    // ========================================================================
    // ========== HELPER: DAY/MONTH INDEX CALCULATOR ==========================
    // ========================================================================
    private int GetRangeIndex(DateTime startDate, DateTime dataDate, int size)
    {
        int totalDays = (size <= 31) ? (dataDate.Date - startDate.Date).Days : 0;

        if (size <= 31)
            return totalDays;

        // Month index
        return ((dataDate.Year - startDate.Year) * 12) + (dataDate.Month - startDate.Month);
    }

    private enum IntervalMode
    {
        Days,
        Months
    }

    private (IntervalMode Mode, int Size, List<(DateTime Start, DateTime End)> Buckets)
        ResolveDateRange(DateTime start, DateTime end)
    {
        // Normalize
        start = start.Date;
        end = end.Date;

        int totalDays = (end - start).Days + 1;

        // Case 1: Today / Yesterday / Same-day
        if (totalDays <= 1)
        {
            return (IntervalMode.Days, 1,
                new List<(DateTime, DateTime)>
                {
                (start, end)
                });
        }

        // Case 2: Daily buckets (<= 31 days)
        if (totalDays <= 31)
        {
            var list = new List<(DateTime, DateTime)>();
            for (int i = 0; i < totalDays; i++)
            {
                var day = start.AddDays(i);
                list.Add((day, day));
            }

            return (IntervalMode.Days, totalDays, list);
        }

        // Case 3: Month buckets (> 31 days)
        var buckets = new List<(DateTime, DateTime)>();
        DateTime cursor = new DateTime(start.Year, start.Month, 1);

        while (cursor <= end)
        {
            var monthStart = cursor;
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            if (monthStart < start) monthStart = start;
            if (monthEnd > end) monthEnd = end;

            buckets.Add((monthStart, monthEnd));
            cursor = cursor.AddMonths(1);
        }

        return (IntervalMode.Months, buckets.Count, buckets);
    }
}
