/* ============================================================
   NIC-2 WEB — CẤU HÌNH DOWNLOAD / DOWNLOAD CONFIG
   Khi có file thật: đổi status thành "ready" và điền url.
   When a real build exists: set status to "ready" and fill url.
   - status: "soon"  -> nút bị khóa, ghi "Sắp ra mắt"
   - status: "ready" -> nút mở khóa (CẦN có url, nếu url trống nút vẫn khóa)
   - url: đường dẫn file, ví dụ "downloads/NIC-2.apk" hoặc link Drive/GitHub
   ============================================================ */
window.NIC2_CONFIG = {
  version: "Test 0.1",
  windows: { status: "soon", url: "" },   // file .exe / .zip
  android: { status: "soon", url: "" }    // file .apk
};
