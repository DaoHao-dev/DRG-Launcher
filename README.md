# DRG Launcher tiếng Việt · Puao v1.2.0

Launcher WPF không chính thức dành cho Deep Rock Galactic trên Windows 64-bit, bản Steam 27475788. Khi mở, ứng dụng tìm game trên máy và hiển thị từng tùy chọn cùng trạng thái hiện tại. Nếu chưa tìm thấy game, dùng **Chọn thư mục** để chọn thư mục Deep Rock Galactic hoặc FSD.

## Giao diện

Ứng dụng đọc ảnh bìa `library_hero.jpg` và logo `logo.png` từ bộ nhớ đệm Steam của trò chơi 548430. Khi thiếu ảnh, ứng dụng hiển thị hình tinh thể và tên game vẽ bằng WPF. Kho mã nguồn không chứa ảnh hay logo của game.

Màn hình chính 708 × 350 hiển thị trạng thái Việt hóa và nút **Chơi qua Steam**. Nhấn **•••** để mở năm mục cài đặt, chọn thư mục, quét lại hoặc xem hướng dẫn. Nhấn **Esc** để đóng hộp thoại hoặc trở về màn hình chính. Kéo vùng ảnh bìa để di chuyển cửa sổ.

## Biên dịch

Trên Windows 64-bit có .NET Framework 4.8, mở PowerShell ở thư mục có `build.ps1` và chạy

```powershell
.\build.ps1 -Test
```

Mở `out\public\DRG Launcher.exe`. Tham số `-Test` kiểm tra màn hình chính, năm mục cài đặt, các hộp thoại khả dụng và nút quay lại. Ảnh `preview.png`, `settings.png` và `fallback.png` được tạo bên cạnh tệp EXE. Kiểm tra này không mở game hay xác nhận các thay đổi trong game.

| Tính năng | Bản biên dịch từ kho Git |
| --- | --- |
| Tìm và mở game, hiển thị ảnh Steam | Có |
| Phụ đề hội thoại | Có, khi đã có cấu hình phù hợp |
| Việt hóa trực tiếp và phông tiếng Việt | Cần gói dữ liệu riêng `pack.gz` |
| Tạo ô bản lưu để thử trang phục | Cần `wardrobe.gz`. Không mở DLC trả phí |
| Phòng 6 người | Thử nghiệm, yêu cầu [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0) tương thích. Chưa kiểm chứng đủ 6 người |

## Bản cá nhân

Nếu bạn đã có đúng ba tệp `pack.gz`, `wardrobe.gz` và `runtime.zip` trong thư mục riêng bên cạnh kho Git, có thể chạy

```powershell
.\build.ps1 -DataDir ..\DRG-Launcher-src -Test
```

Script kiểm tra SHA-256 của từng tệp rồi tạo `out\local\DRG Launcher.exe`. Các tệp này không được tải tự động. Bản cá nhân có tùy chọn cài UE4SS 4.0.0 kèm tập lệnh co-op. Giấy phép UE4SS nằm trong [LICENSE-UE4SS.txt](LICENSE-UE4SS.txt).

## Lưu ý khi sử dụng

- Thoát game và sao lưu tiến trình trước khi thay đổi. Các bản sao lưu do launcher tạo nằm ở `FSD\Saved\DRGLauncher\Backup`.
- Khi dùng Việt hóa, để ngôn ngữ trong game là English. Bản dịch có dùng dịch máy, còn một số đoạn tiếng Anh. Cần tối thiểu 2,8 GB trống khi đổi bản dịch hoặc phông. Steam có thể khôi phục tệp gốc khi cập nhật game.
- Sau khi cài co-op, chủ phòng nhấn Ctrl + F6 tại trạm trước khi mở phòng bạn bè. Shift + F6 khôi phục giới hạn cũ trong phiên. Tránh dùng đồng thời với More Players Balanced.

## Chia sẻ mã nguồn

Chỉ đưa nội dung của kho mã nguồn này lên GitHub. Thư mục `out` và dữ liệu cá nhân đã được loại khỏi Git bằng danh sách cho phép trong `.gitignore`. Nếu thêm tệp mã nguồn mới, cập nhật danh sách đó và kiểm tra bằng `git status` cùng `git ls-files`. Không đính kèm bản lưu, dữ liệu game hoặc bản biên dịch cá nhân vào bản phát hành.
