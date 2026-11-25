namespace QuanLyCuaHangBanhMi.Models;

/// <summary>
/// Quy định bán hàng dùng chung toàn chuỗi (một dòng duy nhất, MaCauHinh = 1).
/// Bảng tạo bằng EF Core Code First, migration ThemCauHinhBanHang.
/// </summary>
public partial class CauHinhBanHang
{
    public int MaCauHinh { get; set; }

    /// <summary>Số tiền khách trả (không tính ship) để được 1 điểm.</summary>
    public decimal TienTichMotDiem { get; set; }

    /// <summary>Giá trị 1 điểm khi đổi trừ vào hóa đơn.</summary>
    public decimal TienMotDiemDoi { get; set; }

    /// <summary>Phí ship gợi ý cho đơn giao hàng tại quầy.</summary>
    public decimal PhiShipNoiBoMacDinh { get; set; }
}
