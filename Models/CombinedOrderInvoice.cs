namespace ShairiStore.Models;

public class CombinedOrderInvoice
{
    public int InvoiceId { get; set; }
    public int OrderId { get; set; }
    public CombinedInvoiceOrder? Orders { get; set; }
    public double InvoiceAmount { get; set; }
    public double PendingAmount { get; set; }
    public string PaymentScreenshot { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string InvoiceBy { get; set; } = string.Empty;
    public int InvoiceStatusId { get; set; }
    public InvoiceStatus? InvoiceStatus { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public ApplicationUser? User { get; set; }
    public string InvoiceSource { get; set; } = string.Empty;
}

public class CombinedInvoiceOrder
{
    public int OrderId { get; set; }
    public int OrderTypeId { get; set; }
    public int SellerId { get; set; }
    public int? BrokerId { get; set; }
    public int OrderStatusId { get; set; }
    public int WarehouseId { get; set; }
    public string OrderBy { get; set; } = string.Empty;
    public string OrderName { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public double TotalAmount { get; set; }
    public string? OrderNotes { get; set; }
    public string? OrderScreenShot { get; set; }
}
