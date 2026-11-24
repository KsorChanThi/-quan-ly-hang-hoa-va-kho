using System.Linq.Expressions;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class NhaCungCapService(WarehouseDb db) : DanhBaService<NhaCungCap>(db), INhaCungCapService
{
    private static readonly Expression<Func<NhaCungCap, PhanHoiDanhBa>> _chieu = muc => new()
    {
        Id = muc.Id,
        Ma = muc.MaNhaCungCap,
        Ten = muc.TenNhaCungCap,
        TrangThai = muc.TrangThai,
        NgayTao = muc.NgayTao,
        NgayCapNhat = muc.NgayCapNhat,
        MaSoThue = muc.MaSoThue,
        SoDienThoai = muc.SoDienThoai,
        Email = muc.Email,
        DiaChi = muc.DiaChi,
        NguoiLienHe = muc.NguoiLienHe,
    };
    private static readonly Func<NhaCungCap, PhanHoiDanhBa> _anhXa = _chieu.Compile();

    protected override int DoDaiMa => 50;
    protected override IQueryable<PhanHoiDanhBa> TruyVan() => TapDuLieu.AsNoTracking().Select(_chieu);
    protected override PhanHoiDanhBa AnhXa(NhaCungCap muc) => _anhXa(muc);
    protected override NhaCungCap Tao(string ma) => new() { MaNhaCungCap = ma };
    protected override void GanNgayCapNhat(NhaCungCap muc, DateTime ngay) => muc.NgayCapNhat = ngay;

    protected override bool GanThongTin(NhaCungCap muc, YeuCauCapNhatDanhBa yeuCau)
    {
        var ten = ChuanHoa(yeuCau.Ten);
        var maSoThue = ChuanHoa(yeuCau.MaSoThue);
        var soDienThoai = ChuanHoa(yeuCau.SoDienThoai);
        var email = ChuanHoa(yeuCau.Email);
        var diaChi = ChuanHoa(yeuCau.DiaChi);
        var nguoiLienHe = ChuanHoa(yeuCau.NguoiLienHe);
        if (ten is null || ten.Length > 150 || maSoThue?.Length > 20 || soDienThoai?.Length > 20 || email?.Length > 100 || diaChi?.Length > 250 || nguoiLienHe?.Length > 100
            || (email is not null && !new EmailAddressAttribute().IsValid(email))
            || (soDienThoai is not null && !new PhoneAttribute().IsValid(soDienThoai)))
            return false;

        muc.TenNhaCungCap = ten;
        muc.MaSoThue = maSoThue;
        muc.SoDienThoai = soDienThoai;
        muc.Email = email;
        muc.DiaChi = diaChi;
        muc.NguoiLienHe = nguoiLienHe;
        return true;
    }

    protected override IQueryable<PhanHoiDanhBa> TimKiem(IQueryable<PhanHoiDanhBa> truyVan, string tuKhoa) =>
        truyVan.Where(muc => muc.Ma.Contains(tuKhoa) || muc.Ten.Contains(tuKhoa)
            || (muc.Email != null && muc.Email.Contains(tuKhoa))
            || (muc.SoDienThoai != null && muc.SoDienThoai.Contains(tuKhoa))
            || (muc.NguoiLienHe != null && muc.NguoiLienHe.Contains(tuKhoa))
            || (muc.MaSoThue != null && muc.MaSoThue.Contains(tuKhoa)));

    protected override IQueryable<NhaCungCap> LocCoTheNgung(IQueryable<NhaCungCap> truyVan) =>
        truyVan.Where(muc => !Db.PhieuNhaps.Any(phieu => phieu.NhaCungCapId == muc.Id && phieu.TrangThai == TrangThaiPhieuNhap.ChoDuyet));

    protected override Task<int> GhiTrangThaiAsync(IQueryable<NhaCungCap> truyVan, bool trangThai, DateTime ngay) =>
        truyVan.ExecuteUpdateAsync(capNhat => capNhat
            .SetProperty(muc => muc.TrangThai, trangThai).SetProperty(muc => muc.NgayCapNhat, ngay));
}
