using System.ComponentModel.DataAnnotations;
using Ts.Client.ViewModels;
using Ts.Client.ViewModels.DeliveryPolicyVms;
using Ts.Client.ViewModels.OrderStatusVms;
using Ts.ShopIn.Client.ViewModels.OrderDetailStatusHistoryVms;
using Ts.ShopIn.Client.ViewModels.ProductDetailVms;

namespace Ts.ShopIn.Client.ViewModels.OrderDetailVms
{
    public class OrderDetailVm : BaseVm
    {
        public int Id { get; set; }
        public int OrderId { get; set; }

        [Display(Name = "Order Status")]
        public int OrderStatusId { get; set; }
        public int? ProductDetailId { get; set; }
        public string Title { get; set; }

        [Display(Name = "Item Qty")]
        public int ItemCount { get; set; }

        public int CurrencyTypeId { get; set; }

        [Display(Name = "Item Price")]
        public decimal ItemPrice { get; set; }

        [Display(Name = "Total Price")]
        public decimal TotalPrice { get; set; }

        public int ShopCategoryId { get; set; }
        public int ExchangePolicyId { get; set; }

        [Display(Name = "Delivery Policy")]
        public int DeliveryPolicyId { get; set; }

        public int ReturnPolicyId { get; set; }

        public OrderStatusVm OrderStatus { get; set; }
        public CurrencyTypeVm CurrencyType { get; set; }
        public DeliveryPolicyVm DeliveryPolicy { get; set; }
        public GetProductDetailForListViewVm ProductDetailForView { get; set; }

        [Display(Name = "Status History")]
        public OrderDetailStatusHistoryVm OrderDetailStatusHistory { get; set; }

        [Display(Name = "Is Downloadable")]
        public bool IsDownloadable { get; set; }

        [Display(Name = "Download Remaining Days")]
        public int IsDownloadableRemainingDays { get; set; }
    }
}
