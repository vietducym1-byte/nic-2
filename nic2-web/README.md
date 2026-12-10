# NIC-2 Web (bản test, theme Simple Glass)

## Đưa lên wasmer.io (không cần CLI)
1. Đăng nhập wasmer.io, vào trang tạo app mới (Deploy an app).
2. Ở ô "Upload your project", kéo thả file zip này (hoặc thư mục đã giải nén) vào.
3. Đợi deploy xong, mở link app.
Nếu Wasmer không nhận ra site, giải nén zip rồi kéo thả cả thư mục đã giải nén (có `index.html` ở gốc).

## Mở khóa nút Download
1. Bỏ file EXE/APK vào `downloads/` (hoặc dùng link Drive/GitHub).
2. Sửa `config.js`: `status: "ready"` và điền `url`.
3. Upload lại lên Wasmer.
Nếu `status` là "ready" nhưng `url` trống, nút vẫn bị khóa.

## Ghi chú
- Chương 3-4 cố ý hiển thị "???" (không spoil).
- Máy/trình duyệt không hỗ trợ blur sẽ tự dùng nền đặc màu tối.
- Thiết bị không phải Windows/Android: hiện dòng "Thiết bị của bạn chưa được hỗ trợ".
