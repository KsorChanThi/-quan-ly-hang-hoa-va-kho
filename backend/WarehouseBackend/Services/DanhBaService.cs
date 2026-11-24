using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Services;

// Dùng chung phân trang, tra cứu và lưu thay đổi. Mỗi service quyết định quy tắc của model tương ứng.
public abstract class DanhBaService<T>(WarehouseDb db) : IDanhBaService where T : class
{
    protected WarehouseDb Db => db;
    protected DbSet<T> TapDuLieu => db.Set<T>();
    protected abstract IQueryable<PhanHoiDanhBa> TruyVan();
    protected abstract T Tao(string ma);
    protected abstract bool GanThongTin(T muc, YeuCauCapNhatDanhBa yeuCau);
    protected abstract void GanNgayCapNhat(T muc, DateTime ngay);
    protected abstract IQueryable<T> LocCoTheNgung(IQueryable<T> truyVan);
    protected abstract Task<int> GhiTrangThaiAsync(IQueryable<T> truyVan, bool trangThai, DateTime ngay);
    protected abstract PhanHoiDanhBa AnhXa(T muc);
    protected abstract int DoDaiMa { get; }

    public async Task<TrangDanhBa?> LayDanhSachAsync(BoLocDanhBa boLoc)
    {
        if (boLoc.Trang < 1 || boLoc.KichThuoc is < 1 or > 100 || boLoc.TimKiem?.Length > 250
            || (long)(boLoc.Trang - 1) * boLoc.KichThuoc > int.MaxValue)
            return null;

        var truyVan = TruyVan();
        if (boLoc.TrangThai is { } trangThai)
            truyVan = truyVan.Where(muc => muc.TrangThai == trangThai);
        if (boLoc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
            truyVan = TimKiem(truyVan, tuKhoa);

        int tong = await truyVan.CountAsync();
        var duLieu = await truyVan.OrderBy(muc => muc.Id)
            .Skip((boLoc.Trang - 1) * boLoc.KichThuoc).Take(boLoc.KichThuoc).ToListAsync();
        return new(duLieu, tong, boLoc.Trang, boLoc.KichThuoc);
    }

    protected virtual IQueryable<PhanHoiDanhBa> TimKiem(IQueryable<PhanHoiDanhBa> truyVan, string tuKhoa) =>
        truyVan.Where(muc => muc.Ma.Contains(tuKhoa) || muc.Ten.Contains(tuKhoa));

    public Task<PhanHoiDanhBa?> LayTheoIdAsync(int id) => TruyVan().SingleOrDefaultAsync(muc => muc.Id == id);

    public async Task<IReadOnlyList<LuaChonDanhBa>> LayDangHoatDongAsync() =>
        await TruyVan().Where(muc => muc.TrangThai).OrderBy(muc => muc.Ten).ThenBy(muc => muc.Id)
            .Select(muc => new LuaChonDanhBa(muc.Id, muc.Ma, muc.Ten)).ToListAsync();

    public async Task<KetQuaDanhBa> TaoAsync(YeuCauTaoDanhBa yeuCau)
    {
        var ma = ChuanHoa(yeuCau.Ma);
        if (ma is null || ma.Length > DoDaiMa)
            return new(TrangThaiDanhBa.DuLieuSai);

        var muc = Tao(ma);
        if (!GanThongTin(muc, yeuCau.ThongTin()))
            return new(TrangThaiDanhBa.DuLieuSai);
        TapDuLieu.Add(muc);
        return await LuuAsync(muc);
    }

    public async Task<KetQuaDanhBa> CapNhatAsync(int id, YeuCauCapNhatDanhBa yeuCau)
    {
        var muc = await TapDuLieu.FindAsync(id);
        if (muc is null)
            return new(TrangThaiDanhBa.KhongTimThay);
        if (!GanThongTin(muc, yeuCau))
            return new(TrangThaiDanhBa.DuLieuSai);

        GanNgayCapNhat(muc, DateTime.UtcNow);
        return await LuuAsync(muc);
    }

    public async Task<KetQuaDanhBa> ThayDoiTrangThaiAsync(int id, bool trangThai)
    {
        // Gộp điều kiện trạng thái và kiểm tra liên kết vào một câu UPDATE để tránh khoảng trống giữa đọc và ghi.
        var truyVan = TapDuLieu.Where(muc => EF.Property<int>(muc, "Id") == id
            && EF.Property<bool>(muc, "TrangThai") != trangThai);
        if (!trangThai)
            truyVan = LocCoTheNgung(truyVan);

        // Serializable khóa phạm vi của các truy vấn liên kết cho đến khi hoàn tất kiểm tra và ghi.
        await using var giaoDich = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var soDong = await GhiTrangThaiAsync(truyVan, trangThai, DateTime.UtcNow);
        var muc = await LayTheoIdAsync(id);
        await giaoDich.CommitAsync();

        if (muc is null)
            return new(TrangThaiDanhBa.KhongTimThay);
        return soDong > 0 || muc.TrangThai == trangThai
            ? new(TrangThaiDanhBa.ThanhCong, muc)
            : new(TrangThaiDanhBa.DangSuDung);
    }

    private async Task<KetQuaDanhBa> LuuAsync(T muc)
    {
        try
        {
            await db.SaveChangesAsync();
            return new(TrangThaiDanhBa.ThanhCong, AnhXa(muc));
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } loi)
        {
            // Unique index phân xử cả khi hai yêu cầu gửi cùng giá trị tại cùng thời điểm.
            db.Entry(muc).State = EntityState.Detached;
            var trangThai = loi.Message.Contains("_MaSoThue", StringComparison.Ordinal)
                ? TrangThaiDanhBa.TrungMaSoThue
                : loi.Message.Contains("_Ten", StringComparison.Ordinal) ? TrangThaiDanhBa.TrungTen : TrangThaiDanhBa.TrungMa;
            return new(trangThai);
        }
    }

    protected static string? ChuanHoa(string? giaTri) =>
        string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();
}
