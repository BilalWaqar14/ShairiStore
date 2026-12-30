namespace ShairiStore.Models;

public class InventoryExportRow
{
    public string CategoryName { get; set; } = string.Empty;
    public string SubCategoryName { get; set; } = string.Empty;
    public double TotalKgs { get; set; }
    public double SoldKgs { get; set; }
    public double AvailableKgs { get; set; }
}
