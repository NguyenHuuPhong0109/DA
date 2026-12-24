using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Models.Entities;

namespace DACN_HTQL.Data;

public static class DbInitializer
{
    /// <summary>
    /// Nạp dữ liệu mẫu ban đầu cho hệ thống.
    /// - Khi reseed = true (--reseed): xóa toàn bộ dữ liệu theo thứ tự ngược khóa ngoại, reset identity về 0 và nạp lại.
    /// - Khi reseed = false (chạy thường): chỉ nạp khi bảng VaiTro rỗng, tránh ghi đè dữ liệu test của người dùng.
    /// </summary>
    public static async Task InitializeAsync(ClinicDbContext db, bool reseed = false)
    {
        if (db.Database.IsRelational())
        {
            try
            {
                await db.Database.MigrateAsync();
            }
            catch
            {
                await db.Database.EnsureCreatedAsync();
            }
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        if (reseed)
        {
            await ClearAllDataAsync(db);
        }
        else
        {
            if (await db.VaiTros.AnyAsync())
            {
                return; // Đã có dữ liệu, không nạp đè
            }
        }

        // ══════════════════════════════════════════════════════════════
        // 1. SEED VAI TRÒ (4 vai trò cốt lõi)
        // ══════════════════════════════════════════════════════════════
        var roles = new[] { "Admin", "LeTan", "BacSi", "BenhNhan" };
        foreach (var r in roles)
        {
            db.VaiTros.Add(new VaiTro { TenVaiTro = r, MoTa = $"Vai trò {r}" });
        }
        await db.SaveChangesAsync();

        var roleAdmin    = await db.VaiTros.FirstAsync(v => v.TenVaiTro == "Admin");
        var roleLeTan    = await db.VaiTros.FirstAsync(v => v.TenVaiTro == "LeTan");
        var roleBacSi    = await db.VaiTros.FirstAsync(v => v.TenVaiTro == "BacSi");
        var roleBenhNhan = await db.VaiTros.FirstAsync(v => v.TenVaiTro == "BenhNhan");

        // ══════════════════════════════════════════════════════════════
        // 2. SEED TÀI KHOẢN DEMO (Mật khẩu chung 123456 băm BCrypt)
        // ══════════════════════════════════════════════════════════════
        var hash123456 = BCrypt.Net.BCrypt.HashPassword("123456");

        var demoAccounts = new (string Username, int RoleId, string Phone)[]
        {
            ("admin",      roleAdmin.MaVaiTro,    "0900000001"),
            ("letan01",    roleLeTan.MaVaiTro,    "0900000002"),
            ("bacsi01",    roleBacSi.MaVaiTro,    "0901234561"),
            ("bacsi02",    roleBacSi.MaVaiTro,    "0901234562"),
            ("bacsi03",    roleBacSi.MaVaiTro,    "0901234563"),
            ("bacsi04",    roleBacSi.MaVaiTro,    "0901234564"),
            ("bacsi05",    roleBacSi.MaVaiTro,    "0901234565"),
            ("bacsi06",    roleBacSi.MaVaiTro,    "0901234566"),
            ("bacsi07",    roleBacSi.MaVaiTro,    "0901234567"),
            ("bacsi08",    roleBacSi.MaVaiTro,    "0901234568"),
            ("bacsi09",    roleBacSi.MaVaiTro,    "0901234569"),
            ("bacsi10",    roleBacSi.MaVaiTro,    "0901234570"),
            ("benhnhan01", roleBenhNhan.MaVaiTro, "0912345671"),
            ("benhnhan02", roleBenhNhan.MaVaiTro, "0912345672"),
            ("benhnhan03", roleBenhNhan.MaVaiTro, "0912345673"),
        };

        foreach (var acc in demoAccounts)
        {
            db.TaiKhoans.Add(new TaiKhoan
            {
                TenTaiKhoan = acc.Username,
                MatKhau     = hash123456,
                SoDienThoai = acc.Phone,
                TrangThai   = "HoatDong",
                MaVaiTro    = acc.RoleId,
            });
        }
        await db.SaveChangesAsync();

        var adminUser    = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
        var leTanUser    = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "letan01");
        var tkBs1        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi01");
        var tkBs2        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi02");
        var tkBs3        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi03");
        var tkBs4        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi04");
        var tkBs5        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi05");
        var tkBs6        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi06");
        var tkBs7        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi07");
        var tkBs8        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi08");
        var tkBs9        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi09");
        var tkBs10       = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "bacsi10");
        var tkBn1        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "benhnhan01");
        var tkBn2        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "benhnhan02");
        var tkBn3        = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "benhnhan03");

        // ══════════════════════════════════════════════════════════════
        // 3. SEED 10 CHUYÊN KHOA
        // ══════════════════════════════════════════════════════════════
        var chuyenKhoas = new (string Ten, string MoTa)[]
        {
            ("Nội tổng quát",      "Khám và điều trị các bệnh lý nội khoa người lớn, tim mạch, tiêu hóa, hô hấp"),
            ("Tai Mũi Họng",       "Khám, nội soi và điều trị các bệnh lý tai mũi họng người lớn và trẻ em"),
            ("Da liễu",            "Điều trị các bệnh ngoài da, dị ứng, viêm da cơ địa và thẩm mỹ y khoa"),
            ("Nhi khoa",           "Khám, tư vấn dinh dưỡng và điều trị bệnh lý chuyên sâu cho trẻ sơ sinh và trẻ nhỏ"),
            ("Tim mạch",           "Khám, chẩn đoán và điều trị chuyên sâu bệnh lý mạch vành, tăng huyết áp, suy tim và loạn nhịp"),
            ("Cơ xương khớp",      "Thăm khám và phục hồi chức năng các bệnh thoái hóa khớp, thoát vị đĩa đệm, loãng xương"),
            ("Tiêu hóa - Gan mật", "Nội soi tiêu hóa, tầm soát và điều trị các bệnh viêm loét dạ dày, trào ngược, viêm gan"),
            ("Sản phụ khoa",       "Khám thai định kỳ, theo dõi sức khỏe mẹ & bé, tầm soát ung thư phụ khoa định kỳ"),
            ("Mắt",                "Đo khúc xạ, khám và điều trị các tật về mắt, viêm kết mạc, đục thủy tinh thể người lớn"),
            ("Răng Hàm Mặt",       "Khám nha khoa tổng quát, điều trị tủy, nhổ răng khôn, phục hình răng sứ và niềng răng"),
        };

        foreach (var ck in chuyenKhoas)
        {
            db.ChuyenKhoas.Add(new ChuyenKhoa
            {
                TenChuyenKhoa = ck.Ten,
                MoTa          = ck.MoTa,
                TrangThai     = "HoatDong"
            });
        }
        await db.SaveChangesAsync();

        var ckNoi     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Nội tổng quát");
        var ckTmh     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Tai Mũi Họng");
        var ckDa      = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Da liễu");
        var ckNhi     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Nhi khoa");
        var ckTim     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Tim mạch");
        var ckKhop    = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Cơ xương khớp");
        var ckTieuHoa = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Tiêu hóa - Gan mật");
        var ckSan     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Sản phụ khoa");
        var ckMat     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Mắt");
        var ckRhm     = await db.ChuyenKhoas.FirstAsync(c => c.TenChuyenKhoa == "Răng Hàm Mặt");

        // ══════════════════════════════════════════════════════════════
        // 4. SEED 10 PHÒNG KHÁM (Phòng 1 đến Phòng 10)
        // ══════════════════════════════════════════════════════════════
        var phongKhams = new (string Ten, string ViTri, int MaCk)[]
        {
            ("Phòng 1",  "Tầng 1 - Khu A", ckNoi.MaChuyenKhoa),
            ("Phòng 2",  "Tầng 1 - Khu A", ckNoi.MaChuyenKhoa),
            ("Phòng 3",  "Tầng 1 - Khu A", ckTmh.MaChuyenKhoa),
            ("Phòng 4",  "Tầng 1 - Khu A", ckTmh.MaChuyenKhoa),
            ("Phòng 5",  "Tầng 1 - Khu A", ckDa.MaChuyenKhoa),
            ("Phòng 6",  "Tầng 1 - Khu A", ckDa.MaChuyenKhoa),
            ("Phòng 7",  "Tầng 2 - Khu B", ckNhi.MaChuyenKhoa),
            ("Phòng 8",  "Tầng 2 - Khu B", ckNhi.MaChuyenKhoa),
            ("Phòng 9",  "Tầng 2 - Khu B", ckTim.MaChuyenKhoa),
            ("Phòng 10", "Tầng 2 - Khu B", ckTim.MaChuyenKhoa),
            ("Phòng 11", "Tầng 2 - Khu B", ckKhop.MaChuyenKhoa),
            ("Phòng 12", "Tầng 2 - Khu B", ckKhop.MaChuyenKhoa),
            ("Phòng 13", "Tầng 2 - Khu B", ckTieuHoa.MaChuyenKhoa),
            ("Phòng 14", "Tầng 2 - Khu B", ckTieuHoa.MaChuyenKhoa),
            ("Phòng 15", "Tầng 3 - Khu C", ckSan.MaChuyenKhoa),
            ("Phòng 16", "Tầng 3 - Khu C", ckSan.MaChuyenKhoa),
            ("Phòng 17", "Tầng 3 - Khu C", ckMat.MaChuyenKhoa),
            ("Phòng 18", "Tầng 3 - Khu C", ckMat.MaChuyenKhoa),
            ("Phòng 19", "Tầng 3 - Khu C", ckRhm.MaChuyenKhoa),
            ("Phòng 20", "Tầng 3 - Khu C", ckRhm.MaChuyenKhoa),
        };

        foreach (var pk in phongKhams)
        {
            db.PhongKhams.Add(new PhongKham
            {
                TenPhong     = pk.Ten,
                ViTri        = pk.ViTri,
                MaChuyenKhoa = pk.MaCk,
                TrangThai    = "HoatDong"
            });
        }
        await db.SaveChangesAsync();

        var pMap = (await db.PhongKhams.ToListAsync()).ToDictionary(p => p.TenPhong);
        var p1  = pMap["Phòng 1"];  var p2  = pMap["Phòng 2"];
        var p3  = pMap["Phòng 3"];  var p4  = pMap["Phòng 4"];
        var p5  = pMap["Phòng 5"];  var p6  = pMap["Phòng 6"];
        var p7  = pMap["Phòng 7"];  var p8  = pMap["Phòng 8"];
        var p9  = pMap["Phòng 9"];  var p10 = pMap["Phòng 10"];
        var p11 = pMap["Phòng 11"]; var p12 = pMap["Phòng 12"];
        var p13 = pMap["Phòng 13"]; var p14 = pMap["Phòng 14"];
        var p15 = pMap["Phòng 15"]; var p16 = pMap["Phòng 16"];
        var p17 = pMap["Phòng 17"]; var p18 = pMap["Phòng 18"];
        var p19 = pMap["Phòng 19"]; var p20 = pMap["Phòng 20"];

        // ══════════════════════════════════════════════════════════════
        // 5. SEED 10 BÁC SĨ HOẠT ĐỘNG
        // ══════════════════════════════════════════════════════════════
        var bacSis = new (string HoTen, string HocVi, string Phone, int MaCk, int MaTk)[]
        {
            ("Nguyễn Minh Khôi",  "BS.CKI",  "0901234561", ckNoi.MaChuyenKhoa,     tkBs1.MaTaiKhoan),
            ("Trần Ngọc Hân",     "ThS.BS",   "0901234562", ckTmh.MaChuyenKhoa,     tkBs2.MaTaiKhoan),
            ("Lê Hoàng Phúc",     "BS.CKI",  "0901234563", ckDa.MaChuyenKhoa,      tkBs3.MaTaiKhoan),
            ("Phạm Thảo Vy",      "ThS.BS",   "0901234564", ckNhi.MaChuyenKhoa,     tkBs4.MaTaiKhoan),
            ("Võ Quốc Bảo",       "BS.CKII", "0901234565", ckTim.MaChuyenKhoa,     tkBs5.MaTaiKhoan),
            ("Đặng Thùy Trang",   "ThS.BS",   "0901234566", ckKhop.MaChuyenKhoa,    tkBs6.MaTaiKhoan),
            ("Hoàng Trung Kiên",  "BS.CKI",  "0901234567", ckTieuHoa.MaChuyenKhoa, tkBs7.MaTaiKhoan),
            ("Bùi Lan Phương",    "BS.CKII", "0901234568", ckSan.MaChuyenKhoa,     tkBs8.MaTaiKhoan),
            ("Đoàn Quang Hải",    "ThS.BS",   "0901234569", ckMat.MaChuyenKhoa,     tkBs9.MaTaiKhoan),
            ("Ngô Thanh Tâm",     "BS.CKI",  "0901234570", ckRhm.MaChuyenKhoa,     tkBs10.MaTaiKhoan),
        };

        foreach (var bs in bacSis)
        {
            db.BacSis.Add(new BacSi
            {
                HoTenBacSi   = bs.HoTen,
                HocVi        = bs.HocVi,
                SoDienThoai  = bs.Phone,
                MaChuyenKhoa = bs.MaCk,
                MaTaiKhoan   = bs.MaTk,
                TrangThai    = "HoatDong"
            });
        }
        await db.SaveChangesAsync();

        var bsKhoi   = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs1.MaTaiKhoan);
        var bsHan    = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs2.MaTaiKhoan);
        var bsPhuc   = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs3.MaTaiKhoan);
        var bsVy     = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs4.MaTaiKhoan);
        var bsBao    = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs5.MaTaiKhoan);
        var bsTrang  = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs6.MaTaiKhoan);
        var bsKien   = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs7.MaTaiKhoan);
        var bsPhuong = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs8.MaTaiKhoan);
        var bsHai    = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs9.MaTaiKhoan);
        var bsTam    = await db.BacSis.FirstAsync(b => b.MaTaiKhoan == tkBs10.MaTaiKhoan);

        var extraDoctorDefs = new (string Username, string HoTen, string HocVi, string Phone, int MaCk, int MaPhong, bool IsRoom2Lead)[]
        {
            ("bacsi11", "Trần Quốc Tuấn",       "TS.BS",   "0935100011", ckNoi.MaChuyenKhoa,     p2.MaPhong,  true),
            ("bacsi12", "Lê Ngọc Minh Châu",    "ThS.BS",  "0935100012", ckNoi.MaChuyenKhoa,     p1.MaPhong,  false),
            ("bacsi13", "Phạm Hoàng Nam",       "BS.CKI",  "0935100013", ckNoi.MaChuyenKhoa,     p2.MaPhong,  false),
            ("bacsi14", "Võ Thị Thu Hà",        "BS",      "0935100014", ckNoi.MaChuyenKhoa,     p1.MaPhong,  false),

            ("bacsi15", "Đặng Minh Quân",       "BS.CKII", "0935100015", ckTmh.MaChuyenKhoa,     p4.MaPhong,  true),
            ("bacsi16", "Huỳnh Ngọc Lan Anh",   "ThS.BS",  "0935100016", ckTmh.MaChuyenKhoa,     p3.MaPhong,  false),
            ("bacsi17", "Đỗ Gia Khánh",         "BS.CKI",  "0935100017", ckTmh.MaChuyenKhoa,     p4.MaPhong,  false),

            ("bacsi18", "Bùi Phương Linh",      "ThS.BS",  "0935100018", ckDa.MaChuyenKhoa,      p6.MaPhong,  true),
            ("bacsi19", "Nguyễn Hữu Thành",     "BS.CKI",  "0935100019", ckDa.MaChuyenKhoa,      p5.MaPhong,  false),

            ("bacsi20", "Trần Thị Thanh Thảo",  "BS.CKII", "0935100020", ckNhi.MaChuyenKhoa,     p8.MaPhong,  true),
            ("bacsi21", "Lý Minh Hiếu",         "ThS.BS",  "0935100021", ckNhi.MaChuyenKhoa,     p7.MaPhong,  false),
            ("bacsi22", "Phan Ngọc Bảo Trâm",   "BS",      "0935100022", ckNhi.MaChuyenKhoa,     p8.MaPhong,  false),

            ("bacsi23", "Vũ Đình Trọng",        "TS.BS",   "0935100023", ckTim.MaChuyenKhoa,     p10.MaPhong, true),
            ("bacsi24", "Ngô Thị Khánh Vy",     "BS.CKI",  "0935100024", ckTim.MaChuyenKhoa,     p9.MaPhong,  false),
            ("bacsi25", "Trịnh Quang Huy",      "ThS.BS",  "0935100025", ckTim.MaChuyenKhoa,     p10.MaPhong, false),

            ("bacsi26", "Dương Tấn Tài",        "BS.CKII", "0935100026", ckKhop.MaChuyenKhoa,    p12.MaPhong, true),
            ("bacsi27", "Hoàng Mai Phương",     "BS.CKI",  "0935100027", ckKhop.MaChuyenKhoa,    p11.MaPhong, false),

            ("bacsi28", "Lâm Đức Anh",          "TS.BS",   "0935100028", ckTieuHoa.MaChuyenKhoa, p14.MaPhong, true),
            ("bacsi29", "Nguyễn Thị Hồng Nhung","ThS.BS",  "0935100029", ckTieuHoa.MaChuyenKhoa, p13.MaPhong, false),
            ("bacsi30", "Phạm Gia Huy",         "BS.CKI",  "0935100030", ckTieuHoa.MaChuyenKhoa, p14.MaPhong, false),

            ("bacsi31", "Võ Ngọc Bích Tuyền",   "BS.CKII", "0935100031", ckSan.MaChuyenKhoa,     p16.MaPhong, true),
            ("bacsi32", "Đặng Thị Cẩm Tú",      "ThS.BS",  "0935100032", ckSan.MaChuyenKhoa,     p15.MaPhong, false),
            ("bacsi33", "Trần Thanh Tùng",      "BS.CKI",  "0935100033", ckSan.MaChuyenKhoa,     p16.MaPhong, false),

            ("bacsi34", "Lê Văn Hoàng",         "ThS.BS",  "0935100034", ckMat.MaChuyenKhoa,     p18.MaPhong, true),
            ("bacsi35", "Huỳnh Thị Kim Ngân",   "BS",      "0935100035", ckMat.MaChuyenKhoa,     p17.MaPhong, false),

            ("bacsi36", "Nguyễn Nhật Minh",     "BS.CKI",  "0935100036", ckRhm.MaChuyenKhoa,     p20.MaPhong, true),
            ("bacsi37", "Bùi Thị Mỹ Duyên",     "ThS.BS",  "0935100037", ckRhm.MaChuyenKhoa,     p19.MaPhong, false),
        };

        var extraAccounts = extraDoctorDefs.Select(d => new TaiKhoan
        {
            TenTaiKhoan = d.Username,
            MatKhau     = hash123456,
            SoDienThoai = d.Phone,
            TrangThai   = "HoatDong",
            MaVaiTro    = roleBacSi.MaVaiTro
        }).ToList();
        db.TaiKhoans.AddRange(extraAccounts);
        await db.SaveChangesAsync();

        var extraDoctors = new List<(BacSi Bs, int MaPhong, bool IsRoom2Lead)>();
        for (int i = 0; i < extraDoctorDefs.Length; i++)
        {
            var d = extraDoctorDefs[i];
            var bsEntity = new BacSi
            {
                HoTenBacSi   = d.HoTen,
                HocVi        = d.HocVi,
                SoDienThoai  = d.Phone,
                MaChuyenKhoa = d.MaCk,
                MaTaiKhoan   = extraAccounts[i].MaTaiKhoan,
                TrangThai    = "HoatDong"
            };
            db.BacSis.Add(bsEntity);
            extraDoctors.Add((bsEntity, d.MaPhong, d.IsRoom2Lead));
        }
        await db.SaveChangesAsync();

        // ══════════════════════════════════════════════════════════════
        // 6. SEED 75 BỆNH NHÂN (Gồm 10 bệnh nhân có SoLanVangHen >= 2)
        // Lưu ý: Tuyệt đối không gán CoCanhBao, để SQL Server tự tính
        // ══════════════════════════════════════════════════════════════
        var dsBenhNhan = new List<BenhNhan>
        {
            // 3 Bệnh nhân gắn tài khoản mẫu
            new BenhNhan { TenBenhNhan = "Lê Tuấn Anh",        SoDienThoai = "0912345671", NamSinh = 1990, GioiTinh = "Nam", Email = "tuananh.le90@gmail.com",    SoLanVangHen = 0 },
            new BenhNhan { TenBenhNhan = "Trần Minh Châu",     SoDienThoai = "0912345672", NamSinh = 1994, GioiTinh = "Nu",  Email = "minhchau.tran94@gmail.com", SoLanVangHen = 1 },
            new BenhNhan { TenBenhNhan = "Phạm Đức Thịnh",     SoDienThoai = "0912345673", NamSinh = 1985, GioiTinh = "Nam", Email = "ducthinh.pham85@gmail.com", SoLanVangHen = 0 },

            // 10 Bệnh nhân có lịch sử vắng hẹn >= 2 lần
            new BenhNhan { TenBenhNhan = "Nguyễn Thành Long",  SoDienThoai = "0988000101", NamSinh = 1988, GioiTinh = "Nam", Email = "thanhlong.nguyen88@gmail.com", SoLanVangHen = 3 },
            new BenhNhan { TenBenhNhan = "Hoàng Thị Thu Hà",   SoDienThoai = "0988000102", NamSinh = 1995, GioiTinh = "Nu",  Email = "thuha.hoang95@gmail.com",      SoLanVangHen = 2 },
            new BenhNhan { TenBenhNhan = "Vũ Quang Minh",      SoDienThoai = "0988000103", NamSinh = 1982, GioiTinh = "Nam", Email = "quangminh.vu82@gmail.com",     SoLanVangHen = 3 },
            new BenhNhan { TenBenhNhan = "Đặng Ngọc Diệp",     SoDienThoai = "0988000104", NamSinh = 1991, GioiTinh = "Nu",  Email = "ngocdiep.dang91@gmail.com",    SoLanVangHen = 2 },
            new BenhNhan { TenBenhNhan = "Bùi Tấn Phát",       SoDienThoai = "0988000105", NamSinh = 1987, GioiTinh = "Nam", Email = "tanphat.bui87@gmail.com",      SoLanVangHen = 3 },
            new BenhNhan { TenBenhNhan = "Đỗ Bảo Trâm",        SoDienThoai = "0988000106", NamSinh = 1999, GioiTinh = "Nu",  Email = "baotram.do99@gmail.com",       SoLanVangHen = 2 },
            new BenhNhan { TenBenhNhan = "Dương Đình Khoa",    SoDienThoai = "0988000107", NamSinh = 1976, GioiTinh = "Nam", Email = "dinhkhoa.duong76@gmail.com",   SoLanVangHen = 3 },
            new BenhNhan { TenBenhNhan = "Mai Phương Thảo",    SoDienThoai = "0988000108", NamSinh = 2002, GioiTinh = "Nu",  Email = "phuongthao.mai02@gmail.com",   SoLanVangHen = 2 },
            new BenhNhan { TenBenhNhan = "Lâm Gia Huy",        SoDienThoai = "0988000109", NamSinh = 1993, GioiTinh = "Nam", Email = "giahuy.lam93@gmail.com",       SoLanVangHen = 2 },
            new BenhNhan { TenBenhNhan = "Hồ Thanh Nhàn",      SoDienThoai = "0988000110", NamSinh = 1984, GioiTinh = "Nu",  Email = "thanhnhan.ho84@gmail.com",     SoLanVangHen = 3 },
        };

        // Sinh 62 bệnh nhân còn lại với tên đầy đủ tự nhiên, không trùng lặp và email cá nhân chuẩn
        var usedNames = new HashSet<string>(dsBenhNhan.Select(b => b.TenBenhNhan), StringComparer.OrdinalIgnoreCase);
        var usedEmails = new HashSet<string>(dsBenhNhan.Select(b => b.Email!), StringComparer.OrdinalIgnoreCase);

        var hoDem = new[] { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô", "Dương", "Lý", "Trịnh", "Đoàn" };
        var tenLotNam = new[] { "Văn", "Đức", "Minh", "Hữu", "Gia", "Quang", "Bảo", "Tuấn", "Công", "Quốc", "Anh", "Thành" };
        var tenLotNu = new[] { "Thị", "Phương", "Thu", "Ngọc", "Thanh", "Kim", "Mỹ", "Bích", "Hồng", "Minh", "Khánh", "Hoài" };
        var tenNam = new[] { "Bình", "Cường", "Dũng", "Hải", "Hiếu", "Hùng", "Huy", "Khánh", "Khoa", "Kiên", "Long", "Nam", "Nghĩa", "Phong", "Phúc", "Quân", "Sơn", "Thắng", "Thịnh", "Tiến", "Tùng", "Vinh", "Việt" };
        var tenNu = new[] { "Anh", "Chi", "Diệp", "Dung", "Giang", "Hà", "Hằng", "Hoa", "Hương", "Lan", "Linh", "Ly", "Mai", "Nga", "Ngân", "Nhi", "Nhung", "Oanh", "Quyên", "Quỳnh", "Trang", "Uyên", "Vân", "Yến" };

        int cursor = 0;
        for (int i = 1; i <= 62; i++)
        {
            bool isNam = (i % 2 == 1);
            var lots = isNam ? tenLotNam : tenLotNu;
            var names = isNam ? tenNam : tenNu;

            string ho, lot, t, hoTen;
            do
            {
                cursor++;
                ho  = hoDem[(cursor * 5 + i) % hoDem.Length];
                lot = lots[(cursor * 3 + i / 2) % lots.Length];
                t   = names[(cursor * 7 + i) % names.Length];
                hoTen = $"{ho} {lot} {t}";
            }
            while (ho == t || lot == t || !usedNames.Add(hoTen));

            string phone = $"0977{i:D6}";
            int namSinh = 1965 + ((i * 7) % 55); // 1965 - 2019

            string baseLocal = $"{BoDauTiengViet(lot)}{BoDauTiengViet(t)}.{BoDauTiengViet(ho)}".ToLowerInvariant();
            string email = $"{baseLocal}{namSinh}@gmail.com";
            int suffix = 1;
            while (!usedEmails.Add(email))
            {
                email = $"{baseLocal}{namSinh}_{suffix++}@gmail.com";
            }

            int vang = (i % 9 == 0) ? 1 : 0; // Một số bệnh nhân từng trễ 1 lần nhẹ

            dsBenhNhan.Add(new BenhNhan
            {
                TenBenhNhan  = hoTen,
                SoDienThoai  = phone,
                NamSinh      = namSinh,
                GioiTinh     = isNam ? "Nam" : "Nu",
                Email        = email,
                SoLanVangHen = vang
            });
        }

        db.BenhNhans.AddRange(dsBenhNhan);
        await db.SaveChangesAsync();

        var allBn = await db.BenhNhans.ToListAsync();
        var bnMap = allBn.ToDictionary(b => b.SoDienThoai);

        var allPhongMap = (await db.PhongKhams.ToListAsync()).ToDictionary(p => p.MaPhong);
        var doctorConfigs = new List<(BacSi Bs, PhongKham Pk)>
        {
            (bsKhoi,   p1),
            (bsHan,    p3),
            (bsPhuc,   p5),
            (bsVy,     p7),
            (bsBao,    p9),
            (bsTrang,  p11),
            (bsKien,   p13),
            (bsPhuong, p15),
            (bsHai,    p17),
            (bsTam,    p19),
        };
        foreach (var ed in extraDoctors.Where(x => x.IsRoom2Lead))
        {
            doctorConfigs.Add((ed.Bs, allPhongMap[ed.MaPhong]));
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var now   = DateTime.Now;

        // ══════════════════════════════════════════════════════════════
        // 7. SEED LỊCH SỬ 14 NGÀY TRƯỚC (today - 14 đến today - 1)
        // ══════════════════════════════════════════════════════════════
        var caTrucList = new List<CaTruc>();
        var khungGioList = new List<KhungGio>();
        var phieuHenList = new List<PhieuDatHen>();
        var phieuSttList = new List<PhieuSoThuTu>();

        int bookingGlobalSeq = 1000;

        for (int dayOffset = -14; dayOffset <= -1; dayOffset++)
        {
            var targetDate = today.AddDays(dayOffset);
            // Mỗi ngày lịch sử tạo 2 ca cho 2 bác sĩ luân phiên
            int bsIdx1 = Math.Abs(dayOffset) % doctorConfigs.Count;
            int bsIdx2 = (Math.Abs(dayOffset) + 1) % doctorConfigs.Count;
            var activeConfigs = new[] { doctorConfigs[bsIdx1], doctorConfigs[bsIdx2] };

            foreach (var cfg in activeConfigs)
            {
                var ca = new CaTruc
                {
                    MaBacSi              = cfg.Bs.MaBacSi,
                    MaPhong              = cfg.Pk.MaPhong,
                    NgayTruc             = targetDate,
                    CaLamViec            = "Sang",
                    GioBatDauCa          = new TimeOnly(7, 30),
                    GioKetThucCa         = new TimeOnly(11, 30),
                    ThoiLuongMoiKhungGio = 15,
                    TrangThaiCa          = "MoKham"
                };
                caTrucList.Add(ca);
            }
        }
        db.CaTrucs.AddRange(caTrucList);
        await db.SaveChangesAsync();

        // Sinh slot và phiếu hẹn cho các ca lịch sử
        int histBnPointer = 0;
        foreach (var ca in caTrucList)
        {
            var cur = ca.GioBatDauCa;
            int slotIdx = 0;
            while (cur.AddMinutes(ca.ThoiLuongMoiKhungGio) <= ca.GioKetThucCa)
            {
                slotIdx++;
                bool isKhungDem = (slotIdx % 4 == 0);
                var next = cur.AddMinutes(ca.ThoiLuongMoiKhungGio);
                var kg = new KhungGio
                {
                    MaCa         = ca.MaCa,
                    GioBatDau    = cur,
                    GioKetThuc   = next,
                    LoaiKhungGio = isKhungDem ? "KhungDem" : "DatHen",
                    TrangThai    = "ConTrong"
                };
                khungGioList.Add(kg);
                cur = next;
            }
        }
        db.KhungGios.AddRange(khungGioList);
        await db.SaveChangesAsync();

        // Nạp phiếu hẹn lịch sử (~70% DaKham, ~15% VangHen, ~15% DaHuy)
        foreach (var ca in caTrucList)
        {
            var datHenSlots = khungGioList.Where(k => k.MaCa == ca.MaCa && k.LoaiKhungGio == "DatHen").Take(7).ToList();
            foreach (var slot in datHenSlots)
            {
                histBnPointer = (histBnPointer + 1) % allBn.Count;
                var bn = allBn[histBnPointer];
                bookingGlobalSeq++;
                var maDatHen = $"BK{ca.NgayTruc:yyMMdd}-{bookingGlobalSeq:D4}";

                int mod = (bookingGlobalSeq % 10);
                string trangThaiHen;
                if (mod < 7)       trangThaiHen = "DaKham";
                else if (mod < 9)  trangThaiHen = "VangHen";
                else               trangThaiHen = "DaHuy";

                slot.TrangThai = (trangThaiHen == "DaHuy") ? "ConTrong" : "DaDat";

                var phieu = new PhieuDatHen
                {
                    MaDatHen         = maDatHen,
                    KenhDatLich      = (bookingGlobalSeq % 3 == 0) ? "DienThoai" : "Online",
                    LyDoKhamSoBo     = "Khám định kỳ tổng quát / theo dõi điều trị",
                    ThoiGianTaoPhieu = ca.NgayTruc.ToDateTime(new TimeOnly(8, 0)).AddDays(-2),
                    GuiNhacLich      = true,
                    TrangThaiHen     = trangThaiHen,
                    MaBenhNhan       = bn.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slot.MaKhungGio
                };
                phieuHenList.Add(phieu);
            }
        }
        db.PhieuDatHens.AddRange(phieuHenList);
        await db.SaveChangesAsync();

        // Tạo PhieuSoThuTu hoàn tất cho các phiếu DaKham lịch sử (đếm tuần tự 1, 2, 3... chung toàn phòng khám theo ngày)
        var histSeqByDate = new Dictionary<DateOnly, int>();
        foreach (var ph in phieuHenList.Where(p => p.TrangThaiHen == "DaKham"))
        {
            var slot = khungGioList.First(k => k.MaKhungGio == ph.MaKhungGio);
            var ca = caTrucList.First(c => c.MaCa == slot.MaCa);
            var checkIn = ca.NgayTruc.ToDateTime(slot.GioBatDau).AddMinutes(-12);
            var wait = 10 + (ph.MaPhieuHen % 15);
            var goiSo = checkIn.AddMinutes(wait);
            var batDau = goiSo.AddMinutes(2);
            var hoanTat = batDau.AddMinutes(15);

            int nextStt = histSeqByDate.GetValueOrDefault(ca.NgayTruc, 0) + 1;
            histSeqByDate[ca.NgayTruc] = nextStt;

            phieuSttList.Add(new PhieuSoThuTu
            {
                SoThuTu            = nextStt,
                NgayCapSo          = ca.NgayTruc,
                LoaiKhach          = "DatTruoc",
                MucUuTien          = 1,
                GioHen             = slot.GioBatDau,
                ThoiGianCheckIn    = checkIn,
                ThoiGianGoiSo      = goiSo,
                ThoiGianBatDauKham = batDau,
                ThoiGianHoanTat    = hoanTat,
                SoLanGoi           = 1,
                TrangThaiPhieu     = "HoanTat",
                MaPhong            = ca.MaPhong,
                MaBenhNhan         = ph.MaBenhNhan,
                MaPhieuHen         = ph.MaPhieuHen
            });
        }
        db.PhieuSoThuTus.AddRange(phieuSttList);
        await db.SaveChangesAsync();

        var usedHistSlotIds = phieuHenList.Select(p => p.MaKhungGio).ToHashSet();
        var warnHistoryTargets = allBn.Where(b => b.SoLanVangHen >= 2).ToList();
        var warnHistPhieus = new List<PhieuDatHen>();
        var warnHistReasons = new[]
        {
            "Khám đau đầu, chóng mặt kéo dài",
            "Tái khám theo dõi huyết áp",
            "Khám tổng quát và xét nghiệm định kỳ",
            "Đặt nhầm ngày khám, xin hủy lịch",
            "Tái khám kiểm tra chỉ số sinh hóa"
        };

        foreach (var wBn in warnHistoryTargets)
        {
            var statuses = new List<string> { "VangHen", "VangHen" };
            if (wBn.SoLanVangHen >= 3) statuses.Add("VangHen");
            statuses.Add("DaKham");
            statuses.Add("DaHuy");

            var usedDatesForWarn = new HashSet<DateOnly>();
            for (int hIdx = 0; hIdx < statuses.Count; hIdx++)
            {
                var freeHistSlot = khungGioList
                    .FirstOrDefault(k => k.LoaiKhungGio == "DatHen"
                                      && k.TrangThai == "ConTrong"
                                      && !usedHistSlotIds.Contains(k.MaKhungGio)
                                      && !usedDatesForWarn.Contains(caTrucList.First(c => c.MaCa == k.MaCa).NgayTruc));
                if (freeHistSlot == null) break;

                usedHistSlotIds.Add(freeHistSlot.MaKhungGio);

                var ca = caTrucList.First(c => c.MaCa == freeHistSlot.MaCa);
                usedDatesForWarn.Add(ca.NgayTruc);
                var st = statuses[hIdx];
                if (st != "DaHuy") freeHistSlot.TrangThai = "DaDat";

                bookingGlobalSeq++;
                warnHistPhieus.Add(new PhieuDatHen
                {
                    MaDatHen         = $"BK{ca.NgayTruc:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = hIdx % 2 == 0 ? "Online" : "DienThoai",
                    LyDoKhamSoBo     = warnHistReasons[hIdx % warnHistReasons.Length],
                    ThoiGianTaoPhieu = ca.NgayTruc.ToDateTime(new TimeOnly(9, 0)).AddDays(-1),
                    GuiNhacLich      = true,
                    TrangThaiHen     = st,
                    MaBenhNhan       = wBn.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = freeHistSlot.MaKhungGio
                });
            }
        }

        if (warnHistPhieus.Count > 0)
        {
            db.PhieuDatHens.AddRange(warnHistPhieus);
            await db.SaveChangesAsync();

            var warnHistStts = new List<PhieuSoThuTu>();
            foreach (var ph in warnHistPhieus.Where(p => p.TrangThaiHen == "DaKham"))
            {
                var slot = khungGioList.First(k => k.MaKhungGio == ph.MaKhungGio);
                var ca = caTrucList.First(c => c.MaCa == slot.MaCa);
                var checkIn = ca.NgayTruc.ToDateTime(slot.GioBatDau).AddMinutes(-10);
                var goiSo = checkIn.AddMinutes(12);
                var batDau = goiSo.AddMinutes(2);
                var hoanTat = batDau.AddMinutes(15);

                int nextStt = histSeqByDate.GetValueOrDefault(ca.NgayTruc, 0) + 1;
                histSeqByDate[ca.NgayTruc] = nextStt;

                warnHistStts.Add(new PhieuSoThuTu
                {
                    SoThuTu            = nextStt,
                    NgayCapSo          = ca.NgayTruc,
                    LoaiKhach          = "DatTruoc",
                    MucUuTien          = 1,
                    GioHen             = slot.GioBatDau,
                    ThoiGianCheckIn    = checkIn,
                    ThoiGianGoiSo      = goiSo,
                    ThoiGianBatDauKham = batDau,
                    ThoiGianHoanTat    = hoanTat,
                    SoLanGoi           = 1,
                    TrangThaiPhieu     = "HoanTat",
                    MaPhong            = ca.MaPhong,
                    MaBenhNhan         = ph.MaBenhNhan,
                    MaPhieuHen         = ph.MaPhieuHen
                });
            }
            if (warnHistStts.Count > 0)
            {
                db.PhieuSoThuTus.AddRange(warnHistStts);
                await db.SaveChangesAsync();
            }
        }

        // ══════════════════════════════════════════════════════════════
        // 8. SEED CA TRỰC 2 NGÀY (Today và Today + 1)
        // 10 Bác sĩ / 10 Phòng khám, MỖI NGÀY ĐỦ 3 CA (Sáng, Chiều, Tối)
        // ══════════════════════════════════════════════════════════════
        var denseCaTrucs = new List<CaTruc>();
        var denseKhungGios = new List<KhungGio>();

        for (int dayOffset = 0; dayOffset <= 1; dayOffset++)
        {
            var targetDate = today.AddDays(dayOffset);

            foreach (var cfg in doctorConfigs)
            {
                // Ca Sáng: 07:30 - 11:30 (slot 15 phút = 16 slot)
                denseCaTrucs.Add(new CaTruc
                {
                    MaBacSi              = cfg.Bs.MaBacSi,
                    MaPhong              = cfg.Pk.MaPhong,
                    NgayTruc             = targetDate,
                    CaLamViec            = "Sang",
                    GioBatDauCa          = new TimeOnly(7, 30),
                    GioKetThucCa         = new TimeOnly(11, 30),
                    ThoiLuongMoiKhungGio = 15,
                    TrangThaiCa          = "MoKham"
                });

                // Ca Chiều: 13:30 - 17:30 (slot 15 phút = 16 slot)
                denseCaTrucs.Add(new CaTruc
                {
                    MaBacSi              = cfg.Bs.MaBacSi,
                    MaPhong              = cfg.Pk.MaPhong,
                    NgayTruc             = targetDate,
                    CaLamViec            = "Chieu",
                    GioBatDauCa          = new TimeOnly(13, 30),
                    GioKetThucCa         = new TimeOnly(17, 30),
                    ThoiLuongMoiKhungGio = 15,
                    TrangThaiCa          = "MoKham"
                });

                // Ca Tối: 18:00 - 20:00 (slot 20 phút = 6 slot)
                denseCaTrucs.Add(new CaTruc
                {
                    MaBacSi              = cfg.Bs.MaBacSi,
                    MaPhong              = cfg.Pk.MaPhong,
                    NgayTruc             = targetDate,
                    CaLamViec            = "Toi",
                    GioBatDauCa          = new TimeOnly(18, 0),
                    GioKetThucCa         = new TimeOnly(20, 0),
                    ThoiLuongMoiKhungGio = 20,
                    TrangThaiCa          = "MoKham"
                });
            }
        }
        db.CaTrucs.AddRange(denseCaTrucs);
        await db.SaveChangesAsync();

        // Tự động sinh KhungGio cho 48 ca trực dày đặc (3 DatHen : 1 KhungDem)
        foreach (var ca in denseCaTrucs)
        {
            var cur = ca.GioBatDauCa;
            int slotIdx = 0;
            while (cur.AddMinutes(ca.ThoiLuongMoiKhungGio) <= ca.GioKetThucCa)
            {
                slotIdx++;
                bool isKhungDem = (slotIdx % 4 == 0); // Slot 4, 8, 12, 16 là KhungDem
                var next = cur.AddMinutes(ca.ThoiLuongMoiKhungGio);
                denseKhungGios.Add(new KhungGio
                {
                    MaCa         = ca.MaCa,
                    GioBatDau    = cur,
                    GioKetThuc   = next,
                    LoaiKhungGio = isKhungDem ? "KhungDem" : "DatHen",
                    TrangThai    = "ConTrong"
                });
                cur = next;
            }
        }
        db.KhungGios.AddRange(denseKhungGios);
        await db.SaveChangesAsync();

        // ══════════════════════════════════════════════════════════════
        // 9. ĐỔ LỊCH HẸN CHO NGÀY MAI (Today + 1)
        // Lấp đầy ~20% khung DatHen (rải đều theo bước nhảy), chừa ~80% ConTrong
        // Gán 1 lịch hẹn cho mỗi tài khoản demo (benhnhan01, benhnhan02, benhnhan03)
        // ══════════════════════════════════════════════════════════════
        var futurePhieuHenList = new List<PhieuDatHen>();
        var bookedPatientPerDay = new HashSet<(int MaBn, DateOnly Ngay)>();

        // 9.1. Gán lịch hẹn đặc biệt cho tài khoản demo bệnh nhân (mỗi tài khoản 1 phiếu vào Today + 1)
        var bn1 = bnMap["0912345671"];
        var bn2 = bnMap["0912345672"];
        var bn3 = bnMap["0912345673"];

        var futureDates = new[] { today.AddDays(1) };

        // benhnhan01: Today + 1 (Phòng 1, Sáng 08:00)
        var slotBn1D1 = denseKhungGios.First(k => k.CaTruc.NgayTruc == futureDates[0] && k.CaTruc.MaPhong == p1.MaPhong && k.CaTruc.CaLamViec == "Sang" && k.GioBatDau == new TimeOnly(8, 0));
        bookingGlobalSeq++;
        futurePhieuHenList.Add(new PhieuDatHen
        {
            MaDatHen = $"BK{futureDates[0]:yyMMdd}-{bookingGlobalSeq:D4}",
            KenhDatLich = "Online",
            LyDoKhamSoBo = "Tái khám kiểm tra huyết áp định kỳ",
            ThoiGianTaoPhieu = now.AddHours(-5),
            GuiNhacLich = true,
            TrangThaiHen = "DaXacNhan",
            MaBenhNhan = bn1.MaBenhNhan,
            MaNguoiTao = tkBn1.MaTaiKhoan,
            MaKhungGio = slotBn1D1.MaKhungGio
        });
        slotBn1D1.TrangThai = "DaDat";
        bookedPatientPerDay.Add((bn1.MaBenhNhan, futureDates[0]));

        // benhnhan02: Today + 1 (Phòng 5 - Da liễu, Chiều 15:00)
        var slotBn2D1 = denseKhungGios.First(k => k.CaTruc.NgayTruc == futureDates[0] && k.CaTruc.MaPhong == p5.MaPhong && k.CaTruc.CaLamViec == "Chieu" && k.GioBatDau == new TimeOnly(15, 0));
        bookingGlobalSeq++;
        futurePhieuHenList.Add(new PhieuDatHen
        {
            MaDatHen = $"BK{futureDates[0]:yyMMdd}-{bookingGlobalSeq:D4}",
            KenhDatLich = "Online",
            LyDoKhamSoBo = "Kiểm tra viêm da tiếp xúc",
            ThoiGianTaoPhieu = now.AddHours(-4),
            GuiNhacLich = true,
            TrangThaiHen = "DaXacNhan",
            MaBenhNhan = bn2.MaBenhNhan,
            MaNguoiTao = tkBn2.MaTaiKhoan,
            MaKhungGio = slotBn2D1.MaKhungGio
        });
        slotBn2D1.TrangThai = "DaDat";
        bookedPatientPerDay.Add((bn2.MaBenhNhan, futureDates[0]));

        // benhnhan03: Today + 1 (Phòng 1, Tối 18:20)
        var slotBn3D1 = denseKhungGios.First(k => k.CaTruc.NgayTruc == futureDates[0] && k.CaTruc.MaPhong == p1.MaPhong && k.CaTruc.CaLamViec == "Toi" && k.GioBatDau == new TimeOnly(18, 20));
        bookingGlobalSeq++;
        futurePhieuHenList.Add(new PhieuDatHen
        {
            MaDatHen = $"BK{futureDates[0]:yyMMdd}-{bookingGlobalSeq:D4}",
            KenhDatLich = "Online",
            LyDoKhamSoBo = "Khám dạ dày buổi tối",
            ThoiGianTaoPhieu = now.AddHours(-6),
            GuiNhacLich = true,
            TrangThaiHen = "DaXacNhan",
            MaBenhNhan = bn3.MaBenhNhan,
            MaNguoiTao = tkBn3.MaTaiKhoan,
            MaKhungGio = slotBn3D1.MaKhungGio
        });
        slotBn3D1.TrangThai = "DaDat";
        bookedPatientPerDay.Add((bn3.MaBenhNhan, futureDates[0]));

        // 9.2. Đổ lịch hẹn rải đều (~20% slot) cho các slot còn lại của Today + 1
        int futureBnIdx = 3;
        foreach (var futureDate in futureDates)
        {
            var daySlots = denseKhungGios
                .Where(k => k.CaTruc.NgayTruc == futureDate && k.LoaiKhungGio == "DatHen" && k.TrangThai == "ConTrong")
                .ToList();

            // Rải đều theo bước nhảy 5 (~20% tổng số slot), chừa ~80% ConTrong ở cả 3 ca Sáng/Chiều/Tối
            var slotsToBook = new List<KhungGio>();
            for (int i = 0; i < daySlots.Count; i += 5)
            {
                slotsToBook.Add(daySlots[i]);
            }

            foreach (var slot in slotsToBook)
            {
                // Tìm bệnh nhân chưa có lịch trong ngày này
                BenhNhan? chosenBn = null;
                for (int attempt = 0; attempt < allBn.Count; attempt++)
                {
                    var cand = allBn[(futureBnIdx + attempt) % allBn.Count];
                    if (!bookedPatientPerDay.Contains((cand.MaBenhNhan, futureDate)))
                    {
                        chosenBn = cand;
                        futureBnIdx = (futureBnIdx + attempt + 1) % allBn.Count;
                        break;
                    }
                }
                if (chosenBn == null) break;

                bookedPatientPerDay.Add((chosenBn.MaBenhNhan, futureDate));
                bookingGlobalSeq++;

                // Phân bổ trạng thái:
                // Nếu bệnh nhân có SoLanVangHen >= 2 -> ChoXacNhan
                // Nếu bệnh nhân thường: ~90% DaXacNhan, ~10% DaHuy (slot trả về ConTrong)
                string trangThaiHen;
                if (chosenBn.SoLanVangHen >= 2)
                {
                    trangThaiHen = "DaXacNhan";
                    slot.TrangThai = "DaDat";
                }
                else if (bookingGlobalSeq % 10 == 0)
                {
                    trangThaiHen = "DaHuy";
                    slot.TrangThai = "ConTrong";
                }
                else
                {
                    trangThaiHen = "DaXacNhan";
                    slot.TrangThai = "DaDat";
                }

                futurePhieuHenList.Add(new PhieuDatHen
                {
                    MaDatHen         = $"BK{futureDate:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = (bookingGlobalSeq % 4 == 0) ? "DienThoai" : "Online",
                    LyDoKhamSoBo     = "Khám theo lịch hẹn trước tại chuyên khoa",
                    ThoiGianTaoPhieu = now.AddHours(-10),
                    GuiNhacLich      = true,
                    TrangThaiHen     = trangThaiHen,
                    MaBenhNhan       = chosenBn.MaBenhNhan,
                    MaNguoiTao       = (bookingGlobalSeq % 4 == 0) ? leTanUser.MaTaiKhoan : adminUser.MaTaiKhoan,
                    MaKhungGio       = slot.MaKhungGio
                });
            }
        }
        db.PhieuDatHens.AddRange(futurePhieuHenList);
        await db.SaveChangesAsync();

        // ══════════════════════════════════════════════════════════════
        // 10. ĐỔ LỊCH HẸN & HÀNG ĐỢI HÔM NAY (TODAY) — GỌN GÀNG, THOÁNG LỊCH
        // Phòng 1-4 có đủ mọi trạng thái demo; Phòng 5-10 để thoáng (2-3 phiếu)
        // Chừa tối thiểu 75% số khung giờ DatHen ở trạng thái ConTrong
        // ══════════════════════════════════════════════════════════════
        var todayPhieuHenList = new List<PhieuDatHen>();
        var todayPhieuSttList = new List<PhieuSoThuTu>();

        var warningPatients = allBn.Where(b => b.SoLanVangHen >= 2).ToList();
        int warnIdx = 0;
        int normalBnIdx = 10;
        int roomIdx = 0;

        foreach (var cfg in doctorConfigs)
        {
            var roomSlots = denseKhungGios
                .Where(k => k.CaTruc.NgayTruc == today && k.CaTruc.MaPhong == cfg.Pk.MaPhong && k.LoaiKhungGio == "DatHen")
                .OrderBy(k => k.GioBatDau)
                .ToList();

            // 1. 1 bệnh nhân ĐANG KHÁM (DangKham - A-001)
            var slotDangKham = roomSlots[0];
            slotDangKham.TrangThai = "DaDat";
            var bnDangKham = allBn[normalBnIdx++ % allBn.Count];
            bookingGlobalSeq++;
            var phDangKham = new PhieuDatHen
            {
                MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                KenhDatLich      = "Online",
                LyDoKhamSoBo     = "Kiểm tra triệu chứng cấp / theo dõi bệnh án",
                ThoiGianTaoPhieu = now.AddHours(-3),
                GuiNhacLich      = true,
                TrangThaiHen     = "DaCheckIn",
                MaBenhNhan       = bnDangKham.MaBenhNhan,
                MaNguoiTao       = adminUser.MaTaiKhoan,
                MaKhungGio       = slotDangKham.MaKhungGio
            };
            todayPhieuHenList.Add(phDangKham);
            bookedPatientPerDay.Add((bnDangKham.MaBenhNhan, today));

            todayPhieuSttList.Add(new PhieuSoThuTu
            {
                SoThuTu            = 1,
                NgayCapSo          = today,
                LoaiKhach          = "DatTruoc",
                MucUuTien          = 1,
                GioHen             = slotDangKham.GioBatDau,
                ThoiGianCheckIn    = now.AddMinutes(-30),
                ThoiGianGoiSo      = now.AddMinutes(-12),
                ThoiGianBatDauKham = now.AddMinutes(-10),
                SoLanGoi           = 1,
                TrangThaiPhieu     = "DangKham",
                MaPhong            = cfg.Pk.MaPhong,
                MaBenhNhan         = bnDangKham.MaBenhNhan,
                PhieuDatHen        = phDangKham
            });

            // 2. 1 khách đặt trước đúng giờ ĐANG CHỜ (A-002)
            var slotA2 = roomSlots[1];
            slotA2.TrangThai = "DaDat";
            var bnA2 = allBn[normalBnIdx++ % allBn.Count];
            bookingGlobalSeq++;
            var phA2 = new PhieuDatHen
            {
                MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                KenhDatLich      = "Online",
                LyDoKhamSoBo     = "Khám chuyên khoa và kiểm tra chỉ số định kỳ",
                ThoiGianTaoPhieu = now.AddHours(-2),
                GuiNhacLich      = true,
                TrangThaiHen     = "DaCheckIn",
                MaBenhNhan       = bnA2.MaBenhNhan,
                MaNguoiTao       = adminUser.MaTaiKhoan,
                MaKhungGio       = slotA2.MaKhungGio
            };
            todayPhieuHenList.Add(phA2);
            bookedPatientPerDay.Add((bnA2.MaBenhNhan, today));

            todayPhieuSttList.Add(new PhieuSoThuTu
            {
                SoThuTu         = 2,
                NgayCapSo       = today,
                LoaiKhach       = "DatTruoc",
                MucUuTien       = 1,
                GioHen          = slotA2.GioBatDau,
                ThoiGianCheckIn = now.AddMinutes(-18),
                SoLanGoi        = 0,
                TrangThaiPhieu  = "DangCho",
                MaPhong         = cfg.Pk.MaPhong,
                MaBenhNhan      = bnA2.MaBenhNhan,
                PhieuDatHen     = phA2
            });

            // 3. 1 khách vãng lai ĐANG CHỜ (W-001, MucUuTien = 3 - không chiếm KhungGio)
            var bnW1 = allBn[normalBnIdx++ % allBn.Count];
            todayPhieuSttList.Add(new PhieuSoThuTu
            {
                SoThuTu         = 1,
                NgayCapSo       = today,
                LoaiKhach       = "VangLai",
                MucUuTien       = 3,
                GioHen          = null,
                ThoiGianCheckIn = now.AddMinutes(-12),
                SoLanGoi        = 0,
                TrangThaiPhieu  = "DangCho",
                MaPhong         = cfg.Pk.MaPhong,
                MaBenhNhan      = bnW1.MaBenhNhan,
                PhieuDatHen     = null
            });

            if (roomIdx < 4)
            {
                // 4. 1 khách đặt trước đến trễ 16-30p ĐANG CHỜ (L-001, MucUuTien = 2)
                var slotL = roomSlots[2];
                slotL.TrangThai = "DaDat";
                var bnL = allBn[normalBnIdx++ % allBn.Count];
                bookingGlobalSeq++;
                var phL = new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Khám đau họng, ho kéo dài và tư vấn đơn thuốc",
                    ThoiGianTaoPhieu = now.AddHours(-3),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaCheckIn",
                    MaBenhNhan       = bnL.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slotL.MaKhungGio
                };
                todayPhieuHenList.Add(phL);
                bookedPatientPerDay.Add((bnL.MaBenhNhan, today));

                todayPhieuSttList.Add(new PhieuSoThuTu
                {
                    SoThuTu         = 1,
                    NgayCapSo       = today,
                    LoaiKhach       = "DatTruocTre",
                    MucUuTien       = 2,
                    GioHen          = TimeOnly.FromDateTime(now.AddMinutes(-22)),
                    ThoiGianCheckIn = now.AddMinutes(-5),
                    SoLanGoi        = 0,
                    TrangThaiPhieu  = "DangCho",
                    MaPhong         = cfg.Pk.MaPhong,
                    MaBenhNhan      = bnL.MaBenhNhan,
                    PhieuDatHen     = phL
                });

                // 5. 1 bệnh nhân ĐÃ BỊ QUA LƯỢT (A-003, SoLanGoi = 3, QuaLuot) để demo Khôi phục hàng chờ
                var slotQ = roomSlots[3];
                slotQ.TrangThai = "DaDat";
                var bnQ1 = allBn[normalBnIdx++ % allBn.Count];
                bookingGlobalSeq++;
                var phQ1 = new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Khám tư vấn kết quả xét nghiệm máu",
                    ThoiGianTaoPhieu = now.AddHours(-4),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaCheckIn",
                    MaBenhNhan       = bnQ1.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slotQ.MaKhungGio
                };
                todayPhieuHenList.Add(phQ1);
                bookedPatientPerDay.Add((bnQ1.MaBenhNhan, today));

                todayPhieuSttList.Add(new PhieuSoThuTu
                {
                    SoThuTu         = 3,
                    NgayCapSo       = today,
                    LoaiKhach       = "DatTruoc",
                    MucUuTien       = 1,
                    GioHen          = slotQ.GioBatDau,
                    ThoiGianCheckIn = now.AddMinutes(-45),
                    ThoiGianGoiSo   = now.AddMinutes(-18),
                    SoLanGoi        = 3,
                    TrangThaiPhieu  = "QuaLuot",
                    MaPhong         = cfg.Pk.MaPhong,
                    MaBenhNhan      = bnQ1.MaBenhNhan,
                    PhieuDatHen     = phQ1
                });

                // 6. 1 phiếu DaXacNhan quá 30 phút chưa check-in để demo nút Quét quá hạn ngay
                var slotOverdue = roomSlots[4];
                slotOverdue.TrangThai = "DaDat";
                var bnOverdue = allBn[normalBnIdx++ % allBn.Count];
                bookingGlobalSeq++;
                todayPhieuHenList.Add(new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Khám tổng quát và kiểm tra đường huyết",
                    ThoiGianTaoPhieu = now.AddHours(-4),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaXacNhan",
                    MaBenhNhan       = bnOverdue.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slotOverdue.MaKhungGio
                });
                bookedPatientPerDay.Add((bnOverdue.MaBenhNhan, today));

                // 7. 1 phiếu ChoXacNhan của bệnh nhân có cờ cảnh báo (SoLanVangHen >= 2) để demo duyệt hẹn
                var slotWarn = roomSlots[5];
                slotWarn.TrangThai = "DaDat";
                var bnWarn = warningPatients[warnIdx++ % warningPatients.Count];
                bookingGlobalSeq++;
                todayPhieuHenList.Add(new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Tái khám chuyên khoa theo lịch hẹn",
                    ThoiGianTaoPhieu = now.AddHours(-1),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaXacNhan",
                    MaBenhNhan       = bnWarn.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slotWarn.MaKhungGio
                });
                bookedPatientPerDay.Add((bnWarn.MaBenhNhan, today));

                // 8. 1 phiếu DaKham / HoanTat đã khám xong
                var slotPast = roomSlots[6];
                slotPast.TrangThai = "DaDat";
                var bnPast = allBn[normalBnIdx++ % allBn.Count];
                bookingGlobalSeq++;
                var phPast = new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Khám hoàn tất ca trong ngày",
                    ThoiGianTaoPhieu = now.AddHours(-5),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaKham",
                    MaBenhNhan       = bnPast.MaBenhNhan,
                    MaNguoiTao       = adminUser.MaTaiKhoan,
                    MaKhungGio       = slotPast.MaKhungGio
                };
                todayPhieuHenList.Add(phPast);
                bookedPatientPerDay.Add((bnPast.MaBenhNhan, today));

                todayPhieuSttList.Add(new PhieuSoThuTu
                {
                    SoThuTu            = 10,
                    NgayCapSo          = today,
                    LoaiKhach          = "DatTruoc",
                    MucUuTien          = 1,
                    GioHen             = slotPast.GioBatDau,
                    ThoiGianCheckIn    = today.ToDateTime(slotPast.GioBatDau).AddMinutes(-10),
                    ThoiGianGoiSo      = today.ToDateTime(slotPast.GioBatDau).AddMinutes(5),
                    ThoiGianBatDauKham = today.ToDateTime(slotPast.GioBatDau).AddMinutes(7),
                    ThoiGianHoanTat    = today.ToDateTime(slotPast.GioBatDau).AddMinutes(22),
                    SoLanGoi           = 1,
                    TrangThaiPhieu     = "HoanTat",
                    MaPhong            = cfg.Pk.MaPhong,
                    MaBenhNhan         = bnPast.MaBenhNhan,
                    PhieuDatHen        = phPast
                });

                // 9. Để lại 1 slot TamKhoa ở Phòng 1-2 để demo mở khóa
                if (roomIdx < 2 && roomSlots.Count > 7)
                {
                    roomSlots[7].TrangThai = "TamKhoa";
                }
            }

            roomIdx++;
        }

        var minUpcomingTime = TimeOnly.FromDateTime(now.AddMinutes(30));
        var bn1Rooms = new[] { p1.MaPhong, p3.MaPhong };
        foreach (var maPhong in bn1Rooms)
        {
            var upcomingSlot = denseKhungGios
                .Where(k => k.CaTruc.NgayTruc == today
                         && k.CaTruc.MaPhong == maPhong
                         && k.LoaiKhungGio == "DatHen"
                         && k.TrangThai == "ConTrong"
                         && k.GioBatDau >= minUpcomingTime)
                .OrderBy(k => k.GioBatDau)
                .FirstOrDefault();

            if (upcomingSlot != null)
            {
                upcomingSlot.TrangThai = "DaDat";
                bookingGlobalSeq++;
                todayPhieuHenList.Add(new PhieuDatHen
                {
                    MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                    KenhDatLich      = "Online",
                    LyDoKhamSoBo     = "Khám chuyên khoa theo lịch hẹn trực tuyến",
                    ThoiGianTaoPhieu = now.AddHours(-2),
                    GuiNhacLich      = true,
                    TrangThaiHen     = "DaXacNhan",
                    MaBenhNhan       = bn1.MaBenhNhan,
                    MaNguoiTao       = tkBn1.MaTaiKhoan,
                    MaKhungGio       = upcomingSlot.MaKhungGio
                });
            }
        }

        var lateFrom = TimeOnly.FromDateTime(now.AddMinutes(-28));
        var lateTo   = TimeOnly.FromDateTime(now.AddMinutes(-16));
        if (lateFrom < lateTo)
        {
            var lateCheckInSlot = denseKhungGios
                .Where(k => k.CaTruc.NgayTruc == today
                         && k.LoaiKhungGio == "DatHen"
                         && k.TrangThai == "ConTrong"
                         && k.GioBatDau >= lateFrom
                         && k.GioBatDau <= lateTo)
                .OrderBy(k => k.CaTruc.MaPhong)
                .ThenBy(k => k.GioBatDau)
                .FirstOrDefault();

            if (lateCheckInSlot != null)
            {
                var bnLate = allBn.FirstOrDefault(b => !bookedPatientPerDay.Contains((b.MaBenhNhan, today)) && b.SoLanVangHen == 0);
                if (bnLate != null)
                {
                    lateCheckInSlot.TrangThai = "DaDat";
                    bookingGlobalSeq++;
                    todayPhieuHenList.Add(new PhieuDatHen
                    {
                        MaDatHen         = $"BK{today:yyMMdd}-{bookingGlobalSeq:D4}",
                        KenhDatLich      = "Online",
                        LyDoKhamSoBo     = "Khám tổng quát (test check-in trễ hạn 16-30 phút)",
                        ThoiGianTaoPhieu = now.AddHours(-3),
                        GuiNhacLich      = true,
                        TrangThaiHen     = "DaXacNhan",
                        MaBenhNhan       = bnLate.MaBenhNhan,
                        MaNguoiTao       = adminUser.MaTaiKhoan,
                        MaKhungGio       = lateCheckInSlot.MaKhungGio
                    });
                    bookedPatientPerDay.Add((bnLate.MaBenhNhan, today));
                }
            }
        }

        db.PhieuDatHens.AddRange(todayPhieuHenList);
        await db.SaveChangesAsync();

        // Đánh lại SoThuTu tuần tự 1, 2, 3... chung toàn phòng khám cho ngày hôm nay theo thứ tự check-in
        int todaySeq = 1;
        foreach (var item in todayPhieuSttList.OrderBy(x => x.ThoiGianCheckIn))
        {
            item.SoThuTu = todaySeq++;
        }

        db.PhieuSoThuTus.AddRange(todayPhieuSttList);
        await db.SaveChangesAsync();

        var shiftTemplates = new (string Ca, TimeOnly Start, TimeOnly End, int SlotMinutes)[]
        {
            ("Sang",  new TimeOnly(7, 30),  new TimeOnly(11, 30), 15),
            ("Chieu", new TimeOnly(13, 30), new TimeOnly(17, 30), 15),
            ("Toi",   new TimeOnly(18, 0),  new TimeOnly(20, 0),  20),
        };

        var extraCaTrucs = new List<CaTruc>();
        foreach (var roomGroup in extraDoctors.Where(x => !x.IsRoom2Lead).GroupBy(x => x.MaPhong))
        {
            int maPhong = roomGroup.Key;
            var docs = roomGroup.ToList();
            int slotCursor = 0;

            foreach (var doc in docs)
            {
                for (int s = 0; s < 2; s++)
                {
                    int dayOffset = 2 + (slotCursor / shiftTemplates.Length);
                    var tmpl = shiftTemplates[slotCursor % shiftTemplates.Length];
                    slotCursor++;

                    extraCaTrucs.Add(new CaTruc
                    {
                        MaBacSi              = doc.Bs.MaBacSi,
                        MaPhong              = maPhong,
                        NgayTruc             = today.AddDays(dayOffset),
                        CaLamViec            = tmpl.Ca,
                        GioBatDauCa          = tmpl.Start,
                        GioKetThucCa         = tmpl.End,
                        ThoiLuongMoiKhungGio = tmpl.SlotMinutes,
                        TrangThaiCa          = "MoKham"
                    });
                }
            }
        }
        db.CaTrucs.AddRange(extraCaTrucs);
        await db.SaveChangesAsync();

        var extraKhungGios = new List<KhungGio>();
        foreach (var ca in extraCaTrucs)
        {
            var cur = ca.GioBatDauCa;
            int idx = 0;
            while (cur.AddMinutes(ca.ThoiLuongMoiKhungGio) <= ca.GioKetThucCa)
            {
                idx++;
                bool isKhungDem = (idx % 4 == 0);
                var next = cur.AddMinutes(ca.ThoiLuongMoiKhungGio);
                extraKhungGios.Add(new KhungGio
                {
                    MaCa         = ca.MaCa,
                    GioBatDau    = cur,
                    GioKetThuc   = next,
                    LoaiKhungGio = isKhungDem ? "KhungDem" : "DatHen",
                    TrangThai    = "ConTrong"
                });
                cur = next;
            }
        }
        db.KhungGios.AddRange(extraKhungGios);
        await db.SaveChangesAsync();

        var vangCountByBn = await db.PhieuDatHens
            .Where(p => p.TrangThaiHen == "VangHen")
            .GroupBy(p => p.MaBenhNhan)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        foreach (var bn in await db.BenhNhans.ToListAsync())
        {
            bn.SoLanVangHen = vangCountByBn.GetValueOrDefault(bn.MaBenhNhan, 0);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Xóa toàn bộ dữ liệu trong Database theo thứ tự ngược khóa ngoại và Reset Identity về 0.
    /// </summary>
    public static async Task ClearAllDataAsync(ClinicDbContext db)
    {
        var sql = @"
            DELETE FROM PhieuSoThuTu;
            DELETE FROM PhieuDatHen;
            DELETE FROM KhungGio;
            DELETE FROM CaTruc;
            DELETE FROM BenhNhan;
            DELETE FROM BacSi;
            DELETE FROM PhongKham;
            DELETE FROM ChuyenKhoa;
            DELETE FROM TaiKhoan;
            DELETE FROM VaiTro;

            -- Reset identity để dòng kế tiếp luôn nhận ID = 1.
            -- Lưu ý: bảng mới tạo (chưa từng insert, last_value IS NULL) mà RESEED 0 thì dòng đầu tiên
            -- sẽ nhận ID = 0 (làm hỏng các kiểm tra '!id' ở frontend); bảng đã từng insert thì RESEED 0
            -- cho dòng kế tiếp ID = 1. Vì vậy phải RESEED 1 với bảng chưa từng dùng.
            DECLARE @tbl SYSNAME, @sql NVARCHAR(400);
            DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
                SELECT t.name FROM sys.tables t
                JOIN sys.identity_columns ic ON ic.object_id = t.object_id
                WHERE t.name IN ('PhieuSoThuTu','PhieuDatHen','KhungGio','CaTruc','BenhNhan',
                                 'BacSi','PhongKham','ChuyenKhoa','TaiKhoan','VaiTro');
            OPEN cur;
            FETCH NEXT FROM cur INTO @tbl;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                IF EXISTS (SELECT 1 FROM sys.identity_columns
                           WHERE object_id = OBJECT_ID(@tbl) AND last_value IS NULL)
                    SET @sql = N'DBCC CHECKIDENT (''' + @tbl + N''', RESEED, 1) WITH NO_INFOMSGS';
                ELSE
                    SET @sql = N'DBCC CHECKIDENT (''' + @tbl + N''', RESEED, 0) WITH NO_INFOMSGS';
                EXEC sp_executesql @sql;
                FETCH NEXT FROM cur INTO @tbl;
            END
            CLOSE cur; DEALLOCATE cur;
        ";
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static string BoDauTiengViet(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        var normalized = input.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && !char.IsWhiteSpace(ch))
            {
                sb.Append(ch);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
