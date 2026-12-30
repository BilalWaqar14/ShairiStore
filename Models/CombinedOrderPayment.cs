namespace ShairiStore.Models;

public class CombinedOrderPayment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public CombinedPaymentOrder? Order { get; set; }
    public double AmountPaid { get; set; }
    public double RemainingAmount { get; set; }
    public int PaymentMethodId { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string PaymentScreenshot { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public string PaidBy { get; set; } = string.Empty;
    public int InvoiceStatusId { get; set; }
    public InvoiceStatus? InvoiceStatus { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public ApplicationUser? User { get; set; }
    public string PaymentSource { get; set; } = string.Empty;
}

public class CombinedPaymentOrder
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
