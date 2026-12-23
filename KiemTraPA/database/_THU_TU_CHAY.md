# Thứ tự chạy script SQL — KiemTraPA

**Luôn sao lưu CSDL trước khi chạy bất kỳ script nào trên CSDL đang có dữ liệu**
(`BACKUP DATABASE [KiemTraPA] TO DISK = N'...\KiemTraPA_truoc_nang_cap.bak' WITH COPY_ONLY, INIT`).

## 1. Cài mới (CSDL trống)

Chạy lần lượt theo tên tệp:

```
01_schema.sql  02_seed_core.sql  03_seed_tieuchi.sql  04_seed_vanban.sql
05_schema_congvan.sql  06_schema_snapshot_giamsat.sql
10_sp_core.sql  11_sp_tieuchi.sql  12_sp_vanban.sql  13_sp_doicongtac.sql
14_sp_phuongan.sql  15_sp_danhgia.sql  16_sp_dashboard.sql  17_sp_baocao.sql
18_sp_taikhoan_bosung.sql  19_sp_phuongan_file_bosung.sql  20_seed_tieuchi_cv187.sql
21_sp_danhgia_fix_lastmodifiedat.sql  22_schema_fa_lien_ket.sql
23_fix_baocao_donvi.sql  24_sp_fa_api.sql
```

`build_and_setup_db.ps1` / `setup_iis_and_db.ps1` làm đúng việc này **chỉ khi CSDL chưa có bảng**.
Nếu CSDL đã có bảng `dbo.TaiKhoan`, hai script dừng ở bước SQL, cảnh báo và chỉ chạy lại toàn bộ khi người dùng gõ
`XOA DU LIEU` (01_schema.sql DROP bảng → mất dữ liệu).

## 2. Nâng cấp CSDL đang dùng

Chỉ chạy các script **chưa chạy**, theo thứ tự số. Với bản đã có tới 21, đợt này chạy:

```
22_schema_fa_lien_ket.sql   (bảng FaNap, FaLienKet..., thêm cột FaNap.PayloadSha256 — chạy lại được)
23_fix_baocao_donvi.sql     (sửa 8 SP báo cáo/danh sách: lọc đơn vị, đến ngày, chỉ tính kết luận đã duyệt)
24_sp_fa_api.sql            (SP cho /api/fa/...; cần cột FaNap.PayloadSha256 của 22)
```

Không chạy lại `01`–`06` (DROP/seed lại) trên CSDL có dữ liệu.

## 3. Bẫy: chạy lại script cũ ghi đè bản mới

`10_sp_core.sql`, `15_sp_danhgia.sql`, `17_sp_baocao.sql`, `18_sp_taikhoan_bosung.sql` (và các `1x_sp_*` khác)
dùng DROP + CREATE. Nếu vì lý do gì phải chạy lại một trong các tệp đó, **phải chạy lại ngay sau nó**:

```
21_sp_danhgia_fix_lastmodifiedat.sql → 23_fix_baocao_donvi.sql → 24_sp_fa_api.sql
```

nếu không, bản sửa trong 21/23/24 bị bản cũ ghi đè mà không báo lỗi.

## 4. Sau khi chạy

Khởi động lại ứng dụng IIS (recycle app pool) để xóa bộ nhớ đệm trạng thái.
