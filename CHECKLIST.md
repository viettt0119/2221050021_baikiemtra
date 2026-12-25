# Nghiệm thu HUMG · lịch 30 phút

Ngày 25/12/2026, UTC+7. Bắt đầu 13:48:52, khóa tính năng 14:13:52, hạn nộp local 14:18:52. Hạn mới thay thế mốc 60 phút ban đầu. Không có thang điểm. Đề chỉ bao gồm chuẩn đầu ra ngoại ngữ.

| Mã | Điểm | Màn hình hoặc yêu cầu | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|
| C1 | | Khởi tạo, migration, chạy lại | SQLite trống tạo thành công. 40 sinh viên, 4 kỳ, 48 kết quả mẫu. Khởi động lại sau khi thêm 2 kết quả giữ đúng 50 dòng. EF xác nhận khớp migration | Đạt |
| C2 | | Tra cứu công khai | POST mã 2121000123 + Đợt 04/2026 trả đúng phiếu có điểm 9 và 6. Đổi sang đợt 03 hoặc mã khác không trả điểm. Mã thiếu, mã một phần hoặc kỳ sai không lộ phiếu | Đạt |
| C3 | | Cán bộ đăng nhập | Tạo tài khoản đầu tiên trên localhost, thử mật khẩu sai rồi đúng. Không đăng nhập bị chuyển về Login khi truy cập thẳng danh sách, chi tiết, chỉnh sửa, Excel, thống kê, POST xóa. Đăng xuất thu hồi truy cập | Đạt |
| U1 | | Sinh viên và đợt thi | Thêm, tìm tên không dấu, sửa hồ sơ, xóa, kiểm tra trùng, cập nhật cũ, chặn nhập trước ngày thi và khóa đợt đã có kết quả | Đạt |
| S1 | | Hai phần thi | Hai ngưỡng độc lập, sát ngưỡng, điểm âm, trên 10, sai độ chính xác, thiếu điểm, đúng cả hai mới đạt | Đạt |
| S2 | | Bảo lưu và thời hạn | Thử đủ 12 tháng, quá hạn, khác sinh viên, khác bậc, nguồn đã dùng. Từ chối sửa và xóa nguồn đang tham chiếu. Kiểm tra hiệu lực 24 tháng cả ngày nhuận | Đạt |
| S3 | | Bậc và miễn kiểm tra | Kiểm thử năm tốt nghiệp 2023/2024, chất lượng cao, tiên tiến, chứng chỉ Anh, Trung, Nhật, Hàn và hạn chứng chỉ | Đạt |
| C4 | | Nhập điểm | Tạo, xem, sửa, tải lại, bảo lưu, xóa, lưu qua khởi động lại. Chặn mã ngoại không tồn tại, trùng sinh viên trong kỳ, thiếu anti-forgery, sửa bản ghi cũ | Đạt |
| C5 | | Lọc và báo cáo | Tìm kiếm, phân trang 20 dòng, lọc trạng thái, xem thống kê, mở XLSX theo bộ lọc bằng openpyxl, đối chiếu mã và kết quả | Đạt |
| C6 | | Nhập Excel | Tải mẫu, từ chối trùng mã, công thức và hồ sơ thiếu. Xem trước không ghi. Xác nhận ghi 2 dòng, xác nhận lặp giữ nguyên số lượng | Đạt |
| U2 | | Giao diện và JS | node --check thành công. Chrome headless 1440 px và 390 px. Tra cứu và đăng nhập thật, thêm sinh viên tiếng Việt, nhập điểm, tìm lại, xóa dữ liệu thử. Bảng điểm di động vừa khung | Đạt |
| C7 | | Release | Restore thành công, build Release 0 lỗi 0 cảnh báo. 23/23 xUnit đạt, 0 bỏ qua. Bộ thử HTTP và trình duyệt kết thúc thành công | Đạt |
| C8 | | Tin học, SMTP, CI/CD, push và deploy | Không thực hiện | Ngoài đề |

## Bằng chứng và mốc thực hiện

- 13:49–13:53. Chốt hợp đồng, Copilot bàn giao bốn view. OpenCode không có mô hình hoạt động, Codex làm S1. Dùng .NET SDK 10.0.302 và EF Core 10.0.15.
- 14:01. Luồng CRUD ban đầu chạy được. Sau m13 và m14 lúc 14:03–14:06, thay cách chấm tạm bằng quy định PDF, chuyển sang lịch 30 phút và tách cổng sinh viên. Kết quả bảng trên chỉ dùng các phép thử phiên bản cuối.
- 14:09–14:12. Sửa lỗi chuyển đổi số theo vùng trên Windows, thử hai vai trò, sửa phần kiểm tra tên tiếng Việt. Chạy riêng máy chủ thử tại cổng 5251 và CSDL tạm.
- 14:13:17. Build, test, kiểm tra JavaScript và mô hình EF thành công. Chốt tính năng trước phút 25.
- 14:14:16. Kiểm tra trực tiếp http://localhost:5116/ với hai mã mẫu và trường hợp sai kỳ. Trang quản lý yêu cầu thiết lập tài khoản đầu tiên. Không tạo sẵn tài khoản trên bản bàn giao.
- 14:14:21. Chạy lại tests/Smoke/verify.py --browser thành công sau khi sửa đóng kết nối SQLite tạm. Ảnh kiểm tra tạo trong artifacts, gồm portal.png, phone.png, lookup.png, desktop.png và mobile.png.

## Giới hạn

Kiểm tra bằng Chrome headless trên Windows. Chưa thử máy in vật lý, tải đồng thời quy mô lớn hay các trình duyệt khác. Chưa xác thực hồ sơ chứng chỉ với cơ quan cấp. Các ngưỡng mẫu dùng thang 10 và phải được cán bộ đối chiếu trước khi nhập kỳ thật. Không có tích hợp hệ thống dữ liệu trường. Hướng dẫn chạy trong README.md.
