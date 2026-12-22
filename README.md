# Việt hóa Phasmophobia

Bản dịch tiếng Việt không chính thức cho **Phasmophobia v0.21.0.0** (PC).
Thực hiện: **25020554-PhMinhDuc**

## Có gì

- Dịch gần như toàn bộ menu, cửa hàng, sổ tay, nhiệm vụ, hướng dẫn, trang phục và sự kiện.
- Thêm chữ tiếng Việt cho 14 font của game, gồm font viết tay, font cửa hàng và font thẻ ID.
- Tự sao lưu trước khi cài, có nút khôi phục bản gốc.

Giữ tiếng Anh: tên các loại ma, câu nói dùng cho nhận diện giọng nói (Spirit Box, Ouija, Monkey Paw), điều khoản pháp lý và các đoạn truyện của sự kiện Alan Wake.

## Cài đặt

1. Tải `VietHoa-Phasmophobia.exe` ở mục [Releases](../../releases/latest).
2. Đặt file vào thư mục game, cùng chỗ với `Phasmophobia.exe`.
3. Tắt hẳn game, mở file và bấm **Cài Việt hóa**.
4. Vào game và để ngôn ngữ là **English**. Bản Việt hóa thay cho tiếng Anh.

File `.exe` chưa có chữ ký số nên Windows có thể hiện cảnh báo. Nếu không yên tâm, bạn có thể xem mã nguồn trong `src` và tự build.

## Khôi phục bản gốc

Tắt game, mở lại file `.exe` và bấm **Khôi phục bản gốc**. Đừng xóa thư mục `VietHoa_Backup`, bản sao lưu nằm ở đó.

**Trước khi cập nhật game, hãy khôi phục bản gốc.** Bộ cài sẽ từ chối ghi nếu file game không đúng phiên bản v0.21.0.0.

## Lưu ý

- Bộ cài có sửa file dữ liệu của game. Chưa rõ việc này có ảnh hưởng khi chơi online hay không, bạn tự cân nhắc rủi ro.
- Một phần chữ của ngôn ngữ Hy Lạp trong game bị thay bằng tiếng Anh để giữ nguyên dung lượng bảng chữ. Khôi phục sẽ trả lại như cũ.

## Tự build

Cần Windows có sẵn .NET Framework 4, không cần cài thêm gì:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

- `src/VietHoa.cs`: mã nguồn bộ cài
- `src/patch.bin.gz`: gói vá, gồm chữ tiếng Việt, hình chữ mới và lệnh chép từ file game của người dùng
- `ban-dich/vi.json`: nội dung bản dịch, để đọc và góp ý. Sửa file này không tự đổi gói vá.

## Bản quyền

Dự án của người hâm mộ, không liên kết với Kinetic Games. Phasmophobia thuộc về Kinetic Games. Repo không chứa file game, bạn cần có sẵn game.

Hình chữ mới dựa trên các font Roboto (Apache 2.0), Caveat và Liberation Sans (SIL OFL 1.1).
