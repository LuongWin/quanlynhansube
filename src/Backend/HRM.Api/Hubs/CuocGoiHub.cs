
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Api.Hubs
{
    public class ThanhVienPhong
    {
        public string ConnectionId { get; set; } = string.Empty;
        public string TaiKhoanId { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public bool IsMicOn { get; set; } = true;
        public bool IsCamOn { get; set; } = true;
    }

    public class CuocGoiHub : Hub
    {
        // Lưu trữ danh sách thành viên trong từng MaPhong (Thread-safe)
        private static readonly ConcurrentDictionary<string, Dictionary<string, ThanhVienPhong>> _danhSachPhong = new();
        private static readonly ConcurrentDictionary<string, string> _connectionPhongMap = new();
        private readonly IServiceScopeFactory _scopeFactory;

        public CuocGoiHub(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public static bool CoThanhVienTrongPhong(string maPhong)
        {
            if (string.IsNullOrWhiteSpace(maPhong)) return false;
            if (_danhSachPhong.TryGetValue(maPhong.ToUpper(), out var dict))
            {
                lock (dict)
                {
                    return dict.Count > 0;
                }
            }
            return false;
        }

        public async Task<List<ThanhVienPhong>> ThamGiaPhongAsync(string maPhong, string taiKhoanId, string hoTen)
        {
            if (string.IsNullOrWhiteSpace(maPhong) || maPhong.Length != 6)
            {
                throw new HubException("Mã phòng không hợp lệ.");
            }

            var connectionId = Context.ConnectionId;
            maPhong = maPhong.ToUpper();
            var existingMembers = new List<ThanhVienPhong>();

            var newMember = new ThanhVienPhong
            {
                ConnectionId = connectionId,
                TaiKhoanId = taiKhoanId,
                HoTen = hoTen,
                IsMicOn = true,
                IsCamOn = true
            };

            _danhSachPhong.AddOrUpdate(maPhong,
                new Dictionary<string, ThanhVienPhong> { { connectionId, newMember } },
                (key, existingDict) =>
                {
                    lock (existingDict)
                    {
                        if (existingDict.Count >= 5)
                        {
                            throw new HubException("Phòng đã đạt giới hạn 5 người (Mesh Network Limit).");
                        }
                        existingMembers = existingDict.Values.ToList();
                        existingDict[connectionId] = newMember;
                    }
                    return existingDict;
                });

            _connectionPhongMap[connectionId] = maPhong;

            await Groups.AddToGroupAsync(connectionId, maPhong);

            // Ghi nhận thời gian bắt đầu cuộc gọi nếu là người đầu tiên
            if (existingMembers.Count == 0)
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                
                var cuocGoi = await dbContext.CuocGoi.FirstOrDefaultAsync(c => c.MaPhong == maPhong);
                if (cuocGoi != null && cuocGoi.ThoiGianBatDau == null)
                {
                    cuocGoi.ThoiGianBatDau = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();
                }
            }

            // Thông báo cho những người còn lại trong phòng rằng có người mới tham gia
            await Clients.OthersInGroup(maPhong).SendAsync("UserJoined", newMember);
            
            return existingMembers;
        }

        public async Task RoiPhongAsync(string maPhong)
        {
            var connectionId = Context.ConnectionId;
            maPhong = maPhong.ToUpper();

            await XulyRoiPhongAsync(connectionId, maPhong);
        }

        public async Task DongPhongHopAsync(string maPhong)
        {
            if (string.IsNullOrWhiteSpace(maPhong)) return;
            maPhong = maPhong.ToUpper();

            // Báo cho tất cả người trong phòng biết là phòng đã bị đóng bởi chủ phòng
            await Clients.Group(maPhong).SendAsync("PhongDaDong", "Phòng họp đã được kết thúc bởi chủ phòng.");

            // Dọn dẹp danh sách phòng trong bộ nhớ
            if (_danhSachPhong.TryRemove(maPhong, out var dict))
            {
                lock (dict)
                {
                    foreach (var connId in dict.Keys)
                    {
                        _connectionPhongMap.TryRemove(connId, out _);
                    }
                    dict.Clear();
                }
            }

            // Cập nhật Database trạng thái ĐÃ KẾT THÚC
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cuocGoi = await dbContext.CuocGoi.FirstOrDefaultAsync(c => c.MaPhong == maPhong);
            if (cuocGoi != null)
            {
                cuocGoi.TrangThai = "DA_KET_THUC";
                cuocGoi.ThoiGianKetThuc = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
        }

        public async Task CapNhatTrangThaiThietBiAsync(bool isMicOn, bool isCamOn)
        {
            var connectionId = Context.ConnectionId;
            if (_connectionPhongMap.TryGetValue(connectionId, out var maPhong))
            {
                if (_danhSachPhong.TryGetValue(maPhong, out var existingDict))
                {
                    lock (existingDict)
                    {
                        if (existingDict.TryGetValue(connectionId, out var member))
                        {
                            member.IsMicOn = isMicOn;
                            member.IsCamOn = isCamOn;
                        }
                    }
                }
                await Clients.OthersInGroup(maPhong).SendAsync("DeviceStateChanged", connectionId, isMicOn, isCamOn);
            }
        }

        public async Task GuiOfferAsync(string targetConnectionId, string offer)
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveOffer", Context.ConnectionId, offer);
        }

        public async Task GuiAnswerAsync(string targetConnectionId, string answer)
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveAnswer", Context.ConnectionId, answer);
        }

        public async Task GuiIceCandidateAsync(string targetConnectionId, string candidate)
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveIceCandidate", Context.ConnectionId, candidate);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var connectionId = Context.ConnectionId;

            if (_connectionPhongMap.TryGetValue(connectionId, out var maPhong))
            {
                await XulyRoiPhongAsync(connectionId, maPhong);
            }

            await base.OnDisconnectedAsync(exception);
        }

        private async Task XulyRoiPhongAsync(string connectionId, string maPhong)
        {
            bool isRoomEmpty = false;

            if (_connectionPhongMap.TryRemove(connectionId, out _))
            {
                if (_danhSachPhong.TryGetValue(maPhong, out var existingDict))
                {
                    lock (existingDict)
                    {
                        existingDict.Remove(connectionId);
                        if (existingDict.Count == 0)
                        {
                            isRoomEmpty = true;
                            _danhSachPhong.TryRemove(maPhong, out _);
                        }
                    }
                }

                await Groups.RemoveFromGroupAsync(connectionId, maPhong);
                await Clients.Group(maPhong).SendAsync("UserLeft", connectionId);

                // Khi tất cả thành viên đã rời phòng (phòng trống 0 người)
                if (isRoomEmpty)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    
                    var cuocGoi = await dbContext.CuocGoi.FirstOrDefaultAsync(c => c.MaPhong == maPhong);
                    if (cuocGoi != null && cuocGoi.TrangThai != "DA_KET_THUC")
                    {
                        cuocGoi.TrangThai = "DA_KET_THUC";
                        cuocGoi.ThoiGianKetThuc = DateTime.UtcNow;
                        await dbContext.SaveChangesAsync();
                    }

                    // Thông báo tới toàn bộ hệ thống rằng phòng họp này đã kết thúc
                    await Clients.All.SendAsync("PhongDaDong", maPhong);
                }
            }
        }
    }

    public class CallHub : CuocGoiHub
    {
        public CallHub(IServiceScopeFactory scopeFactory) : base(scopeFactory) { }
    }
}

