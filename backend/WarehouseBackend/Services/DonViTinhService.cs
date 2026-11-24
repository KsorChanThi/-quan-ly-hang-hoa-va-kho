using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class DonViTinhService(WarehouseDb db) : DanhBaService<DonViTinh>(db), IDonViTinhService
{
    private static readonly Expression<Func<DonViTinh, PhanHoiDanhBa>> _chieu = muc => new()
    {
        Id = muc.Id,
        Ma = muc.MaDonViTinh,
        Ten = muc.TenDonViTinh,
        TrangThai = muc.TrangThai,
        NgayTao = muc.NgayTao,
        NgayCapNhat = muc.NgayCapNhat,
    };
    private static readonly Func<DonViTinh, PhanHoiDanhBa> _anhXa = _chieu.Compile();

    protected override int DoDaiMa => 100;
    protected override IQueryable<PhanHoiDanhBa> TruyVan() => TapDuLieu.AsNoTracking().Select(_chieu);
    protected override PhanHoiDanhBa AnhXa(DonViTinh muc) => _anhXa(muc);
    protected override DonViTinh Tao(string ma) => new() { MaDonViTinh = ma };
    protected override void GanNgayCapNhat(DonViTinh muc, DateTime ngay) => muc.NgayCapNhat = ngay;

    protected override bool GanThongTin(DonViTinh muc, YeuCauCapNhatDanhBa yeuCau)
    {
        var ten = ChuanHoa(yeuCau.Ten);
        if (ten is null || ten.Length > 200)
            return false;

        muc.TenDonViTinh = ten;
        return true;
    }

    protected override IQueryable<DonViTinh> LocCoTheNgung(IQueryable<DonViTinh> truyVan) =>
        truyVan.Where(muc => !Db.SanPhams.Any(sp => sp.IdDonViTinh == muc.Id && sp.TrangThai == TrangThaiSanPham.DangKinhDoanh));

    protected override Task<int> GhiTrangThaiAsync(IQueryable<DonViTinh> truyVan, bool trangThai, DateTime ngay) =>
        truyVan.ExecuteUpdateAsync(capNhat => capNhat
            .SetProperty(muc => muc.TrangThai, trangThai).SetProperty(muc => muc.NgayCapNhat, ngay));
}
