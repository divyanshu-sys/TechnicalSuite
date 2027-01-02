namespace Ts.ShopIn.Dto.HomeDtos
{
    public class ChartResponseDto
    {
        public List<string> Labels { get; set; } = [];
        public List<decimal> Datasets { get; set; } = [];
    }
}
