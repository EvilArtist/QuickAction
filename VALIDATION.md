## MicaWindow trực tiếp, nền đồng nhất — 2026-11-11

- DockWindow kế thừa MicaWPF.Lite.Controls.MicaWindow trong XAML/code-behind; nạp ThemeDictionary/ControlsDictionary. Dùng Acrylic trên chính HWND dock, bỏ cửa sổ nền phụ và vùng Acrylic inset.
- AllowsTransparency=false để dùng nền hệ thống trực tiếp. Góc bo chuẩn Windows (8 DIP) thay cho pill tùy biến. Ô tìm kiếm, hàng ứng dụng và vùng cuộn dùng Background=Transparent; tint phủ thống nhất toàn cửa sổ.
- Animation cập nhật kích thước cửa sổ thật; chặn callback animation lồng khi đặt vị trí native. Các kiểm thử đã đổi để kiểm tra nền bám bounds thay vì giữ envelope native cố định.
- Build đạt, 0 cảnh báo/lỗi. 36 kiểm tra góc alpha, 36 ca pixel desktop ngoài góc, 20 đảo chiều, stalled dispatcher, hide/show, topmost, tìm kiếm/Admin, kéo thả, cỡ icon và opacity đạt. Kiểm tra Settings cũng chạy để kiểm soát ảnh hưởng tài nguyên MicaWPF.
- Ảnh desktop xác nhận không còn dải nền inset lệch màu. Các mô tả layered window, pill và inset Acrylic ở dưới là lịch sử, không còn áp dụng.

## Loại nền đen ngoài góc — 2026-11-11

- Xác nhận HWND nền đã có region bo góc nhưng DWM Acrylic vẫn vẽ ra ngoài. Không phải BorderThickness hoặc Canvas.
- Giữ MicaWPF; giới hạn hình chữ nhật Acrylic nằm hoàn toàn trong Border bo góc. Inset theo radius × (1 − 1/√2), làm tròn theo pixel và thêm một pixel an toàn. Mép ngoài dùng tint WPF không blur; ở opacity thấp có thể thấy khác biệt giữa mép và phần giữa.
- Kiểm tra `--blur` nghiêm ngặt đạt: 36 ca góc/transition ở bốn cạnh, pixel ngoài shape không đổi (max 0); độ tương phản sọc ở giữa giảm 89.50 → 0.00. Nội dung, click, hide/show và topmost đạt.
- `--mica` giờ dùng cùng kiểm thử nghiêm ngặt; đã bỏ nhánh chỉ báo KNOWN DWM LIMIT. Kết quả này thay thế giới hạn tràn góc ghi ở các mục lịch sử dưới.

## Bỏ Canvas khỏi dock — 2026-11-11

- Layout dùng Grid chứa Border nền bo góc và nội dung bên trong; cửa sổ giữ WindowStyle=None, AllowsTransparency=True, Background=Transparent, BorderThickness=0. Không còn Canvas hoặc Canvas.SetLeft/SetTop.
- Border dùng Margin để neo theo cạnh màn hình; nội dung giữ kích thước layout đích trong animation. Clip cục bộ ngăn nội dung con tràn góc Border khi mở/thu. Geometry riêng chỉ phục vụ hit-test và căn nền MicaWPF.
- Build Release đạt, 0 cảnh báo/lỗi. 36 ca alpha, đảo chiều, stalled dispatcher, hide/show, tìm kiếm/Admin, kéo scrollbar/shortcut/dock, 3 cỡ icon × 4 cạnh và opacity đều đạt.
- Giới hạn clip lớp blur DWM của MicaWPF vẫn như đã ghi ở dưới.

## Chuyển DockWindow sang XAML — 2026-11-11

- `QuickAction/DockWindow.xaml` chứa cửa sổ trong suốt, Border/CornerRadius, bố cục dock, template shortcut ghim và hàng ứng dụng, search/empty state, style và tài nguyên animation.
- `QuickAction/DockWindow.xaml.cs` giữ điều phối trạng thái, dữ liệu hiển thị, xử lý click/drag/drop, tray, monitor/DPI và MicaWPF. Không còn dựng các panel/nút/hàng trong C#; helper icon dùng chung vẫn tải icon hệ thống lúc chạy.
- Build Release đạt, không cảnh báo/lỗi. Kiểm thử tìm kiếm, danh sách rỗng, nút Admin, phân biệt kéo scrollbar/dock/shortcut, 3 cỡ icon × 4 cạnh và opacity đạt. 36 ca alpha và các ca animation/đảo chiều/ẩn hiện đạt.
- Kiểm tra ảnh desktop xác nhận tiêu đề, icon, các nút và danh sách hiển thị. Giới hạn blur DWM ngoài góc vẫn tồn tại như mục dưới; đổi sang XAML không khắc phục giới hạn này.

## WPF Border + CornerRadius / MicaWPF — 2026-11-11

- Branch: `codex/feature-wpf-shape-mica`. Người dùng chọn MicaWPF và `Border` + `CornerRadius` cho shape; Settings giữ nguyên.
- Dock dùng `WindowStyle=None`, `AllowsTransparency=true`. Thay Path nền bằng Border; cập nhật bounds và CornerRadius theo animation, giữ geometry chung để clip nội dung con. WPF `DoubleAnimation` + cubic easing thay timer resize.
- `MicaWPF.Lite` 7.1.0 cung cấp Acrylic trên cửa sổ nền không layered. Bounds cửa sổ nền bám Border đang hiển thị; cửa sổ WPF nội dung giữ envelope cố định trong transition. Bỏ dependency build/copy DLL C++.
- Build Release: 0 lỗi, 0 cảnh báo. 66 kiểm thử core đạt ở lượt trước. Kiểm tra lại sau thay Border: 36 ca alpha, 8 ca không resize HWND nội dung giữa frame, 20 lần đảo chiều, stalled dispatcher, hide/show, opacity fallback và 3 cỡ icon × 4 cạnh đều đạt.
- `--mica` kiểm tra Acrylic thật (độ tương phản sọc 89.50 → 0.00), chữ/icon nằm trên nền, nền không chặn click, vòng đời hide/show và topmost: đạt. Báo riêng chênh lệch pixel ngoài góc; không coi đó là kiểm thử clipping đạt.
- **Giới hạn còn tồn tại:** Border.CornerRadius chỉ clip WPF, không clip vật liệu DWM. Pixel ngoài góc vẫn thay đổi 84–171 khi bật blur. `--blur` vẫn giữ assertion nghiêm ngặt và sẽ thất bại tại góc; `--mica` báo `KNOWN DWM LIMIT` cho phần này rồi tiếp tục kiểm tra hành vi khác. Không khẳng định blur bám shape hoàn toàn.
- Windows trước build 22621 dùng WPF tint không Acrylic. Chưa kiểm tra nhiều màn hình vật lý khác DPI.

# Kết quả kiểm tra — 2026-10-28

## Sửa blur tràn góc và lệch animation — 2026-11-02

- Video người dùng cho thấy accent blur vẫn phủ hình chữ nhật ngoài phần WPF bo góc. Kiểm tra cũ đo blur ở giữa và alpha WPF nên đã bỏ sót lỗi; alpha WPF không chứng minh được vùng blur của compositor.
- Thay accent blur/SetWindowRgn bằng Windows Composition HostBackdropBrush. Blur và tint dùng chung container với CompositionRoundedRectangleGeometry; cập nhật offset, size và radius từ chính SetReveal của animation. Giữ cửa sổ native cố định giữa các frame.
- Thành phần C++ nhỏ dùng Windows SDK và C++/WinRT có sẵn trong SDK, build tự động và đóng kèm QuickAction.Native.dll; không tải thư viện bên thứ ba. Không khởi tạo được compositor thì dùng nền WPF đục.
- Build Release đạt, 0 lỗi và 0 cảnh báo. Kiểm tra pixel desktop: nền sọc có độ tương phản 127 khi tắt lớp nền và 0 khi bật blur ở độ đục 30%.
- 36 ca kiểm tra vùng ngoài clip trên desktop đạt: 4 cạnh × (all, 3 frame thu, idle, 3 frame mở, all). Mỗi frame lấy từ 4 tới 4486 điểm ngoài hình bo góc/vùng đang hiển thị; chênh lệch pixel tối đa khi bật lớp nền là 0.
- 36 kiểm tra alpha WPF, 8 ca không resize native giữa frame và các ca hồi quy đảo chiều, mất focus, ẩn/hiện tiếp tục đạt.
- Chưa thay thế kiểm tra nhiều màn hình vật lý khác DPI hoặc kiểm tra FPS bằng profiler trên máy người dùng.

## Khôi phục blur nền — 2026-11-02

**Bản thử đầu tiên, đã được thay thế bởi mục sửa blur tràn góc phía trên.**

- Bật compositor accent blur trên cửa sổ layered; native region bám theo geometry bo góc trong mỗi frame mở/thu. Không resize HWND thêm giữa các frame.
- Giữ tùy chọn độ đục; nền đục khi Windows tắt transparency, dùng high contrast hoặc không hỗ trợ blur.
- Build Release: 0 lỗi, 0 cảnh báo. 36 ca alpha góc và các ca hồi quy animation, đảo chiều, mất focus, ẩn/hiện đều đạt.
- Kiểm tra `--blur` lấy pixel desktop trên nền sọc thật: độ tương phản giảm từ 89.50 khi tắt blur xuống 0.81 khi bật blur ở độ đục 30%. Đây là kiểm tra compositor thực tế, không chỉ RenderTargetBitmap của WPF.
- Chưa kiểm tra trực tiếp nhiều màn hình vật lý khác DPI và fallback high contrast trên phiên người dùng.

## Sửa nhấp nháy / kẹt giữa mở–thu — 2026-10-31

- Animation được cập nhật bởi DispatcherTimer 16 ms và thời gian thực đã trôi qua, không phụ thuộc sự kiện CompositionTarget.Rendering. Sau khi UI chậm, tick tiếp theo chốt trạng thái đích nếu đã đủ 400 ms.
- Yêu cầu đổi sang trạng thái hiện tại không tạo lại giao diện; mất focus khi đang ở dạng viên thuốc không render lại. Chặn render lồng nhau do sự kiện native khi đặt vị trí cửa sổ.
- Hover được kiểm tra bằng tọa độ chuột với geometry đang hiển thị, thay cho IsMouseOver của cửa sổ bao lớn hơn dock. Ẩn dock dừng timer; hiện lại chốt đúng trạng thái.
- Kiểm thử đạt: mất focus, 20 yêu cầu mở lặp, chặn luồng UI 550 ms rồi tiếp tục, ẩn/hiện giữa transition, 20 lần đảo chiều nhanh, 8 ca không resize native giữa frame và 36 ca alpha góc.
- Đây là kiểm tra hồi quy trong harness Windows; chưa tái hiện trực tiếp chuỗi thao tác gây lỗi trên phiên debug của người dùng.

## Sửa giật khi animation — 2026-10-31

- Thay resize HWND từng frame bằng một cửa sổ bao cố định trong transition, chỉ nội suy geometry hiển thị. Kích thước native được chốt ở đầu/cuối; không truy vấn monitor/DPI hoặc thay đổi bố cục nội dung ở mỗi frame.
- Tạm chặn hover và thao tác lên nội dung khi đang chuyển động; xử lý parent của phần tử text khi bắt đầu drag để tránh truyền ContentElement vào VisualTreeHelper.
- Build Release đạt; 8 ca lấy mẫu xác nhận không có native resize qua 15 frame, 36 kiểm tra alpha góc vẫn đạt. Không dùng kết quả này để khẳng định FPS thực tế trên mọi máy.

## Animation kích thước — 2026-10-31

- Mở rộng/thu gọn width và height trong 400 ms, cubic ease-out; cập nhật vị trí ghim và clipping theo từng frame.
- Tôn trọng thiết lập animation của Windows; hủy animation khi kéo hoặc đóng, đổi hướng/màn hình không nội suy qua desktop.
- Kiểm thử lấy mẫu frame 25% xác nhận kích thước trung gian ở 8 trường hợp (pill/all × 4 cạnh); xác nhận animation kết thúc, 36 kiểm tra góc trong suốt tiếp tục đạt.

## Sửa nền ngoài dock — 2026-10-31

- Bỏ DWM Acrylic và clipping bằng region native; chuyển sang `AllowsTransparency=true`, nền cửa sổ transparent, cắt nội dung theo hình bo góc và bỏ đường viền trắng.
- Build Release: 0 lỗi, 0 cảnh báo.
- 36 kiểm tra render đạt ở Left/Right/Top/Bottom, idle/pill/all và 100/150/200%: cả bốn góc có alpha=0, điểm giữa vẫn hiển thị. Xác nhận HWND thật có `WS_EX_LAYERED`.
- Các mức DPI trên là kích thước render trong test, không thay thế kiểm tra nhiều màn hình vật lý khác DPI.
- Đánh đổi rõ ràng: nền dock bán trong suốt, không còn backdrop blur. Mô tả kính mờ bên dưới là kết quả của bản cũ.

## Đã thực hiện

- Build Release WPF/.NET 10: 0 lỗi, 0 cảnh báo.
- 31 kiểm thử lõi và tích hợp đạt: tạo lệnh EXE/BAT/CMD/PS1/MSI, quoting, Unicode, runas, pin/reorder, atomic save/backup/recovery, import/export, ZIP traversal, phiên bản JSON, vị trí bốn cạnh, tọa độ âm và kích thước DPI.
- Chạy EXE harness và script CMD vô hại thực tế: xác nhận chương trình nhận đúng đối số Unicode và có khoảng trắng.
- Kiểm tra trực tiếp Windows UI: Settings hiển thị tiếng Việt; tạo và lưu shortcut Notepad; ghim shortcut; All Apps hiển thị tên, chương trình, Admin, Run và Bỏ ghim; icon EXE được trích xuất.
- Kiểm tra trực tiếp dock bên trái: kính mờ, Settings phía trên, All Apps phía dưới, app ghim ở giữa; đóng All Apps trở về viên thuốc; tự thu về thanh idle 10 × 100.
- Publish self-contained win-x64 hoàn tất; runtimeconfig liệt kê runtime .NET và WindowsDesktop được đóng kèm.

## Chưa kiểm chứng trực tiếp

- Hiển thị đồng thời các tình huống màn hình phụ khác DPI, tháo màn hình khi đang chạy; các phép tính đã có kiểm thử.
- Luồng UAC admin/chọn Cancel, MSI cài đặt thực tế và lỗi chính sách PowerShell trên máy người dùng.
- Startup sau đăng nhập Windows, transparency bị tắt và high contrast, kéo thả/sắp xếp bằng chuột trong mọi hướng dock.

Không coi các mục trên là đã đạt chỉ từ kết quả build hoặc kiểm thử logic. Checklist đầy đủ nằm trong README.

## Chẩn đoán cửa sổ

`QuickAction.exe --diagnostics <đường-dẫn-log>` ghi các bước khởi động, đưa dock lên taskbar và mở All Apps để hỗ trợ kiểm tra bằng công cụ UI. Chế độ chạy thông thường không đưa dock lên taskbar. Không bật chế độ này khi thiết lập startup.
