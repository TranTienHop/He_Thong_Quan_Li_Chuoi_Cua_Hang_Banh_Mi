namespace QuanLyCuaHangBanhMi.Models
{
    public sealed class ProductSaveModel
    {
        public int ProductId { get; init; }
        public string Code { get; init; } = "";
        public string Name { get; init; } = "";
        public int CategoryId { get; init; }
        public decimal Price { get; init; }
        public string Unit { get; init; } = "";
        public bool IsActive { get; init; }
    }
}
