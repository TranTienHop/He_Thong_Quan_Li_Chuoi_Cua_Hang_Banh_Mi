using System;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi
{
    /// <summary>
    /// Gốc lắp ráp (composition root): nơi DUY NHẤT chọn lớp cài đặt cho từng interface rồi truyền xuống form
    /// qua constructor (DI). Form chỉ biết interface (IoC); đổi cách lưu đơn = đổi một dòng ở đây.
    /// </summary>
    internal sealed class ApplicationServices
    {
        private ApplicationServices(IAuthService authService, IOrderService orderService)
        {
            AuthService = authService ?? throw new ArgumentNullException(nameof(authService));
            OrderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
        }

        public IAuthService AuthService { get; }
        public IOrderService OrderService { get; }

        /// <summary>Đăng nhập đi qua ChoCsdlAuthService: đợi cơ sở dữ liệu (chuẩn bị nền) sẵn sàng trước khi kiểm tra tài khoản.</summary>
        public static ApplicationServices CreateDefault() => new(
            new ChoCsdlAuthService(new AuthServiceImpl()),
            new OrderServiceImpl(new OrderRepository()));
    }
}
