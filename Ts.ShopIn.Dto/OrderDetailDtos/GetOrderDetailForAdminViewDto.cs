using Ts.Dto.CurrencyTypeDtos;
using Ts.Dto.OrderStatusDtos;
using Ts.ShopIn.Dto.OrderDetailStatusHistoryDtos;

namespace Ts.ShopIn.Dto.OrderDetailDtos
{
    public class GetOrderDetailForAdminViewDto : OrderDetailDto
    {
        public OrderStatusDto OrderStatus { get; set; }
        public CurrencyTypeDto CurrencyType { get; set; }
        public OrderDetailStatusHistoryDto OrderDetailStatusHistory { get; set; }
        public bool IsDownloadable { get; set; }
        public int IsDownloadableRemainingDays { get; set; }
    }
}
