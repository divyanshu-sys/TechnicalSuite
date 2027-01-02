using System.ComponentModel.DataAnnotations;
using Ts.Client.ViewModels;
using Ts.Client.ViewModels.DeliveryPolicyVms;
using Ts.Client.ViewModels.ExchangePolicyVms;
using Ts.Client.ViewModels.OrderStatusVms;
using Ts.Client.ViewModels.ReturnPolicyVms;
using Ts.Client.ViewModels.ShopCategoryVms;
using Ts.ShopIn.Client.ViewModels.OrderDetailStatusHistoryVms;
using Ts.ShopIn.Client.ViewModels.ProductDetailVms;

namespace Ts.ShopIn.Client.ViewModels.OrderDetailVms
{
    public class OrderDetailVm : BaseVm
    {
        public int Id { get; set; }
        public int OrderId { get; set; }

        [Display(Name = "Status")]
        public int OrderStatusId { get; set; }

        public int? ProductDetailId { get; set; }
        public string Title { get; set; }

        [Display(Name = "Qty")]
        public int ItemCount { get; set; }

        public int CurrencyTypeId { get; set; }

        [Display(Name = "Price")]
        public decimal ItemPrice { get; set; }

        [Display(Name = "Total Price")]
        public decimal TotalPrice { get; set; }

        [Display(Name = "Shop Category")]
        public int ShopCategoryId { get; set; }

        [Display(Name = "Exchange Policy")]
        public int ExchangePolicyId { get; set; }

        [Display(Name = "Delivery Policy")]
        public int DeliveryPolicyId { get; set; }

        [Display(Name = "Return Policy")]
        public int ReturnPolicyId { get; set; }

        public OrderStatusVm OrderStatus { get; set; }
        public CurrencyTypeVm CurrencyType { get; set; }
        public DeliveryPolicyVm DeliveryPolicy { get; set; }
        public ShopCategoryVm ShopCategory { get; set; }
        public ExchangePolicyVm ExchangePolicy { get; set; }
        public ReturnPolicyVm ReturnPolicy { get; set; }
        public GetProductDetailForListViewVm ProductDetailForView { get; set; }

        [Display(Name = "Status History")]
        public OrderDetailStatusHistoryVm OrderDetailStatusHistory { get; set; }

        [Display(Name = "Is Downloadable")]
        public bool IsDownloadable { get; set; }

        [Display(Name = "Download Remaining Days")]
        public int IsDownloadableRemainingDays { get; set; }
    }
}
