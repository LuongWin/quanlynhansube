namespace ThongBao.Api.UngDung;
public sealed class LoiTrungDuLieuException(Exception loiGoc) : Exception("Dữ liệu trùng khóa.", loiGoc);
public sealed class LoiXungDotDuLieuException(Exception loiGoc) : Exception("Dữ liệu đã thay đổi.", loiGoc);
