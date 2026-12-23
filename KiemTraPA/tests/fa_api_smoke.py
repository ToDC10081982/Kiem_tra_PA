#!/usr/bin/env python3
"""Kiểm thử khói API máy-gọi-máy KiemTraPA (/api/fa/*) cho Fault_Analysis.

CHƯA chạy được trên máy phát triển hiện tại (không có SQL Server / IIS Express).
Chạy trên máy có KiemTraPA đang chạy (run_fa.bat, cổng 8400) và CSDL đã có:
  - script 22_schema_fa_lien_ket.sql, 24_sp_fa_api.sql;
  - 2 tài khoản KiemTraPA vai trò NguoiDanhGia ở 2 đơn vị KHÁC nhau (A, B), đã gán
    FaTenDangNhap (vd 'thu.a', 'thu.b');
  - (tùy chọn) 1 mã hồ sơ thuộc đơn vị A để thử xem chi tiết chéo đơn vị.

Ví dụ:
  py -3.13 fa_api_smoke.py --nguoi-a thu.a --nguoi-b thu.b --ma-a PA-2026-0001
  py -3.13 fa_api_smoke.py --nguoi-a thu.a --nguoi-b thu.b --cho-phep-ghi   # thêm thử POST (tạo 1 hồ sơ Nháp)

Hai khóa riêng, đọc từ tệp: --khoa-file (khóa Gateway, mặc định
Fault_Analysis\\Gateway\\logs\\.khoa_kiemtrapa) và --khoa-portal-file (khóa Portal, mặc định
...\\.khoa_kiemtrapa_portal). Nguồn gọi do khóa quyết định, X-FA-Nguon chỉ ghi nhật ký.
Không bao giờ in khóa. Chỉ dùng thư viện chuẩn (urllib).
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid

DEFAULT_KHOA = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                             "..", "..", "..", "Gateway", "logs", ".khoa_kiemtrapa"))
DEFAULT_KHOA_PORTAL = DEFAULT_KHOA + "_portal"

KET_QUA = []


def goi(base, method, path, headers=None, body=None, params=None):
    url = base.rstrip("/") + path
    if params:
        url += "?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, data=body, method=method, headers=headers or {})
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            raw = r.read()
            status = r.status
    except urllib.error.HTTPError as e:
        raw = e.read()
        status = e.code
    try:
        data = json.loads(raw.decode("utf-8")) if raw else None
    except ValueError:
        data = {"_khong_phai_json": raw[:200].decode("utf-8", "replace")}
    return status, data


def kiem(ten, dieu_kien, chi_tiet=""):
    KET_QUA.append((ten, bool(dieu_kien)))
    print(("ĐẠT  " if dieu_kien else "LỖI  ") + ten + (("  -- " + chi_tiet) if (chi_tiet and not dieu_kien) else ""))


def tieu_de(khoa, nguoi, nguon=None):
    # nguon: chỉ để thử rằng X-FA-Nguon KHÔNG ảnh hưởng quyền (nguồn lấy theo khóa).
    h = {"X-FA-Khoa": khoa}
    if nguon is not None:
        h["X-FA-Nguon"] = nguon
    if nguoi is not None:
        h["X-FA-Nguoi"] = urllib.parse.quote(nguoi, safe="")
    return h


def multipart(truong, tep):
    ranh = "----faapi" + uuid.uuid4().hex
    parts = []
    for k, v in truong.items():
        parts.append(("--" + ranh + "\r\n"
                      'Content-Disposition: form-data; name="%s"\r\n\r\n' % k).encode("utf-8")
                     + v.encode("utf-8") + b"\r\n")
    for i, (ten, noi_dung, ctype) in enumerate(tep):
        parts.append(("--" + ranh + "\r\n"
                      'Content-Disposition: form-data; name="tep%d"; filename="%s"\r\n'
                      "Content-Type: %s\r\n\r\n" % (i, ten, ctype)).encode("utf-8")
                     + noi_dung + b"\r\n")
    parts.append(("--" + ranh + "--\r\n").encode("utf-8"))
    return b"".join(parts), "multipart/form-data; boundary=" + ranh


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except AttributeError:
        pass
    ap =argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--base", default="http://localhost:8400")
    ap.add_argument("--khoa-file", default=DEFAULT_KHOA, help="tệp khóa Gateway")
    ap.add_argument("--khoa-portal-file", default=DEFAULT_KHOA_PORTAL, help="tệp khóa Portal (chỉ khóa này được POST)")
    ap.add_argument("--nguoi-a", required=True, help="tên cổng FA đã gán, đơn vị A")
    ap.add_argument("--nguoi-b", required=True, help="tên cổng FA đã gán, đơn vị B (khác A)")
    ap.add_argument("--ma-a", help="mã hồ sơ thuộc đơn vị A (thử xem chéo)")
    ap.add_argument("--cho-phep-ghi", action="store_true", help="thử POST: tạo 1 hồ sơ Nháp ở đơn vị A")
    a = ap.parse_args()

    try:
        with open(a.khoa_file, "r", encoding="utf-8") as f:
            khoa = f.read().strip()
    except OSError:
        print("Không đọc được tệp khóa (đường dẫn trong --khoa-file).")
        return 2
    if not khoa:
        print("Tệp khóa rỗng.")
        return 2
    try:
        with open(a.khoa_portal_file, "r", encoding="utf-8") as f:
            khoa_p = f.read().strip()
    except OSError:
        khoa_p = ""
    if not khoa_p:
        print("(không có khóa Portal: bỏ qua các ca POST /api/fa/ho-so)")
    elif khoa_p == khoa:
        print("Khóa Portal trùng khóa Gateway: máy chủ sẽ từ chối mọi khóa (401). Tạo lại một trong hai.")
        return 2

    B = a.base

    # 1. health
    s, d = goi(B, "GET", "/api/fa/health")
    kiem("health 200 + dich_vu", s == 200 and d == {"ok": True, "dich_vu": "kiemtrapa"}, "%s %s" % (s, d))

    # 2. sai khóa / thiếu khóa
    s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de("sai-" + uuid.uuid4().hex, a.nguoi_a))
    kiem("401 khi sai khóa", s == 401 and (d or {}).get("loi") == "khoa_sai", "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/ho-so", {"X-FA-Nguoi": a.nguoi_a, "X-FA-Nguon": "gateway"})
    kiem("401 khi thiếu khóa", s == 401, "%s %s" % (s, d))

    # 3. người lạ / thiếu người / nguồn sai
    s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de(khoa, "nguoi.la." + uuid.uuid4().hex[:8]))
    kiem("403 người lạ", s == 403 and (d or {}).get("loi") == "chua_co_tai_khoan_kiemtrapa", "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de(khoa, None))
    kiem("403 thiếu X-FA-Nguoi", s == 403, "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de(khoa, a.nguoi_a, nguon="portal"))
    kiem("X-FA-Nguon bị bỏ qua (GET vẫn 200)", s == 200, "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/ho-so", dict(tieu_de(khoa, a.nguoi_a), **{"X-Forwarded-For": "10.0.0.1"}))
    kiem("403 khi có X-Forwarded-For", s == 403 and (d or {}).get("loi") == "khong_ho_tro_proxy", "%s %s" % (s, d))

    # 4. lọc theo đơn vị A / B (người không phải Admin bị ép đúng đơn vị)
    don_vi = {}
    for nhan, nguoi in (("A", a.nguoi_a), ("B", a.nguoi_b)):
        s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de(khoa, nguoi), params={"gioi_han": "30"})
        ok = s == 200 and isinstance(d, dict) and "ho_so" in d
        kiem("danh sách %s 200" % nhan, ok, "%s %s" % (s, d))
        if not ok:
            continue
        pv = (d.get("pham_vi") or {}).get("don_vi")
        don_vi[nhan] = pv
        kiem("danh sách %s chỉ thuộc đơn vị %s" % (nhan, pv), all(h.get("don_vi") == pv for h in d["ho_so"]))
        kiem("danh sách %s ≤ 30 dòng" % nhan, len(d["ho_so"]) <= 30)
        kiem("kết luận chỉ khi đã duyệt (%s)" % nhan,
             all(h.get("ket_luan") is None for h in d["ho_so"] if not h.get("da_duyet")))
    if "A" in don_vi and "B" in don_vi:
        kiem("A và B khác đơn vị (điều kiện thử)", don_vi["A"] != don_vi["B"], str(don_vi))
        s, d = goi(B, "GET", "/api/fa/ho-so", tieu_de(khoa, a.nguoi_a), params={"don_vi": don_vi["B"] or ""})
        kiem("A gửi ?don_vi=B vẫn bị ép về A",
             s == 200 and all(h.get("don_vi") == don_vi["A"] for h in d.get("ho_so", [])), "%s" % s)

    # 5. chi tiết chéo đơn vị
    if a.ma_a:
        s, d = goi(B, "GET", "/api/fa/ho-so/" + urllib.parse.quote(a.ma_a), tieu_de(khoa, a.nguoi_a))
        kiem("A xem hồ sơ của A: 200", s == 200 and (d or {}).get("ma") == a.ma_a, "%s %s" % (s, d))
        if s == 200:
            kiem("vi_pham ≤ 40, chuỗi ≤ 300", len(d.get("vi_pham", [])) <= 40 and all(
                len(v.get("bang_chung") or "") <= 300 and len(v.get("khuyen_nghi") or "") <= 300
                for v in d.get("vi_pham", [])))
            kiem("không lộ đường dẫn tệp", "App_Data" not in json.dumps(d, ensure_ascii=False))
        s, d = goi(B, "GET", "/api/fa/ho-so/" + urllib.parse.quote(a.ma_a), tieu_de(khoa, a.nguoi_b))
        kiem("B xem hồ sơ của A: 404", s == 404 and (d or {}).get("loi") == "khong_tim_thay", "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/ho-so/KHONG-CO-" + uuid.uuid4().hex[:6], tieu_de(khoa, a.nguoi_a))
    kiem("hồ sơ không tồn tại: 404", s == 404, "%s %s" % (s, d))

    # 6. tiêu chí, thống kê, 404 đường dẫn lạ
    s, d = goi(B, "GET", "/api/fa/tieu-chi", tieu_de(khoa, a.nguoi_a), params={"gioi_han": "100"})
    kiem("tieu-chi 200, ≤ 60", s == 200 and len((d or {}).get("tieu_chi", [])) <= 60, "%s" % s)
    s, d = goi(B, "GET", "/api/fa/thong-ke", tieu_de(khoa, a.nguoi_a), params={"theo": "don_vi"})
    kiem("thong-ke don_vi chỉ đơn vị A", s == 200 and all(
        r.get("nhan") == don_vi.get("A") for r in (d or {}).get("dong", [])), "%s %s" % (s, d))
    s, d = goi(B, "GET", "/api/fa/thong-ke", tieu_de(khoa, a.nguoi_a), params={"theo": "xyz"})
    kiem("thong-ke theo sai: 400", s == 400, "%s" % s)
    s, d = goi(B, "DELETE", "/api/fa/ho-so/PA-2026-0001", tieu_de(khoa, a.nguoi_a))
    kiem("DELETE không có: 404", s == 404, "%s" % s)

    # 7. POST: gateway bị từ chối; thiếu Idempotency-Key; idempotency
    pdf = b"%PDF-1.4\n% fa_api_smoke\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n"
    truong = {
        "ten_doi": "Đội thử API " + uuid.uuid4().hex[:6],
        "ten_cong_viec": "Thử nạp qua API (fa_api_smoke) - xóa sau khi thử",
        "dia_diem": "TBA thử",
        "tu_luc": "2027-01-05T08:00:00",
        "den_luc": "2027-01-05T11:00:00",
        "loai_he_thong": "OT",
        "ke_hoach_tom_tat": "B1 <thử ký tự đặc biệt> & tiếng Việt",
    }
    body, ctype = multipart(truong, [("thu.pdf", pdf, "application/pdf")])
    h = tieu_de(khoa, a.nguoi_a, nguon="portal")
    h.update({"Content-Type": ctype, "Idempotency-Key": "smoke-" + uuid.uuid4().hex})
    s, d = goi(B, "POST", "/api/fa/ho-so", h, body)
    kiem("POST bằng khóa Gateway (dù X-FA-Nguon=portal): 403", s == 403 and (d or {}).get("loi") == "chi_portal_duoc_nap", "%s %s" % (s, d))

    if not khoa_p:
        loi = [t for t, ok in KET_QUA if not ok]
        print("\nTổng: %d kiểm, %d lỗi" % (len(KET_QUA), len(loi)))
        return 1 if loi else 0
    h = tieu_de(khoa_p, a.nguoi_a)
    h.update({"Content-Type": ctype})
    s, d = goi(B, "POST", "/api/fa/ho-so", h, body)
    kiem("POST thiếu Idempotency-Key: 400", s == 400, "%s %s" % (s, d))

    body_sai, ctype_sai = multipart(truong, [("gia.pdf", b"PK\x03\x04 khong phai pdf", "application/pdf")])
    h = tieu_de(khoa_p, a.nguoi_a)
    h.update({"Content-Type": ctype_sai, "Idempotency-Key": "smoke-" + uuid.uuid4().hex})
    s, d = goi(B, "POST", "/api/fa/ho-so", h, body_sai)
    kiem("POST tệp sai magic bytes: 400", s == 400, "%s %s" % (s, d))

    if a.cho_phep_ghi:
        key = "smoke-" + uuid.uuid4().hex
        h = tieu_de(khoa_p, a.nguoi_a)
        h.update({"Content-Type": ctype, "Idempotency-Key": key})
        s1, d1 = goi(B, "POST", "/api/fa/ho-so", h, body)
        kiem("POST lần 1: ok, da_co=false", s1 == 200 and (d1 or {}).get("ok") and (d1 or {}).get("da_co") is False,
             "%s %s" % (s1, d1))
        s2, d2 = goi(B, "POST", "/api/fa/ho-so", h, body)
        kiem("POST lần 2 cùng key: da_co=true, cùng mã",
             s2 == 200 and (d2 or {}).get("da_co") is True and (d2 or {}).get("ma_ho_so") == (d1 or {}).get("ma_ho_so"),
             "%s %s" % (s2, d2))
        body_khac, ctype_khac = multipart(dict(truong, ten_cong_viec=truong["ten_cong_viec"] + " (khác)"),
                                          [("thu.pdf", pdf, "application/pdf")])
        h_khac = tieu_de(khoa_p, a.nguoi_a)
        h_khac.update({"Content-Type": ctype_khac, "Idempotency-Key": key})
        s, d = goi(B, "POST", "/api/fa/ho-so", h_khac, body_khac)
        kiem("cùng key, nội dung khác: 409", s == 409, "%s %s" % (s, d))
        if s1 == 200:
            kiem("sha256 trả về 64 ký tự", all(len(t.get("sha256", "")) == 64 for t in d1.get("tep", [])))
            ma = d1.get("ma_ho_so")
            s, d = goi(B, "GET", "/api/fa/ho-so/" + urllib.parse.quote(ma), tieu_de(khoa, a.nguoi_a))
            kiem("hồ sơ mới ở trạng thái Nhap", s == 200 and d.get("trang_thai") == "Nhap", "%s %s" % (s, d))
            s, d = goi(B, "GET", "/api/fa/ho-so/" + urllib.parse.quote(ma), tieu_de(khoa, a.nguoi_b))
            kiem("B không thấy hồ sơ A vừa nạp: 404", s == 404, "%s" % s)
            h3 = tieu_de(khoa_p, a.nguoi_b)
            h3.update({"Content-Type": ctype, "Idempotency-Key": key})
            s, d = goi(B, "POST", "/api/fa/ho-so", h3, body)
            kiem("B dùng lại key của A: 409, không lộ hồ sơ", s == 409 and "ma_ho_so" not in (d or {}), "%s %s" % (s, d))
            print("Đã tạo hồ sơ thử %s (Nháp) ở đơn vị A: xóa tay sau khi thử nếu cần." % ma)
    else:
        print("(bỏ qua POST tạo hồ sơ: thêm --cho-phep-ghi để thử idempotency)")

    loi = [t for t, ok in KET_QUA if not ok]
    print("\nTổng: %d kiểm, %d lỗi" % (len(KET_QUA), len(loi)))
    return 1 if loi else 0


if __name__ == "__main__":
    sys.exit(main())
