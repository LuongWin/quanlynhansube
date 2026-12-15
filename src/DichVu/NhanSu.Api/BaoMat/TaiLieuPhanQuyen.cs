using HRM.Api.Controllers;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace HRM.Api.BaoMat;

public sealed class TaiLieuPhanQuyen : IOperationFilter
{
    public void Apply(OpenApiOperation thaoTac, OperationFilterContext nguCanh)
    {
        var lop = nguCanh.MethodInfo.DeclaringType;
        if (lop != typeof(PhanQuyenController) && lop != typeof(PhongBanController)) return;
        var ten = nguCanh.MethodInfo.Name;
        thaoTac.Description = ten switch
        {
            nameof(PhanQuyenController.LayQuyenCuaToiAsync) => "Tài khoản đang hoạt động. Quyền, menu và phạm vi nhân sự lấy từ database.",
            nameof(PhanQuyenController.LayDanhMucAsync) when lop == typeof(PhanQuyenController) =>
                "ADMIN. Danh sách vai trò, chức năng và thao tác được phép cấu hình.",
            nameof(PhanQuyenController.LayQuyenVaiTroAsync) => "ADMIN. Đọc cấu hình vai trò và lưu ETag để gửi khi cập nhật.",
            nameof(PhanQuyenController.CapNhatQuyenAsync) => "ADMIN. Thay thế quyền Phòng ban. Mảng quyen rỗng thu hồi toàn bộ. Các thao tác khác cần Xem.",
            nameof(PhongBanController.LayDanhMucAsync) => "Tài khoản đang hoạt động. Chỉ trả mã, tên và ID phòng ban.",
            nameof(PhongBanController.LayUngVienTruongPhongAsync) => "Xem và PhanCongTruongPhong. Truyền phongBanId khi chỉnh sửa.",
            nameof(PhongBanController.LayDanhSachNhanVien) => "Xem và XemNhanSu trong phạm vi phòng được quản lý.",
            nameof(PhongBanController.TaoMoi) => "Xem và Them. Cần PhanCongTruongPhong nếu chọn trưởng phòng.",
            nameof(PhongBanController.CapNhat) => "Xem và Sua. Bỏ qua truongPhongId để giữ nguyên. Đổi hoặc gửi null để bỏ phân công cần PhanCongTruongPhong.",
            nameof(PhongBanController.Xoa) => "Xem và Xoa. Phòng không còn nhân viên.",
            _ => "Cần quyền Xem phòng ban."
        };
        thaoTac.Responses["401"] = new() { Description = "Chưa xác thực" };
        thaoTac.Responses["403"] = new() { Description = "Không đủ quyền hoặc ngoài phạm vi dữ liệu" };
        if (ten is not (nameof(PhanQuyenController.LayQuyenVaiTroAsync) or nameof(PhanQuyenController.CapNhatQuyenAsync))) return;
        thaoTac.Responses["200"].Headers["ETag"] = new()
        {
            Description = "Phiên bản ma trận đã chuẩn hóa", Schema = new() { Type = "string" }
        };
        thaoTac.Responses["404"] = new() { Description = "Không tìm thấy vai trò" };
        if (ten != nameof(PhanQuyenController.CapNhatQuyenAsync)) return;
        thaoTac.Parameters.Add(new OpenApiParameter
        {
            Name = "If-Match", In = ParameterLocation.Header, Required = true,
            Description = "ETag vừa đọc, bao gồm dấu ngoặc kép", Schema = new() { Type = "string" }
        });
        thaoTac.Responses["400"] = new() { Description = "Ma trận không hợp lệ" };
        thaoTac.Responses["412"] = new() { Description = "Cần đọc lại phiên bản mới" };
        thaoTac.Responses["428"] = new() { Description = "Thiếu If-Match" };
    }
}
