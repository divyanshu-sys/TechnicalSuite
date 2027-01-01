namespace Ts.ShopIn.Dto.ProductDetailDtos
{
    public class GetProductDetailForOrderViewDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int ShopCategoryId { get; set; }
        public string ShopCategoryName { get; set; }
        public string ProductDetailLink { get; set; }
        public string MainImageUrl { get; set; }
    }
}
