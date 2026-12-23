# KiemTraPA — Phần mềm Kiểm tra phương án thi công về An ninh mạng

Phần mềm nội bộ EVNNPT/PTC1. Tài liệu này dành cho:

- **Quản trị IT**: xem mục 2, 3, 4 để cài đặt và triển khai.
- **Lãnh đạo Ban KHCN/ATTT**: xem mục 5, là các điểm còn ở dạng đề xuất hoặc giả định, cần xác nhận trước khi dùng chính thức.

## 1. Giới thiệu

KiemTraPA dùng để kiểm tra phương án thi công và biện pháp an toàn của đội công tác có tuân thủ quy định An ninh mạng / An toàn thông tin (ANM/ATTT) hay không. Phần mềm đối chiếu phương án với bộ tiêu chí rút ra từ QĐ 1118/QĐ-EVN, QĐ 1936/QĐ-EVNNPT, CV 5808/EVNNPT-KHCN và tài liệu đào tạo Tier 1; phân loại mức vi phạm; đưa ra kết luận **Đạt / Đạt có điều kiện / Không đạt** và xuất biên bản đánh giá.

Phạm vi v1: chỉ đánh giá phần ANM/ATTT của phương án. Phần mềm **không** kiểm tra an toàn lao động điện (quy trình an toàn điện) và **không** thay thế việc phê duyệt phiếu công tác.

## 2. Yêu cầu hệ thống

| Thành phần | Yêu cầu |
|---|---|
| Máy chủ ứng dụng | Windows Server có IIS, bật ASP.NET 4.x |
| Nền tảng | .NET Framework 4.6 |
| Cơ sở dữ liệu | SQL Server 2016 trở lên |
| Công cụ build | Visual Studio 2019 (ASP.NET MVC 5, C# 7.3) |
| Trình duyệt người dùng | Trình duyệt hiện đại (Edge, Chrome, Firefox) |

**Gói NuGet phải cài thủ công:**

| Gói | Dùng để | Ghi chú |
|---|---|---|
| `ClosedXML` | Xuất báo cáo thống kê ra Excel | Bắt buộc. Chọn phiên bản tương thích .NET Framework 4.6; NuGet tự kéo theo `DocumentFormat.OpenXml` |
| `Newtonsoft.Json` | Trả dữ liệu JSON cho các màn hình | Cài nếu project báo thiếu tham chiếu |
| `Microsoft.AspNet.Mvc` (5.x), `Microsoft.AspNet.Razor`, `Microsoft.AspNet.WebPages`, `Microsoft.Web.Infrastructure` | Khung ASP.NET MVC 5 | Cài hoặc Restore nếu project báo thiếu tham chiếu |

**Thư viện giao diện qua CDN:** Bootstrap 5, Chart.js, DataTables.net được nạp từ CDN. Máy trạm của người dùng cần truy cập được các địa chỉ CDN này. Nếu mạng nội bộ không ra Internet, phải tải các thư viện về thư mục `Content\` và `Scripts\` rồi sửa đường dẫn trong layout.

## 3. Hướng dẫn cài đặt lần đầu

Thực hiện tuần tự các bước sau.

**Bước 1. Mở solution và nạp file vào project**

1. Mở `KiemTraPA\KiemTraPA.sln` bằng Visual Studio 2019.
2. Trong Solution Explorer, bật **Show All Files**, chọn các file và thư mục chưa thuộc project (`App_Start`, `Helpers`, `Models`, `DataAccess`, `Controllers`, `Views`, `Content`, `Scripts`) rồi chọn **Include In Project**, hoặc dùng **Add → Existing Item**.

Lý do: solution được dựng bằng script bên ngoài IDE, nên một số file đã có trên đĩa nhưng có thể chưa được khai báo trong file `.csproj`. File chưa khai báo sẽ không được biên dịch.

**Bước 2. Tạo cơ sở dữ liệu**

1. Tạo một database trống trên SQL Server (ví dụ `KiemTraPA`).
2. Chạy các script trong thư mục `KiemTraPA\database\` **đúng theo thứ tự số**. Chạy sai thứ tự sẽ lỗi do thiếu bảng hoặc thiếu dữ liệu tham chiếu.

| Thứ tự | File | Nội dung |
|---|---|---|
| 1 | `01_schema.sql` | Tạo bảng |
| 2 | `02_seed_core.sql` | Dữ liệu nền |
| 3 | `03_seed_tieuchi.sql` | Bộ tiêu chí ANM/ATTT |
| 4 | `04_seed_vanban.sql` | Danh mục văn bản quy định |
| 5 | `05_schema_congvan.sql` | Thêm cột công văn 2 cấp (đơn vị gửi, PTC1 duyệt) và `CoGiamSat` vào bảng `PhuongAn` — **phải chạy trước** `14_sp_phuongan.sql` vì SP đó tham chiếu các cột này |
| 6 | `06_schema_snapshot_giamsat.sql` | Thêm cột snapshot mức vi phạm/nội dung tiêu chí vào `DanhGia_ChiTiet`, cột `LastModifiedAt` vào `DanhGia`, thủ tục chống mất dữ liệu khi lưu đồng thời — **phải chạy trước** `15_sp_danhgia.sql` |
| 7 | `10_sp_core.sql` | Thủ tục dùng chung |
| 8 | `11_sp_tieuchi.sql` | Thủ tục Tiêu chí |
| 9 | `12_sp_vanban.sql` | Thủ tục Văn bản quy định |
| 10 | `13_sp_doicongtac.sql` | Thủ tục Đội công tác |
| 11 | `14_sp_phuongan.sql` | Thủ tục Hồ sơ phương án |
| 12 | `15_sp_danhgia.sql` | Thủ tục Đánh giá |
| 13 | `16_sp_dashboard.sql` | Thủ tục Dashboard |
| 14 | `17_sp_baocao.sql` | Thủ tục Báo cáo |
| 15 | `18_sp_taikhoan_bosung.sql` | Thủ tục bổ sung cho màn Quản lý Tài khoản |
| 16 | `19_sp_phuongan_file_bosung.sql` | Thủ tục bổ sung xử lý file đính kèm hồ sơ phương án |
| 17 | `20_seed_tieuchi_cv187.sql` | Bổ sung 16 tiêu chí từ Phụ lục II/III công văn 187/EVNNPT-VTCNTT+KT (tổng 73 → 89 tiêu chí) |

**Sửa lỗi quan trọng (2026-12-06):** 2 script thêm cột (nay là số 5, 6) ban đầu được đặt số 20, 21 — đứng SAU các script thủ tục (10-19) mà chúng bổ sung cột cho. Trên SQL Server, thủ tục tham chiếu cột chưa tồn tại ở bảng ĐÃ CÓ sẽ báo lỗi ngay khi tạo (khác với bảng chưa tồn tại — trường hợp đó mới được hoãn kiểm tra). Nếu cài đặt mới hoàn toàn theo đúng thứ tự số cũ (20, 21 sau cùng) sẽ lỗi ngay ở `14_sp_phuongan.sql`/`15_sp_danhgia.sql`. Đã đổi số thành 05, 06 để chạy trước nhóm thủ tục. Nếu máy nào đã chạy script theo tên cũ (`20_schema_congvan.sql`, `21_schema_snapshot_giamsat.sql`), nội dung không đổi — chỉ đổi tên file, không cần chạy lại.

**Bước 3. Cấu hình chuỗi kết nối**

Mở `KiemTraPA\src\KiemTraPA.Web\Web.config`, sửa connection string tên `KiemTraPAConnection` trỏ tới máy chủ và database vừa tạo. Tài khoản SQL dùng cho ứng dụng chỉ cần quyền đọc/ghi dữ liệu và thực thi thủ tục trên database này; không dùng tài khoản `sa`.

**Bước 4. Cài gói NuGet**

Trong Visual Studio: **Tools → NuGet Package Manager → Manage NuGet Packages for Solution**, cài `ClosedXML` cho project `KiemTraPA.Web`. Cài thêm các gói ở mục 2 nếu project báo thiếu tham chiếu.

**Bước 5. Build, chạy và thiết lập ban đầu**

1. Build solution. Nếu có lỗi biên dịch, xem mục 4.
2. Chạy ứng dụng, đăng nhập bằng tài khoản `admin`, mật khẩu lấy từ biến môi trường `KIEMTRAPA_ADMIN_PASSWORD` hoặc tệp một lần `App_Data\admin_mat_khau_lan_dau.txt` (không có mật khẩu mặc định; bắt buộc đổi ở lần đăng nhập đầu). Tài khoản này được tự tạo ở lần chạy đầu tiên nếu bảng `TaiKhoan` rỗng.
3. **Đổi mật khẩu tài khoản `admin` ngay sau khi đăng nhập lần đầu.** Mật khẩu mặc định được ghi công khai trong tài liệu này, không được để nguyên trên hệ thống đang dùng.
4. Vào **Danh mục Đơn vị** để khai báo các đơn vị thật, thay cho dữ liệu mẫu.

**Cách chạy thử nhanh (dev/test, không cần IIS đầy đủ):** dùng **IIS Express** — chạy dưới chính tài khoản Windows đang đăng nhập nên kết nối LocalDB bình thường, không vướng vấn đề danh tính nêu ở mục 4.4. Cài (1 lần): `choco install iisexpress -y`. Chạy: double-click `KiemTraPA\run_iisexpress.bat`, mở `http://localhost:8400/` (cổng 8090 thuộc Portal Fault_Analysis).

**Khi triển khai lên IIS đầy đủ** (production): publish project `KiemTraPA.Web`, tạo Site và Application Pool cùng tên **`KiemTraPA`** (chạy .NET CLR v4.0 chế độ Integrated), cấu hình HTTPS vì phần mềm dùng Forms Authentication tự dựng (không tích hợp SSO). **Xem mục 4.4 trước khi làm bước này** — AppPool chạy dưới tài khoản ảo riêng, không tự truy cập được LocalDB cá nhân của người dựng máy.

Thư mục `KiemTraPA\` có sẵn 3 file `.bat` để quản lý Site/AppPool IIS đầy đủ qua `appcmd.exe` (chạy với quyền Administrator): `start_checker.bat`, `stop_checker.bat`, `restart_checker.bat`. Nếu đặt tên Site/AppPool trên IIS khác `"KiemTraPA"`, sửa lại biến `SITE_NAME`/`APPPOOL_NAME` ở đầu mỗi file.

## 4. Giới hạn đã biết

1. **Đã build và chạy thử thành công** trên 1 máy dev (Windows 11, VS2022 Build Tools + workload ASP.NET/Web, SQL Server LocalDB, IIS Express). Đã xác nhận (tại thời điểm đó): build sạch (0 lỗi), 73 tiêu chí nạp đúng (nay là **89** sau khi chạy thêm `20_seed_tieuchi_cv187.sql`, **chưa chạy thử lại build+seed mới này**), đăng nhập `admin` (mật khẩu thời đó) hoạt động, cả 8 module chính (Dashboard, Phương án, Đội công tác, Tiêu chí, Văn bản quy định, Đơn vị, Tài khoản, Báo cáo) tải được khi đã đăng nhập. Các lỗi phát hiện trong quá trình build/chạy thử đã được sửa trực tiếp trong mã nguồn (xem danh sách ở mục 4.2–4.5 dưới), **chưa qua kiểm thử nghiệp vụ đầy đủ** (ví dụ: tạo hồ sơ phương án thật, chạy hết luồng đánh giá, xuất biên bản) — nên vẫn cần người dùng thật kiểm tra kỹ trước khi dùng chính thức.
2. **Gói ClosedXML không dùng được.** Phiên bản ClosedXML restore qua NuGet (0.102.2) chỉ có target `netstandard2.0/2.1`, không tương thích .NET Framework 4.6 của dự án. Đã viết lại `Helpers\ClsExcel.cs` dùng trực tiếp `DocumentFormat.OpenXml.Spreadsheet` (đã có sẵn bản net46), bỏ hẳn tham chiếu ClosedXML/ExcelNumberFormat khỏi `.csproj` và `packages.config`.
3. **`Microsoft.CodeDom.Providers.DotNetCompilerPlatform` (Roslyn) không tự copy `bin\roslyn\csc.exe`** khi build ngoài Visual Studio IDE (vì project được dựng bằng tay, không qua NuGet Package Manager). Đã thêm `<Import>` thẳng file `.props` của package vào `KiemTraPA.Web.csproj` để tự copy khi build — không cần làm gì thêm.
4. **LocalDB không dùng được với IIS Site/AppPool đầy đủ theo Windows Authentication mặc định.** Application Pool trên IIS chạy dưới tài khoản ảo riêng (`IIS APPPOOL\<tên pool>`), khác tài khoản Windows của người tạo LocalDB — nên không tự kết nối được (`Cannot create an automatic instance` / lỗi mạng). Tính năng `sqllocaldb share` (dùng chung instance giữa các tài khoản) được thiết kế để giải quyết đúng việc này, nhưng **không hoạt động ổn định trên máy dev đã test** (named pipe của instance chia sẻ không lắng nghe, dù đăng ký registry thành công) — chưa rõ nguyên nhân (có thể đặc thù phiên bản Windows/LocalDB của máy đó). LocalDB cũng **không hỗ trợ SQL Authentication** (chỉ Windows Authentication), nên không dùng cách tạo tài khoản SQL riêng để né vấn đề danh tính. Khuyến nghị khi lên production: dùng **SQL Server (Express/Standard) với TCP + SQL Authentication** (không dùng LocalDB — LocalDB chỉ dành cho máy dev cá nhân), hoặc đặt Application Pool chạy dưới đúng tài khoản Windows sở hữu LocalDB (`appcmd set apppool /processModel.identityType:SpecificUser ...`, cần mật khẩu tài khoản đó). Môi trường dev/test trong tài liệu này dùng **IIS Express** để né hẳn vấn đề này (xem mục 3).
5. **machineKey trong `Web.config` phải tự generate lại** — bản mẫu ban đầu có placeholder không phải hex hợp lệ, gây lỗi "Decryption key specified has invalid hex characters" ngay khi vào trang đăng nhập. Đã sinh key hex hợp lệ cho máy dev đã test; **mỗi môi trường (dev/test/production) phải tự sinh key riêng**, không dùng chung.
6. **Biên bản Word chưa theo chuẩn OpenXML.** Chức năng xuất biên bản dùng kỹ thuật lưu HTML dưới đuôi `.doc`. Microsoft Word mở được và đủ dùng cho v1, nhưng đây không phải file `.docx` chuẩn; định dạng có thể lệch khi mở bằng phần mềm khác.
7. **Đính chính:** mục này trước đây ghi "chưa có AI nào xử lý hồ sơ phương án" — **không chính xác**, phần mềm đã có action `PhanTichAiGoiY` (`PhuongAnController`) gọi một dịch vụ Ollama cục bộ trong mạng nội bộ (`10.6.0.42:11435`, qua `OllamaAnmExtractor.cs`) để gợi ý đọc hồ sơ — đúng chủ trương chạy cục bộ, không đưa dữ liệu ra ngoài mạng nội bộ/lên cloud công khai (QĐ 1118/QĐ-EVN, Phụ lục III mục 10), nhưng action này còn thiếu `[Authorize]` và chưa ghi nhật ký nội dung đã gửi — đang được bổ sung. Người đánh giá vẫn tự đọc và tự chấm từng tiêu chí — phần mềm không tự kết luận thay. Riêng nút "Xem nội dung" trên màn hình Checklist (trích text thuần từ file đính kèm, không gọi AI) không đổi.
   - **Lộ trình đã thống nhất với người dùng:** Giai đoạn 1 (hiện tại) — trích xuất text từ `.docx` có chữ, và PDF có lớp text Unicode sạch. Giai đoạn 1b (mới phát hiện khi đọc hồ sơ mẫu thật — xem CLAUDE.md mục 13.3): một số PDF thật có lớp text nhưng dùng font cũ không-Unicode (TCVN3/VNI) — trích ra chữ rác, KHÔNG phải ảnh scan, cần xử lý riêng (nhận diện và báo "font cũ, chưa hỗ trợ" thay vì hiện chữ rác), khác với OCR. Giai đoạn 2 (sắp tới) — OCR cho phương án **đã ký, dạng scan/ảnh thật** (ví dụ đã xác nhận có file scan 100% không trích được text trong `Du_lieu_PA_mau/`). Hạ tầng PTC1 đã có sẵn **cổng OCR PaddleOCR tại `10.6.0.42:8119`** (header `X-API-Key`) — nên gọi cổng này, không cần tự cài Tesseract — chưa làm ở bước này.
8. **Rủi ro bảo mật/toàn vẹn dữ liệu phát hiện qua review kiến trúc (đang được xử lý):**
   - Thiếu kiểm soát theo đơn vị (`DonViId`) ở `PhuongAnController`, `DashboardController`, `BaoCaoController`, `DoiCongTacController` — chỉ `DanhGiaController` có kiểm tra; một đơn vị có thể xem/sửa/xóa dữ liệu của đơn vị khác.
   - XSS lưu trữ tại `Views/PhuongAn/Form.cshtml` (chuỗi JSON đưa vào `<script>` qua `Html.Raw` không escape `</script>`).
   - Lưu chi tiết đánh giá không nằm trong transaction và không kiểm soát tranh chấp (concurrency) — hai người lưu cùng lúc có thể mất dữ liệu của nhau.
   - Hồ sơ vẫn sửa được nội dung/file khi đang ở trạng thái Chờ đánh giá/Đã đánh giá (chỉ khóa khi Đã duyệt).
   - Biên bản đã duyệt có thể đổi lại mức vi phạm nếu sau đó sửa dữ liệu đội/hệ thống tác động, vì mức không được chụp lại (snapshot) tại thời điểm duyệt.
   - Tiêu chí "Chưa đủ thông tin" chưa tự động trả hồ sơ về trạng thái Nháp/Trả lại như mục 7 của CLAUDE.md yêu cầu.

## 5. Điểm cần Ban KHCN/ATTT xác nhận trước khi dùng chính thức

Các điểm dưới đây là đề xuất hoặc giả định của nhóm xây dựng. Kết quả chấm của phần mềm chỉ nên dùng để tham khảo cho đến khi các điểm này được xác nhận.

| STT | Nội dung | Hiện trạng trong phần mềm | Cần xác nhận |
|---|---|---|---|
| 1 | **Bảng phân loại mức vi phạm** Nghiêm trọng / Nặng / Nhẹ và **quy tắc nâng bậc** (khi hệ thống tác động là OT, HTTT cấp độ cao, vi phạm lặp lại, nhà thầu thực hiện không có giám sát) | Là **đề xuất** suy ra từ Phụ lục III và Phụ lục IV của QĐ 1118/QĐ-EVN. QĐ 1118 và QĐ 1936 chỉ phân loại mức **sự cố** ANM, không phân loại mức **vi phạm** của phương án thi công | Bảng mức và quy tắc nâng bậc có đúng theo mẫu nội bộ nào của EVNNPT/PTC1 không; nếu không có mẫu thì có chấp nhận bảng đề xuất không |
| 2 | **Tiêu chí lấy từ tài liệu đào tạo Tier 1** (nhóm 8.2 trong đặc tả) | Được gắn cờ "Đề xuất" trong hệ thống, vì chưa đối chiếu được hết với số điều/khoản gốc của QĐ 1118 và QĐ 1936 | Rà soát từng tiêu chí, bổ sung điều khoản căn cứ hoặc loại bỏ, trước khi dùng để chấm chính thức |
| 3 | **Phạm vi v1** | Giả định bao gồm cả IT và OT, cả đội nội bộ và nhà thầu | Phạm vi thực tế có hẹp hơn không (ví dụ chỉ OT: TBA, rơ le, SCADA) |
| 4 | **Vai trò người dùng** | Ba vai trò `Admin`, `NguoiDanhGia`, `LanhDaoDuyet` là giả định kỹ thuật ban đầu | Đơn vị nào thực hiện đánh giá (phòng ATTT, kỹ thuật hay an toàn) và ai duyệt kết luận cuối |
| 5 | **Văn bản hết hiệu lực được QĐ 1936 viện dẫn** (QĐ 1828/QĐ-EVN, NĐ 53/2022) | Phần mềm chỉ lấy phần yêu cầu kỹ thuật của QĐ 1936, không dùng các văn bản đã hết hiệu lực này làm căn cứ pháp lý | Xác nhận cách xử lý này là phù hợp |
| 6 | ~~Quan hệ QĐ 717/QĐ-EVN ↔ QĐ 1118/QĐ-EVN~~ | **Đã xác nhận (2026-12-06):** 717 là quy định cũ; phương án dẫn 717 vì được lập trước khi 1118 có hiệu lực | Dùng 1118 làm căn cứ đánh giá cho mọi phương án, kể cả phương án lập trước 1118; không chấm "dẫn căn cứ cũ" là vi phạm |
| 7 | **Cấu trúc 1 công văn — nhiều trạm/địa điểm** | Hồ sơ thật thường gộp nhiều TBA trong 1 công văn (ví dụ 7 TBA/1 công văn ở Ninh Bình); v1 chỉ mô hình 1 phương án = 1 địa điểm | Xác nhận có cần tách bảng `PhuongAn_DiaDiem` và chấm riêng từng TBA hay không trước khi sửa cấu trúc dữ liệu |

Bộ tiêu chí lưu trong cơ sở dữ liệu (bảng `TieuChi`), không cố định trong mã nguồn, nên có thể điều chỉnh sau khi Ban xác nhận mà không phải sửa chương trình.

## 6. Cấu trúc module

Tên controller dưới đây đã đối chiếu với thư mục `src\KiemTraPA.Web\Controllers\` thực tế trên đĩa.

| Module | Chức năng | Controller chính |
|---|---|---|
| Đăng nhập, tài khoản | Forms Authentication, đổi mật khẩu, phân vai trò | `AccountController` |
| Dashboard | Tổng quan số hồ sơ, kết luận, vi phạm theo mức | `DashboardController` |
| Đội công tác | Quản lý đội, đội trưởng, loại đội (nội bộ / nhà thầu) | `DoiCongTacController` |
| Hồ sơ phương án | Danh sách có bộ lọc; nhập/sửa thông tin đội, ngày giờ thực hiện, kế hoạch các bước, thông tin ANM khai báo, file đính kèm | `PhuongAnController` |
| Danh mục Tiêu chí | Bộ tiêu chí ANM/ATTT, điều khoản căn cứ, nguồn áp dụng, mức mặc định, cờ Đề xuất, phiên bản | `TieuChiController` |
| Văn bản quy định | Danh mục văn bản căn cứ | `VanBanQuyDinhController` |
| Đánh giá phương án | Checklist, tính mức vi phạm và nâng bậc, kết luận, duyệt, xuất biên bản | `DanhGiaController` |
| Báo cáo thống kê | Thống kê theo đơn vị, đội, nhóm vi phạm, thời gian; xuất Excel | `BaoCaoController` |
| Danh mục Đơn vị | Khai báo đơn vị | `DonViController` |
| Quản lý Tài khoản | Tạo tài khoản, phân vai trò/đơn vị, khóa/mở khóa, đặt lại mật khẩu | `TaiKhoanController` |
| API tích hợp Fault_Analysis | `api/fa/*` máy-gọi-máy cho Gateway trợ lý (đọc) và Portal (nạp hồ sơ Nháp); khóa đọc từ tệp, chỉ localhost | `FaApiController` |

**Tích hợp với Fault_Analysis (cổng 8400, api/fa, khóa):** chạy `KiemTraPA\run_fa.bat` (cổng 8400), sao lưu CSDL rồi chạy `database\22_schema_fa_lien_ket.sql` → `23_fix_baocao_donvi.sql` → `24_sp_fa_api.sql` (xem `database\_THU_TU_CHAY.md`), gán `TaiKhoan.FaTenDangNhap` cho từng người. Hai khóa riêng: Gateway `Gateway\logs\.khoa_kiemtrapa` (đọc, kiểm tra sơ bộ), Portal `Gateway\logs\.khoa_kiemtrapa_portal` (nạp hồ sơ); nguồn gọi lấy theo khóa, không theo `X-FA-Nguon`; không đặt sau reverse proxy. Chi tiết ở mục cùng tên trong `HUONG_DAN_CAI_DAT_DUNG_THU.md`.

Mỗi module theo mẫu 4 file: `DataAccess`, `Models`, `Controller`, `View`. Thủ tục SQL tương ứng nằm trong `database\` (xem bảng ở mục 3, bước 2).

## 7. Ghi chú phiên bản

Outline v0.1 — xem `CLAUDE.md` tại gốc dự án để biết đặc tả đầy đủ.
