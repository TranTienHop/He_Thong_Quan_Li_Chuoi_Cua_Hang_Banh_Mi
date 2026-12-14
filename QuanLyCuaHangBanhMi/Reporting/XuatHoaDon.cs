using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Forms;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>
    /// Cách xuất hóa đơn sau khi thanh toán (tương ứng Notifier trong sơ đồ lớp mẫu).
    /// Màn hình bán hàng chỉ biết interface này; thêm cách xuất mới (email, SMS…) không phải sửa POS.
    /// </summary>
    public interface IXuatHoaDon
    {
        string Ten { get; }
        void Xuat(IWin32Window owner, int maHoaDon, ThanhToan thanhToan);
    }

    /// <summary>In hóa đơn giấy khổ 80mm (xem trước rồi in).</summary>
    public sealed class InHoaDonGiay : IXuatHoaDon
    {
        public string Ten => L.T("Hóa đơn giấy");

        public void Xuat(IWin32Window owner, int maHoaDon, ThanhToan thanhToan)
        {
            // Chỉ tiền mặt mới in dòng "Khách đưa / Tiền thối".
            if (thanhToan is TienMat tienMat)
                ReceiptPrinter.ShowPreview(owner, maHoaDon, tienMat.TienKhachDua, tienMat.TienThoi);
            else
                ReceiptPrinter.ShowPreview(owner, maHoaDon);
        }
    }

    /// <summary>
    /// Hóa đơn điện tử dạng file HTML lưu trong Tài liệu\BanhMiNgon\HoaDonDienTu và mở để gửi khách.
    /// Chưa kết nối nhà cung cấp hóa đơn điện tử của cơ quan thuế.
    /// </summary>
    public sealed class HoaDonDienTu : IXuatHoaDon
    {
        private static readonly CultureInfo Vn = new("vi-VN");

        public string Ten => L.T("Hóa đơn điện tử");

        public static string ThuMucLuu => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BanhMiNgon", "HoaDonDienTu");

        public void Xuat(IWin32Window owner, int maHoaDon, ThanhToan thanhToan)
        {
            try
            {
                (DataTable header, DataTable lines, DataTable payments) = ReceiptService.LoadForPrint(maHoaDon);
                if (header.Rows.Count == 0) return;
                DataRow h = header.Rows[0];

                Directory.CreateDirectory(ThuMucLuu);
                string path = Path.Combine(ThuMucLuu, $"{h["MaDonLocal"]}.html");
                File.WriteAllText(path, TaoHtml(h, lines, payments, thanhToan), new UTF8Encoding(true));
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                QuanLyCuaHangBanhMi.UI.ErrorMessages.Show(owner, L.T("Không tạo được hóa đơn điện tử"), ex);
            }
        }

        private static string Tien(object value) => Convert.ToDecimal(value).ToString("N0", Vn) + " đ";
        private static string E(object? value) => WebUtility.HtmlEncode(Convert.ToString(value) ?? "");

        private static string TaoHtml(DataRow h, DataTable lines, DataTable payments, ThanhToan thanhToan)
        {
            var sb = new StringBuilder();
            sb.Append(L.T("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><title>Hóa đơn "))
              .Append(E(h["MaDonLocal"])).Append("</title><style>")
              .Append("body{font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:32px auto;color:#1e293b}")
              .Append("h1{color:#C2187C;font-size:22px;margin:0}table{width:100%;border-collapse:collapse;margin:16px 0}")
              .Append("td,th{padding:6px 4px;border-bottom:1px solid #e5e2e9;text-align:left}td.r,th.r{text-align:right}")
              .Append(".muted{color:#64748b;font-size:13px}.total{font-size:18px;font-weight:600;color:#7A0A4E}")
              .Append("</style></head><body>");

            sb.Append("<h1>").Append(E(h["TenChiNhanh"])).Append("</h1>");
            if (!h.IsNull("DiaChi")) sb.Append("<div class=\"muted\">").Append(E(h["DiaChi"])).Append("</div>");
            sb.Append(L.T("<p><b>HÓA ĐƠN BÁN HÀNG ĐIỆN TỬ</b><br><span class=\"muted\">Số "))
              .Append(E(h["MaDonLocal"])).Append(" · ")
              .Append(Convert.ToDateTime(h["NgayTao"]).ToString("dd/MM/yyyy HH:mm")).Append(L.T(" · Thu ngân "))
              .Append(E(h["ThuNgan"])).Append("</span></p>");
            if (!h.IsNull("TenKhach"))
                sb.Append(L.T("<p>Khách hàng: ")).Append(E(h["TenKhach"])).Append(" — ").Append(E(h["SdtKhach"])).Append("</p>");

            sb.Append(L.T("<table><tr><th>Món</th><th class=\"r\">SL</th><th class=\"r\">Đơn giá</th><th class=\"r\">Thành tiền</th></tr>"));
            foreach (DataRow r in lines.Rows)
            {
                sb.Append("<tr><td>").Append(E(r["TenSanPhamChup"]));
                if (!r.IsNull("GhiChu")) sb.Append("<div class=\"muted\">").Append(E(r["GhiChu"])).Append("</div>");
                sb.Append("</td><td class=\"r\">").Append(Convert.ToDecimal(r["SoLuong"]).ToString("0.##", Vn))
                  .Append("</td><td class=\"r\">").Append(Tien(r["DonGia"]))
                  .Append("</td><td class=\"r\">").Append(Tien(r["ThanhTien"])).Append("</td></tr>");
            }
            sb.Append("</table>");

            sb.Append(L.T("<p>Tiền hàng: ")).Append(Tien(h["TongTienHang"])).Append(L.T("<br>Giảm giá: ")).Append(Tien(h["TienGiam"]))
              .Append(L.T("<br>Phí ship: ")).Append(Tien(h["PhiShip"])).Append("</p>");
            sb.Append(L.T("<p class=\"total\">Tổng thanh toán: ")).Append(Tien(h["TongThanhToan"])).Append("</p>");
            foreach (DataRow p in payments.Rows)
                sb.Append("<div class=\"muted\">").Append(E(ThanhToan.TenHinhThuc(p.Field<string>("HinhThuc") ?? "")))
                  .Append(": ").Append(Tien(p["SoTien"])).Append("</div>");
            if (thanhToan is TienMat tm && tm.TienThoi > 0)
                sb.Append(L.T("<div class=\"muted\">Khách đưa ")).Append(Tien(tm.TienKhachDua))
                  .Append(L.T(" · Tiền thối ")).Append(Tien(tm.TienThoi)).Append("</div>");

            sb.Append(L.T("<p class=\"muted\">Cảm ơn quý khách!</p></body></html>"));
            return sb.ToString();
        }
    }
}
