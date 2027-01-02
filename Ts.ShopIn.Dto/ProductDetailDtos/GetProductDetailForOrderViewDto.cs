using Ts.Dto.ShopCategoryDtos;

namespace Ts.ShopIn.Dto.ProductDetailDtos
{
    public class GetProductDetailForOrderViewDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int ShopCategoryId { get; set; }
        public ShopCategoryDto ShopCategory { get; set; }
        public string ProductDetailUrl { get; set; }
    }
}
