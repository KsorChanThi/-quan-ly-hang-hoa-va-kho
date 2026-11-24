using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Services;

/// <summary>Ghi gói XLSX theo Open XML bằng thư viện chuẩn .NET, dùng dữ liệu đã được Service tổng hợp.</summary>
public sealed class XuatExcelService : IXuatExcelService
{
    private const string SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string DocRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string Types = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly CultureInfo _batBien = CultureInfo.InvariantCulture;

    public (Stream NoiDung, string TenTep) TaoTep(string loai, PhanHoiBaoCao baoCao, CancellationToken huy)
    {
        var tongHop = new BangBaoCao("TongHop", "Tổng hợp", [new("Chỉ số"), new("Giá trị")],
            baoCao.ThongKe.Select(x => new DongBaoCao([x.Ten, x.GiaTri])).ToArray(), baoCao.ThongKe.Count);
        BangBaoCao[] bang = [tongHop, .. baoCao.Bang];
        var tep = new MemoryStream();
        try
        {
            using (var zip = new ZipArchive(tep, ZipArchiveMode.Create, leaveOpen: true))
            {
                GhiXml(zip, "[Content_Types].xml", w =>
                {
                    w.WriteStartElement("Types", Types);
                    PhanTu(w, Types, "Default", ("Extension", "rels"), ("ContentType", "application/vnd.openxmlformats-package.relationships+xml"));
                    PhanTu(w, Types, "Default", ("Extension", "xml"), ("ContentType", "application/xml"));
                    void BoSung(string path, string mime) => PhanTu(w, Types, "Override", ("PartName", path),
                        ("ContentType", $"application/vnd.openxmlformats-officedocument.spreadsheetml.{mime}+xml"));
                    BoSung("/xl/workbook.xml", "sheet.main");
                    BoSung("/xl/styles.xml", "styles");
                    for (int i = 1; i <= bang.Length; i++) BoSung($"/xl/worksheets/sheet{i}.xml", "worksheet");
                    w.WriteEndElement();
                });
                GhiXml(zip, "_rels/.rels", w =>
                {
                    w.WriteStartElement("Relationships", PkgRel);
                    LienKet(w, "rId1", "officeDocument", "xl/workbook.xml");
                    w.WriteEndElement();
                });
                GhiXml(zip, "xl/_rels/workbook.xml.rels", w =>
                {
                    w.WriteStartElement("Relationships", PkgRel);
                    for (int i = 1; i <= bang.Length; i++) LienKet(w, $"rId{i}", "worksheet", $"worksheets/sheet{i}.xml");
                    LienKet(w, $"rId{bang.Length + 1}", "styles", "styles.xml");
                    w.WriteEndElement();
                });
                GhiXml(zip, "xl/workbook.xml", w =>
                {
                    w.WriteStartElement("workbook", SheetNs);
                    w.WriteAttributeString("xmlns", "r", null, DocRel);
                    w.WriteStartElement("bookViews", SheetNs);
                    PhanTu(w, SheetNs, "workbookView");
                    w.WriteEndElement();
                    w.WriteStartElement("sheets", SheetNs);
                    for (int i = 1; i <= bang.Length; i++)
                    {
                        w.WriteStartElement("sheet", SheetNs);
                        w.WriteAttributeString("name", bang[i - 1].Ten);
                        w.WriteAttributeString("sheetId", i.ToString(_batBien));
                        w.WriteAttributeString("r", "id", DocRel, $"rId{i}");
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                    w.WriteEndElement();
                });
                GhiXml(zip, "xl/styles.xml", w =>
                {
                    using var noiDung = new StringReader(KieuO);
                    using var xml = XmlReader.Create(noiDung);
                    w.WriteNode(xml, true);
                });
                for (int i = 0; i < bang.Length; i++)
                {
                    var chiSo = i == 0 ? baoCao.ThongKe : null;
                    GhiXml(zip, $"xl/worksheets/sheet{i + 1}.xml", w => GhiBang(w, baoCao, bang[i], chiSo, huy));
                }
            }
            tep.Position = 0;
            var tienTo = loai switch
            {
                "imports" => "BaoCaoNhapKho", "exports" => "BaoCaoXuatKho",
                "inventory" => "BaoCaoTonKho", _ => "BaoCaoNhapXuatTon"
            };
            var hauTo = baoCao.Ky is { } ky ? $"{ky.TuNgay:yyyyMMdd}_{ky.DenNgay:yyyyMMdd}" : $"{baoCao.ThoiDiem:yyyyMMdd_HHmmss}";
            return (tep, $"{tienTo}_{hauTo}.xlsx");
        }
        catch
        {
            tep.Dispose();
            throw;
        }
    }

    private static void GhiBang(XmlWriter w, PhanHoiBaoCao baoCao, BangBaoCao bang,
        IReadOnlyList<ChiSoBaoCao>? chiSo, CancellationToken huy)
    {
        const int hangTieuDe = 7;
        w.WriteStartElement("worksheet", SheetNs);
        w.WriteStartElement("sheetViews", SheetNs);
        w.WriteStartElement("sheetView", SheetNs);
        w.WriteAttributeString("workbookViewId", "0");
        PhanTu(w, SheetNs, "pane", ("ySplit", "7"), ("topLeftCell", "A8"), ("activePane", "bottomLeft"), ("state", "frozen"));
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("cols", SheetNs);
        for (int i = 0; i < bang.Cot.Count; i++)
        {
            string stt = (i + 1).ToString(_batBien);
            string rong = bang.Cot[i].Kieu == "text" ? "32" : "23";
            PhanTu(w, SheetNs, "col", ("min", stt), ("max", stt), ("width", rong), ("customWidth", "1"));
        }
        w.WriteEndElement();
        w.WriteStartElement("sheetData", SheetNs);
        Dong(1, [baoCao.TieuDe], _ => "header");
        Dong(2, [baoCao.Ky is { } ky ? $"Kỳ báo cáo: {ky.TuNgay:dd/MM/yyyy} – {ky.DenNgay:dd/MM/yyyy}"
            : $"Thời điểm lấy tồn hiện tại: {baoCao.ThoiDiem:dd/MM/yyyy HH:mm:ss}"]);
        Dong(3, ["Múi giờ Việt Nam UTC+7"]);
        Dong(4, ["Tạo báo cáo", baoCao.ThoiDiem.DateTime], i => i == 1 ? "date" : "text");
        Dong(5, [baoCao.BoLoc.Count == 0 ? "Bộ lọc: Tất cả" : $"Bộ lọc: {string.Join(" | ", baoCao.BoLoc)}"]);
        Dong(6, [bang.TieuDe]);
        Dong(hangTieuDe, bang.Cot.Select(c => (object?)c.TieuDe).ToArray(), _ => "header");

        for (int i = 0; i < bang.DuLieu.Count; i++)
        {
            huy.ThrowIfCancellationRequested();
            Dong(hangTieuDe + 1 + i, bang.DuLieu[i].GiaTri,
                cot => chiSo is not null && cot == 1 ? chiSo[i].Kieu : bang.Cot[cot].Kieu);
        }
        if (bang.DuLieu.Count == 0 || (chiSo is not null && baoCao.Bang.All(x => x.DuLieu.Count == 0)))
            Dong(hangTieuDe + bang.DuLieu.Count + 1, ["Không có dữ liệu"]);
        w.WriteEndElement();
        if (chiSo is null && bang.DuLieu.Count > 0)
            PhanTu(w, SheetNs, "autoFilter", ("ref", $"A7:{(char)('A' + bang.Cot.Count - 1)}{hangTieuDe + bang.DuLieu.Count}"));
        w.WriteEndElement();

        void Dong(int hang, IReadOnlyList<object?> giaTri, Func<int, string>? kieu = null)
        {
            w.WriteStartElement("row", SheetNs);
            w.WriteAttributeString("r", hang.ToString(_batBien));
            for (int i = 0; i < giaTri.Count; i++)
                GhiO(w, $"{(char)('A' + i)}{hang}", giaTri[i], kieu?.Invoke(i) ?? "text");
            w.WriteEndElement();
        }
    }

    private static void GhiO(XmlWriter w, string diaChi, object? giaTri, string kieu)
    {
        w.WriteStartElement("c", SheetNs);
        w.WriteAttributeString("r", diaChi);
        if (giaTri is DateTime ngay && ngay.Year >= 1900)
        {
            var gioVn = ngay.Kind == DateTimeKind.Utc ? ngay.Add(ThoiGianBaoCao.MuiGio) : ngay;
            w.WriteAttributeString("s", "1");
            w.WriteElementString("v", SheetNs, gioVn.ToOADate().ToString("R", _batBien));
        }
        else if (giaTri is int or long or decimal)
        {
            w.WriteAttributeString("s", kieu == "money" ? "3" : "2");
            w.WriteElementString("v", SheetNs, Convert.ToString(giaTri, _batBien));
        }
        else
        {
            // inlineStr giữ nguyên mã và buộc Excel đọc mọi nội dung người dùng như văn bản.
            w.WriteAttributeString("t", "inlineStr");
            if (kieu == "header") w.WriteAttributeString("s", "4");
            w.WriteStartElement("is", SheetNs);
            w.WriteStartElement("t", SheetNs);
            w.WriteAttributeString("xml", "space", null, "preserve");
            string chuoi = giaTri is DateTime cu
                ? (cu.Kind == DateTimeKind.Utc ? cu.Add(ThoiGianBaoCao.MuiGio) : cu).ToString("dd/MM/yyyy HH:mm:ss", _batBien)
                : giaTri?.ToString() ?? (kieu is "number" or "money" ? "Không xác định" : "—");
            w.WriteString(ChuanHoaVanBan(chuoi));
            w.WriteEndElement();
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static string ChuanHoaVanBan(string chuoi)
    {
        // Excel có thể giải mã mẫu _xNNNN_ ngay cả trong ô chuỗi. Mã hóa dấu gạch dưới
        // của mẫu có sẵn để mã sản phẩm và mã phiếu vẫn giữ nguyên khi mở workbook.
        chuoi = Regex.Replace(chuoi, "_(?=[xX][0-9a-fA-F]{4}_)", "_x005F_");
        var sach = new StringBuilder(chuoi.Length);
        foreach (var kyTu in chuoi.EnumerateRunes())
            if (kyTu.Value > char.MaxValue || XmlConvert.IsXmlChar((char)kyTu.Value))
                sach.Append(kyTu.ToString());
        return sach.ToString();
    }

    private static void LienKet(XmlWriter w, string id, string loai, string dich) =>
        PhanTu(w, PkgRel, "Relationship", ("Id", id), ("Type", $"{DocRel}/{loai}"), ("Target", dich));

    private static void PhanTu(XmlWriter w, string ns, string ten, params (string Ten, string GiaTri)[] thuocTinh)
    {
        w.WriteStartElement(ten, ns);
        foreach (var (khoa, giaTri) in thuocTinh) w.WriteAttributeString(khoa, giaTri);
        w.WriteEndElement();
    }

    private static void GhiXml(ZipArchive zip, string path, Action<XmlWriter> ghi)
    {
        using var stream = zip.CreateEntry(path).Open();
        using var w = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        w.WriteStartDocument();
        ghi(w);
        w.WriteEndDocument();
    }

    private const string KieuO = """
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="3"><numFmt numFmtId="164" formatCode="dd/mm/yyyy hh:mm:ss"/>
            <numFmt numFmtId="165" formatCode="#,##0"/><numFmt numFmtId="166" formatCode="#,##0.00 &quot;VND&quot;"/></numFmts>
          <fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>
          <fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="5">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="165" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="166" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;
}
