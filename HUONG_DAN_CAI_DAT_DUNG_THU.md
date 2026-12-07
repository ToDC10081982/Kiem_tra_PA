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
3. Mở trình duyệt (Chrome/Edge/Firefox), vào địa chỉ: **http://localhost:8090/**

### Đăng nhập lần đầu

- Tên đăng nhập: `admin`
- Mật khẩu: `Admin@123`
- **Đổi mật khẩu ngay** sau khi vào (menu Tài khoản).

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

## Góp ý / báo lỗi

Mọi góp ý về giao diện, quy trình, tiêu chí đánh giá — gửi trực tiếp cho người phụ trách dự án (docongto). Khi báo lỗi, chụp màn hình lỗi kèm mô tả bạn đang làm gì thì bị lỗi, để xử lý nhanh hơn.
