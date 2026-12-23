# Hướng dẫn cài KiemTraPA lên máy cá nhân để dùng thử

Chào bạn, đây là bản **dùng thử** phần mềm Kiểm tra phương án thi công ANM/ATTT (KiemTraPA). Cài lên máy riêng của mình để xem thử, góp ý — **chưa phải bản chính thức**, dữ liệu bạn nhập vào chỉ nằm trên máy bạn, không ảnh hưởng ai khác. Sau khi mọi người góp ý xong, phần mềm sẽ được đưa lên máy chủ thật để dùng chính thức.

Làm theo đúng thứ tự các bước dưới. Có 2 phần: **cài đặt (làm 1 lần)** và **dùng hằng ngày**.

## Bạn cần gì trước khi bắt đầu

- Máy Windows 10/11 (64-bit), có kết nối Internet lúc cài.
- Quyền Administrator trên máy (hỏi IT nếu máy bạn không có sẵn).
- Có khoảng 6-8 GB dung lượng trống (công cụ build chiếm khá nhiều).
- Toàn bộ thư mục dự án — xin người gửi cho bạn thư mục `Kiem_Tra_PA` (qua USB, chia sẻ mạng, hoặc nén `.zip`), gồm:
  - `KiemTraPA\` (mã nguồn phần mềm)
  - `quy_dinh_ATTT\` (văn bản quy định làm căn cứ)
  - `Du_lieu_PA_mau\` (phương án mẫu để test)
  - `README.md`, `HUONG_DAN_CAI_DAT_DUNG_THU.md` (file này)

Copy nguyên thư mục `Kiem_Tra_PA` vào ổ đĩa nào cũng được trên máy bạn (ví dụ `D:\Kiem_Tra_PA`). Các bước dưới đây dùng đúng cấu trúc thư mục, không quan trọng ổ đĩa/tên thư mục cha.

---

## PHẦN 1 — Cài đặt (chỉ làm 1 lần trên mỗi máy)

### Bước 1. Cài công cụ cần thiết

1. Mở thư mục `Kiem_Tra_PA\KiemTraPA\`.
2. Chuột phải file **`install_prerequisites.ps1`** → **Run with PowerShell**.
   - Nếu Windows chặn không cho chạy file `.ps1` bằng cách double-click, mở PowerShell, gõ `Set-ExecutionPolicy -Scope Process Bypass`, bấm Enter, rồi gõ `.\install_prerequisites.ps1`.
3. Windows sẽ hỏi quyền Administrator (hộp thoại UAC) — bấm **Yes**.
4. Chờ cài xong. Bước này cài 3 thứ: Chocolatey (trình quản lý cài đặt), Visual Studio Build Tools (để biên dịch phần mềm), SQL Server LocalDB (cơ sở dữ liệu riêng cho máy bạn), IIS Express (để chạy thử website). **Có thể mất 10-20 phút** tùy mạng — cứ để chạy, không tắt cửa sổ.
5. Thấy dòng `XONG BUOC CAI CONG CU.` là xong bước này.

### Bước 2. Build phần mềm + tạo cơ sở dữ liệu

1. Đóng cửa sổ PowerShell (Admin) ở Bước 1.
2. Mở PowerShell **bình thường** (không cần Admin), vào thư mục `Kiem_Tra_PA\KiemTraPA\`.
3. Chạy: `.\build_and_setup_db.ps1`
4. Chờ xong (thường 1-2 phút). Thấy dòng `XONG! Chay 'run_iisexpress.bat'...` là xong.

**Nếu bước nào báo lỗi:** chụp màn hình lỗi, gửi cho người phụ trách (xem mục "Góp ý / báo lỗi" ở cuối file).

---

## PHẦN 2 — Dùng hằng ngày

### Mở phần mềm

1. Vào thư mục `Kiem_Tra_PA\KiemTraPA\`, double-click **`run_iisexpress.bat`**.
2. Giữ cửa sổ đen (command prompt) đang mở — đó là phần mềm đang chạy. Đóng cửa sổ này là phần mềm dừng.
3. Mở trình duyệt (Chrome/Edge/Firefox), vào địa chỉ: **http://localhost:8400/** (cổng 8090 thuộc Portal Fault_Analysis)

### Đăng nhập lần đầu

- Tên đăng nhập: `admin`
- Mật khẩu: không có mật khẩu mặc định. Nếu trước lần chạy đầu bạn đặt biến môi trường `KIEMTRAPA_ADMIN_PASSWORD` (≥ 8 ký tự) thì dùng mật khẩu đó; nếu không, ứng dụng sinh mật khẩu ngẫu nhiên và ghi **một lần** vào `src\KiemTraPA.Web\App_Data\admin_mat_khau_lan_dau.txt` (mở tệp này để lấy).
- Lần đăng nhập đầu, ứng dụng **bắt buộc đổi mật khẩu** (trang Đổi mật khẩu); đổi xong tệp `admin_mat_khau_lan_dau.txt` tự bị xóa. Nếu còn tệp này thì xóa tay.

### Thử nghiệm với phương án mẫu

1. Vào **Đội công tác** → tạo 1 đội (ví dụ tên mình, loại "Nội bộ").
2. Vào **Hồ sơ phương án** → tạo hồ sơ mới, chọn đội vừa tạo, điền thông tin, đính kèm file mẫu trong `Du_lieu_PA_mau\`.
3. Vào **Đánh giá** → bắt đầu đánh giá hồ sơ đó. Ở màn hình chấm điểm, bấm nút **"Xem nội dung"** cạnh file đính kèm để đọc nội dung ngay trên trang (không cần mở Word riêng) — rồi chấm từng tiêu chí theo đúng phương án.
4. Thử các màn khác: **Dashboard** (tổng quan), **Báo cáo thống kê**, **Danh mục tiêu chí** (xem toàn bộ 73 tiêu chí ANM/ATTT đang áp dụng).

### Dừng phần mềm

Đóng cửa sổ đen (command prompt) đang chạy `run_iisexpress.bat`, hoặc bấm `Ctrl+C` trong cửa sổ đó rồi gõ `Y`.

---

## Lưu ý quan trọng

- Đây là **bản dùng thử trên máy cá nhân**, dữ liệu chỉ lưu trên máy bạn (không chia sẻ với máy khác, không ai khác xem được hồ sơ bạn nhập). Khi lên máy chủ thật, dữ liệu sẽ được tạo lại từ đầu — **không cần giữ dữ liệu test**, cứ nhập thử thoải mái.
- Bảng phân loại mức vi phạm (Nghiêm trọng/Nặng/Nhẹ) và một số tiêu chí lấy từ tài liệu đào tạo Tier 1 vẫn là **đề xuất**, chưa được Ban KHCN/ATTT xác nhận chính thức — phần mềm có ghi chú rõ ở các trang liên quan.
- Không nhập dữ liệu vận hành thật/nhạy cảm vào bản dùng thử này.

## Bảo mật khi cài (bắt buộc đọc trước khi lên máy chủ)

- **Sao lưu CSDL trước** khi chạy bất kỳ script nâng cấp nào.
- **Script SQL `23_fix_baocao_donvi.sql`** (cần SQL Server 2016 SP1 trở lên vì dùng `CREATE OR ALTER`): chạy **sau 21** và **trước 22/24** trên CSDL đã có. Script này thêm cột `TaiKhoan.PhaiDoiMatKhau`, lọc báo cáo theo đơn vị, chặn tự duyệt, bắt buộc `LastModifiedAt` khi lưu/duyệt và thêm thủ tục "Trả hồ sơ bổ sung". Chưa chạy 23 thì trang Báo cáo sẽ lỗi.
- **machineKey:** `Web.config` không còn khóa cố định (`<machineKey validation="HMACSHA256" decryption="AES" />`, khóa tự sinh theo máy). Nếu chạy nhiều máy chủ sau cân bằng tải, hoặc muốn phiên đăng nhập không mất khi khởi động lại app pool, sinh khóa riêng cho từng môi trường:

  ```powershell
  powershell -ExecutionPolicy Bypass -File KiemTraPA\sinh_machinekey.ps1            # mặc định src\KiemTraPA.Web\Web.config
  powershell -ExecutionPolicy Bypass -File KiemTraPA\sinh_machinekey.ps1 -WebConfig D:\iis\KiemTraPA\Web.config -Force
  ```

  Script tự sao lưu `Web.config` thành `.bak_<thời gian>`, không in khóa ra màn hình. **Không commit** Web.config đã có khóa; ghi khóa trực tiếp trên máy chủ.
- **Cookie qua HTTPS:** khi chạy sau HTTPS, đổi `requireSSL="true"` ở cả `<forms>` và `<httpCookies>` trong `Web.config`.
- **Thư mục văn bản quy định:** appSettings `QuyDinhRootPath` (để trống = `quy_dinh_ATTT` cạnh thư mục dự án). Chỉ mở được tệp `.pdf`, `.docx`, `.pptx` nằm trong thư mục này.
- **Khóa đăng nhập:** sai mật khẩu 5 lần thì tài khoản bị khóa 10 phút (lưu trong bộ nhớ, mất khi khởi động lại app).
- **Tài khoản admin cũ:** nếu CSDL đã có admin tạo bằng mật khẩu mặc định của bản trước, hãy đổi mật khẩu đó ngay (menu Đổi mật khẩu), vì phần mềm không tự bắt đổi tài khoản cũ.

## Tích hợp với Fault_Analysis (cổng 8400, api/fa, khóa)

Phần này dành cho quản trị khi chạy KiemTraPA cùng hệ thống Fault_Analysis (trợ lý LibreChat qua Gateway, Portal nạp hồ sơ). Không cần cho người dùng thử thông thường.

- **Chạy:** `KiemTraPA\run_fa.bat` mở KiemTraPA ở `http://localhost:8400/` (chỉ localhost, không dừng chờ phím, không in thông tin đăng nhập). Cổng 8090 thuộc Portal Fault_Analysis, không dùng cho KiemTraPA khi chạy tích hợp.
- **Cơ sở dữ liệu:** sao lưu trước, rồi chạy `database\22_schema_fa_lien_ket.sql` → `23_fix_baocao_donvi.sql` → `24_sp_fa_api.sql` (thứ tự và bẫy chạy lại script cũ: `database\_THU_TU_CHAY.md`). `build_and_setup_db.ps1`/`setup_iis_and_db.ps1` không còn tự chạy lại `01_schema.sql` trên CSDL đã có dữ liệu.
- **Khóa (hai khóa riêng):** API đọc khóa từ **tệp** (không từ Web.config), tính từ thư mục `src\KiemTraPA.Web`:
  - khóa **Gateway** (trợ lý, chỉ đọc + `POST api/fa/kiem-tra-so-bo`): `Fault_Analysis\Gateway\logs\.khoa_kiemtrapa`, đổi bằng appSettings `FaKhoaFile`;
  - khóa **Portal** (được `POST api/fa/ho-so` nạp hồ sơ): `Fault_Analysis\Gateway\logs\.khoa_kiemtrapa_portal`, đổi bằng appSettings `FaKhoaPortalFile`.
  
  Nguồn gọi (`gateway`/`portal`) do **khóa khớp** quyết định; tiêu đề `X-FA-Nguon` chỉ ghi nhật ký, không dùng để phân quyền. Mỗi khóa ≥ 32 ký tự và hai khóa phải khác nhau; nếu không, mọi lời gọi bị từ chối (401) và nhật ký ghi một dòng lỗi cấu hình (không in khóa). Thiếu tệp khóa Portal thì chỉ tắt đường nạp; thiếu cả hai thì mọi lời gọi 401. Portal phải dùng tệp `.khoa_kiemtrapa_portal`, Gateway dùng `.khoa_kiemtrapa`. Đừng dán khóa vào chat, log hay tài liệu.
- **Không đặt sau reverse proxy:** API chỉ nhận lời gọi từ chính máy (localhost). Yêu cầu có `X-Forwarded-For`, `Forwarded`, `Via` hoặc `X-Real-IP` bị từ chối (403 `khong_ho_tro_proxy`).
- **Máy chủ AI:** chỉ Ollama trong mạng nội bộ; tên máy (không phải IP nội bộ) phải khai trong appSettings `OllamaHostChoPhep` (danh sách cách nhau bởi dấu phẩy, mặc định trống). Tên mô hình có chữ `cloud` bị từ chối.
- **Gán người dùng:** mỗi tài khoản cổng Fault_Analysis phải được quản trị gán tay vào một tài khoản KiemTraPA (cột `TaiKhoan.FaTenDangNhap`). Chưa gán → 403. Vai trò và đơn vị luôn lấy từ tài khoản KiemTraPA đó. Ví dụ (chạy trong SSMS, thay tên thật):

  ```sql
  UPDATE dbo.TaiKhoan SET FaTenDangNhap = N'nguyen.van.a' WHERE TenDangNhap = N'nguyenvana';
  -- Gỡ quyền gọi API: UPDATE dbo.TaiKhoan SET FaTenDangNhap = NULL WHERE TenDangNhap = N'nguyenvana';
  ```

- **Các đường dẫn:** `GET api/fa/health` (không cần khóa), `GET api/fa/ho-so`, `GET api/fa/ho-so/{mã}`, `GET api/fa/tieu-chi`, `GET api/fa/thong-ke?theo=...`, `POST api/fa/ho-so` (chỉ Portal, tạo hồ sơ **Nháp**, bắt buộc `Idempotency-Key`). Không có đường dẫn nào nộp, đánh giá, duyệt, sửa tiêu chí/tài khoản hay xóa. Kết luận chỉ lấy từ đánh giá đã duyệt.
- **Tệp nạp:** tối đa 5 tệp .docx/.doc/.pdf, mỗi tệp ≤ 20 MB; riêng `api/fa` cho cả yêu cầu tới ~105 MB (`<location path="api/fa">` trong `Web.config`), vượt thì trả 413 `{"loi":"tep_qua_lon"}`. Cùng `Idempotency-Key` mà nội dung khác → 409. Tệp không lưu được → 207 `ok:false` (giữ thư mục tạm để xử lý tay).
- **Kiểm thử nhanh:** `py -3.13 KiemTraPA\tests\fa_api_smoke.py --help` (cần SQL Server có dữ liệu thử, xem đầu tệp).

## Góp ý / báo lỗi

Mọi góp ý về giao diện, quy trình, tiêu chí đánh giá — gửi trực tiếp cho người phụ trách dự án (docongto). Khi báo lỗi, chụp màn hình lỗi kèm mô tả bạn đang làm gì thì bị lỗi, để xử lý nhanh hơn.
