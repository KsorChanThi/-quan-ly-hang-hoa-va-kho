using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class DanhMucService(WarehouseDb db) : DanhBaService<DanhMuc>(db), IDanhMucService
{
    private static readonly Expression<Func<DanhMuc, PhanHoiDanhBa>> _chieu = muc => new()
    {
        Id = muc.Id,
        Ma = muc.MaDanhMuc,
        Ten = muc.TenDanhMuc,
        TrangThai = muc.TrangThai,
        NgayTao = muc.NgayTao,
        NgayCapNhat = muc.NgayCapNhat,
        MoTa = muc.MoTa,
    };
    private static readonly Func<DanhMuc, PhanHoiDanhBa> _anhXa = _chieu.Compile();

    protected override int DoDaiMa => 100;
    protected override IQueryable<PhanHoiDanhBa> TruyVan() => TapDuLieu.AsNoTracking().Select(_chieu);
    protected override PhanHoiDanhBa AnhXa(DanhMuc muc) => _anhXa(muc);
    protected override DanhMuc Tao(string ma) => new() { MaDanhMuc = ma };
    protected override void GanNgayCapNhat(DanhMuc muc, DateTime ngay) => muc.NgayCapNhat = ngay;

    protected override bool GanThongTin(DanhMuc muc, YeuCauCapNhatDanhBa yeuCau)
    {
        var ten = ChuanHoa(yeuCau.Ten);
        var moTa = ChuanHoa(yeuCau.MoTa);
        if (ten is null || ten.Length > 200 || moTa?.Length > 1000)
            return false;

        muc.TenDanhMuc = ten;
        muc.MoTa = moTa;
        return true;
    }

    protected override IQueryable<DanhMuc> LocCoTheNgung(IQueryable<DanhMuc> truyVan) =>
        truyVan.Where(muc => !Db.SanPhams.Any(sp => sp.IdDanhMuc == muc.Id && sp.TrangThai == TrangThaiSanPham.DangKinhDoanh));

    protected override Task<int> GhiTrangThaiAsync(IQueryable<DanhMuc> truyVan, bool trangThai, DateTime ngay) =>
        truyVan.ExecuteUpdateAsync(capNhat => capNhat
            .SetProperty(muc => muc.TrangThai, trangThai).SetProperty(muc => muc.NgayCapNhat, ngay));
}
