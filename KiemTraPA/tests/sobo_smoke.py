#!/usr/bin/env python3
"""Kiểm thử khói "kiểm tra sơ bộ ATTT một tệp phương án" (POST/GET /api/fa/kiem-tra-so-bo).

Chạy trên máy có KiemTraPA đang chạy (run_fa.bat, cổng 8400), CSDL có bộ tiêu chí (sp_TieuChi_GetActive)
và Ollama nội bộ (OllamaHost trong Web.config) đang mở. Cần:
  - tài khoản A vai trò NguoiDanhGia (hoặc Admin) đã gán FaTenDangNhap (--nguoi-a);
  - (tùy chọn) tài khoản B khác (--nguoi-b) để thử lấy job của người khác -> 404;
  - (tùy chọn) tài khoản vai trò khác Admin/NguoiDanhGia (--nguoi-khong-quyen) -> 403.

Ví dụ:
  py -3.13 sobo_smoke.py --nguoi-a thu.a --nguoi-b thu.b --tep "..\\..\\Du_lieu_PA_mau\\T500TT- PAHT ket noi tin hieu GW ATS-B01-bs tin hieu.docx"
  py -3.13 sobo_smoke.py --nguoi-a thu.a --tep phuong_an.docx --khong-cho      # chỉ kiểm tra nhận job, không chờ xong

Khóa đọc từ tệp (--khoa-file, mặc định Fault_Analysis\\Gateway\\logs\\.khoa_kiemtrapa); không in khóa.
KHÔNG in nội dung tệp hay trích dẫn (chỉ đếm). Chỉ dùng thư viện chuẩn.
"""
import argparse
import json
import os
import sys
import time
import urllib.error
import urllib.request
import uuid

DEFAULT_KHOA = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                             "..", "..", "..", "Gateway", "logs", ".khoa_kiemtrapa"))
KET_QUA_HOP_LE = {"co_bang_chung", "khong_thay_bang_chung", "chua_du_thong_tin", "khong_ap_dung"}
KQ = []


def goi(base, method, path, headers=None, body=None, timeout=60):
    req = urllib.request.Request(base.rstrip("/") + path, data=body, method=method, headers=headers or {})
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r:
            raw, status = r.read(), r.status
    except urllib.error.HTTPError as e:
        raw, status = e.read(), e.code
    try:
        return status, (json.loads(raw.decode("utf-8")) if raw else None)
    except ValueError:
        return status, {"_khong_phai_json": True}


def kiem(ten, ok, chi_tiet=""):
    KQ.append(bool(ok))
    print(("ĐẠT  " if ok else "LỖI  ") + ten + (("  -- " + str(chi_tiet)) if (chi_tiet and not ok) else ""))


def td(khoa, nguoi, nguon="gateway", extra=None):
    h = {"X-FA-Khoa": khoa, "X-FA-Nguon": nguon, "X-FA-Nguoi": nguoi}
    h.update(extra or {})
    return h


def multipart(truong, ten_tep, noi_dung, ten_truong_tep="tep"):
    ranh = "----sobo" + uuid.uuid4().hex
    parts = []
    for k, v in truong.items():
        parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"\r\n\r\n" % (ranh, k)).encode("utf-8")
                     + v.encode("utf-8") + b"\r\n")
    parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"; filename=\"%s\"\r\n"
                  "Content-Type: application/octet-stream\r\n\r\n" % (ranh, ten_truong_tep, ten_tep)).encode("utf-8")
                 + noi_dung + b"\r\n")
    parts.append(("--%s--\r\n" % ranh).encode("utf-8"))
    return b"".join(parts), "multipart/form-data; boundary=" + ranh


def post(base, khoa, nguoi, truong, ten_tep, noi_dung, extra=None, ten_truong_tep="tep"):
    body, ctype = multipart(truong, ten_tep, noi_dung, ten_truong_tep)
    h = td(khoa, nguoi, extra=extra)
    h["Content-Type"] = ctype
    return goi(base, "POST", "/api/fa/kiem-tra-so-bo", h, body, timeout=120)


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except (AttributeError, ValueError):
        pass
    ap = argparse.ArgumentParser()
    ap.add_argument("--base", default="http://localhost:8400")
    ap.add_argument("--khoa-file", default=DEFAULT_KHOA)
    ap.add_argument("--nguoi-a", required=True)
    ap.add_argument("--nguoi-b")
    ap.add_argument("--nguoi-khong-quyen")
    ap.add_argument("--tep", required=True, help="tệp .docx/.pdf phương án để thử")
    ap.add_argument("--khong-cho", action="store_true", help="không chờ job xong")
    ap.add_argument("--cho-toi-da", type=int, default=1500, help="giây chờ tối đa (mặc định 25 phút)")
    a = ap.parse_args()

    with open(a.khoa_file, encoding="utf-8") as f:
        khoa = f.read().strip()
    with open(a.tep, "rb") as f:
        du_lieu = f.read()
    ten = os.path.basename(a.tep)

    # 1. Xác thực / kiểm tra đầu vào
    s, d = post(a.base, "sai-khoa", a.nguoi_a, {}, ten, du_lieu)
    kiem("khóa sai -> 401", s == 401, s)
    s, d = post(a.base, khoa, a.nguoi_a, {}, "cu.doc", b"\xd0\xcf\x11\xe0" + b"0" * 100)
    kiem(".doc cũ -> 400 doc_cu_khong_ho_tro", s == 400 and (d or {}).get("loi") == "doc_cu_khong_ho_tro", (s, d))
    s, d = post(a.base, khoa, a.nguoi_a, {}, "gia.pdf", b"khong phai pdf" * 10)
    kiem("magic bytes sai -> 400", s == 400 and (d or {}).get("loi") == "noi_dung_tep_khong_dung_dinh_dang", (s, d))
    s, d = post(a.base, khoa, a.nguoi_a, {"loai_he_thong": "XYZ"}, ten, du_lieu)
    kiem("loai_he_thong sai -> 400", s == 400, (s, d))
    s, d = post(a.base, khoa, a.nguoi_a, {}, ten, du_lieu, ten_truong_tep="file")
    kiem("thiếu trường 'tep' -> 400 thieu_tep", s == 400 and (d or {}).get("loi") == "thieu_tep", (s, d))
    if a.nguoi_khong_quyen:
        s, d = post(a.base, khoa, a.nguoi_khong_quyen, {}, ten, du_lieu)
        kiem("vai trò khác Admin/NguoiDanhGia -> 403", s == 403 and (d or {}).get("loi") == "vai_tro_khong_duoc_kiem_tra", (s, d))

    # 2. Tạo job (cờ để trống -> AI gợi ý) + Idempotency-Key
    key = "sobo-smoke-" + uuid.uuid4().hex[:12]
    s, d = post(a.base, khoa, a.nguoi_a, {}, ten, du_lieu, extra={"Idempotency-Key": key})
    kiem("POST hợp lệ -> 202 {job, trang_thai, so_tieu_chi}", s == 202 and d and d.get("job") and d.get("so_tieu_chi", 0) > 0, (s, d))
    if s != 202:
        return tong_ket()
    job = d["job"]
    s2, d2 = post(a.base, khoa, a.nguoi_a, {}, ten, du_lieu, extra={"Idempotency-Key": key})
    kiem("lặp Idempotency-Key -> cùng job", s2 == 202 and (d2 or {}).get("job") == job, (s2, d2))
    s3, d3 = post(a.base, khoa, a.nguoi_a, {}, ten, du_lieu + b"\0", extra={"Idempotency-Key": key})
    kiem("cùng key, khác nội dung -> 409", s3 == 409, (s3, d3))

    # 3. Quyền sở hữu job
    if a.nguoi_b:
        s, d = goi(a.base, "GET", "/api/fa/kiem-tra-so-bo/" + job, td(khoa, a.nguoi_b))
        kiem("người khác lấy job -> 404", s == 404, s)
    s, d = goi(a.base, "GET", "/api/fa/kiem-tra-so-bo/" + str(uuid.uuid4()), td(khoa, a.nguoi_a))
    kiem("job không tồn tại -> 404", s == 404, s)

    # 4. Chờ kết quả
    bat_dau = time.time()
    while True:
        s, d = goi(a.base, "GET", "/api/fa/kiem-tra-so-bo/" + job, td(khoa, a.nguoi_a))
        if s != 200 or not d:
            kiem("GET job -> 200", False, s)
            return tong_ket()
        td_ = d.get("tien_do") or {}
        print("     ... %s %s/%s (%ds)" % (d.get("trang_thai"), td_.get("da_xu_ly"), td_.get("tong"), time.time() - bat_dau))
        if d.get("trang_thai") != "dang_chay" or a.khong_cho or time.time() - bat_dau > a.cho_toi_da:
            break
        time.sleep(15)

    for k in ("job", "trang_thai", "tien_do", "nguon_van_ban", "canh_bao", "tom_tat", "co_dieu_kien", "tieu_chi", "luu_y", "do_moi", "nguon"):
        kiem("có khóa '%s'" % k, k in d)
    tc = d.get("tieu_chi") or []
    kiem("mọi ket_qua thuộc 4 giá trị (không có Đạt/Không đạt)", all(x.get("ket_qua") in KET_QUA_HOP_LE for x in tc))
    kiem("co_bang_chung luôn có trich_dan <= 300 ký tự",
         all(x.get("trich_dan") and len(x["trich_dan"]) <= 300 for x in tc if x.get("ket_qua") == "co_bang_chung"))
    kiem("khong_thay/chua_du/khong_ap_dung không có trich_dan",
         all(x.get("trich_dan") is None for x in tc if x.get("ket_qua") != "co_bang_chung"))
    tt = d.get("tom_tat") or {}
    kiem("tom_tat khớp danh sách", sum(tt.values()) == len(tc), (tt, len(tc)))
    print("     trạng thái=%s nguồn=%s tóm tắt=%s cờ=%s cảnh báo=%d" % (
        d.get("trang_thai"), d.get("nguon_van_ban"), json.dumps(tt), json.dumps(d.get("co_dieu_kien")), len(d.get("canh_bao") or [])))
    if d.get("trang_thai") == "loi":
        print("     thông báo: %s" % d.get("thong_bao"))
    return tong_ket()


def tong_ket():
    print("Tổng: %d/%d đạt" % (sum(KQ), len(KQ)))
    return 0 if all(KQ) else 1


if __name__ == "__main__":
    sys.exit(main())
