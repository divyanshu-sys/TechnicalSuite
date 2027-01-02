using Ts.Common.HelperExtensions;
using Ts.Dto.ShopCategoryDtos;
namespace Ts.ShopIn.Client.ViewModels.ProductDetailVms
{
    public class GetProductDetailForListViewVm : CurrencyBaseVm
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int ShopCategoryId { get; set; }
        public ShopCategoryDto ShopCategory { get; set; }
        public string ProductDetailLink { get; set; }
        public string ProductDetailUrl { get; set; }
        public string MainImageUrl { get; set; }
        public decimal Mrp { get; set; }
        public decimal Price { get; set; }
        public DateTime? PublishedOn { get; set; }
        public string PublishedOnIst => PublishedOn?.ToDateTimeIstString();
    }
}
