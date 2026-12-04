# SỔ TAY VẬN HÀNH VÀ GIẢI THÍCH CHI TIẾT NGHIỆP VỤ HỆ THỐNG
**Dự án:** Hệ thống Quản lý và Điều phối Khám bệnh Thông minh (`DACN_HTQL`)  
**Phiên bản mã nguồn:** .NET 11.0 / C# 13 / EF Core / SQL Server  
**Đối tượng sử dụng:** Quản trị viên hệ thống, Nhân viên Lễ tân, Bác sĩ khám bệnh, Tester & Giảng viên đánh giá

---

## MỤC LỤC TỔNG QUAN

1. [Tổng Quan Kiến Trúc & Cây Điều Hướng Toàn Hệ Thống](#1-tổng-quan-kiến-trúc--cây-điều-hướng-toàn-hệ-thống)
2. [Phân Hệ Công Khai & Bệnh Nhân (Public Portal)](#2-phân-hệ-công-khai--bệnh-nhân-public-portal)
   - [2.1 Trang chủ](#21-trang-chủ-)
   - [2.2 Đăng ký, Đăng nhập & Đăng xuất](#22-đăng-ký-đăng-nhập--đăng-xuất)
   - [2.3 Quy trình Đặt lịch khám trực tuyến 4 bước](#23-quy-trình-đặt-lịch-khám-trực-tuyến-4-bước)
   - [2.4 Phiếu đặt hẹn điện tử & Mã QR Code](#24-phiếu-đặt-hẹn-điện-tử--mã-qr-code)
   - [2.5 Tra cứu lịch hẹn & Hủy hẹn trước giờ khám](#25-tra-cứu-lịch-hẹn--hủy-hẹn-trước-giờ-khám)
3. [Phân Hệ Lễ Tân (Reception Desk)](#3-phân-hệ-lễ-tân-reception-desk)
   - [3.1 Màn hình Điều phối Hàng đợi hôm nay](#31-màn-hình-điều-phối-hàng-đợi-hôm-nay)
   - [3.2 Thuật toán Check-in Lịch hẹn & Phân loại Số thứ tự](#32-thuật-toán-check-in-lịch-hẹn--phân-loại-số-thứ-tự)
   - [3.3 Tiếp nhận bệnh nhân Vãng lai (Walk-in)](#33-tiếp-nhận-bệnh-nhân-vãng-lai-walk-in)
4. [Phân Hệ Bác Sĩ (Doctor Station)](#4-phân-hệ-bác-sĩ-doctor-station)
   - [4.1 Màn hình Khám bệnh theo Phòng](#41-màn-hình-khám-bệnh-theo-phòng)
   - [4.2 Cơ chế Gọi số thông minh & Hybrid TTS phát loa Bluetooth](#42-cơ-chế-gọi-số-thông-minh--hybrid-tts-phát-loa-bluetooth)
   - [4.3 Bắt đầu khám, Hoàn tất & Xử lý vắng mặt](#43-bắt-đầu-khám-hoàn-tất--xử-lý-vắng-mặt)
   - [4.4 Lịch sử ca trực của Bác sĩ](#44-lịch-sử-ca-trực-của-bác-sĩ)
5. [Phân Hệ Quản Trị Viên (Admin Portal)](#5-phân-hệ-quản-trị-viên-admin-portal)
   - [5.1 Nhóm Lễ tân: Hàng đợi hôm nay](#51-nhóm-lễ-tân-hàng-đợi-hôm-nay)
   - [5.2 Nhóm Vận hành: Tổng quan (BI Dashboard)](#52-nhóm-vận-hành-tổng-quan-bi-dashboard)
   - [5.3 Nhóm Vận hành: Lịch làm việc (Ca trực & Khung giờ)](#53-nhóm-vận-hành-lịch-làm-việc-ca-trực--khung-giờ)
   - [5.4 Nhóm Danh mục cơ sở: Chuyên khoa, Phòng khám, Bác sĩ](#54-nhóm-danh-mục-cơ-sở-chuyên-khoa-phòng-khám-bác-sĩ)
   - [5.5 Nhóm Hệ thống: Quản lý tài khoản](#55-nhóm-hệ-thống-quản-lý-tài-khoản)
6. [Các Cơ Chế Chạy Ngầm, An Toàn & Bảo Mật Hệ Thống](#6-các-cơ-chế-chạy-ngầm-an-toàn--bảo-mật-hệ-thống)

---

## 1. Tổng Quan Kiến Trúc & Cây Điều Hướng Toàn Hệ Thống

Hệ thống `DACN_HTQL` được tổ chức theo mô hình **Portal Layout phân quyền đa vai trò** với hai không gian chính:
1. **Giao diện công chúng (Public View):** Sử dụng `_Layout.cshtml` với thanh điều hướng tối giản (chỉ chứa Logo và nút Đăng nhập / Đăng ký / Thông tin tài khoản) cùng chân trang cố định sát đáy (`site-footer`).
2. **Không gian điều hành nội bộ (Portal View):** Sử dụng `_PortalLayout.cshtml` với thanh Sidebar trái chuẩn Tabler Admin, hỗ trợ responsive trượt Offcanvas Drawer trên thiết bị di động (< 992px).

```mermaid
graph TD
    Root["Hệ Thống DACN_HTQL"]
    
    subgraph Public["Công Khai & Bệnh Nhân"]
        Home["/ (Trang chủ)"]
        Booking["/DatLich (Quy trình 4 bước)"]
        Lookup["/DatLich/TraCuu (Tra cứu & Hủy)"]
        Auth["/TaiKhoan (Đăng nhập / Đăng ký)"]
    end
    
    subgraph Internal["Thanh Sidebar Quản Trị (_PortalLayout)"]
        SecLT["Nhóm LỄ TÂN"]
        LTQueue["Hàng đợi hôm nay (/LeTan)"]
        
        SecVH["Nhóm VẬN HÀNH"]
        AdminBI["Tổng quan (/Admin)"]
        AdminShift["Lịch làm việc (/Admin/CaTruc)"]
        
        SecDM["Nhóm DANH MỤC CƠ SỞ"]
        AdminSpec["Chuyên khoa (/Admin/ChuyenKhoa)"]
        AdminRoom["Phòng khám (/Admin/PhongKham)"]
        AdminDoc["Bác sĩ (/Admin/BacSi)"]
        
        SecHT["Nhóm HỆ THỐNG"]
        AdminAcc["Quản lý tài khoản (/Admin/TaiKhoan)"]
    end
    
    Root --> Public
    Root --> Internal
    SecLT --> LTQueue
    SecVH --> AdminBI
    SecVH --> AdminShift
    SecDM --> AdminSpec
    SecDM --> AdminRoom
    SecDM --> AdminDoc
    SecHT --> AdminAcc
```

---

## 2. Phân Hệ Công Khai & Bệnh Nhân (Public Portal)

### 2.1 Trang chủ (`/`)
- **Đường dẫn & Thao tác:** Truy cập trực tiếp tại `http://localhost:5072/` (hoặc nhấp vào Logo phòng khám tại góc trái trên cùng ở mọi trang).
- **Mục đích:** Cung cấp cổng thông tin chào đón bệnh nhân, giới thiệu các dịch vụ khám bệnh và cung cấp lối tắt nhanh đến luồng Đặt lịch và Tra cứu.
- **Thành phần & Thao tác:**
  - **Nút "Đặt lịch khám":** Nút bấm màu xanh thương hiệu (`btn-primary`), nhấp vào sẽ chuyển hướng trực tiếp đến luồng đặt lịch `/DatLich`.
  - **Nút "Tra cứu lịch hẹn":** Nút viền xám (`btn-outline-secondary`), nhấp vào sẽ chuyển đến màn hình tra cứu `/DatLich/TraCuu`.
  - **Khối nhập mã nhanh:** Ô nhập mã phiếu hẹn mẫu gợi ý dạng `BKyyMMdd-xxx` kèm nút tìm kiếm nhanh.
  - **Khối giới thiệu dịch vụ:** 4 thẻ tính năng nổi bật (Chủ động thời gian, Hàng đợi thông minh, Gọi số tự động, Thông báo nhắc lịch).
  - **Sticky Footer:** Cố định sát đáy trang web, hiển thị thông tin địa chỉ, giờ làm việc và đường dây nóng cấp cứu.
- **Quy tắc & Ràng buộc:** Không yêu cầu đăng nhập; hiển thị mượt mà trên cả desktop và điện thoại di động.

---

### 2.2 Đăng ký, Đăng nhập & Đăng xuất

```mermaid
sequenceDiagram
    autonumber
    actor User as Bệnh nhân / Nhân viên
    participant C as TaiKhoanController
    participant DB as SQL Server (DACN_HTQL)
    participant Auth as Cookie Authentication

    User->>C: POST /TaiKhoan/DangNhap (TenTaiKhoan, MatKhau)
    C->>DB: Query TaiKhoan theo TenTaiKhoan & TrangThai = HoatDong
    DB-->>C: Trả về TaiKhoan + Hash BCrypt + VaiTro
    C->>C: BCrypt.Verify(MatKhau, Hash)
    alt Mật khẩu đúng
        C->>Auth: Cấp Cookie .AspNetCore.Cookies (Claims: Name, Role, Id)
        C-->>User: 302 Redirect về ReturnUrl hoặc / (theo VaiTro)
    else Mật khẩu sai / Tài khoản không tồn tại
        C-->>User: 200 OK + Banner báo lỗi "Tên tài khoản hoặc mật khẩu không đúng."
    end
```

#### A. Đăng nhập (`/TaiKhoan/DangNhap`)
- **Đường dẫn & Thao tác:** Nhấp vào liên kết **Đăng nhập** ở góc trên bên phải thanh Header.
- **Mục đích:** Xác thực danh tính người dùng và cấp phiên làm việc (Claims Authentication Cookie).
- **Thành phần:**
  - Ô `Tên tài khoản`: Nhập username đã đăng ký.
  - Ô `Mật khẩu`: Nhập mật khẩu bí mật (tối thiểu 6 ký tự).
  - Hộp kiểm `Ghi nhớ đăng nhập`: Kéo dài thời hạn sống của cookie xác thực (Persistent Cookie 30 ngày).
  - Nút `Đăng nhập`: Gửi dữ liệu form qua phương thức POST có kèm Anti-Forgery Token.
  - Banner cảnh báo lỗi (`alert--error`): Hiển thị thông báo khi sai tài khoản/mật khẩu hoặc tài khoản đã bị khóa.
- **Quy tắc & Điều hướng tự động sau đăng nhập:**
  - Tài khoản có vai trò `Admin`: Tự động điều hướng về `/Admin` (Tổng quan BI).
  - Tài khoản có vai trò `LeTan`: Tự động điều hướng về `/LeTan` (Hàng đợi hôm nay).
  - Tài khoản có vai trò `BacSi`: Tự động điều hướng về `/BacSi` (Màn hình Khám bệnh).
  - Tài khoản `BenhNhan`: Tự động điều hướng về Trang chủ `/` hoặc `ReturnUrl` trước đó.

#### B. Đăng ký (`/TaiKhoan/DangKy`)
- **Đường dẫn & Thao tác:** Nhấp liên kết **Đăng ký** trên thanh Header.
- **Mục đích:** Cho phép bệnh nhân mới tự tạo tài khoản cá nhân gắn liền với Số điện thoại.
- **Thành phần:** Ô `Họ và tên`, `Số điện thoại` (10 chữ số), `Tên tài khoản` (tối thiểu 4 ký tự), `Mật khẩu`, `Xác nhận mật khẩu`, Nút `Tạo tài khoản`.
- **Ràng buộc:**
  - Tên tài khoản không được trùng với tài khoản đã có trong bảng `TaiKhoan`.
  - Số điện thoại phải đúng 10 số đầu 0; nếu đã tồn tại trong hệ thống sẽ báo lỗi ngăn ngừa đăng ký trùng lặp.
  - Mật khẩu được mã hóa một chiều an toàn bằng thuật toán **BCrypt** trước khi lưu vào CSDL.

#### C. Đăng xuất (`/TaiKhoan/DangXuat`)
- **Đường dẫn & Thao tác:** Nhấp vào nút **Đăng xuất** ở chân thanh Sidebar (`_PortalLayout`) hoặc góc trên bên phải (`_Layout`).
- **Mục đích:** Hủy bỏ phiên xác thực, xóa Cookie trình duyệt và quay về trang chủ công khai.
- **Ràng buộc:** Thực thi qua phương thức POST kèm mã xác thực Anti-Forgery Token để chống tấn công CSRF.

---

### 2.3 Quy trình Đặt lịch khám trực tuyến 4 bước (`/DatLich`)

Quy trình được tổ chức thành 4 bước tuần tự, có thanh tiến trình trạng thái trực quan:

```mermaid
flowchart TD
    S1["Bước 1: Chọn Chuyên Khoa<br/>(10 thẻ SVG duotone xanh lá)"] -->|Chọn khoa| S2["Bước 2: Chọn Bác Sĩ & Ngày<br/>(Lọc bác sĩ theo khoa, chọn ngày trực)"]
    S2 -->|Chọn bác sĩ & ngày| S3["Bước 3: Chọn Khung Giờ<br/>(Slot 15 phút, trạng thái Trong/DaDat/Khoa)"]
    S3 -->|Chọn slot khả dụng| S4["Bước 4: Xác Nhận & Nhập Thông Tin<br/>(Họ tên, SĐT, Lý do khám)"]
    S4 -->|POST XacNhan thành công| S5["Phiếu Hẹn Điện Tử (/DatLich/PhieuHen)<br/>(Mã BKyyMMdd-xxx + QR Code)"]
```

#### Bước 1: Chọn Chuyên khoa
- **Giao diện:** Lưới 10 thẻ chuyên khoa y khoa phong cách tối giản. Mỗi thẻ chứa **ảnh biểu tượng SVG duotone xanh lá** chuẩn kích thước, tên chuyên khoa và mô tả tóm tắt.
- **Cơ chế chống dính trạng thái (Fix Bug):** Tích hợp hàm `resetSpecialtyCards()` trong JavaScript. Khi người dùng bấm nút **Quay lại** từ Bước 2 về Bước 1, toàn bộ trạng thái `active`, `selected`, `aria-pressed="true"` được dọn sạch và gọi `.blur()` trên thẻ đang giữ focus, đảm bảo giao diện quay về trạng thái ban đầu sạch sẽ.

#### Bước 2: Chọn Bác sĩ & Ngày khám
- **Giao diện:** Danh sách bác sĩ thuộc chuyên khoa đã chọn kèm học vị (`BS.CKI`, `ThS.BS`, `BS.CKII`), số điện thoại và phòng khám phân công.
- **Bộ chọn ngày:** Hiển thị danh sách ngày khám khả dụng. Những ngày bác sĩ có ca trực đang mở sẽ hiển thị kèm chấm xanh trạng thái (`status-dot--success`).

#### Bước 3: Chọn Khung giờ khám (Slot 15 phút)
- **Giao diện:** Lưới các khung giờ trong ca trực của bác sĩ (thời lượng 15 phút/khung giờ).
- **Màu sắc trạng thái khung giờ:**
  - `Trắng viền xanh`: Khung giờ còn trống (`Trong`), người dùng có thể nhấp để chọn.
  - `Xám nhạt (Disabled)`: Khung giờ đã được bệnh nhân khác đặt (`DaDat`) hoặc đã bị khóa (`Khoa`), không thể chọn.

#### Bước 4: Xác nhận thông tin bệnh nhân
- **Giao diện:** Tóm tắt thông tin đặt hẹn (Chuyên khoa, Bác sĩ, Ngày khám, Giờ khám) và form nhập thông tin cá nhân:
  - Ô `Họ và tên` bệnh nhân (bắt buộc).
  - Ô `Số điện thoại` liên hệ (10 chữ số).
  - Ô `Lý do khám sơ bộ` (mô tả triệu chứng).
  - Nút bấm `Xác nhận đặt lịch`: Thực hiện kiểm tra đồng thời và tạo phiếu.

---

### 2.4 Phiếu đặt hẹn điện tử & Mã QR Code (`/DatLich/PhieuHen`)
- **Đường dẫn & Thao tác:** Tự động chuyển hướng đến sau khi đặt lịch thành công, hoặc truy cập lại qua chức năng Tra cứu.
- **Mục đích:** Cung cấp bằng chứng đặt hẹn chính thức cho bệnh nhân mang đến phòng khám để quét mã Check-in tự động tại quầy lễ tân.
- **Nội dung hiển thị:**
  - **Mã đặt hẹn độc bản:** Định dạng `BKyyMMdd-xxx` (ví dụ: `BK261125-014`).
  - **Mã QR Code động:** Được vẽ trực tiếp trên thẻ `<canvas id="qrcode">` bằng thư viện `qrcode.min.js`, mã hóa trực tiếp chuỗi mã đặt hẹn. Lễ tân chỉ cần dùng máy quét 2D để hoàn tất check-in trong 1 giây.
  - **Thông tin chi tiết:** Họ tên bệnh nhân, bác sĩ phụ trách, chuyên khoa, phòng khám tiếp nhận, ngày khám và khung giờ hẹn.
  - **Hướng dẫn chuẩn bị:** Lời nhắc đến trước giờ hẹn 10–15 phút để làm thủ tục tiếp đón.

---

### 2.5 Tra cứu lịch hẹn & Hủy hẹn trước giờ khám (`/DatLich/TraCuu`)
- **Đường dẫn & Thao tác:** Nhấp mục **Tra cứu lịch hẹn** trên Header (hoặc truy cập `/DatLich/TraCuu`).
- **Mục đích:** Cho phép bệnh nhân tra cứu lại thông tin phiếu hẹn đã đặt và thực hiện quyền hủy lịch hẹn khi có việc bận đột xuất.
- **Thành phần & Thao tác:**
  - Ô nhập `Mã đặt hẹn` (ví dụ `BK261125-014`).
  - Ô nhập `Số điện thoại` đã dùng khi đặt hẹn (dùng làm khóa bảo mật 2 lớp).
  - Nút `Tra cứu`: Gửi truy vấn tìm kiếm phiếu hẹn.
  - Khi tìm thấy phiếu: Hiển thị thẻ tóm tắt phiếu hẹn, trạng thái hiện tại (`DaXacNhan`, `CheckIn`, `HoanTat`, `DaHuy`, `VangHen`).
  - Nút `Hủy lịch hẹn`: Chỉ hiển thị khi phiếu hẹn còn ở trạng thái `DaXacNhan` hoặc `ChoXacNhan`.
- **Quy tắc nghiệp vụ hủy hẹn:**
  - Chỉ cho phép hủy trước giờ hẹn tối thiểu **60 phút** (hoặc cấu hình tương ứng trong `DatLichService`).
  - Khi hủy thành công: Trạng thái phiếu hẹn chuyển thành `DaHuy`, khung giờ khám liên kết lập tức được hoàn trả về trạng thái `Trong` để bệnh nhân khác có thể đặt lại.

---

## 3. Phân Hệ Lễ Tân (Reception Desk)

### 3.1 Màn hình Điều phối Hàng đợi hôm nay (`/LeTan`)
- **Đường dẫn & Thao tác:** Đăng nhập tài khoản `letan01` / `123456` -> Hệ thống tự động chuyển đến `/LeTan` (hoặc nhấp mục **Hàng đợi hôm nay** trên Sidebar).
- **Mục đích:** Giám sát toàn bộ dòng chảy bệnh nhân trong ngày, thực hiện thủ tục tiếp đón, cấp số thứ tự và điều phối luồng vào từng phòng khám.
- **Bố cục 2 cột chuyên nghiệp:**
  - **Cột Trái (Hàng đợi thực tế):** Hiển thị danh sách các bệnh nhân đã check-in đang xếp hàng chờ vào khám, phân tách theo từng phòng khám hoặc xem tất cả.
  - **Cột Phải (Bảng điều khiển nhanh):**
    * Khối **Tiếp nhận vãng lai (Walk-in)**.
    * Khối **Phiếu hẹn chờ xác nhận** (danh sách bệnh nhân đã đặt online nhưng chưa có mặt tại quầy).
  - **Thanh công cụ phía trên:** Ô tìm kiếm tức thời theo SĐT hoặc Mã hẹn `BK...`, bộ lọc theo phòng khám (`Tất cả các phòng`, `Phòng 101`, `Phòng 102`...).

---

### 3.2 Thuật toán Check-in Lịch hẹn & Phân loại Số thứ tự

Quy trình check-in là trái tim điều phối của hệ thống, xử lý tự động theo sơ đồ phân nhánh thời gian:

```mermaid
flowchart TD
    Scan["Bệnh nhân đến quầy<br/>(Quét mã QR hoặc đọc SĐT)"] --> TimeCheck{"Kiểm tra độ chênh lệch:<br/>Thời gian hiện tại vs Giờ hẹn"}
    
    TimeCheck -->|Đến sớm hoặc Trễ ≤ 15 phút| CaseA["CẤP SỐ ĐÚNG HẸN<br/>Tiền tố: A-xxx<br/>Mức ưu tiên: 1"]
    TimeCheck -->|Đến trễ 16 – 30 phút| CaseL["HẠ ƯU TIÊN TRỄ HẸN<br/>Tiền tố: L-xxx<br/>Mức ưu tiên: 2"]
    TimeCheck -->|Đến trễ > 30 phút| CaseNoShow["HỦY DO VẮNG HẸN<br/>Chuyển trạng thái: VangHen<br/>Tăng SoLanVangHen của Bệnh nhân"]
    
    WalkIn["Khách vãng lai (Walk-in)<br/>Không đặt trước"] --> CaseW["CẤP SỐ VÃNG LAI<br/>Tiền tố: W-xxx<br/>Mức ưu tiên: 3"]
```

#### Bảng Quy Tắc Phân Loại & Thứ Tự Ưu Tiên Hàng Đợi

| Tiền tố | Loại khách (`LoaiKhach`) | Mức ưu tiên (`MucUuTien`) | Điều kiện áp dụng | Vị trí phục vụ |
| :---: | :--- | :---: | :--- | :--- |
| **`A-xxx`** | `DatTruoc` | **1** | Bệnh nhân đặt lịch trước, có mặt đúng giờ hoặc đến trễ trong vòng **15 phút**. | **Ưu tiên cao nhất:** Được gọi vào phòng khám đầu tiên theo đúng khung giờ đã hẹn (khi vào cửa sổ 15 phút). |
| **`L-xxx`** | `DatTruocTre` | **2** | Bệnh nhân đặt trước nhưng đến trễ trong khoảng **16 đến 30 phút**. | **Ưu tiên trung bình (Hạ bậc trễ):** Xếp sau nhóm đặt trước đúng giờ `A-xxx` nhưng vẫn được phục vụ trước khách vãng lai `W-xxx`. |
| **`W-xxx`** | `VangLai` | **3** | Bệnh nhân không đặt trước đăng ký tại quầy, hoặc bệnh nhân đặt trước bị gọi quá lượt (`QuaLuot`) quay lại được khôi phục. | **Ưu tiên thấp nhất:** Phục vụ sau nhóm `A-xxx` và `L-xxx` theo thứ tự check-in trước gọi trước. |
| — | `VangHen` | — | Bệnh nhân đặt trước nhưng quá **30 phút** kể từ giờ hẹn vẫn chưa có mặt tại quầy check-in. | **Hủy hẹn tự động:** Phiếu hẹn bị hủy, giải phóng chỗ cho người khác. Bệnh nhân muốn khám phải đăng ký lại theo diện vãng lai `W-xxx`. |

---

### 3.3 Tiếp nhận bệnh nhân Vãng lai (Walk-in)
- **Thao tác thực hiện:**
  1. Tại khung **Tiếp nhận vãng lai** ở cột phải màn hình Lễ tân.
  2. Nhập **Số điện thoại** của bệnh nhân.
  3. Chọn **Phòng khám** cần tiếp nhận (ví dụ `Phòng 101 - Nội tổng quát`).
  4. Bấm nút **Check-in Walk-in** (`POST /LeTan/CheckInVangLai`).
- **Xử lý hệ thống:**
  - Hệ thống kiểm tra xem SĐT đã có hồ sơ trong bảng `BenhNhan` chưa; nếu chưa có sẽ tự động khởi tạo hồ sơ bệnh nhân mới.
  - Cấp ngay một phiếu số thứ tự có tiền tố `W` (ví dụ `W-005`), gán mức ưu tiên 3, trạng thái `DangCho` và đẩy vào hàng đợi của phòng khám đã chọn.

---

## 4. Phân Hệ Bác Sĩ (Doctor Station)

### 4.1 Màn hình Khám bệnh theo Phòng (`/BacSi`)
- **Đường dẫn & Thao tác:** Đăng nhập tài khoản Bác sĩ (ví dụ `bacsi01` / `123456`) -> Hệ thống nhận diện vai trò và tự động chuyển về `/BacSi` (hoặc nhấp mục **Khám bệnh** trên Sidebar).
- **Mục đích:** Cung cấp không gian làm việc chuyên dụng cho Bác sĩ tại bàn khám: theo dõi hàng đợi riêng của phòng mình, gọi số, khám bệnh và ghi nhận kết quả.
- **Thành phần giao diện:**
  - **Khối bệnh nhân đang khám (Active Card):** Hiển thị nổi bật số thứ tự (ví dụ `A-001`), họ tên, năm sinh, giới tính, lý do khám và thời gian đã khám.
  - **Các nút tác vụ chính:**
    * Nút **Gọi số tiếp theo**: Kích hoạt thuật toán lấy bệnh nhân có mức ưu tiên cao nhất đang chờ.
    * Nút **Gọi lại (Recall)**: Phát lại âm thanh gọi loa cho bệnh nhân hiện tại nếu chưa thấy vào phòng.
    * Nút **Bắt đầu khám**: Chuyển trạng thái phiếu sang `DangKham`, tính mốc thời gian bắt đầu.
    * Nút **Hoàn thành khám**: Nhập kết luận khám và kết thúc ca bệnh.
    * Nút **Vắng mặt / Bỏ qua**: Đánh dấu bệnh nhân không có mặt sau nhiều lần gọi (`QuaLuot`).
  - **Bảng hàng đợi chờ khám:** Danh sách các số thứ tự tiếp theo đang xếp hàng theo đúng thứ tự ưu tiên `A` -> `L` -> `W`.

---

### 4.2 Cơ chế Gọi số thông minh & Hybrid TTS phát loa Bluetooth

```mermaid
sequenceDiagram
    autonumber
    actor BS as Bác sĩ
    participant View as Giao diện Web (/BacSi)
    participant API as /api/tts/speak (Backend)
    participant Google as Google Translate TTS
    participant WebSpeech as Web Speech API (Browser)
    actor Speaker as Loa Phòng Khám / Bluetooth

    BS->>View: Bấm "Gọi số tiếp theo" / "Gọi lại"
    View->>API: AJAX POST /BacSi/GoiSoTiepTheo (maPhong)
    API-->>View: Trả về JSON (soThuTu, tenBenhNhan, tenPhong)
    
    rect rgb(240, 248, 255)
        Note over View,Google: TẦNG 1: Server-side Google TTS (Ưu tiên số 1)
        View->>API: GET /api/tts/speak?text=Mời bệnh nhân...
        API->>Google: Fetch audio stream (vi-VN)
        alt Google TTS Thành công (HTTP 200)
            API-->>View: Trả về Audio stream audio/mpeg (> 1KB)
            View->>Speaker: new Audio(url).play() phát loa chất lượng cao
        else Mất mạng / Bị chặn
            Note over View,WebSpeech: TẦNG 2: Client-side Fallback (Dự phòng tức thì)
            View->>WebSpeech: window.speechSynthesis.speak(utterance)
            WebSpeech->>Speaker: Giọng đọc offline của Windows/Chrome
        end
    end
```

- **Kiến trúc Hybrid 2 tầng chống nghẽn âm thanh:**
  - **Tầng 1 (Primary - Server Audio Stream):** Gọi endpoint `/api/tts/speak?text=...`, backend thực hiện lấy file âm thanh `audio/mpeg` tiếng Việt chuẩn, tự nhiên và stream về trình duyệt phát trực tiếp qua Loa Bluetooth.
  - **Tầng 2 (Fallback - Client Speech Synthesis):** Nếu đường truyền internet bị mất hoặc Google TTS bị timeout, JavaScript tại client lập tức kích hoạt `window.speechSynthesis` đọc bằng giọng nói tích hợp sẵn của hệ điều hành, đảm bảo trong mọi tình huống phòng khám luôn phát được âm thanh gọi bệnh nhân.

---

### 4.3 Bắt đầu khám, Hoàn tất & Xử lý vắng mặt
- **Bắt đầu khám (`POST /BacSi/BatDauKham`):** Chuyển `TrangThaiPhieu` thành `DangKham`. Ghi nhận `ThoiGianBatDauKham`.
- **Hoàn thành khám (`POST /BacSi/HoanThanhKham`):** Chuyển `TrangThaiPhieu` thành `HoanTat`, ghi nhận `ThoiGianHoanTat`. Nếu phiếu này liên kết với một phiếu hẹn trực tuyến `PhieuDatHen`, trạng thái phiếu hẹn cũng được tự động cập nhật thành `HoanTat`.
- **Bỏ qua khi vắng mặt (`POST /BacSi/BoQua`):** Nếu gọi quá 3 lần mà bệnh nhân không có mặt, bác sĩ bấm **Bỏ qua**. Trạng thái chuyển thành `QuaLuot` (`TrangThaiHen = "VangHen"`, tăng `SoLanVangHen`). Nếu sau đó bệnh nhân xuất hiện lại, Lễ tân có thể bấm **Khôi phục** tại màn hình `/LeTan`, phiếu được khôi phục về hàng đợi mức ưu tiên 3 (`DangCho`), trả trạng thái hẹn về `DaCheckIn` và hoàn lại `SoLanVangHen`.

---

### 4.4 Lịch sử ca trực của Bác sĩ (`/BacSi/LichSuCa`)
- **Đường dẫn:** Nhấp mục **Lịch sử ca** trên Sidebar (hoặc truy cập `/BacSi/LichSuCa`).
- **Mục đích:** Giúp bác sĩ kiểm tra và đối soát lại toàn bộ danh sách bệnh nhân mình đã khám trong ca làm việc hiện tại hoặc các ngày trước đó.
- **Bảng dữ liệu hiển thị:** Mã phiếu, Số thứ tự, Họ tên bệnh nhân, Loại khách (Đặt trước / Vãng lai), Giờ check-in, Giờ bắt đầu khám, Giờ hoàn tất và Trạng thái hoàn thành.

---

## 5. Phân Hệ Quản Trị Viên (Admin Portal)

Toàn bộ các chức năng quản trị được sắp xếp khoa học trên thanh Sidebar theo đúng 4 nhóm danh mục thực tế:

---

### 5.1 Nhóm Lễ tân: Hàng đợi hôm nay
- **Đường dẫn:** Nhấp mục **Hàng đợi hôm nay** trong nhóm `LỄ TÂN` trên Sidebar (trỏ về `/LeTan`).
- **Quyền hạn:** Quản trị viên (`Admin`) có toàn quyền truy cập như nhân viên Lễ tân để hỗ trợ điều phối tiếp đón bệnh nhân trong các giờ cao điểm.

---

### 5.2 Nhóm Vận hành: Tổng quan (BI Dashboard)

```mermaid
graph TD
    Dashboard["Màn Hình Tổng Quan (/Admin)"]
    
    subgraph TopBar["Thanh Tiêu Đề & Tác Vụ"]
        BtnFilter["Nút Bộ Lọc (Đóng/Mở Drawer)"]
        BtnScan["Nút Quét Quá Hạn (QuetQuaHanNgay)"]
        BtnCsv["Nút Xuất CSV (ExportBaoCaoCsv)"]
    end
    
    subgraph Drawer["Khối Bộ Lọc Trượt CSS Grid (biFilterDrawer)"]
        DateRange["Từ ngày - Đến ngày"]
        FilterSpec["Lọc theo Chuyên khoa"]
        FilterDoc["Lọc theo Bác sĩ"]
    end
    
    subgraph KPI["4 Thẻ KPI Cốt Lõi"]
        KPI1["Tỷ lệ vắng hẹn (No-show Rate)"]
        KPI2["Hoàn tất khám (Completion Rate)"]
        KPI3["Thời gian chờ TB (Avg Wait Time)"]
        KPI4["Lấp đầy khung hẹn (Fill Rate)"]
    end
    
    subgraph Tabs["3 Tab Phân Tích Chuyên Sâu"]
        Tab1["Tab 1: Biểu đồ & Xu hướng"]
        Tab2["Tab 2: Hiệu suất Bác sĩ & Chuyên khoa"]
        Tab3["Tab 3: Cảnh báo vắng hẹn (Risk List)"]
    end
    
    Dashboard --> TopBar
    Dashboard --> Drawer
    Dashboard --> KPI
    Dashboard --> Tabs
```

#### A. Đường dẫn & Thao tác truy cập
- **Đường dẫn:** Đăng nhập `admin` / `123456` -> Menu Sidebar -> Nhóm **Vận hành** -> Bấm **Tổng quan** (`/Admin`).

#### B. Các nút tác vụ nhanh trên đầu trang
1. **Nút "Quét quá hạn":** Gọi phương thức `POST /Admin/QuetQuaHanNgay`. Thực hiện kích hoạt quy trình quét cưỡng bức: chuyển tất cả lịch hẹn quá 30 phút thành `VangHen`, cập nhật số lần vắng của bệnh nhân và quét lịch hẹn ngày mai để gửi tin nhắc khám.
2. **Nút "Xuất CSV":** Gọi `GET /Admin/ExportBaoCaoCsv`. Xuất toàn bộ số liệu thống kê trong kỳ lọc ra file `.csv` chuẩn encoding `UTF-8 with BOM` tiếng Việt, hỗ trợ mở trực tiếp trên Excel mà không bị lỗi font chữ.
3. **Nút "Bộ lọc":** Nút chuyển đổi trạng thái ẩn/hiện của ngăn kéo trượt chứa bộ lọc thời gian, chuyên khoa và bác sĩ.

#### C. Cơ chế Drawer Bộ lọc trượt mượt mà (CSS Grid Drawer)
- Khối bộ lọc được bọc trong container `.bi-filter-drawer` sử dụng công nghệ chuyển động `grid-template-rows: 0fr` sang `grid-template-rows: 1fr` với thời gian `300ms ease-in-out`.
- Mặc định khi tải trang, bộ lọc được thu gọn gọn gàng để tối ưu không gian hiển thị cho các chỉ số KPI. Khi người dùng nhấp nút **Bộ lọc**, thanh trượt mở xuống êm ái mà không gây giật khung hình hay xung đột với thư viện Bootstrap.

#### D. Công thức tính 4 thẻ KPI cốt lõi trên hàng ngang

$$
\text{Tỷ lệ vắng hẹn (No-Show Rate)} = \frac{\text{Số ca Vắng hẹn}}{\text{Đã xác nhận} + \text{Check-in} + \text{Đã khám} + \text{Vắng hẹn}} \times 100\%
$$

$$
\text{Tỷ lệ hoàn tất khám} = \frac{\text{Số ca đã hoàn thành khám}}{\text{Tổng phiếu đặt hẹn trong kỳ}} \times 100\%
$$

$$
\text{Thời gian chờ TB (phút)} = \frac{\sum (\text{Thời gian Bác sĩ gọi số} - \text{Thời gian Bệnh nhân Check-in})}{\text{Tổng số lượt gọi số thành công}}
$$

$$
\text{Tỷ lệ lấp đầy khung hẹn} = \frac{\text{Số khung giờ đã được đặt hẹn}}{\text{Tổng số khung giờ mở trong các ca trực}} \times 100\%
$$

#### E. Nội dung chi tiết 3 Tab phân tích chuyên sâu
1. **Tab 1: Biểu đồ & Xu hướng:**
   - *Biểu đồ cột (Lưu lượng bệnh nhân theo khung giờ):* Nhãn trục X nằm ngang rút gọn dạng `7h`, `8h`, `9h`... đến `17h`. Hiệu ứng cột đẩy mượt từ đáy lên.
   - *Biểu đồ Donut (Cơ cấu trạng thái khám):* Phân bổ tỷ lệ giữa Khám đúng giờ, Trễ hẹn, Khách vãng lai và Vắng hẹn. Hiệu ứng xoay nạp mượt mà.
2. **Tab 2: Hiệu suất Bác sĩ & Chuyên khoa:**
   - *Biểu đồ cột ngang (Tỷ lệ vắng hẹn theo Bác sĩ):* Trục tung hiển thị danh sách 10 bác sĩ, trục hoành thang đo phần trăm `0%` đến `100%`. Hiệu ứng các thanh thông số trượt từ trái sang phải (`delay` bậc thang từng bác sĩ).
   - *Bảng xếp hạng hiệu suất:* Thống kê chi tiết theo từng chuyên khoa và bác sĩ về số lượt tiếp nhận, số ca hoàn tất và thời gian phục vụ trung bình.
3. **Tab 3: Cảnh báo vắng hẹn (High-risk Patients):**
   - Danh sách các bệnh nhân có số lần vắng hẹn $\ge 2$ lần kèm cờ cảnh báo màu đỏ (`CoCanhBao = true`). Hệ thống tự động gợi ý Lễ tân yêu cầu xác nhận kỹ hoặc áp dụng chính sách đặt cọc trước khi xếp lịch.

---

### 5.3 Nhóm Vận hành: Lịch làm việc (Ca trực & Khung giờ)
- **Đường dẫn:** Menu Sidebar -> Nhóm **Vận hành** -> Bấm **Lịch làm việc** (`/Admin/CaTruc`).
- **Mục đích:** Quản lý kế hoạch phân ca trực cho bác sĩ theo phòng khám và ngày trực; tự động sinh các khung giờ đặt hẹn (slot 15 phút).
- **Thành phần & Thao tác:**
  - Bộ chọn ngày trực để xem danh sách ca làm việc.
  - Nút **Tạo ca trực mới** (`/Admin/TaoCaTruc`): Chọn Bác sĩ, Phòng khám, Ngày trực, Giờ bắt đầu ca (ví dụ `07:30`), Giờ kết thúc ca (ví dụ `11:30`), Thời lượng mỗi khung giờ (`15 phút`). Khi lưu, hệ thống **tự động cắt và sinh ra 16 khung giờ** tương ứng trong bảng `KhungGio`.
  - Nút **Xem chi tiết khung giờ** (`/Admin/KhungGioDetail`): Xem trạng thái từng slot (`Trong`, `DaDat`, `Khoa`). Quản trị viên có thể chủ động bấm **Khóa slot** (nếu bác sĩ bận đột xuất) hoặc **Mở slot**.
  - Nút **Xóa ca trực**: Chỉ cho phép xóa khi ca trực chưa có khung giờ nào phát sinh phiếu đặt hẹn của bệnh nhân.

---

### 5.4 Nhóm Danh mục cơ sở: Chuyên khoa, Phòng khám, Bác sĩ

#### A. Chuyên khoa (`/Admin/ChuyenKhoa`)
- **Mục đích:** Quản lý danh mục 10 chuyên khoa của phòng khám.
- **Thao tác:** Xem danh sách, Thêm mới (`TaoChuyenKhoa`), Sửa (`SuaChuyenKhoa`), Khóa/Mở khóa hoặc Xóa chuyên khoa (ràng buộc: không được xóa chuyên khoa đang có phòng khám hoặc bác sĩ liên kết).

#### B. Phòng khám (`/Admin/PhongKham`)
- **Mục đích:** Quản lý danh mục 10 phòng khám thực tế (Phòng 101 -> Phòng 110).
- **Thao tác:** Quản lý tên phòng, vị trí tầng/khu vực và chuyên khoa phụ trách của phòng.

#### C. Bác sĩ (`/Admin/BacSi`)
- **Mục đích:** Quản lý danh sách bác sĩ làm việc tại phòng khám.
- **Thao tác:** Thêm mới hồ sơ bác sĩ kèm liên kết tài khoản đăng nhập, gán học vị (`BS.CKI`, `ThS.BS`, `BS.CKII`), chuyên khoa và số điện thoại liên lạc.

---

### 5.5 Nhóm Hệ thống: Quản lý tài khoản (`/Admin/TaiKhoan`)
- **Đường dẫn:** Menu Sidebar -> Nhóm **Hệ thống** -> Bấm **Quản lý tài khoản** (`/Admin/TaiKhoan`).
- **Mục đích:** Quản trị tập trung toàn bộ tài khoản người dùng của phòng khám, phân định rõ ràng giữa nhóm nhân sự vận hành và nhóm bệnh nhân.
- **Hệ thống 3 Tab chuyển đổi linh hoạt:**
  - **Tab 1: Bác sĩ & Lễ tân (`?nhom=NhanSu` - Mặc định khi mở từ Sidebar):** Hiển thị danh sách tài khoản thuộc vai trò `Admin`, `BacSi`, `LeTan`. Tích hợp bộ nút lọc nhanh theo vai trò: `Tất cả nhân sự`, `Bác sĩ`, `Lễ tân`, `Quản trị viên`.
  - **Tab 2: Bệnh nhân (`?nhom=BenhNhan`):** Hiển thị danh sách tài khoản của bệnh nhân đăng ký sử dụng hệ thống.
  - **Tab 3: Tất cả (`?nhom=TatCa`):** Xem toàn bộ tài khoản trong hệ thống.
- **Thao tác quản trị tài khoản:**
  - Nút **Tạo tài khoản** (`/Admin/TaoTaiKhoan`): Tạo tài khoản mới, chọn vai trò và đặt mật khẩu khởi tạo.
  - Nút **Khóa**: Khóa quyền đăng nhập của tài khoản vi phạm (chuyển trạng thái `BiKhoa`). Hệ thống có cơ chế bảo vệ an toàn: **Tuyệt đối không cho phép khóa tài khoản admin gốc**.
  - Nút **Mở khóa**: Khôi phục trạng thái `HoatDong` cho tài khoản.

---

## 6. Các Cơ Chế Chạy Ngầm, An Toàn & Bảo Mật Hệ Thống

### 6.1 Tiến trình quét ngầm tự động `VangHenBackgroundService`
- **Nguyên lý hoạt động:** Được cấu hình chạy dưới dạng `BackgroundService` của ASP.NET Core, tự động kích hoạt ngay khi máy chủ web khởi động.
- **Chu kỳ quét:** Tự động thực thi mỗi **5 phút/lần** (chu kỳ nền).
- **Nhiệm vụ kép:**
  1. **Quét vắng hẹn:** Truy vấn toàn bộ các phiếu hẹn trong ngày có trạng thái `ChoXacNhan` hoặc `DaXacNhan` mà giờ hẹn đã trôi qua quá **30 phút** nhưng bệnh nhân chưa check-in. Tự động chuyển trạng thái phiếu sang `VangHen`, tăng biến đếm `SoLanVangHen` của bệnh nhân. Nếu `SoLanVangHen >= 2`, cột tính toán `CoCanhBao` tự động kích hoạt cờ đỏ trên CSDL.
  2. **Gửi nhắc lịch ngày mai:** Quét các phiếu hẹn của ngày hôm sau (`NgayTruc == Today + 1`) có cờ `GuiNhacLich = false` để mô phỏng gửi tin nhắn/email nhắc bệnh nhân chuẩn bị giờ khám.

---

### 6.2 Cơ chế chống đặt trùng khung giờ (Optimistic Concurrency)
- **Vấn đề giải quyết:** Khi có 2 hoặc nhiều bệnh nhân cùng mở một khung giờ trống trên màn hình và bấm nút "Xác nhận đặt lịch" tại cùng một tích tắc.
- **Giải pháp kỹ thuật:** Bảng `KhungGio` được trang bị trường `PhienBanDong` (`rowversion` / `timestamp` trong SQL Server). Khi bệnh nhân mở form xác nhận, chuỗi `PhienBanDong` được mang theo dạng ẩn. Khi lưu vào CSDL, Entity Framework Core sẽ so sánh:
  $$ \text{WHERE } MaKhungGio = @id \text{ AND } PhienBanDong = @version $$
- Nếu đã có giao dịch khác can thiệp trước làm thay đổi phiên bản dòng, hệ thống phát sinh ngoại lệ `DbUpdateConcurrencyException`, lập tức hủy giao dịch và thông báo rõ ràng cho bệnh nhân sau: *"Khung giờ khám vừa được người khác giữ chỗ, vui lòng chọn khung giờ khác"*.

---

### 6.3 Phân quyền truy cập dựa trên vai trò (Role-Based Access Control - RBAC)
Hệ thống thiết lập hàng rào bảo vệ đa lớp qua thuộc tính `[Authorize(Roles = "...")]`:

| Không gian URL | Quyền hạn cho phép (`Roles`) | Hành vi khi vi phạm quyền truy cập |
| :--- | :--- | :--- |
| **`/Admin/*`** | Duy nhất vai trò **`Admin`** | Bệnh nhân / Lễ tân / Bác sĩ cố tình truy cập sẽ lập tức bị chặn, trả mã HTTP **`302`** chuyển hướng về trang báo lỗi `/TaiKhoan/TuChoiTruyCap` (Access Denied) hoặc trang Đăng nhập. |
| **`/LeTan/*`** | Vai trò **`Admin`** hoặc **`LeTan`** | Bệnh nhân và Bác sĩ không có thẩm quyền vào quầy tiếp đón sẽ bị từ chối truy cập. |
| **`/BacSi/*`** | Vai trò **`Admin`** hoặc **`BacSi`** | Bệnh nhân và Lễ tân không thể can thiệp vào nghiệp vụ khám bệnh của Bác sĩ. |
| **`/DatLich/*`** | **Công khai** (Khách vãng lai hoặc Bệnh nhân) | Mọi người dùng đều có thể truy cập để thực hiện đặt lịch và tra cứu. |

---

### 6.4 Bảo mật dữ liệu & Xác thực mật khẩu
- Mật khẩu của toàn bộ tài khoản (Admin, Bác sĩ, Lễ tân, Bệnh nhân) đều được mã hóa bằng thuật toán băm chậm **BCrypt** kèm muối ngẫu nhiên (salt), chống hoàn toàn các hình thức tấn công vét cạn (brute-force) hoặc tra cứu bảng cầu vồng (rainbow table).
- Toàn bộ các thao tác gửi dữ liệu làm thay đổi trạng thái (POST, PUT, DELETE) đều được bảo vệ bởi **Anti-Forgery Token** chống tấn công giả mạo yêu cầu chéo trang (CSRF).
