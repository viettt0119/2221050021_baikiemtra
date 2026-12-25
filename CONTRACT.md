# HUMG · Hợp đồng v3 · 25/12/2026

**Thời gian chính thức** 13:48:52–14:18:52 (UTC+7), 30 phút theo cập nhật m13. Khóa tính năng chậm nhất 14:13:52. Ưu tiên luồng công khai và đăng nhập theo m14–m15. Chỉ chạy local, không push, không deploy. Không có thang điểm.

**Phạm vi** Quản lý kết quả thi chuẩn đầu ra ngoại ngữ của sinh viên HUMG. Dùng phần ngoại ngữ trong Quyết định 1164/QĐ-MĐC ngày 02/12/2021, Điều 2, 5, 6 và Phụ lục 2–3. Không triển khai Tin học. Giao diện tham khảo cổng CFI HUMG. Tra cứu bằng đúng mã sinh viên và kỳ thi theo yêu cầu riêng.

Gốc `D:\New folder\baithi`, solution HUMG.slnx, web baithi.csproj, namespace baithi, kiểm thử tests/App.Tests/App.Tests.csproj. Dùng AGENTS.md từ AGENTS.template.md và hướng dẫn trong AI-MVC-EXAM. Không có AI-DOTNET-MVC.md trong gói.

## Quyền ghi đã bàn giao

| Mã | Phiên | File và đầu việc | Kết quả |
|---|---|---|---|
| C1–C5 | Codex a5@msi | Dự án, cấu hình, Program, Data, Migrations, Controllers, Models, Services, UI chính, tests, tài liệu | Tích hợp, giữ toàn bộ quyền ghi cuối |
| U1 | Copilot a6@msi | Views/Students và Views/Exams, mỗi thư mục Index/Edit | Nhận 13:50, bàn giao và dừng ghi 13:52 trước hạn 14:06. Codex cập nhật v2–v3 |
| S1 | OpenCode a7@msi | Services/Features/GradePolicy.cs và tests/App.Tests/GradePolicyTests.cs | Mô hình không hỗ trợ. Gửi lại một lần, xác minh tiến trình đã dừng lúc 13:51. Codex tiếp quản và tự kiểm thử |

Không mở thêm phiên. Chỉ Codex chạy restore, build, migration, máy chủ và kiểm thử.

## Dữ liệu, xét đạt và ràng buộc

- Student có Id số nguyên, Code duy nhất, FullName, ClassName, BirthDate, GraduationYear, ProgramType và minh chứng tùy chọn. Chuẩn yêu cầu theo năm tốt nghiệp và chương trình. Xét miễn bằng chứng chỉ đủ ngưỡng và còn hạn hoặc diện được công nhận theo Điều 5. Chương trình tiên tiến xét riêng theo Điều 2.
- Exam có Id, Name, Language, ExamDate, Level, ComputerMark, SpeakingMark. Tên đợt và ngoại ngữ là một cặp duy nhất. Hội đồng quyết định hai ngưỡng. Không sửa đợt đã có kết quả.
- ExamResult liên kết Student và Exam qua StudentId, ExamId, mỗi cặp duy nhất. Không xóa cha đã có kết quả. Mọi bản ghi nghiệp vụ có Guid Version để kiểm tra ghi đè. Điểm thang 10 lưu theo đơn vị 0,01 trong SQLite.
- GradePolicy.Evaluate(ExamResult) xét độc lập Computer (Nghe, Đọc, Viết) và Speaking (Nói). Cả hai đạt mới đạt kỳ thi. GradePolicy.CanUse xác thực phần bảo lưu từ lần chưa đạt của cùng sinh viên, ngoại ngữ và bậc, trong 12 tháng từ ngày thi gốc. ComputerSourceId hoặc SpeakingSourceId trỏ đến bản gốc được khóa. Không nối hạn. Hiệu lực kết quả đạt 24 tháng. Ngày xét theo giờ Việt Nam.
- Một tài khoản cán bộ đầu tiên do người vận hành tạo trên loopback, không mật khẩu mặc định. Hệ thống xác thực cookie, kiểm tra tài khoản còn tồn tại, bắt buộc anti-forgery trên POST. Không có chế độ tự đăng nhập. Phiên xác thực có hiệu lực tối đa 4 giờ.

## Giao diện và bảo vệ thao tác

| HTTP | Đầu vào và kết quả | Quyền |
|---|---|---|
| GET, POST / hoặc /Lookup/Index | code và examId từ form, LookupPage chứa tối đa một phiếu đúng cặp khóa. Không có kết quả trả thông báo chung | Công khai |
| GET, POST /Account/Login | Thiết lập khi chưa có tài khoản trên localhost hoặc đăng nhập, sau đó chuyển về trang quản lý | Công khai có giới hạn |
| POST /Account/Logout | Xóa phiên và cookie | Cán bộ |
| GET /Students, /Exams | q, danh sách có liên kết lịch sử | Cán bộ |
| GET, POST /Students/Edit/{id}, /Exams/Edit/{id} | Entity với Id, Version. Mã 0 tạo, sai trả lại form, đúng chuyển danh sách | Cán bộ |
| GET /Results | q, studentId, examId, language, status, sort, page, pageSize. ResultsPage với số lượng sau lọc, 10/20/50 dòng | Cán bộ |
| GET, POST /Results/Edit/{id} | ResultForm, xác minh quan hệ, kiểm tra version, nguồn bảo lưu và trùng trong transaction | Cán bộ |
| GET /Results/Details/{id}, /Results/Export | Phiếu in hoặc Excel dùng cùng bộ lọc | Cán bộ |
| POST /Students/Delete/{id}, /Exams/Delete/{id}, /Results/Delete/{id} | Xác nhận và gửi version, chặn xóa nguồn và dữ liệu đang dùng | Cán bộ |
| GET /Import, /Import/Template | Tải mẫu Excel ba cột | Cán bộ |
| POST /Import/Preview, /Import/Confirm | Tối đa 2 MB, 500 dòng, không công thức, chỉ thêm mới. Lưu bản xem trước 10 phút theo phiên. Kiểm tra lại trước khi ghi trong transaction | Cán bộ |
| GET /Home, /Home/Guide | Thống kê và hướng dẫn | Cán bộ |

## Nhật ký

- 13:49 v1 theo lịch 60 phút, chưa có PDF. Đã ghép và chạy luồng nhập điểm ban đầu. Phép tính tạm và thời hạn ban đầu đã được thay thế.
- 14:04 v2 theo lịch EXAM-30, áp dụng PDF. Thay điểm trung bình bốn kỹ năng bằng hai phần thi, thêm bảo lưu, thời hạn, chương trình và minh chứng. Tạo migration ForeignLanguageResults trên CSDL mới.
- 14:06 v3 tách tra cứu công khai và tài khoản cán bộ. Thay đổi do Codex thực hiện sau khi nhận toàn bộ quyền ghi. Kiểm chứng lần cuối trong CHECKLIST.md.
