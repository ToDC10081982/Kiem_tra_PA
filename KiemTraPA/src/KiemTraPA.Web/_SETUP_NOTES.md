# Ghi chú thiết lập dự án KiemTraPA.Web (Agent A)

File này KHÔNG phải tài liệu nghiệp vụ — chỉ là hướng dẫn kỹ thuật để mở project
trong Visual Studio 2019 và những điểm cần người khác (hoặc agent khác) kiểm tra lại.

## 1. Loại project đã chọn

`KiemTraPA.Web.csproj` được viết tay dạng **ASP.NET MVC 5 Web Application Project**
(không phải Web Site Project) vì đây là mô hình chuẩn, tương thích tốt nhất với quy ước
4-file-module (DataAccess/Models/Controller/View) và với `packages.config` (NuGet
style cũ, không SDK-style) — phù hợp VS2019 + .NET Framework 4.6.

File `.csproj` này được viết **bằng text editor ngoài IDE**, không phải do VS2019
sinh ra, nên:

1. **Khi mở `KiemTraPA.sln` lần đầu trong VS2019**, project có thể hiện cảnh báo nhẹ
   hoặc thiếu một số metadata mà VS tự sinh (ví dụ GUID flavor, DevelopmentServerPort).
   Có thể bỏ qua hoặc để VS tự ghi đè khi Save.
2. **Mọi file mới do các agent khác tạo** (Controller/View/Model/DataAccess của module
   của họ) sẽ KHÔNG tự xuất hiện trong project vì `.csproj` không dùng wildcard include
   (dự án .NET Framework cũ không hỗ trợ wildcard mặc định). Sau khi tạo file bằng
   text editor, phải mở Solution Explorer trong VS2019 → bật "Show All Files" → chuột
   phải vào file/folder mới → **"Include In Project"** (tương đương "Add Existing
   Item"). Nếu không làm bước này, file tồn tại trên đĩa nhưng KHÔNG được build.
3. **Restore NuGet packages** ngay sau khi mở solution: chuột phải Solution →
   "Restore NuGet Packages" (hoặc Package Manager Console: `Update-Package -reinstall`).
   `packages.config` đã khai báo đủ các package cần: Microsoft.AspNet.Mvc,
   Microsoft.AspNet.Razor, Microsoft.AspNet.WebPages, Microsoft.AspNet.Web.Optimization,
   WebGrease, Antlr, Newtonsoft.Json, ClosedXML (+ DocumentFormat.OpenXml,
   ExcelNumberFormat), Microsoft.CodeDom.Providers.DotNetCompilerPlatform.
   Version ghi trong `packages.config`/HintPath của `.csproj` là **giả định tại thời
   điểm viết code** — môi trường này không có mạng/NuGet để resolve phiên bản thật,
   nên sau khi restore, nếu VS cài phiên bản khác, **phải tự sửa lại HintPath** trong
   `.csproj` (hoặc để VS tự sửa khi build báo lỗi thiếu reference).
4. **Bootstrap 5 / Chart.js / DataTables / Select2 / jQuery**: nhúng trực tiếp qua CDN
   trong `_Layout.cshtml` (KHÔNG qua NuGet/LibMan), theo đúng chỉ đạo chung. Các thẻ
   `<script>/<link>` CDN KHÔNG có thuộc tính `integrity` (SRI hash) vì môi trường này
   không truy cập được Internet để lấy hash chính xác — nếu môi trường production có
   yêu cầu SRI, cần tự lấy hash chính thức từ cdnjs trước khi thêm.

## 2. Database

- `database\01_schema.sql`: tạo 12 bảng. Chạy trước tiên trên SQL Server đã tạo sẵn
  database tên `KiemTraPA` (câu `IF DB_ID(...) IS NULL` chỉ cảnh báo, không tự tạo DB).
- `database\02_seed_core.sql`: seed 1 dòng DonVi mẫu (PTC1). KHÔNG seed tài khoản admin
  bằng SQL — tài khoản admin được tự sinh lúc `Application_Start` (xem mục 3).
- `database\10_sp_core.sql`: 6 stored procedure core (DonVi, TaiKhoan, NhatKyThaoTac).
- Thứ tự chạy: `01_schema.sql` → `10_sp_core.sql` → `02_seed_core.sql`.
- Các module khác (PhuongAn, TieuChi, DanhGia, DoiCongTac...) tự viết SP riêng trong
  file riêng (ví dụ `database\20_sp_phuongan.sql`), KHÔNG sửa `01_schema.sql`.

## 3. Tài khoản Admin mặc định

`Cls_ConnData.BootstrapAdminIfEmpty()` được gọi trong `Global.asax.cs ->
Application_Start()`. Nếu bảng `TaiKhoan` đang rỗng, tự tạo:

- Tên đăng nhập: `admin`
- Mật khẩu: không có mặc định — lấy từ biến môi trường `KIEMTRAPA_ADMIN_PASSWORD` (≥ 8 ký tự) hoặc tệp một lần `App_Data\admin_mat_khau_lan_dau.txt`; bắt buộc đổi ở lần đăng nhập đầu.
- Vai trò: `Admin`

**PHẢI đổi mật khẩu này ngay sau khi triển khai lần đầu.** Hash dùng PBKDF2
(`Rfc2898DeriveBytes`, 100000 vòng) qua `ClaimsHelper.Hash`/`GenerateSalt` — cùng một
hàm dùng lúc đăng nhập, nên không bao giờ lệch thuật toán.

Nếu kết nối CSDL lỗi (chưa chạy schema/SP, sai connection string) lúc khởi động,
`BootstrapAdminIfEmpty` chỉ ghi log (`App_Data\Logs`) và KHÔNG làm sập ứng dụng —
nhưng khi đó sẽ không có tài khoản nào để đăng nhập, cần tự kiểm tra log.

## 4. Những điểm CẦN người khác / bước sau kiểm tra lại

1. **machineKey trong `Web.config` là placeholder** — bắt buộc tự generate lại
   (validationKey/decryptionKey) cho từng môi trường trước khi lên production, không
   dùng chung giữa Dev/Test/Production, không commit key thật vào source control.
2. **Connection string `KiemTraPAConnection` trong `Web.config` là placeholder**
   (`Data Source=.;Initial Catalog=KiemTraPA;Integrated Security=True`) — đổi cho đúng
   server/database/tài khoản SQL thật khi deploy.
3. **Phiên bản NuGet package** trong `packages.config`/HintPath là giả định, cần xác
   nhận lại khi restore thật (xem mục 1.3).
4. **CDN không có SRI hash** (xem mục 1.4) — nếu cần tăng cường an toàn, lấy hash
   chính thức từ cdnjs.cloudflare.com trước khi lên production.
5. **DonViController / TaiKhoanController đầy đủ CRUD tài khoản**: `DonViController`
   đã có CRUD đơn giản (Index/GetList/Save/ToggleHieuLuc). Riêng **TaiKhoanController**
   (quản trị người dùng, danh sách/tạo/khóa tài khoản) CHƯA được tạo trong phạm vi Agent
   A — menu sidebar đã có link tới `TaiKhoan/Index` nhưng controller/view chưa tồn tại,
   agent/người phụ trách quản trị người dùng cần tự bổ sung (DataAccess/Model đã có sẵn
   `Cls_sqlTaiKhoan`/`TaiKhoanEntity`/`TaoTaiKhoanViewModel` để tái sử dụng).
6. **Các controller khác trong menu sidebar** (`Dashboard`, `PhuongAn`, `DoiCongTac`,
   `DanhGia`, `TieuChi`, `VanBanQuyDinh`, `BaoCao`) đều do các agent khác phụ trách —
   chưa tồn tại trong phạm vi Agent A. Trước khi chạy ứng dụng lần đầu, route mặc định
   `Dashboard/Index` sẽ lỗi 404 cho tới khi agent phụ trách Dashboard tạo controller đó.
7. **ClsExcel.cs** dùng API điển hình của ClosedXML (`XLWorkbook`, `Worksheets.Add`,
   `Cell(r,c).Value`, `SaveAs(stream)`) dựa trên hiểu biết chung về thư viện — vì không
   build thử được trong môi trường này, cần build thật (sau khi NuGet restore) để xác
   nhận API khớp đúng phiên bản ClosedXML cài được.
8. **Web Application Project vs Web Site Project**: nếu nhóm thực tế muốn dùng kiểu
   Web Site Project (không cần `.csproj`, không cần "Add Existing Item" mỗi lần thêm
   file), cần bàn lại — hiện tại đã chọn Web Application Project vì khớp tốt hơn với
   quy ước 4-file-module và `packages.config`.
