# Mèo theo chuột

![Mèo mướp rồi chó Shiba chạy theo chấm laser, vỗ, vồ, lăn và sủa "Gâu!"](docs/demo.gif)

Một bé mèo (hoặc chó Shiba) sống trên màn hình Windows: chạy theo con trỏ chuột, ngồi cạnh khi bạn dừng tay và ngủ khi bạn đi vắng. Bấm chuột xuyên qua được thú cưng nên không cản việc bạn đang làm.

Viết bằng C# thuần với WinForms, hình vẽ hoàn toàn bằng code, không dùng thư viện ngoài.

## Tải và chạy

**[Tải MeoTheoChuot.exe](https://github.com/Monomee/cat-follow-mouse/releases/latest/download/MeoTheoChuot.exe)** (Windows 10/11 64-bit), để vào một thư mục riêng rồi bấm đúp. Không cần cài đặt.

> **Windows hiện bảng xanh "Windows protected your PC"?** Đó là vì file chưa có chữ ký số. Bấm **More info**, rồi bấm **Run anyway**. Thường chỉ phải làm một lần cho mỗi bản tải về.
>
> Trên Windows 11 có bật Smart App Control, app có thể bị chặn hẳn và không có nút bỏ qua.

Chỉ nên tải từ trang này. Nếu muốn chắc chắn, bạn có thể đọc code rồi [tự build](#tự-build). Các bản đã phát hành nằm ở trang [Releases](https://github.com/Monomee/cat-follow-mouse/releases).

Biểu tượng mặt thú cưng nằm ở góc phải thanh tác vụ (có thể trong mũi tên `^`). Bấm chuột phải vào đó để mở menu.

## Thú cưng làm gì

| Bạn làm | Thú cưng làm |
|---|---|
| Di chuột | Chạy theo rồi ngồi cạnh con trỏ |
| Bấm trái / phải / giữa | Vỗ trái / vỗ phải / vồ hai chân |
| Bấm đúp | Nhảy |
| Cuộn chuột | Lăn |
| Lắc chuột nhẹ / mạnh | Được cưng nựng / chóng mặt |
| Đổi âm lượng | Kêu hoặc sủa |
| Windows đang bận (con trỏ xoay) | Ngồi chờ tải |
| Để yên | Ngồi, liếm chân, sau 25 giây thì ngủ |

## Menu

- **Chọn thú:** Mèo đen, Mèo mướp, Mèo trắng, Mèo Xiêm, Chó Shiba
- **Kích thước:** Nhỏ, Vừa, To, Rất to
- **Tốc độ đuổi:** Bình thường, Nhanh, Rất nhanh, Bám sát con trỏ
- **Động tác:** cho thú cưng diễn thử từng động tác
- **Con trỏ thành chấm laser:** đổi con trỏ Windows thành chấm đỏ
- **Cuộn len để chơi:** thả một cuộn len, kéo và ném được
- **Tuỳ chọn:** bật/tắt phản ứng với chuột và âm lượng, tự ẩn khi có app toàn màn hình, viền sáng cho nền tối, khởi động cùng Windows

### Về chấm laser

- Con trỏ bận và con trỏ kéo giãn cửa sổ được giữ nguyên. App nào tự vẽ con trỏ riêng thì vẫn hiện con trỏ của app đó.
- Thoát app là con trỏ về như cũ. Nếu app bị tắt ngang (Task Manager) mà chấm đỏ còn, hãy mở lại app rồi tắt laser, hoặc đăng nhập lại Windows.

## Riêng tư

App chỉ đọc vị trí con trỏ, nút chuột, bánh xe, mức âm lượng và kích thước cửa sổ đang mở. Không đọc bàn phím, không vào mạng.

Cài đặt lưu trong `cai-dat.ini` cạnh file exe, hoặc trong `%APPDATA%\MeoTheoChuot` nếu thư mục đó không cho ghi.

## Tự build

Dùng trình biên dịch có sẵn trong Windows, không phải cài thêm gì:

1. `git clone https://github.com/Monomee/cat-follow-mouse.git`, hoặc **Code → Download ZIP** rồi giải nén.
2. Bấm đúp `build.bat` để tạo `MeoTheoChuot.exe`.

## Sửa code

| File | Nội dung |
|---|---|
| `src/Meo.cs` | Chuyển động: lò xo, bước chân, đuôi, động tác |
| `src/Ve.cs` | Hình vẽ và màu lông |
| `src/App.cs` | Cửa sổ trong suốt, đọc chuột, menu, laser |

Sửa xong thì thoát app rồi chạy lại `build.bat`. Muốn thêm thú mới, thêm một mục vào `Skin.Build` trong `src/Ve.cs`.

## Gỡ bỏ

Tắt "Khởi động cùng Windows" trong menu nếu đã bật, thoát app, rồi xoá thư mục.
