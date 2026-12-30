using ShairiStore.Models;

namespace ShairiStore.Repositories;

public interface IPaymentRepository
{
    Task<PagedResult<CombinedOrderPayment>> ListAllPaymentsAsync(int pageNumber, int pageSize);
    Task<List<OrderPayment>> ListPaymentsAsync();

}
