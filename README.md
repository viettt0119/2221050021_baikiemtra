# HUMG · Tra cứu và quản lý kết quả thi chuẩn đầu ra ngoại ngữ

Ứng dụng ASP.NET Core MVC trên .NET 10, EF Core và SQLite. Chạy trên máy cục bộ. Tài nguyên giao diện dùng tệp trong wwwroot. Không cần SQL Server hay dịch vụ bên ngoài.

## Chạy từ thư mục chứa baithi.csproj

```powershell
dotnet restore HUMG.slnx
dotnet build HUMG.slnx -c Release --no-restore
dotnet run --project baithi.csproj -c Release --no-build --launch-profile http
```

Mở [trang tra cứu](http://localhost:5116/). Chạy nhanh khi đã cài SDK .NET 10 bằng `dotnet run --project baithi.csproj`. Dừng máy chủ trong terminal bằng Ctrl+C trước khi mở phiên khác trên cùng cổng.

## Trình diễn trong hai phút

1. **Sinh viên** mở trang chủ, nhập mã mẫu **2121000123**, chọn **Đợt 04/2026 · Tiếng Anh · Bậc 3 · 15/11/2026**, bấm **Tra cứu**. Điểm mẫu hai phần là 9 và 6, kết quả đạt. Chọn Đợt 03/2026 với cùng mã sẽ không có kết quả. Mã **2121000125** trong Đợt 04/2026 minh họa bảo lưu phần Nói. Đây là dữ liệu giả lập.
2. **Cán bộ** chọn [Đăng nhập cán bộ](http://localhost:5116/Account/Login). Khi chưa có tài khoản, chỉ máy cục bộ được tạo tài khoản đầu tiên. Tự đặt tên đăng nhập 3–40 ký tự và mật khẩu 8–128 ký tự, xác nhận rồi đăng nhập. Ứng dụng không lưu mật khẩu rõ, không có mật khẩu mặc định. Khởi tạo tài khoản trước khi cho người khác dùng chung máy.
3. Mở **Sinh viên** để thêm hồ sơ, chọn chương trình và năm tốt nghiệp. Có thể ghi nhận một minh chứng đã kiểm tra. Mở **Đợt thi** để tạo kỳ thi với bậc và hai điểm đạt của Hội đồng. Chỉ nhập điểm từ ngày thi trở đi.
4. Chọn **Kết quả thi → Nhập điểm**, tìm sinh viên bằng tên không dấu hoặc mã, chọn kỳ thi, nhập hai điểm rồi lưu. Tải lại, tìm kết quả, bấm tên để in phiếu. Kiểm tra bằng trang tra cứu trong cửa sổ riêng tư. Mỗi sinh viên có tối đa một kết quả trong mỗi kỳ.
5. Nhập nhiều sinh viên qua **Nhập điểm → Nhập từ Excel**. Tải mẫu gồm mã sinh viên, điểm Nghe - Đọc - Viết và điểm Nói. Dùng đúng một trang tính, tối đa 500 dòng dữ liệu, tệp .xlsx tối đa 2 MB, không công thức. Xem trước, kiểm tra và xác nhận trong 10 phút ở cùng phiên. Chỉ thêm mới. Với điểm bảo lưu, dùng biểu mẫu nhập đơn.
6. **Xuất Excel** lấy tất cả các trang theo bộ lọc. **Thống kê** tách lượt thi đạt tại ngày thi và số sinh viên đủ chuẩn hiện tại. Biểu tượng bên cạnh tên cán bộ ở cuối menu dùng để đăng xuất.

## Quy tắc và giới hạn

Áp dụng phần ngoại ngữ trong Quyết định 1164/QĐ-MĐC ngày 02/12/2021 ở thư mục AI-MVC-EXAM. Chỉ xét kết quả chuẩn đầu ra, không quản lý Tin học, phân lớp đầu vào, học phí hoặc điểm học phần.

- Điều 2 quy định chương trình tiêu chuẩn tốt nghiệp đến 2023 cần bậc 2, từ 2024 cần bậc 3. Chất lượng cao cần bậc 4. Tiên tiến xét IELTS ≥ 5.5, TOEIC L&R ≥ 660, TOEFL ITP ≥ 550, TOEFL iBT ≥ 65 hoặc tương đương đã được công nhận. Dùng năm dự kiến trong hồ sơ, cần cập nhật nếu thay đổi.
- Điều 5 và phụ lục 2, 3 được dùng để kiểm tra minh chứng. Cán bộ chịu trách nhiệm xác minh hồ sơ và nhập ngày hết hạn. Chứng chỉ hết hạn không được tính. Thông báo đủ chuẩn là hỗ trợ xét, quyết định chính thức do trường ban hành. JLPT N5 được tính cho mức bậc 2 theo bảng phụ lục 3. Chương trình tiên tiến vẫn cần chứng chỉ riêng.
- Điều 6 chia phần thi máy gồm Nghe, Đọc, Viết và phần phỏng vấn Nói. Ứng dụng dùng thang 10, tối đa hai chữ số thập phân cho mỗi phần. Mức 5 của dữ liệu mẫu chỉ để thử. Ngưỡng từng phần do cán bộ nhập theo Hội đồng, khóa khi đợt có điểm. Phải đạt cả hai phần.
- Phần đã đạt của lần chưa đạt được sử dụng lại khi chọn đúng nguồn gốc cùng sinh viên, ngoại ngữ và bậc, thi sau lần gốc và không quá 12 tháng. Không nối dài bằng cách bảo lưu tiếp. Không sửa hoặc xóa nguồn đang dùng. Kết quả đạt có hiệu lực 24 tháng từ ngày hoàn thành. Dùng ngày Việt Nam, tính cả ngày cuối.
- Trang công khai chỉ trả đúng một phiếu theo mã và kỳ thi. Người biết hai thông tin này có thể xem phiếu. Giới hạn sử dụng trong môi trường local. Chức năng quản lý luôn yêu cầu đăng nhập, kể cả khi chạy mẫu.

## Dữ liệu và kiểm thử

Lần đầu ứng dụng tự chạy migration và tạo 40 hồ sơ, 4 kỳ và 48 kết quả mẫu trong `App_Data/demo.db`. Để khởi động với CSDL riêng trống, đặt `$env:SeedDemo='false'` trong PowerShell trước khi chạy. Khi đó ứng dụng dùng `App_Data/humg.db` và yêu cầu thiết lập tài khoản riêng. Có thể đặt `ConnectionStrings__HUMG` để dùng một đường dẫn SQLite khác. Không đặt vào wwwroot. Cấu hình dữ liệu mẫu chỉ dùng dữ liệu giả.

```powershell
dotnet test tests/App.Tests/App.Tests.csproj -c Release --no-build
node --check wwwroot/js/site.js
```

Xem thêm [CONTRACT.md](CONTRACT.md) và [CHECKLIST.md](CHECKLIST.md) để đối chiếu phạm vi và các phép thử thực tế.

### Kiểm tra tích hợp tùy chọn

Sau khi build Release, chạy tại thư mục gốc trên Windows. Bộ thử dùng cổng 5251 riêng, CSDL tạm và tài khoản ngẫu nhiên. Cần Python 3 với requests, beautifulsoup4 và openpyxl. Tùy chọn trình duyệt cần thêm websocket-client và Chrome tại đường dẫn cài đặt chuẩn ở Program Files. Các thư viện này chỉ dành cho kiểm thử tích hợp.

```powershell
python -X utf8 tests/Smoke/verify.py
python -X utf8 tests/Smoke/verify.py --browser
```
